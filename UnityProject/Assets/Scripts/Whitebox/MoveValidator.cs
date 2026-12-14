using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    public enum MoveType { Move, Capture }

    public struct MoveInfo
    {
        /// <summary>移动起点。仅当用 3 参数构造时有效；2 参数构造时为默认值 (0,0)。</summary>
        public Coord from;
        public Coord to;
        public MoveType type;

        public MoveInfo(Coord to, MoveType t)
        {
            from = default;
            this.to = to;
            type = t;
        }

        /// <summary>带起点的构造（技能钩子需要知道从哪来）。</summary>
        public MoveInfo(Coord from, Coord to, MoveType t)
        {
            this.from = from;
            this.to = to;
            type = t;
        }
    }

    /// <summary>
    /// 走法验证：根据棋子原型计算所有合法落点。
    /// 返回的列表区分"移动"（空格）和"吃子"（敌方占据）。
    /// </summary>
    public static class MoveValidator
    {
        /// <summary>
        /// 计算给定棋子在当前棋盘上的所有合法走法。
        /// </summary>
        public static List<MoveInfo> GetMoves(ChessPiece piece, ChessBoard board)
        {
            switch (piece.archetype)
            {
                case PieceArchetype.Ju:  return GetJuMoves(piece, board);
                case PieceArchetype.Ma:  return GetMaMoves(piece, board);
                case PieceArchetype.Pao: return GetPaoMoves(piece, board);
                case PieceArchetype.Bing:return GetBingMoves(piece, board);
            }
            return new List<MoveInfo>();
        }

        // 车：四方向直线，遇第一个棋子止；若是敌方可吃
        static List<MoveInfo> GetJuMoves(ChessPiece p, ChessBoard b)
        {
            var result = new List<MoveInfo>();
            Coord[] dirs = { new Coord(0,1), new Coord(0,-1), new Coord(1,0), new Coord(-1,0) };
            foreach (var d in dirs)
            {
                Coord c = p.coord + d;
                while (b.IsValid(c))
                {
                    var occupant = b.GetAt(c);
                    if (occupant == null)
                    {
                        result.Add(new MoveInfo(c, MoveType.Move));
                    }
                    else
                    {
                        if (occupant.camp != p.camp)
                            result.Add(new MoveInfo(c, MoveType.Capture));
                        break; // 遇子即止
                    }
                    c = c + d;
                }
            }
            return result;
        }

        // 马：8 个 L 型方向，蹩马腿
        static List<MoveInfo> GetMaMoves(ChessPiece p, ChessBoard b)
        {
            var result = new List<MoveInfo>();
            // 每项：目标偏移 + 蹩马腿偏移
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
                Coord tgt = p.coord + o.target;
                Coord leg = p.coord + o.leg;
                if (!b.IsValid(tgt)) continue;
                // 蹩马腿：腿位有子则不能走
                if (!b.IsEmpty(leg)) continue;
                var occupant = b.GetAt(tgt);
                if (occupant == null)
                    result.Add(new MoveInfo(tgt, MoveType.Move));
                else if (occupant.camp != p.camp)
                    result.Add(new MoveInfo(tgt, MoveType.Capture));
            }
            return result;
        }

        // 炮：移动同车（不可越子）；吃子必须正好隔一个"炮架"
        static List<MoveInfo> GetPaoMoves(ChessPiece p, ChessBoard b)
        {
            var result = new List<MoveInfo>();
            Coord[] dirs = { new Coord(0,1), new Coord(0,-1), new Coord(1,0), new Coord(-1,0) };
            foreach (var d in dirs)
            {
                Coord c = p.coord + d;
                bool jumped = false; // 是否已越过炮架
                while (b.IsValid(c))
                {
                    var occupant = b.GetAt(c);
                    if (!jumped)
                    {
                        if (occupant == null)
                        {
                            result.Add(new MoveInfo(c, MoveType.Move)); // 空格可移动
                        }
                        else
                        {
                            jumped = true; // 第一个子作为炮架
                        }
                    }
                    else
                    {
                        // 已过炮架，找第一个棋子
                        if (occupant != null)
                        {
                            if (occupant.camp != p.camp)
                                result.Add(new MoveInfo(c, MoveType.Capture));
                            break;
                        }
                    }
                    c = c + d;
                }
            }
            return result;
        }

        // 兵：向前一格；过河后可横走；不可后退
        /// <summary>
        /// 兵/卒：十字方向各走一格（不再限制"只能前进、过河才能横走"）。
        ///
        /// 为什么放开：兵是编成体系里的填缝单位——便宜、每回合都能动（1 点行动力）。
        /// 锁成只能前进的话，它连"回防据点"都做不到，玩家就永远没理由带它，
        /// 又会退回"只上名将"的老问题。
        /// 兵的输出不靠走法，靠移动后的十字溅射（见 GameManager.ResolveBingSplash）。
        /// </summary>
        static List<MoveInfo> GetBingMoves(ChessPiece p, ChessBoard b)
        {
            var result = new List<MoveInfo>();
            TryAdd(p, b, new Coord(p.coord.col, p.coord.row - 1), result);   // 上
            TryAdd(p, b, new Coord(p.coord.col, p.coord.row + 1), result);   // 下
            TryAdd(p, b, new Coord(p.coord.col - 1, p.coord.row), result);   // 左
            TryAdd(p, b, new Coord(p.coord.col + 1, p.coord.row), result);   // 右
            return result;
        }

        static void TryAdd(ChessPiece p, ChessBoard b, Coord c, List<MoveInfo> result)
        {
            if (!b.IsValid(c)) return;
            var occupant = b.GetAt(c);
            if (occupant == null)
                result.Add(new MoveInfo(c, MoveType.Move));
            else if (occupant.camp != p.camp)
                result.Add(new MoveInfo(c, MoveType.Capture));
        }
    }
}
