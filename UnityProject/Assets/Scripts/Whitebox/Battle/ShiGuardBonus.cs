using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 士的专属机制「近卫」。
    ///
    /// 设定：士的移动是"斜 1 格 / 锚定最近友军的斜角"，天生贴在友军身边；
    /// 当士与己方主将处于**同一条无遮挡斜线**上时，获得 +1 攻击力——
    /// 体现"贴身护驾，主将身旁战意更盛"。
    ///
    /// 注意：旧的"+1 移动力"已废弃。士的可达格完全由锚定规则决定、与移动力无关，
    /// 给移动力加成不会改变它任何一格可达范围，只会让界面数字骗人。
    ///
    /// 纯逻辑、无 Unity 依赖，可离线测试。
    /// </summary>
    public static class ShiGuardBonus
    {
        /// <summary>贴身护驾时的移动力加成。**已废弃**，保留常量只为兼容旧调用。</summary>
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
        /// 士的有效移动力。**近卫不再给移动力加成**：士的可达格由"斜 1 格 + 锚定"决定，
        /// 与移动力无关，加数值只会让界面上的"移动 2 格"骗人。这里原样返回基础值。
        /// </summary>
        public static int EffectiveMoveRange(ChessPiece shi, BattleMap map, ChessBoard board)
            => shi != null ? shi.EffectiveMoveRange : 0;

        /// <summary>
        /// 士的有效攻击力（含近卫加成）。
        /// </summary>
        public static int EffectiveAttack(ChessPiece shi, BattleMap map, ChessBoard board, int baseAttack)
        {
            return IsGuardActive(shi, map, board) ? baseAttack + AttackBonus : baseAttack;
        }

        /// <summary>
        /// 查找己方主君。
        ///
        /// 优先 isLord（真的那枚主君棋子），找不到才退化成"己方的将"——
        /// 否则编成里多带一个"将"，士会跑去护卫那个将，近卫加成整个错位。
        /// </summary>
        static ChessPiece FindLord(ChessPiece shi, ChessBoard board)
        {
            ChessPiece fallback = null;
            foreach (var p in board.GetCamp(shi.camp))
            {
                if (!p.IsAlive) continue;
                if (p.isLord) return p;
                if (fallback == null && p.archetype == PieceArchetype.Jiang) fallback = p;
            }
            return fallback;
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
        /// 计算士的移动范围。
        ///
        /// 直接委托统一入口：士的可达格由"斜 1 格 + 锚定友军"决定，与移动力无关，
        /// 所以不再临时改写棋子状态（旧实现会让 UI 与真实可达格不一致）。
        /// </summary>
        public static List<ReachableStep> GetReachable(ChessPiece shi, BattleMap map, ChessBoard board)
        {
            if (shi == null) return new List<ReachableStep>();
            return MovementCalculator.GetReachable(shi, map, board);
        }
    }
}
