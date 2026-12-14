namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 棋职的"人话"说明：职业名、走法、攻击方式、攻击距离。
    ///
    /// 为什么需要它：棋盘格子若绑定了命名角色（如敌方赵云），格子上只写人名，
    /// 玩家看不出它的棋职和射程 —— 布阵/查看时必须靠这块文字把规则翻出来。
    /// 数值一律问 MovementCalculator / AttackCalculator，避免两处规则各写一遍写歪。
    /// </summary>
    public static class PieceInfo
    {
        /// <summary>职业名（车/马/炮/兵/象/士/将）。</summary>
        public static string ArchetypeName(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return "车";
                case PieceArchetype.Ma:    return "马";
                case PieceArchetype.Pao:   return "炮";
                case PieceArchetype.Bing:  return "兵";
                case PieceArchetype.Xiang: return "象";
                case PieceArchetype.Shi:   return "士";
                default:                   return "将";
            }
        }

        /// <summary>走法（怎么移动）。</summary>
        public static string MoveStyle(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return "直线四方向推进，遇子止（不可越子）";
                case PieceArchetype.Ma:    return "L 形跳（2×1），有蹩马腿";
                case PieceArchetype.Pao:   return "直线四方向推进，走子不可越子";
                case PieceArchetype.Bing:  return "十字四向各走一格（上下左右等价）";
                case PieceArchetype.Xiang: return "田字跳，有塞象眼；不能过河（限己方前 5 行）";
                case PieceArchetype.Shi:   return "斜 1 格；或沿斜线锚定最近的己方棋子，落到其斜前/斜后（可穿过它，斜线可吃子）";
                case PieceArchetype.Jiang: return "八方向各走一格（无九宫限制）";
                default:                   return "八方向各走一格";
            }
        }

        /// <summary>攻击方式（打得到的形状 / 特殊要求）。</summary>
        public static string AttackStyle(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return "正交十字四向各 1 格（贴身直击，不越子）";
                case PieceArchetype.Pao:   return "直线隔一子打（必须有炮架）";
                case PieceArchetype.Ma:    return "马步八点（2×1），可蹩马腿";
                case PieceArchetype.Xiang: return "斜线四向，不限距离，遇子止";
                case PieceArchetype.Shi:   return "正交十字四向，最多 2 格";
                case PieceArchetype.Jiang: return "相邻 8 格（含斜向）";
                default:                   return "十字四向各 1 格";
            }
        }

        /// <summary>攻击距离文案：象是唯一的无限射程，其余一律 N 格。</summary>
        public static string RangeText(PieceArchetype a)
            => a == PieceArchetype.Xiang ? "斜线不限" : $"{AttackCalculator.RangeOf(a)} 格";

        /// <summary>是否远程（原地就能打）。</summary>
        public static bool IsRanged(PieceArchetype a)
            => AttackCalculator.KindOf(a) == AttackKind.Ranged;

        /// <summary>近战/远程的短标签。</summary>
        public static string KindText(PieceArchetype a)
            => IsRanged(a) ? "远程" : "近战";

        /// <summary>默认移动力（没被角色/羁绊改过时用）。</summary>
        public static int DefaultMove(PieceArchetype a)
            => MovementCalculator.DefaultMoveRange(a);

        // ===== 布阵深度（摆位受职业约束）=====

        /// <summary>
        /// 该棋职可部署的"深度区间"（0 = 己方最底行，1 = 倒数第二行，以此类推）。
        ///
        /// 规则动机：强子必须后置。若车/将能直接摆在最前排，开局就是"强子贴脸"，
        /// 布阵区再大也失去意义——真正的取舍应该来自"我想让谁离前线更近"。
        /// 象棋本身就是这个思路（车马炮在底线，兵在第四线），这里沿用。
        ///
        /// | 棋职 | 可放深度 | 直觉 |
        /// |------|---------|------|
        /// | 将   | 0       | 主帅压阵，只能最后一行 |
        /// | 车   | 0       | 重装主力，只能最后一行 |
        /// | 马   | 0–1     | 突袭单位，起手靠后 |
        /// | 士   | 0–1     | 护卫主将 |
        /// | 炮   | 0–2     | 远程火力，可往前站一点 |
        /// | 象   | 0–2     | 中距，可顶到第三行 |
        /// | 兵   | 0–4     | 消耗品，允许前压到中线附近 |
        /// </summary>
        public static (int min, int max) DeployDepth(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Jiang: return (0, 0);
                case PieceArchetype.Ju:    return (0, 0);
                case PieceArchetype.Ma:    return (0, 1);
                case PieceArchetype.Shi:   return (0, 1);
                case PieceArchetype.Pao:   return (0, 2);
                case PieceArchetype.Xiang: return (0, 2);
                case PieceArchetype.Bing:  return (0, 4);
                default:                   return (0, 2);
            }
        }

        /// <summary>布阵深度的可读文案（界面提示用）。</summary>
        public static string DeployDepthText(PieceArchetype a)
        {
            var (min, max) = DeployDepth(a);
            if (max == 0) return "仅最底行";
            return $"最底 {max + 1} 行";
        }
    }
}
