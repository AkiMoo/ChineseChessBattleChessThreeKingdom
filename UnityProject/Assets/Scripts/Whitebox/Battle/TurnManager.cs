using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>火纹式单位状态：每单位每回合可"移动 1 次 + 行动 1 次"。</summary>
    public enum UnitState
    {
        Ready,   // 未行动，可移动可攻击
        Moved,   // 已移动，还可攻击一次
        Acted,   // 已行动，本回合结束
    }

    /// <summary>回合阶段。</summary>
    public enum PhaseKind
    {
        PlayerPhase,
        EnemyPhase,
    }

    /// <summary>
    /// 火纹式回合管理器：
    ///   我方全体行动完 → 敌方全体行动 → 回合数 +1 → 回到我方
    ///
    /// 与旧"行动点池"的区别：
    ///   旧：全局 2~3 点，任意分配
    ///   新：每单位各有 1 次移动 + 1 次行动
    /// </summary>
    public class TurnManager
    {
        public PhaseKind CurrentPhase { get; private set; } = PhaseKind.PlayerPhase;
        public int TurnNumber { get; private set; } = 1;

        /// <summary>本阶段是否已结束（用于流程控制）。</summary>
        public bool PhaseEnded { get; private set; }

        // ---- 单位状态追踪 ----
        readonly Dictionary<int, UnitState> states = new Dictionary<int, UnitState>();

        public TurnManager() { }

        // ===== 单位状态查询与变更 =====

        public UnitState GetState(ChessPiece p)
        {
            if (p == null) return UnitState.Acted;
            if (states.TryGetValue(p.id, out var s)) return s;
            return UnitState.Ready;
        }

        public void SetState(ChessPiece p, UnitState s)
        {
            if (p == null) return;
            states[p.id] = s;
            // 同步到棋子字段（供渲染与旧代码读取）
            p.hasMoved = s != UnitState.Ready;
            p.hasActed = s == UnitState.Acted;
        }

        /// <summary>标记该单位已移动（Ready → Moved）。</summary>
        public void MarkMoved(ChessPiece p)
        {
            if (p == null) return;
            if (GetState(p) == UnitState.Ready) SetState(p, UnitState.Moved);
        }

        /// <summary>标记该单位已行动（→ Acted）。</summary>
        public void MarkActed(ChessPiece p)
        {
            if (p == null) return;
            SetState(p, UnitState.Acted);
        }

        /// <summary>该单位本回合是否还能被选中（未 Acted）。</summary>
        public bool CanBeSelected(ChessPiece p)
        {
            if (p == null || !p.IsAlive) return false;
            if (p.camp != CurrentCamp) return false;
            return GetState(p) != UnitState.Acted;
        }

        /// <summary>该单位本回合是否还能移动。</summary>
        public bool CanMove(ChessPiece p)
        {
            if (!CanBeSelected(p)) return false;
            return GetState(p) == UnitState.Ready;
        }

        /// <summary>该单位本回合是否还能攻击（Ready 或 Moved 都可以）。</summary>
        public bool CanAttack(ChessPiece p)
        {
            return CanBeSelected(p);
        }

        /// <summary>当前阶段的阵营。</summary>
        public Camp CurrentCamp =>
            CurrentPhase == PhaseKind.PlayerPhase ? Camp.Player : Camp.AI;

        // ===== 阶段切换 =====

        /// <summary>把某阵营所有存活单位重置为 Ready。</summary>
        public void ResetCamp(ChessBoard board, Camp camp)
        {
            if (board == null) return;
            foreach (var p in board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                states[p.id] = UnitState.Ready;
                p.hasMoved = false;
                p.hasActed = false;
            }
        }

        /// <summary>
        /// 结束当前阶段，切换到下一阶段。
        /// 玩家阶段结束 → 敌方阶段；敌方阶段结束 → 新回合的玩家阶段。
        /// </summary>
        public void AdvancePhase(ChessBoard board)
        {
            if (CurrentPhase == PhaseKind.PlayerPhase)
            {
                CurrentPhase = PhaseKind.EnemyPhase;
                ResetCamp(board, Camp.AI);
            }
            else
            {
                CurrentPhase = PhaseKind.PlayerPhase;
                TurnNumber++;
                ResetCamp(board, Camp.Player);
            }
            PhaseEnded = false;
        }

        /// <summary>当前阶段的所有单位是否都已行动完。</summary>
        public bool IsPhaseComplete(ChessBoard board)
        {
            if (board == null) return true;
            foreach (var p in board.GetCamp(CurrentCamp))
            {
                if (!p.IsAlive) continue;
                if (GetState(p) != UnitState.Acted) return false;
            }
            return true;
        }

        /// <summary>当前阶段还未行动的单位列表。</summary>
        public List<ChessPiece> GetPendingUnits(ChessBoard board)
        {
            var list = new List<ChessPiece>();
            if (board == null) return list;
            foreach (var p in board.GetCamp(CurrentCamp))
            {
                if (!p.IsAlive) continue;
                if (GetState(p) != UnitState.Acted) list.Add(p);
            }
            return list;
        }

        /// <summary>取当前阶段第一个可操作的单位（火纹式"自动跳转到下一个未行动单位"）。</summary>
        public ChessPiece GetNextPendingUnit(ChessBoard board)
        {
            var pending = GetPendingUnits(board);
            return pending.Count > 0 ? pending[0] : null;
        }

        /// <summary>重置整个回合管理器（新战斗开始时调用）。</summary>
        public void ResetAll(ChessBoard board)
        {
            states.Clear();
            CurrentPhase = PhaseKind.PlayerPhase;
            TurnNumber = 1;
            PhaseEnded = false;
            ResetCamp(board, Camp.Player);
            ResetCamp(board, Camp.AI);
        }
    }
}
