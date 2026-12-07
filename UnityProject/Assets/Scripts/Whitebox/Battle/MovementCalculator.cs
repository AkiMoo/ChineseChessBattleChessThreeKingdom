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
                case PieceArchetype.Ju:    return 3;   // 车：重装突击
                case PieceArchetype.Pao:   return 4;   // 炮：远程火力（射程无限但需炮架，靠机动找位）
                case PieceArchetype.Ma:    return 1;   // 马：跳跃一次（象棋式，8 个落点）
                case PieceArchetype.Xiang: return 2;   // 象：中距
                case PieceArchetype.Shi:   return 2;   // 士：斜线护卫（机动低于车，定位是护航）
                case PieceArchetype.Jiang: return 1;   // 将：指挥
                case PieceArchetype.Bing:  return 1;   // 兵：消耗
                default:                   return 2;
            }
        }

        /// <summary>该棋职是否"直线型"（移动不可拐弯）。车/炮=正交，士=斜交。</summary>
        public static bool IsStraightLine(PieceArchetype a)
            => a == PieceArchetype.Ju || a == PieceArchetype.Pao || a == PieceArchetype.Shi;

        /// <summary>该棋职的直线方向集（士走斜线，其余走正交）。</summary>
        static Coord[] StraightDirs(PieceArchetype a)
            => a == PieceArchetype.Shi ? Dirs.Diagonal : Dirs.Orthogonal;

        /// <summary>
        /// 计算某棋子的移动范围。
        /// 返回的格子均可到达（空格）或可攻击（敌方占据）。
        /// </summary>
        public static List<ReachableStep> GetReachable(ChessPiece piece, BattleMap map, ChessBoard board)
        {
            var result = new List<ReachableStep>();
            if (piece == null || map == null) return result;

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
    }
}
