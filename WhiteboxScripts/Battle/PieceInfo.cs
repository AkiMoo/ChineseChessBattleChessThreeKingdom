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
                case PieceArchetype.Bing:  return "前进一步，过河后可横走";
                case PieceArchetype.Xiang: return "田字跳，有塞象眼";
                case PieceArchetype.Shi:   return "斜线四方向推进，不可越子";
                default:                   return "正交走一格";
            }
        }

        /// <summary>攻击方式（打得到的形状 / 特殊要求）。</summary>
        public static string AttackStyle(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return "直线四方向，遇子止（不越子）";
                case PieceArchetype.Pao:   return "直线隔一子打（必须有炮架）";
                case PieceArchetype.Ma:    return "马步八点（2×1），可蹩马腿";
                case PieceArchetype.Xiang: return "田字四角，可塞象眼";
                case PieceArchetype.Shi:   return "斜线四方向，遇子止";
                case PieceArchetype.Jiang: return "正交相邻 1 格";
                default:                   return "正前方 1 格（过河后可横扫）";
            }
        }

        /// <summary>攻击距离文案：无限 / N 格。</summary>
        public static string RangeText(PieceArchetype a)
        {
            int r = AttackCalculator.RangeOf(a);
            return r <= 0 ? "无限（受地形/棋子阻挡）" : $"{r} 格";
        }

        /// <summary>是否远程（原地就能打）。</summary>
        public static bool IsRanged(PieceArchetype a)
            => AttackCalculator.KindOf(a) == AttackKind.Ranged;

        /// <summary>近战/远程的短标签。</summary>
        public static string KindText(PieceArchetype a)
            => IsRanged(a) ? "远程" : "近战";

        /// <summary>默认移动力（没被角色/羁绊改过时用）。</summary>
        public static int DefaultMove(PieceArchetype a)
            => MovementCalculator.DefaultMoveRange(a);
    }
}
