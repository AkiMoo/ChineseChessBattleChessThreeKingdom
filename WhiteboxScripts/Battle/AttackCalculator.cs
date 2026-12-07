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
                case PieceArchetype.Ju:    return AttackKind.Ranged;  // 车：直线远程
                case PieceArchetype.Pao:   return AttackKind.Ranged;  // 炮：隔子远程
                case PieceArchetype.Shi:   return AttackKind.Ranged;  // 士：斜线远程（主教）
                case PieceArchetype.Ma:    return AttackKind.Melee;   // 马：跳跃近战
                case PieceArchetype.Xiang: return AttackKind.Melee;
                case PieceArchetype.Jiang: return AttackKind.Melee;
                case PieceArchetype.Bing:  return AttackKind.Melee;
                default:                   return AttackKind.Melee;
            }
        }

        /// <summary>各棋职的攻击射程（0 = 无限，仅受阻挡）。</summary>
        public static int RangeOf(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return 0;   // 直线无限
                case PieceArchetype.Pao:   return 0;   // 直线无限（需隔子）
                case PieceArchetype.Shi:   return 3;   // 斜线 3 格（护卫，不该有车级射程）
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
                case PieceArchetype.Ju:    return GetLineRange(from, map, board);
                case PieceArchetype.Pao:   return GetPaoRange(from, map, board);
                case PieceArchetype.Shi:   return GetBishopRange(from, map, board);
                case PieceArchetype.Ma:    return GetKnightRange(from, map, board);
                case PieceArchetype.Xiang: return GetElephantRange(from, map, board);
                case PieceArchetype.Jiang: return GetStepRange(from, map, board);
                case PieceArchetype.Bing:  return GetPawnRange(piece, from, map, board);
            }
            return result;
        }

        /// <summary>
        /// 士式（主教）：四斜方向延伸，遇子止（该格进入范围，但不再延伸）。
        /// 射程上限 RangeOf(Shi)=3 格——士是护卫，不该拥有车级的无限斜线射程。
        /// </summary>
        static List<Coord> GetBishopRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            int maxRange = RangeOf(PieceArchetype.Shi);
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = from + d;
                int dist = 1;
                while (map.IsValid(c) && dist <= maxRange)
                {
                    if (!map.IsPassable(c, PieceArchetype.Shi)) break;

                    result.Add(c);
                    if (board != null && !board.IsEmpty(c)) break;   // 遇子止步
                    c = c + d;
                    dist++;
                }
            }
            return result;
        }

        /// <summary>车式直线：四方向延伸，遇子止（该格进入范围，但不再延伸）。</summary>
        static List<Coord> GetLineRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = from + d;
                while (map.IsValid(c))
                {
                    if (!map.IsPassable(c, PieceArchetype.Ju)) break;

                    result.Add(c);
                    if (board != null && !board.IsEmpty(c)) break;   // 遇子止步
                    c = c + d;
                }
            }
            return result;
        }

        /// <summary>炮式：直线延伸，越过第一个子（炮架）后，第一个棋子可打。</summary>
        static List<Coord> GetPaoRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = from + d;
                bool jumped = false;
                while (map.IsValid(c))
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

        /// <summary>象式：4 个田字落点（含塞象眼）。</summary>
        static List<Coord> GetElephantRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            var targets = new Coord[]
            {
                new Coord( 2, 2), new Coord( 2,-2), new Coord(-2, 2), new Coord(-2,-2)
            };
            foreach (var t in targets)
            {
                Coord tgt = from + t;
                Coord eye = from + new Coord(t.col / 2, t.row / 2);
                if (!map.IsValid(tgt)) continue;
                if (!map.IsPassable(tgt, PieceArchetype.Xiang)) continue;
                if (board != null && !board.IsEmpty(eye)) continue;
                if (!map.IsPassable(eye, PieceArchetype.Xiang)) continue;
                result.Add(tgt);
            }
            return result;
        }

        /// <summary>将式：正交 1 格。</summary>
        static List<Coord> GetStepRange(Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = from + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Jiang)) continue;
                result.Add(c);
            }
            return result;
        }

        /// <summary>兵式：向前 1 格；跨中线后可横打。</summary>
        static List<Coord> GetPawnRange(ChessPiece piece, Coord from, BattleMap map, ChessBoard board)
        {
            var result = new List<Coord>();
            int forward = piece.camp == Camp.Player ? -1 : 1;
            var deltas = new List<Coord> { new Coord(0, forward) };

            bool crossed = piece.camp == Camp.Player
                ? from.row < map.Rows / 2
                : from.row >= map.Rows / 2;
            if (crossed)
            {
                deltas.Add(new Coord(1, 0));
                deltas.Add(new Coord(-1, 0));
            }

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
