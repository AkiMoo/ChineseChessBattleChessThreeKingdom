using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>攻击类型：近战（走到相邻格打）/ 远程（原地打射程内）。</summary>
    public enum AttackKind
    {
        Melee,      // 近战：需移动到目标相邻格
        Ranged,     // 远程：原地即可攻击射程内目标
    }

    /// <summary>
    /// 攻击范围计算（火纹式：攻击与移动分离）。
    ///
    /// 与移动的区别：
    ///   - 移动受移动力/地形消耗限制
    ///   - 攻击受射程限制，**不受移动力限制**
    ///   - 炮的攻击有"隔子"要求（炮架）
    /// </summary>
    public static class AttackCalculator
    {
        /// <summary>各棋职的攻击类型。</summary>
        public static AttackKind KindOf(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return AttackKind.Ranged;  // 车：原地可打，但射程只有贴身 1 格
                case PieceArchetype.Pao:   return AttackKind.Ranged;  // 炮：隔子远程
                case PieceArchetype.Shi:   return AttackKind.Ranged;  // 士：正交十字 2 格
                case PieceArchetype.Ma:    return AttackKind.Melee;   // 马：跳跃近战
                case PieceArchetype.Xiang: return AttackKind.Ranged;  // 象：斜线长射（后方支援）
                case PieceArchetype.Jiang: return AttackKind.Melee;
                case PieceArchetype.Bing:  return AttackKind.Melee;
                default:                   return AttackKind.Melee;
            }
        }

        /// <summary>象的斜线射程没有上限，用一个足够大的哨兵值表示（不会被棋盘边界触及）。</summary>
        public const int UnlimitedRange = 99;

        /// <summary>
        /// 各棋职的攻击射程（格数）。
        ///
        /// 原则上射程有限：射程一旦无限，"移动到哪"就不再影响输出，距离感随之消失。
        /// **唯一例外是象**——它是坐镇后方的远程支援，移动被"不过河"锁死，
        /// 若射程再有限，它就既到不了前线也打不到前线，彻底变成摆设。
        /// 所以给象"斜线不限距离、遇子止"，用射界换走位，和炮的"正交隔子"形成对照。
        ///
        /// 车是个例外中的例外：**移动 4 格直线滑行（冲得远），出手却只够正交 1 格**。
        /// 它的价值从"远远打"变成了"冲进去、贴身重击"——想打人就必须先花掉移动贴上去，
        /// 于是"车从哪条线切入"重新变成决策，而不是站在后排白嫖输出。
        ///
        /// 当前威胁半径：车 4+1=5，炮 4+3=7（需炮架），象 2+∞（受斜线遮挡约束），
        /// 士 1+2=3，其余 ≤3。
        /// </summary>
        public static int RangeOf(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return 1;   // 正交十字 1 格（贴身直击）
                case PieceArchetype.Pao:   return 3;   // 直线 3 格（需炮架）
                case PieceArchetype.Shi:   return 2;   // 正交十字 2 格
                case PieceArchetype.Xiang: return UnlimitedRange;  // 斜线不限距离，遇子止
                default:                   return 1;   // 其余近战 1 格
            }
        }

        /// <summary>
        /// 计算从 from 位置出发、该棋职能攻击到的所有格子。
        /// 不考虑移动力（火纹式：可先移动再攻击）。
        /// </summary>
        /// <param name="from">攻击发起位置（可能是移动后的位置）。</param>
        public static List<Coord> GetAttackRange(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            if (piece == null || map == null) return result;

            switch (piece.archetype)
            {
                // 车：移动仍是直线滑行（见 MovePatterns.Line），出手只够贴身正交 1 格
                case PieceArchetype.Ju:    return GetCrossRange(from, map, board,
                                                PieceArchetype.Ju, RangeOf(PieceArchetype.Ju));
                case PieceArchetype.Pao:   return GetPaoRange(from, map, board);
                case PieceArchetype.Shi:   return GetShiRange(from, map, board);
                // 马：日字落点 + 角色专属的贴身十字（CharacterDefinition.crossAttackRange）。
                // 只给日字的话，马跳到敌人**身边**反而打不着，「咆哮」这种贴身震退技能永远没机会触发。
                case PieceArchetype.Ma:    return WithPersonalCross(piece, from, map, board,
                                                GetKnightRange(from, map, board));
                case PieceArchetype.Xiang: return GetElephantRange(from, map, board);
                case PieceArchetype.Jiang: return GetStepRange(from, map, board);
                case PieceArchetype.Bing:  return GetPawnRange(piece, from, map, board);
            }
            return result;
        }

        /// <summary>
        /// 正交十字 N 格，遇子止。
        ///
        /// 三个使用者共用这一把尺子：士的正面十字 2 格、车的贴身 1 格、关羽「武圣」余击的 2 格。
        /// 不分开写的原因——它们只是格数不同，形状必须完全一致，
        /// 否则"正交十字"这四个字会对应出三种手感，玩家没法靠直觉判断距离。
        /// </summary>
        public static List<Coord> GetCrossRange(Coord from, BattleMap map, ChessBoard board,
            PieceArchetype arch, int maxRange)
        {
            var result = new List<Coord>();
            if (map == null) return result;
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = from + d;
                int dist = 1;
                while (map.IsValid(c) && dist <= maxRange)
                {
                    if (!map.IsPassable(c, arch)) break;

                    result.Add(c);
                    if (board != null && !board.IsEmpty(c)) break;   // 遇子止步
                    c = c + d;
                    dist++;
                }
            }
            return result;
        }

        /// <summary>
        /// 士式（盾角）：**正交四向**各最多 2 格，遇子止。
        ///
        /// 与走法刻意错开方向——士沿斜线靠位（锚定友军），却朝正面十字出手。
        /// 它站在友军的斜角上，能打到的是友军正前方那片区域，
        /// 所以士的职责是"替友军看住正面"，而不是自己冲锋。
        /// </summary>
        static List<Coord> GetShiRange(Coord from, BattleMap map, ChessBoard board)
            => GetCrossRange(from, map, board, PieceArchetype.Shi, RangeOf(PieceArchetype.Shi));

        // ===== 关羽「武圣」：击杀后的余击 =====

        /// <summary>
        /// 「武圣」余击的射程：正交十字 2 格。
        ///
        /// 为什么不是"再打一次正常射程"：车的射程只有 1 格，
        /// 若余击也用 1 格，关羽杀完人还得先挪一步才能补刀，"连斩"就成了空话。
        /// 给到 2 格，等于"杀完这个，顺手够到它身后那一圈"——
        /// 清线的感觉出来了，又不会远到变成全屏点杀。
        /// </summary>
        public const int WushengRange = 2;

        /// <summary>武圣余击能覆盖的格（不论有没有人）。</summary>
        public static List<Coord> GetWushengRange(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board)
        {
            if (piece == null) return new List<Coord>();
            return GetCrossRange(from, map, board, piece.archetype, WushengRange);
        }

        /// <summary>武圣余击能打到的敌方格。</summary>
        public static List<Coord> GetWushengStrikeTargets(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board)
        {
            var list = new List<Coord>();
            if (piece == null || board == null) return list;

            foreach (var c in GetWushengRange(piece, from, map, board))
            {
                var occ = board.GetAt(c);
                if (occ != null && occ.camp != piece.camp && occ.IsAlive)
                    list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// 角色专属射界：在棋职默认射界之外，再补一圈**贴身正交**（`CharacterDefinition.crossAttackRange`）。
        ///
        /// 目前只有张飞用到（马 + 1 格正交）：马的日字落点天然跳过"紧贴着自己"的那四格，
        /// 于是"跳到敌阵里挥矛"这个动作打不到任何贴身的敌人，他的「咆哮」也就没有触发机会。
        /// 补 1 格正交后，马落到人堆边上能直接开打，震退才有用武之地。
        /// 这是角色私人射界，不改棋职规则——别的马仍然只有日字。
        /// </summary>
        static List<Coord> WithPersonalCross(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board, List<Coord> baseCells)
        {
            if (piece == null || map == null) return baseCells;
            if (piece.characterDef == null || piece.characterDef.crossAttackRange <= 0) return baseCells;

            foreach (var c in GetCrossRange(from, map, board, piece.archetype, piece.characterDef.crossAttackRange))
                if (!baseCells.Contains(c)) baseCells.Add(c);
            return baseCells;
        }

        /// <summary>炮式：直线延伸至射程上限，越过第一个子（炮架）后，第一个棋子可打。</summary>
        static List<Coord> GetPaoRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            int maxRange = RangeOf(PieceArchetype.Pao);
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = from + d;
                bool jumped = false;
                int dist = 1;
                while (map.IsValid(c) && dist <= maxRange)
                {
                    if (!map.IsPassable(c, PieceArchetype.Pao)) break;

                    var occ = board != null ? board.GetAt(c) : null;
                    if (!jumped)
                    {
                        if (occ != null) jumped = true;   // 第一个子 = 炮架
                    }
                    else
                    {
                        if (occ != null)
                        {
                            result.Add(c);
                            break;
                        }
                    }
                    c = c + d;
                    dist++;
                }
            }
            return result;
        }

        /// <summary>马式：8 个 L 型落点（含蹩马腿）。</summary>
        static List<Coord> GetKnightRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            var offsets = new (Coord target, Coord leg)[]
            {
                (new Coord( 1, 2), new Coord( 0, 1)),
                (new Coord(-1, 2), new Coord( 0, 1)),
                (new Coord( 1,-2), new Coord( 0,-1)),
                (new Coord(-1,-2), new Coord( 0,-1)),
                (new Coord( 2, 1), new Coord( 1, 0)),
                (new Coord( 2,-1), new Coord( 1, 0)),
                (new Coord(-2, 1), new Coord(-1, 0)),
                (new Coord(-2,-1), new Coord(-1, 0)),
            };
            foreach (var o in offsets)
            {
                Coord tgt = from + o.target;
                Coord leg = from + o.leg;
                if (!map.IsValid(tgt)) continue;
                if (!map.IsPassable(tgt, PieceArchetype.Ma)) continue;
                if (board != null && !board.IsEmpty(leg)) continue;
                if (!map.IsPassable(leg, PieceArchetype.Ma)) continue;
                result.Add(tgt);
            }
            return result;
        }

        /// <summary>
        /// 象式（丞相）：**斜线不限距离，遇子止**。
        ///
        /// 这是象唯一的"强"处，也是它存在的理由：移动被不过河锁在后五排，
        /// 若射界再短，它就既走不出去也打不出去。用"远射"换"走不动"，
        /// 于是象的玩法从"去前线"变成"研究怎么让斜线别被自己人堵住"。
        /// 注意攻击不吃"塞象眼"——塞眼只限制田字跳，不限制斜线射界。
        /// </summary>
        static List<Coord> GetElephantRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = from + d;
                while (map.IsValid(c))
                {
                    if (!map.IsPassable(c, PieceArchetype.Xiang)) break;

                    result.Add(c);
                    if (board != null && !board.IsEmpty(c)) break;   // 遇子止步
                    c = c + d;
                }
            }
            return result;
        }

        /// <summary>将式：八方向 1 格（与移动一致，贴身后四斜也能打）。</summary>
        static List<Coord> GetStepRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            foreach (var d in Dirs.All)
            {
                Coord c = from + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Jiang)) continue;
                result.Add(c);
            }
            return result;
        }

        /// <summary>兵式：十字四向各 1 格（与兵的四向走法保持一致，走得到就打得着）。</summary>
        static List<Coord> GetPawnRange(ChessPiece piece, Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            var deltas = new List<Coord>
            {
                new Coord(0, 1), new Coord(0, -1), new Coord(1, 0), new Coord(-1, 0)
            };

            foreach (var d in deltas)
            {
                Coord c = from + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Bing)) continue;
                result.Add(c);
            }
            return result;
        }

        /// <summary>
        /// 取"从 from 位置出发，能实际攻击到的敌方棋子"。
        /// 即攻击范围内且有敌方棋子的格。
        /// </summary>
        public static List<ChessPiece> GetAttackableEnemies(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board)
        {
            var list = new List<ChessPiece>();
            if (board == null) return list;

            foreach (var c in GetAttackRange(piece, from, map, board))
            {
                var occ = board.GetAt(c);
                if (occ != null && occ.camp != piece.camp && occ.IsAlive)
                    list.Add(occ);
            }
            return list;
        }

        /// <summary>
        /// 取"从 from 位置出发，能实际攻击到的敌方棋子坐标"。
        /// 即攻击范围内且有敌方棋子的格（供 UI 高亮 / GameManager 判定用）。
        /// </summary>
        public static List<Coord> GetAttackableEnemyCoords(ChessPiece piece, Coord from,
            BattleMap map, ChessBoard board)
        {
            var list = new List<Coord>();
            if (board == null) return list;

            foreach (var c in GetAttackRange(piece, from, map, board))
            {
                var occ = board.GetAt(c);
                if (occ != null && occ.camp != piece.camp && occ.IsAlive)
                    list.Add(c);
            }
            return list;
        }

        /// <summary>
        /// 计算某棋子在当前位置的"威胁范围"（用于 AI 与 UI 显示）。
        /// </summary>
        public static List<Coord> GetThreatRange(ChessPiece piece, BattleMap map, ChessBoard board)
            => GetAttackRange(piece, piece.coord, map, board);
    }
}
