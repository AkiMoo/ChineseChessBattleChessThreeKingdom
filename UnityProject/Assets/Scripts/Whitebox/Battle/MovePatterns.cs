using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 走法模式：定义"从某格出发，能**一步**走到哪些相邻格"。
    ///
    /// 重要：Extend 只返回"单步可达的相邻格"，不返回整条射线。
    /// 这样 MovementCalculator 的 BFS 才能逐格累积地形消耗与移动力。
    ///
    /// 象棋走法 = 单步几何形状（直线 1 格 / L型跳跃 / 田字跳跃 …）
    /// 火纹移动力 = BFS 能走多少步
    /// </summary>
    public interface IMovePattern
    {
        /// <summary>
        /// 返回从 origin 出发、"一步"能到达的相邻格。
        /// 已考虑该步的阻挡（遇子止步、蹩腿、塞眼），但不考虑移动力与地形消耗。
        /// </summary>
        /// <param name="moverCamp">移动者阵营（判断目标格是敌是可吃、还是己方不可去）。</param>
        IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp);
    }

    /// <summary>可达格 + 到达它的"几何步数"（BFS 中恒为 1，保留字段便于扩展）。</summary>
    public struct ReachableStep
    {
        public Coord coord;
        /// <summary>几何步数（单步扩展恒为 1）。</summary>
        public int steps;
        /// <summary>是否被敌方棋子占据（可吃）。</summary>
        public bool isCapture;

        public ReachableStep(Coord c, int s, bool capture)
        {
            coord = c;
            steps = s;
            isCapture = capture;
        }
    }

    /// <summary>四方向偏移常量。</summary>
    public static class Dirs
    {
        public static readonly Coord[] Orthogonal =
        {
            new Coord(0, 1), new Coord(0, -1), new Coord(1, 0), new Coord(-1, 0)
        };

        public static readonly Coord[] Diagonal =
        {
            new Coord(1, 1), new Coord(1, -1), new Coord(-1, 1), new Coord(-1, -1)
        };

        /// <summary>八方向（正交 + 斜交）。将帅用它——没有九宫限制，但只走一格。</summary>
        public static readonly Coord[] All =
        {
            new Coord(0, 1), new Coord(0, -1), new Coord(1, 0), new Coord(-1, 0),
            new Coord(1, 1), new Coord(1, -1), new Coord(-1, 1), new Coord(-1, -1)
        };
    }

    /// <summary>
    /// 直线模式（车、炮的移动）：四方向各 1 格（单步）。
    /// BFS 会沿直线逐格推进，因此效果上等同"直线延伸"。
    /// </summary>
    public class LinePattern : IMovePattern
    {
        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var d in Dirs.Orthogonal)
            {
                Coord c = origin + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Ju)) continue;

                var occupant = board != null ? board.GetAt(c) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(c, 1, true);
                    continue;   // 己方占据，不可进入（BFS 也不会继续）
                }
                yield return new ReachableStep(c, 1, false);
            }
        }
    }

    /// <summary>
    /// 骑士模式（马）：8 个 L 型落点（跳跃），含蹩马腿判定。
    /// 一次跳跃 = 一步。
    /// </summary>
    public class KnightPattern : IMovePattern
    {
        static readonly (Coord target, Coord leg)[] Offsets =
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

        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var o in Offsets)
            {
                Coord tgt = origin + o.target;
                Coord leg = origin + o.leg;
                if (!map.IsValid(tgt)) continue;
                if (!map.IsPassable(tgt, PieceArchetype.Ma)) continue;

                // 蹩马腿：腿位有棋子则不能跳
                if (board != null && !board.IsEmpty(leg)) continue;
                // 腿位是城墙/河流也挡
                if (!map.IsPassable(leg, PieceArchetype.Ma)) continue;

                var occupant = board != null ? board.GetAt(tgt) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(tgt, 1, true);
                    continue;
                }
                yield return new ReachableStep(tgt, 1, false);
            }
        }
    }

    /// <summary>
    /// 斜线单步模式（旧士走法）：斜 1 格。
    /// 保留用于"九宫士"这类传统变体。
    /// </summary>
    public class DiagonalPattern : IMovePattern
    {
        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = origin + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Shi)) continue;

                var occupant = board != null ? board.GetAt(c) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(c, 1, true);
                    continue;
                }
                yield return new ReachableStep(c, 1, false);
            }
        }
    }

    /// <summary>
    /// 斜线延伸模式（新士走法 · 主教）：四斜方向逐格推进，遇子止步。
    /// 由 MovementCalculator 的"方向锁定"直线实现调用，Extend 只返回斜向邻格。
    /// </summary>
    public class DiagonalLinePattern : IMovePattern
    {
        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var d in Dirs.Diagonal)
            {
                Coord c = origin + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Shi)) continue;

                var occupant = board != null ? board.GetAt(c) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(c, 1, true);
                    continue;
                }
                yield return new ReachableStep(c, 1, false);
            }
        }
    }

    /// <summary>田字模式（象）：4 个田字落点，含塞象眼。</summary>
    public class ElephantPattern : IMovePattern
    {
        static readonly Coord[] Targets =
        {
            new Coord( 2, 2), new Coord( 2,-2), new Coord(-2, 2), new Coord(-2,-2)
        };

        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var t in Targets)
            {
                Coord tgt = origin + t;
                Coord eye = origin + new Coord(t.col / 2, t.row / 2);   // 象眼
                if (!map.IsValid(tgt)) continue;
                if (!map.IsPassable(tgt, PieceArchetype.Xiang)) continue;

                if (board != null && !board.IsEmpty(eye)) continue;     // 塞象眼
                if (!map.IsPassable(eye, PieceArchetype.Xiang)) continue;

                var occupant = board != null ? board.GetAt(tgt) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(tgt, 1, true);
                    continue;
                }
                yield return new ReachableStep(tgt, 1, false);
            }
        }
    }

    /// <summary>
    /// 十字模式（兵）：上下左右各 1 格，四向等价。
    ///
    /// 不用"象棋兵只能前进"：本作的移动力是火纹式 BFS，兵移动力 1，
    /// 若只能前向，它就永远只能朝一个方向挪，退不回来、也堵不住侧翼。
    /// 十字四向 + 移动力 1 = "贴脸最灵活、但一次只走一格"，这才是兵该有的手感。
    /// </summary>
    public class CrossPattern : IMovePattern
    {
        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            var deltas = new List<Coord>
            {
                new Coord(0, 1), new Coord(0, -1), new Coord(1, 0), new Coord(-1, 0)
            };

            foreach (var d in deltas)
            {
                Coord c = origin + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Bing)) continue;

                var occupant = board != null ? board.GetAt(c) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(c, 1, true);
                    continue;
                }
                yield return new ReachableStep(c, 1, false);
            }
        }
    }

    /// <summary>
    /// 八方向单步模式（将）：上下左右斜 1 格。
    /// 将没有射程、没有机动，唯一能救的就是"每个方向都能挪"，否则贴不住人、绕不开墙。
    /// </summary>
    public class StepPattern : IMovePattern
    {
        public IEnumerable<ReachableStep> Extend(Coord origin, BattleMap map, ChessBoard board, Camp moverCamp)
        {
            foreach (var d in Dirs.All)
            {
                Coord c = origin + d;
                if (!map.IsValid(c)) continue;
                if (!map.IsPassable(c, PieceArchetype.Jiang)) continue;

                var occupant = board != null ? board.GetAt(c) : null;
                if (occupant != null)
                {
                    if (occupant.camp != moverCamp)
                        yield return new ReachableStep(c, 1, true);
                    continue;
                }
                yield return new ReachableStep(c, 1, false);
            }
        }
    }

    /// <summary>按棋职取走法模式（无状态单例，安全共享）。</summary>
    public static class MovePatterns
    {
        static readonly IMovePattern Line = new LinePattern();
        static readonly IMovePattern Knight = new KnightPattern();
        static readonly IMovePattern Diagonal = new DiagonalPattern();
        static readonly IMovePattern DiagonalLine = new DiagonalLinePattern();
        static readonly IMovePattern Elephant = new ElephantPattern();
        static readonly IMovePattern Cross = new CrossPattern();
        static readonly IMovePattern Step = new StepPattern();

        public static IMovePattern Get(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return Line;
                case PieceArchetype.Pao:   return Line;           // 炮移动同车
                case PieceArchetype.Ma:    return Knight;
                case PieceArchetype.Xiang: return Elephant;
                // 士不再走逐格推进：它的移动是"斜 1 格 / 锚定最近友军斜角"，
                // 由 MovementCalculator.GetShiReachable 单独计算，这里不会被调用。
                case PieceArchetype.Shi:   return DiagonalLine;
                case PieceArchetype.Jiang: return Step;
                case PieceArchetype.Bing:  return Cross;
                default:                   return Step;
            }
        }

        /// <summary>传统九宫士走法（斜 1 格），供变体使用。</summary>
        public static IMovePattern GetTraditionalShi() => Diagonal;
    }
}
