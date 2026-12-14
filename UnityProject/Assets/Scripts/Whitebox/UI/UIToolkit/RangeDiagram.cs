using UnityEngine;
using UnityEngine.UIElements;

namespace WuxiaChess.Whitebox.UI
{
    /// <summary>
    /// 详情面板里的「攻击范围图示」：以棋子为中心的一小块格子图。
    ///
    ///     · 红 ·
    ///     红 将 红        ← 中心写棋职汉字，红块 = 这一手打得到
    ///     · 红 ·
    ///
    /// 窗口 3×3 / 5×5 / 7×7 由射程包围盒决定（见 RangeDiagramModel），
    /// 车的无限射线被窗口截断时，边界格朝外的边描一道亮红 —— 表示"还在往外延伸"，
    /// 免得被误读成射程只有 3 格。
    /// </summary>
    public class RangeDiagram : VisualElement
    {
        // 底色系（深色面板）：暗色打底，红色只留给"打得到"，别的信息一律压低
        static readonly Color CEmpty       = new Color(0.132f, 0.142f, 0.168f, 1f);
        static readonly Color CWAll        = new Color(0.072f, 0.076f, 0.090f, 1f);
        static readonly Color CAttack      = new Color(0.760f, 0.230f, 0.200f, 0.58f);
        static readonly Color CAttackEnemy = new Color(0.930f, 0.290f, 0.230f, 1f);
        static readonly Color CAttackAlly  = new Color(0.520f, 0.190f, 0.170f, 0.34f);
        static readonly Color CAlly        = new Color(0.270f, 0.330f, 0.430f, 1f);
        static readonly Color CEnemy       = new Color(0.430f, 0.200f, 0.200f, 1f);
        static readonly Color CSelf        = new Color(0.949f, 0.780f, 0.302f, 0.20f);
        static readonly Color CEdge        = new Color(1.000f, 0.520f, 0.400f, 1f);

        /// <summary>格子总宽预算：窗口最大 7 格，7×28 = 196，正好塞进右栏。</summary>
        const int WidthBudget = 196;

        VisualElement grid;

        public RangeDiagram()
        {
            style.flexDirection = FlexDirection.Column;
            style.marginBottom = 8;

            grid = new VisualElement();
            grid.style.flexDirection = FlexDirection.Column;
            grid.style.alignSelf = Align.FlexStart;
            grid.SetPadding(5);
            grid.SetRadius(5);
            grid.style.backgroundColor = new Color(0.048f, 0.052f, 0.064f, 1f);
            Add(grid);

            Add(BuildLegend());

            Hide();
        }

        /// <summary>收起图示（没有可展示的棋子时）。</summary>
        public void Hide() => style.display = DisplayStyle.None;

        /// <summary>按当前棋子重画。棋子不在盘上（托盘里的待上阵单位）时自动隐藏。</summary>
        public void Show(ChessPiece self, GameManager gm)
        {
            if (self == null || gm == null || gm.Board == null || gm.Map == null) { Hide(); return; }

            var window = RangeDiagramModel.Build(self, gm.Board, gm.Map, gm.GetAttackRangeCells(self));
            if (window == null || !window.IsValid) { Hide(); return; }

            Rebuild(window, self);
            style.display = DisplayStyle.Flex;
        }

        void Rebuild(RangeWindow w, ChessPiece self)
        {
            grid.Clear();

            int span = Mathf.Max(w.Cols, w.Rows);
            int cell = Mathf.Clamp(WidthBudget / Mathf.Max(1, span) - 2, 16, 30);

            for (int dr = 0; dr < w.Rows; dr++)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                grid.Add(row);

                for (int dc = 0; dc < w.Cols; dc++)
                    row.Add(MakeCell(w, dc, dr, cell, self));
            }
        }

        VisualElement MakeCell(RangeWindow w, int dc, int dr, int cell, ChessPiece self)
        {
            var kind = w.At(dc, dr);

            var box = new VisualElement();
            box.style.width = cell;
            box.style.height = cell;
            box.style.marginRight = 1;
            box.style.marginBottom = 1;
            box.style.backgroundColor = ColorOf(kind);
            box.style.justifyContent = Justify.Center;
            box.style.alignItems = Align.Center;

            // 中心格写棋职汉字（将/车/马…），一眼知道这张图是谁的
            if (kind == RangeCellKind.Self)
            {
                box.style.borderTopWidth = box.style.borderBottomWidth = 1;
                box.style.borderLeftWidth = box.style.borderRightWidth = 1;
                box.style.borderTopColor = box.style.borderBottomColor = UIStyles.AccentGold;
                box.style.borderLeftColor = box.style.borderRightColor = UIStyles.AccentGold;

                var label = UIStyles.MakeText(PieceInfo.ArchetypeName(self.archetype),
                    cell >= 24 ? 15 : 11, UIStyles.AccentGold);
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                box.Add(label);
                return box;
            }

            // 射线被窗口截断：朝外那条边描亮色，表示"还往外延伸"
            var edges = w.EdgeAt(dc, dr);
            if (edges != RangeEdge.None)
            {
                if ((edges & RangeEdge.Up) != 0) { box.style.borderTopWidth = 2; box.style.borderTopColor = CEdge; }
                if ((edges & RangeEdge.Down) != 0) { box.style.borderBottomWidth = 2; box.style.borderBottomColor = CEdge; }
                if ((edges & RangeEdge.Left) != 0) { box.style.borderLeftWidth = 2; box.style.borderLeftColor = CEdge; }
                if ((edges & RangeEdge.Right) != 0) { box.style.borderRightWidth = 2; box.style.borderRightColor = CEdge; }
            }

            return box;
        }

        static Color ColorOf(RangeCellKind kind)
        {
            switch (kind)
            {
                case RangeCellKind.Self:        return CSelf;
                case RangeCellKind.Attack:      return CAttack;
                case RangeCellKind.AttackEnemy: return CAttackEnemy;
                case RangeCellKind.AttackAlly:  return CAttackAlly;
                case RangeCellKind.Ally:        return CAlly;
                case RangeCellKind.Enemy:       return CEnemy;
                case RangeCellKind.Wall:        return CWAll;
                default:                        return CEmpty;
            }
        }

        // ===== 图例：色块 + 一个字，不写句子 =====

        VisualElement BuildLegend()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 5;

            row.Add(MakeChip(CAttack, "打"));
            row.Add(MakeChip(CAttackEnemy, "中"));
            row.Add(MakeChip(CAttackAlly, "挡"));
            row.Add(MakeChip(CWAll, "墙"));
            return row;
        }

        static VisualElement MakeChip(Color color, string label)
        {
            var chip = new VisualElement();
            chip.style.flexDirection = FlexDirection.Row;
            chip.style.alignItems = Align.Center;
            chip.style.marginRight = 9;

            var swatch = new VisualElement();
            swatch.style.width = 9;
            swatch.style.height = 9;
            swatch.style.marginRight = 3;
            swatch.style.backgroundColor = color;
            chip.Add(swatch);

            chip.Add(UIStyles.MakeText(label, 11, UIStyles.TextDim));
            return chip;
        }
    }
}
