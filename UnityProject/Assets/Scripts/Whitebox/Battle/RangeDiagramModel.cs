using System;
using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>图示里单格的语义。这里只说"这格是什么"，颜色由 UI 决定。</summary>
    public enum RangeCellKind
    {
        /// <summary>普通空地，不在射程内。</summary>
        Empty,

        /// <summary>图示的主角自己（窗口正中心）。</summary>
        Self,

        /// <summary>射程内的空格。</summary>
        Attack,

        /// <summary>射程内站着敌人 —— 这一手能真打中它。</summary>
        AttackEnemy,

        /// <summary>射程内站着自己人：火力覆盖到了，但打不到（等于被自己人挡住）。</summary>
        AttackAlly,

        /// <summary>己方单位，不在射程内。</summary>
        Ally,

        /// <summary>敌方单位，不在射程内。</summary>
        Enemy,

        /// <summary>地形不通（墙/河），射线在此中断。</summary>
        Wall
    }

    /// <summary>窗口边界的"射程还在往外延伸"方向标记（车/炮这种无限射程靠它说明被截断了）。</summary>
    [Flags]
    public enum RangeEdge
    {
        None  = 0,
        Up    = 1,   // row 减小（屏幕上往上，AI 方向）
        Right = 2,   // col 增大
        Down  = 4,   // row 增大（屏幕上往下，玩家方向）
        Left  = 8    // col 减小
    }

    /// <summary>
    /// 以棋子为中心的一小块格子图（局部窗口），不是缩略的整张棋盘。
    ///
    /// 形状示例（将，3×3）：
    ///     · 红 ·
    ///     红 将 红
    ///     · 红 ·
    /// 窗口大小由实际射程决定（3×3 / 5×5 / 7×7），射线被窗口截断时在
    /// 边界格上打 <see cref="RangeEdge"/> 标记，说明"还在往外延伸"，避免玩家
    /// 把车的无限射程误读成只有 3 格。
    /// </summary>
    public class RangeWindow
    {
        /// <summary>窗口左上角对应的棋盘坐标。</summary>
        public int MinCol;
        public int MinRow;

        /// <summary>窗口尺寸（已按棋盘边界裁剪，所以可能不对称）。</summary>
        public int Cols;
        public int Rows;

        /// <summary>中心（棋子所在格）在窗口内的下标。</summary>
        public int CenterCol;
        public int CenterRow;

        /// <summary>格子语义，下标 [dc, dr]（窗口内相对坐标）。</summary>
        public RangeCellKind[,] Cells;

        /// <summary>该格朝哪些方向还有射程延续（只有被窗口裁掉时才非 None）。</summary>
        public RangeEdge[,] Edges;

        public bool IsValid => Cells != null && Cols > 0 && Rows > 0;

        public RangeCellKind At(int dc, int dr) => Cells[dc, dr];

        public RangeEdge EdgeAt(int dc, int dr) => Edges[dc, dr];
    }

    /// <summary>
    /// 把"这个子打得到哪些格"折成一张局部窗口图，供详情面板画成图示。
    ///
    /// 纯逻辑、不碰 UnityEngine，所以能直接进 SimTest 断言：
    /// UI 只负责把 <see cref="RangeCellKind"/> 涂成颜色、把 <see cref="RangeEdge"/> 画成箭头，
    /// 判断规则没有第二份实现。
    /// </summary>
    public static class RangeDiagramModel
    {
        /// <summary>窗口最大半径（7×7）。再大就不是"图示"而是一张棋盘了。</summary>
        public const int MaxRadius = 3;

        /// <summary>窗口最小半径（3×3）：哪怕射程只有一格，也留出可读的边框。</summary>
        public const int MinRadius = 1;

        /// <summary>
        /// 生成窗口。棋子不在盘上（托盘里的待上阵单位）或参数不合法时返回 null。
        /// attackCells 直接来自 AttackCalculator 的结果，不在这里重算射程。
        /// </summary>
        public static RangeWindow Build(ChessPiece self, ChessBoard board, BattleMap map,
            ICollection<Coord> attackCells)
        {
            if (self == null || board == null || map == null) return null;
            // 托盘里的棋子 coord 没有意义，画出来会指着别人的位置说话
            if (!board.IsValid(self.coord) || board.GetAt(self.coord) != self) return null;

            var attack = attackCells != null ? new HashSet<Coord>(attackCells) : new HashSet<Coord>();
            var center = self.coord;

            // 取景半径只看"这个棋职的形状能伸多长"，不看当前是否被挡住：
            // 否则车被自己人堵一格后窗口会缩成 2×2，同一颗子的图示形状每回合都在变。
            int radius = RadiusOf(self.archetype);

            // 临时射程会超出棋职的固有形状（如关羽「武圣」余击把车临时拉到正交 2 格），
            // 取景半径要跟着放大，否则最外圈被裁掉，图示看起来像打不到。
            foreach (var c in attack)
            {
                int d = Math.Max(Math.Abs(c.col - center.col), Math.Abs(c.row - center.row));
                if (d > radius) radius = Math.Min(d, MaxRadius);
            }
            int halfW = radius, halfH = radius;

            var w = new RangeWindow
            {
                MinCol = Math.Max(0, center.col - halfW),
                MinRow = Math.Max(0, center.row - halfH),
            };
            int maxCol = Math.Min(board.Cols - 1, center.col + halfW);
            int maxRow = Math.Min(board.Rows - 1, center.row + halfH);

            w.Cols = maxCol - w.MinCol + 1;
            w.Rows = maxRow - w.MinRow + 1;
            w.CenterCol = center.col - w.MinCol;
            w.CenterRow = center.row - w.MinRow;
            w.Cells = new RangeCellKind[w.Cols, w.Rows];
            w.Edges = new RangeEdge[w.Cols, w.Rows];

            for (int dc = 0; dc < w.Cols; dc++)
            {
                for (int dr = 0; dr < w.Rows; dr++)
                {
                    var c = new Coord(w.MinCol + dc, w.MinRow + dr);
                    w.Cells[dc, dr] = Classify(self, board, map, attack, c);
                }
            }

            MarkEdges(w, attack, center);
            return w;
        }

        /// <summary>
        /// 取景半径：这颗子的攻击形状最远能伸几格。
        ///
        /// 这是"相机焦距"，不是规则 —— 射程规则一律问 AttackCalculator：
        ///   炮=3、士=2 按实际射程取景
        ///   车=1（贴身直击）→ 3×3 窗口就够，不再按"无限直线"取景
        ///   马/象 RangeOf=1，但一步就能跨 2 格（L 型 / 田字）→ 2
        ///   将/兵 只够相邻 1 格 → 1
        /// </summary>
        static int RadiusOf(PieceArchetype a)
        {
            if (a == PieceArchetype.Ma || a == PieceArchetype.Xiang) return 2;

            int range = AttackCalculator.RangeOf(a);
            if (range <= 0) return MaxRadius;            // 无限射程
            return Math.Min(Math.Max(range, MinRadius), MaxRadius);
        }

        /// <summary>单格语义。顺序即优先级：自己 → 射程 → 地形 → 其他棋子。</summary>
        static RangeCellKind Classify(ChessPiece self, ChessBoard board, BattleMap map,
            HashSet<Coord> attack, Coord c)
        {
            if (c == self.coord) return RangeCellKind.Self;

            bool inRange = attack.Contains(c);
            var occ = board.GetAt(c);

            if (occ != null && occ.IsAlive)
            {
                if (occ.camp == self.camp)
                    return inRange ? RangeCellKind.AttackAlly : RangeCellKind.Ally;
                return inRange ? RangeCellKind.AttackEnemy : RangeCellKind.Enemy;
            }

            if (inRange) return RangeCellKind.Attack;
            if (!map.IsPassable(c, self.archetype)) return RangeCellKind.Wall;
            return RangeCellKind.Empty;
        }

        /// <summary>
        /// 被窗口裁掉的那部分射程，记到窗口边界格上：
        /// 找到延出去的格子 a，把它朝内一格的格子标上"朝 a 的方向还有延伸"。
        /// 因棋盘边界被裁的格子不会进 attack（坐标非法），所以不会误标。
        /// </summary>
        static void MarkEdges(RangeWindow w, HashSet<Coord> attack, Coord center)
        {
            foreach (var a in attack)
            {
                int dc = a.col - w.MinCol, dr = a.row - w.MinRow;
                if (dc >= 0 && dc < w.Cols && dr >= 0 && dr < w.Rows) continue;   // 在窗口内，没被裁

                int sx = Math.Sign(a.col - center.col);
                int sy = Math.Sign(a.row - center.row);
                if (sx == 0 && sy == 0) continue;

                int ic = a.col - sx - w.MinCol;
                int ir = a.row - sy - w.MinRow;
                if (ic < 0 || ic >= w.Cols || ir < 0 || ir >= w.Rows) continue;

                w.Edges[ic, ir] |= DirectionOf(sx, sy);
            }
        }

        /// <summary>把坐标增量翻译成屏幕方向（row 增大 = 往下，与 ChessBoard 一致）。</summary>
        static RangeEdge DirectionOf(int sx, int sy)
        {
            RangeEdge e = RangeEdge.None;
            if (sx > 0) e |= RangeEdge.Right;
            if (sx < 0) e |= RangeEdge.Left;
            if (sy > 0) e |= RangeEdge.Down;
            if (sy < 0) e |= RangeEdge.Up;
            return e;
        }
    }
}
