using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>关卡胜利条件类型。</summary>
    public enum VictoryType
    {
        Annihilate,   // 歼灭全部敌人
        Seize,        // 占领据点（我方单位站上据点并存活到回合开始）
        Defend,       // 防守 N 回合
        Survive,      // 存活 N 回合
        Escort,       // 护送目标单位到指定格
        DefeatBoss,   // 击杀敌方主将
    }

    /// <summary>战斗结算结果。</summary>
    public enum BattleOutcome
    {
        Ongoing,      // 未分胜负
        PlayerWin,    // 我方胜
        PlayerLose,   // 我方败
    }

    /// <summary>
    /// 胜利条件判定：根据关卡配置 + 当前战场状态，判断战斗是否结束。
    /// 纯逻辑，可离线测试。
    /// </summary>
    public static class VictoryCondition
    {
        /// <summary>
        /// 判定当前战斗结果。
        /// </summary>
        /// <param name="type">胜利条件类型。</param>
        /// <param name="board">棋盘。</param>
        /// <param name="turnNumber">当前回合数（从 1 开始）。</param>
        /// <param name="turnLimit">回合限制（Defend/Survive 用）。</param>
        /// <param name="strongholds">据点位置列表（Seize 用）。</param>
        /// <param name="escortGoal">护送目标格（Escort 用）。</param>
        /// <param name="escortUnitId">被护送单位的 id（Escort 用，-1 表示不指定）。</param>
        public static BattleOutcome Evaluate(
            VictoryType type,
            ChessBoard board,
            int turnNumber,
            int turnLimit = 0,
            List<Coord> strongholds = null,
            Coord? escortGoal = null,
            int escortUnitId = -1)
        {
            if (board == null) return BattleOutcome.Ongoing;

            // 通用败北条件：我方全灭
            var players = board.GetCamp(Camp.Player);
            if (CountAlive(players) == 0) return BattleOutcome.PlayerLose;

            switch (type)
            {
                case VictoryType.Annihilate:
                    return EvaluateAnnihilate(board);

                case VictoryType.Seize:
                    return EvaluateSeize(board, strongholds);

                case VictoryType.Defend:
                case VictoryType.Survive:
                    return EvaluateSurvive(board, turnNumber, turnLimit);

                case VictoryType.Escort:
                    return EvaluateEscort(board, escortGoal, escortUnitId);

                case VictoryType.DefeatBoss:
                    return EvaluateDefeatBoss(board);

                default:
                    return BattleOutcome.Ongoing;
            }
        }

        // ---- 歼灭：敌方全灭 ----
        static BattleOutcome EvaluateAnnihilate(ChessBoard board)
        {
            var enemies = board.GetCamp(Camp.AI);
            return CountAlive(enemies) == 0 ? BattleOutcome.PlayerWin : BattleOutcome.Ongoing;
        }

        // ---- 占领：我方任一存活单位站在据点上 ----
        static BattleOutcome EvaluateSeize(ChessBoard board, List<Coord> strongholds)
        {
            if (strongholds == null || strongholds.Count == 0) return BattleOutcome.Ongoing;

            foreach (var p in board.GetCamp(Camp.Player))
            {
                if (!p.IsAlive) continue;
                foreach (var s in strongholds)
                {
                    if (p.coord.col == s.col && p.coord.row == s.row)
                        return BattleOutcome.PlayerWin;
                }
            }
            return BattleOutcome.Ongoing;
        }

        // ---- 防守/存活：撑过 N 回合 ----
        static BattleOutcome EvaluateSurvive(ChessBoard board, int turnNumber, int turnLimit)
        {
            if (turnLimit <= 0) return BattleOutcome.Ongoing;
            return turnNumber > turnLimit ? BattleOutcome.PlayerWin : BattleOutcome.Ongoing;
        }

        // ---- 护送：目标单位抵达目标格 ----
        static BattleOutcome EvaluateEscort(ChessBoard board, Coord? goal, int escortUnitId)
        {
            if (goal == null) return BattleOutcome.Ongoing;
            var g = goal.Value;

            if (escortUnitId >= 0)
            {
                // 指定单位
                foreach (var p in board.GetCamp(Camp.Player))
                {
                    if (p.id != escortUnitId) continue;
                    if (!p.IsAlive) return BattleOutcome.PlayerLose;   // 被护送者阵亡 → 失败
                    if (p.coord.col == g.col && p.coord.row == g.row)
                        return BattleOutcome.PlayerWin;
                }
                return BattleOutcome.Ongoing;
            }

            // 未指定：任一我方单位抵达即可
            foreach (var p in board.GetCamp(Camp.Player))
            {
                if (!p.IsAlive) continue;
                if (p.coord.col == g.col && p.coord.row == g.row)
                    return BattleOutcome.PlayerWin;
            }
            return BattleOutcome.Ongoing;
        }

        // ---- 斩首：敌方主将阵亡 ----
        static BattleOutcome EvaluateDefeatBoss(ChessBoard board)
        {
            var enemies = board.GetCamp(Camp.AI);

            // ① 关卡显式标记的主将（新关卡走这条：主将可以是车/马/炮，不必是「将」）
            bool anyMarked = false;
            foreach (var e in enemies)
            {
                if (!e.isBoss) continue;
                anyMarked = true;
                if (e.IsAlive) return BattleOutcome.Ongoing;   // 主将还活着
            }
            if (anyMarked) return BattleOutcome.PlayerWin;

            // ② 旧关卡没有标记：退回「敌方帅/将」
            bool anyJiang = false;
            foreach (var e in enemies)
            {
                if (e.archetype != PieceArchetype.Jiang) continue;
                anyJiang = true;
                if (e.IsAlive) return BattleOutcome.Ongoing;
            }
            if (anyJiang) return BattleOutcome.PlayerWin;

            // 既无标记也无「将」 → 退化为歼灭判定
            return EvaluateAnnihilate(board);
        }

        static int CountAlive(List<ChessPiece> list)
        {
            int n = 0;
            foreach (var p in list) if (p.IsAlive) n++;
            return n;
        }

        /// <summary>胜利条件的可读描述（用于 UI）。</summary>
        public static string Describe(VictoryType type, int turnLimit = 0)
        {
            switch (type)
            {
                case VictoryType.Annihilate: return "歼灭全部敌人";
                case VictoryType.Seize:      return "占领据点";
                case VictoryType.Defend:     return $"防守 {turnLimit} 回合";
                case VictoryType.Survive:    return $"存活 {turnLimit} 回合";
                case VictoryType.Escort:     return "护送目标抵达指定位置";
                case VictoryType.DefeatBoss: return "击杀敌方主将";
                default:                     return "未知条件";
            }
        }
    }
}
