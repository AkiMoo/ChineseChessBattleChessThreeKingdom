using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 士的专属机制「近卫」。
    ///
    /// 设定：士改用国际象棋主教走法（斜线长射程）后，成为"斜线护卫"。
    /// 当士与己方主将（Jiang）处于**同一条无遮挡斜线**上时，
    /// 获得 +1 移动力 与 +1 攻击力 —— 体现"贴身护驾，主将身旁战意更盛"。
    ///
    /// 纯逻辑、无 Unity 依赖，可离线测试。
    /// </summary>
    public static class ShiGuardBonus
    {
        /// <summary>贴身护驾时的移动力加成。</summary>
        public const int MoveBonus = 1;

        /// <summary>贴身护驾时的攻击力加成。</summary>
        public const int AttackBonus = 1;

        /// <summary>
        /// 判断该士是否处于"近卫"状态：
        /// 需满足 ① 自身是士且存活 ② 棋盘上存在己方主将
        /// ③ 二者在同一斜线上 ④ 中间无任何棋子遮挡。
        /// </summary>
        public static bool IsGuardActive(ChessPiece shi, BattleMap map, ChessBoard board)
        {
            if (shi == null || board == null) return false;
            if (shi.archetype != PieceArchetype.Shi) return false;
            if (!shi.IsAlive) return false;

            var lord = FindLord(shi, board);
            if (lord == null) return false;

            return IsOnClearDiagonal(shi.coord, lord.coord, map, board);
        }

        /// <summary>
        /// 士的有效移动力（含近卫加成）。
        /// </summary>
        public static int EffectiveMoveRange(ChessPiece shi, BattleMap map, ChessBoard board)
        {
            int baseRange = shi != null ? shi.EffectiveMoveRange : 0;
            return IsGuardActive(shi, map, board) ? baseRange + MoveBonus : baseRange;
        }

        /// <summary>
        /// 士的有效攻击力（含近卫加成）。
        /// </summary>
        public static int EffectiveAttack(ChessPiece shi, BattleMap map, ChessBoard board, int baseAttack)
        {
            return IsGuardActive(shi, map, board) ? baseAttack + AttackBonus : baseAttack;
        }

        /// <summary>查找己方主将（同阵营的 Jiang）。</summary>
        static ChessPiece FindLord(ChessPiece shi, ChessBoard board)
        {
            foreach (var p in board.GetCamp(shi.camp))
            {
                if (!p.IsAlive) continue;
                if (p.archetype == PieceArchetype.Jiang) return p;
            }
            return null;
        }

        /// <summary>
        /// 判断 a、b 是否在同一条斜线上，且中间无棋子/障碍遮挡。
        /// </summary>
        public static bool IsOnClearDiagonal(Coord a, Coord b, BattleMap map, ChessBoard board)
        {
            int dc = b.col - a.col;
            int dr = b.row - a.row;

            // 必须斜向：|dc| == |dr| 且不为 0
            if (dc == 0 || dr == 0) return false;
            if (System.Math.Abs(dc) != System.Math.Abs(dr)) return false;

            int stepC = dc > 0 ? 1 : -1;
            int stepR = dr > 0 ? 1 : -1;

            Coord cur = new Coord(a.col + stepC, a.row + stepR);
            while (cur.col != b.col || cur.row != b.row)
            {
                if (map != null && !map.IsPassable(cur, PieceArchetype.Shi)) return false;
                if (board != null && !board.IsEmpty(cur)) return false;   // 被遮挡
                cur = new Coord(cur.col + stepC, cur.row + stepR);
            }
            return true;
        }

        /// <summary>
        /// 计算士的移动范围（含近卫加成）。
        /// 与 MovementCalculator.GetReachable 的区别：移动力可能被 +1。
        /// </summary>
        public static List<ReachableStep> GetReachable(ChessPiece shi, BattleMap map, ChessBoard board)
        {
            if (shi == null) return new List<ReachableStep>();

            int bonus = IsGuardActive(shi, map, board) ? MoveBonus : 0;
            if (bonus == 0) return MovementCalculator.GetReachable(shi, map, board);

            // 临时提升移动力后计算（计算完还原，避免污染棋子状态）
            int saved = shi.moveRange;
            int baseRange = shi.EffectiveMoveRange;
            shi.moveRange = baseRange + bonus;
            var result = MovementCalculator.GetReachable(shi, map, board);
            shi.moveRange = saved;
            return result;
        }
    }
}
