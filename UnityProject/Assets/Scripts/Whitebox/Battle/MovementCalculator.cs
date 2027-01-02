using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 移动范围计算：把"走法模式（象棋几何）" + "移动力" + "地形消耗"结合起来。
    ///
    /// 关键：不同棋职的"可拐弯性"不同：
    ///   - 直线类（车/炮=正交，士=斜交）：一旦选定方向就不能拐弯 → 方向锁定推进
    ///   - 跳跃类（马/象）：每次跳跃可换方向 → 普通 BFS
    ///   - 兵/将：单步，无所谓
    /// </summary>
    public static class MovementCalculator
    {
        /// <summary>各棋职的默认移动力。</summary>
        public static int DefaultMoveRange(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return 4;   // 车：重装突击。移动 4 格滑行找位置，落地后只够贴身打 1 格
                case PieceArchetype.Pao:   return 4;   // 炮：全靠机动找炮架位，与车并列全场最高
                // 马/象的"移动力"是**跳数**，不是格数：1 = 一个日字（8 个落点）。
                // 曾经写成 2（连跳两次），结果是开阔地可达 40 格、最远 4 格——马比车还快，
                // 蓝区铺满半个盘面。连跳改由羁绊/技能给（移 +1 就是两跳），基础只走一步。
                case PieceArchetype.Ma:    return 1;   // 马：一回合一个日字，和象棋同一节奏
                case PieceArchetype.Xiang: return 2;   // 象：中距
                case PieceArchetype.Shi:   return 1;   // 士：斜 1 格 / 锚定友军，一回合一动
                case PieceArchetype.Jiang: return 1;   // 将：指挥
                case PieceArchetype.Bing:  return 1;   // 兵：消耗
                default:                   return 2;
            }
        }

        /// <summary>该棋职是否"直线型"（移动不可拐弯）。车/炮=正交。</summary>
        public static bool IsStraightLine(PieceArchetype a)
            => a == PieceArchetype.Ju || a == PieceArchetype.Pao;

        /// <summary>
        /// 该棋职是否"跳跃型"（马/象）。
        ///
        /// 跳跃型的移动力是**跳数**，所以「移 +1」对它不是"多走一格"，而是"多跳一次"——
        /// 马 1 跳是 8 格，2 跳直接变 40 格（半个盘面），等于把羁绊的 +1 放大成翻倍。
        /// 因此跳跃型**不吃任何移动力加成**（羁绊/光环都一样），想给它加机动只能靠
        /// 授予走法（MoveExtendEffect 的 grantExtraArchetype）或技能，不能用 +N 调。
        /// </summary>
        public static bool IsJumpType(PieceArchetype a)
            => a == PieceArchetype.Ma || a == PieceArchetype.Xiang;

        /// <summary>该棋职的直线方向集（车/炮走正交）。</summary>
        static Coord[] StraightDirs(PieceArchetype a) => Dirs.Orthogonal;

        /// <summary>
        /// 计算某棋子的移动范围。
        /// 返回的格子均可到达（空格）或可攻击（敌方占据）。
        /// </summary>
        public static List<ReachableStep> GetReachable(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var result = new List<ReachableStep>();
            if (piece == null || map == null) return result;

            // 士的移动是"锚定友军"而非逐格推进，BFS 表达不了，单独走一条分支。
            if (piece.archetype == PieceArchetype.Shi)
                return GetShiReachable(piece, map, board);

            return IsStraightLine(piece.archetype)
                ? GetReachableStraight(piece, map, board)
                : GetReachableJumping(piece, map, board);
        }

        // ===== 直线型（车/炮=正交，士=斜交）：方向锁定，不拐弯 =====

        static List<ReachableStep> GetReachableStraight(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var result = new List<ReachableStep>();
            int moveRange = piece.EffectiveMoveRange;
            var dirs = StraightDirs(piece.archetype);

            foreach (var d in dirs)
            {
                Coord c = piece.coord + d;
                int cost = 0;

                while (map.IsValid(c))
                {
                    var def = map.GetTerrainDef(c);
                    if (!def.IsPassable) break;

                    cost += def.moveCost;
                    if (cost > moveRange) break;

                    var occ = board != null ? board.GetAt(c) : null;
                    if (occ != null)
                    {
                        if (occ.camp != piece.camp)
                            result.Add(new ReachableStep(c, cost, true));
                        break;   // 遇子止步（不分敌我）
                    }

                    result.Add(new ReachableStep(c, cost, false));
                    c = c + d;
                }
            }
            return result;
        }

        // ===== 跳跃型（马/象/士/兵/将）：BFS 逐跳，可换方向 =====

        static List<ReachableStep> GetReachableJumping(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var result = new List<ReachableStep>();
            int moveRange = piece.EffectiveMoveRange;
            var pattern = MovePatterns.Get(piece.archetype);

            var cost = new Dictionary<Coord, int>();
            var info = new Dictionary<Coord, ReachableStep>();
            var settled = new HashSet<Coord>();

            var start = piece.coord;
            var open = new List<Coord> { start };
            cost[start] = 0;

            while (open.Count > 0)
            {
                int bestIdx = 0;
                for (int i = 1; i < open.Count; i++)
                    if (cost[open[i]] < cost[open[bestIdx]]) bestIdx = i;
                Coord cur = open[bestIdx];
                open.RemoveAt(bestIdx);

                if (!settled.Add(cur)) continue;
                int curCost = cost[cur];
                if (curCost >= moveRange) continue;

                foreach (var step in pattern.Extend(cur, map, board, piece.camp))
                {
                    // 在敌境升变的象可以向己方退回。回到本方五行后重新遵守不过河限制。
                    if (piece.archetype == PieceArchetype.Xiang && !InOwnZone(piece.camp, step.coord, map)
                        && !(piece.promotedThisBattle && !InOwnZone(piece.camp, cur, map)
                             && (piece.camp == Camp.Player ? step.coord.row > cur.row : step.coord.row < cur.row)))
                        continue;

                    var def = map.GetTerrainDef(step.coord);
                    if (!def.IsPassable) continue;

                    // 跳跃型单位（马/象）：每一跳固定消耗 1，与落点地形无关。
                    // 理由：象棋的"马"是跳过障碍物落子，不是"走过去"，
                    // 地形只决定能否落脚（IsPassable），不该按 moveCost 累加，
                    // 否则跳到森林(2)/山地(3)会一次耗尽移动力，表现为"走不动"。
                    int nextCost = curCost + 1;
                    if (nextCost > moveRange) continue;

                    if (!cost.TryGetValue(step.coord, out int prev) || nextCost < prev)
                    {
                        cost[step.coord] = nextCost;
                        info[step.coord] = new ReachableStep(step.coord, nextCost, step.isCapture);

                        if (!step.isCapture)
                        {
                            var occ = board != null ? board.GetAt(step.coord) : null;
                            if (occ == null) open.Add(step.coord);
                        }
                    }
                }
            }

            cost.Remove(start);
            info.Remove(start);
            foreach (var kv in info) result.Add(kv.Value);
            return result;
        }

        /// <summary>只取可移动到的空格。</summary>
        public static List<Coord> GetMoveTargets(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var list = new List<Coord>();
            foreach (var s in GetReachable(piece, map, board))
                if (!s.isCapture) list.Add(s.coord);
            return list;
        }

        /// <summary>只取可攻击的敌方目标格。</summary>
        public static List<Coord> GetAttackTargets(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var list = new List<Coord>();
            foreach (var s in GetReachable(piece, map, board))
                if (s.isCapture) list.Add(s.coord);
            return list;
        }

        // ===== 士（盾角）：斜 1 格 + 锚定友军斜角 =====

        /// <summary>
        /// 士的可达格，两种来源：
        ///   ① 斜线 1 格（基础步，保证散阵时不至于彻底动不了）；
        ///   ② 沿斜线找到**最近的己方棋子** A，落到 A 的斜前/斜后格。
        ///
        /// ② 的判定（用户定的"盾角"规则）：
        ///   - 扫描途中遇到**敌方**棋子 → 该方向整条作废，够不到后面的 A；
        ///   - 斜线上有多个己方棋子，只认离自己最近的那个，后面的不作数；
        ///   - 允许**穿过 A 本身**落到 A 的远侧格（这是"贴到友军前面挡刀"的关键一步）；
        ///   - 落点上若站着敌方棋子，就是象棋式吃子：标记 isCapture，能否真吃由 R6 的确定击杀把关。
        ///
        /// 移动力只用来表达"一回合动一次"，锚定本身不限距离——
        /// 距离完全由最近的友军位置决定，阵型越密士越灵活，散阵则退化回斜 1 格。
        /// </summary>
        static List<ReachableStep> GetShiReachable(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var result = new List<ReachableStep>();
            if (piece == null || map == null) return result;

            var seen = new HashSet<Coord>();

            // ① 斜线 1 格。落点上若有敌人，就是象棋式"走过去吃"——
            //    这里只标 isCapture，是否真吃由 R6 的"确定击杀"把关。
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = piece.coord + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Shi)) continue;

                var occ = board != null ? board.GetAt(c) : null;
                if (occ != null)
                {
                    if (occ.camp != piece.camp && seen.Add(c))
                        result.Add(new ReachableStep(c, 1, true));
                    continue;   // 己方占位不能停
                }
                if (seen.Add(c)) result.Add(new ReachableStep(c, 1, false));
            }

            // ② 锚定：沿斜线找最近的己方棋子
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = piece.coord + d;
                while (map.IsValid(c))
                {
                    var occ = board != null ? board.GetAt(c) : null;
                    if (occ != null)
                    {
                        if (occ.camp != piece.camp) break;    // 敌方挡路，整条方向作废

                        // 找到锚点 A = c：近侧格（与士之间）与远侧格（穿过 A 之后）都可落
                        TryAddAnchor(result, seen, c - d, piece, map, board);
                        TryAddAnchor(result, seen, c + d, piece, map, board);
                        break;
                    }
                    if (!map.IsPassable(c, PieceArchetype.Shi)) break;
                    c = c + d;
                }
            }

            return result;
        }

        /// <summary>锚点落点校验：界内、可通行；友军占位不可停，敌方占位记为吃子步。</summary>
        static void TryAddAnchor(List<ReachableStep> result, HashSet<Coord> seen,
            Coord at, ChessPiece piece, BattleMap map, ChessBoard board)
        {
            if (at == piece.coord) return;                       // A 紧贴士时，近侧格就是自己
            if (!map.IsValid(at)) return;
            if (!map.IsPassable(at, PieceArchetype.Shi)) return;

            var occ = board != null ? board.GetAt(at) : null;
            if (occ != null && occ.camp == piece.camp) return;   // 友军占位不能停

            if (seen.Add(at)) result.Add(new ReachableStep(at, 1, occ != null));
        }

        /// <summary>
        /// 该格是否落在某阵营的"己方前 5 行"内。
        /// 玩家在下方（row 大），AI 在上方（row 小），所以两侧的判定方向相反。
        /// </summary>
        static bool InOwnZone(Camp camp, Coord c, BattleMap map)
        {
            int rows = map.Rows;
            int limit = System.Math.Min(5, rows);
            return camp == Camp.Player ? c.row >= rows - limit : c.row < limit;
        }
    }
}
