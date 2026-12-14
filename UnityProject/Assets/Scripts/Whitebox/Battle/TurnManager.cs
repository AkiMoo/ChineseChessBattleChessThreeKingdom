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

    /// <summary>回合制模式。</summary>
    public enum TurnOrder
    {
        /// <summary>旧式：我方全员行动完 → 敌方全员行动 → 回合 +1。</summary>
        Phased,

        /// <summary>
        /// 整轮交替（实际使用的模式）：我方把手上的 3 步走完 → 敌方走完它的 3 步 → 回合 +1。
        /// 一方步数用尽或无可动单位即让位，中途不来回切换。
        /// </summary>
        Alternating,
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

        /// <summary>
        /// 是否启用"行动力门槛"（交替模式下为 true）。
        /// 关掉时退回旧行为：每单位每回合都能动一次，行为完全不变——
        /// 这样 Phased 老模式不受新机制影响，回归测试也不会因为 AP 挂掉。
        /// </summary>
        public bool UseEnergy { get; set; }

        /// <summary>该单位此刻是否攒够了行动力（不启用行动力时恒为 true）。</summary>
        bool MeetsEnergy(ChessPiece p) => !UseEnergy || (p != null && p.CanAfford);

        // ===== R1：每回合每方的步数 =====
        //
        // 旧实现在 GameManager 里用 playerActedThisRound / quota 决定敌方动几次，
        // 结果是"你动几个敌人就动几个"，不可预测；而且你动完之后敌方配额还没用完时，
        // 玩家会面对一个"所有棋子都灰掉、只能连点结束回合"的界面。
        //
        // 现在双方各自持有一个独立步数池，谁先耗尽谁让位——规则只有一条，没有配额。

        /// <summary>R1：每回合每方的步数。调到 99 可退回"全员各动一次"做 A/B 对照。</summary>
        public int ActionsPerTurn { get; set; } = 3;

        public int PlayerActionsLeft { get; private set; }
        public int AiActionsLeft { get; private set; }

        /// <summary>取某阵营剩余步数。</summary>
        public int ActionsLeft(Camp camp)
            => camp == Camp.Player ? PlayerActionsLeft : AiActionsLeft;

        /// <summary>回合开始时双方步数重置。</summary>
        public void ResetActions()
        {
            PlayerActionsLeft = ActionsPerTurn;
            AiActionsLeft = ActionsPerTurn;
        }

        /// <summary>消耗一步。</summary>
        public void SpendAction(Camp camp)
        {
            if (camp == Camp.Player) { if (PlayerActionsLeft > 0) PlayerActionsLeft--; }
            else                     { if (AiActionsLeft > 0) AiActionsLeft--; }
        }

        /// <summary>
        /// R3：该阵营此刻还能不能行动 = 步数还有 且 存在可动单位。
        /// 步数用完或无可动单位，该方即让位。
        /// </summary>
        public bool CanAct(ChessBoard board, Camp camp)
            => ActionsLeft(camp) > 0 && HasPendingUnits(board, camp);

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

        /// <summary>该单位本回合是否还能被选中（未 Acted 且攒够行动力）。</summary>
        public bool CanBeSelected(ChessPiece p)
        {
            if (p == null || !p.IsAlive) return false;
            if (p.camp != CurrentCamp) return false;
            if (!MeetsEnergy(p)) return false;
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

        /// <summary>
        /// 把某阵营所有存活单位重置为 Ready。
        /// 启用行动力时顺带回复 1 点——这是"每回合 +1"的唯一入口，
        /// 别在别处再 +1，否则强子会提前攒满，节奏就废了。
        /// </summary>
        public void ResetCamp(ChessBoard board, Camp camp)
        {
            if (board == null) return;
            foreach (var p in board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                states[p.id] = UnitState.Ready;
                p.hasMoved = false;
                p.hasActed = false;
                // 一次性技能标记不跨回合：没花掉的余击在这里兜底清一遍，
                // 免得"上回合没用的武圣余击"变成新回合的免费射程。
                p.wushengStrike = false;
                if (UseEnergy) p.RecoverEnergy();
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
                if (GetState(p) != UnitState.Acted && MeetsEnergy(p)) return false;
            }
            return true;
        }

        /// <summary>当前阶段还未行动的单位列表（行动力不够的不算，它们在攒）。</summary>
        public List<ChessPiece> GetPendingUnits(ChessBoard board)
        {
            var list = new List<ChessPiece>();
            if (board == null) return list;
            foreach (var p in board.GetCamp(CurrentCamp))
            {
                if (!p.IsAlive) continue;
                if (!MeetsEnergy(p)) continue;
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
            ResetActions();
        }

        // ===== 交替行动（Alternating）=====
        //
        // 与 Phased 的区别：
        //   Phased      —— 阶段制，CurrentPhase 决定"现在轮到谁"，一方全员走完才换边。
        //   Alternating —— 单位制，双方各自轮流动 1 个单位；
        //                  CurrentPhase 始终留在 PlayerPhase（AI 的单步由协程直接驱动），
        //                  所以这里所有查询都必须显式传 camp，不能依赖 CurrentCamp。

        /// <summary>指定阵营是否还有未行动单位（行动力不够的不算）。</summary>
        public bool HasPendingUnits(ChessBoard board, Camp camp)
        {
            if (board == null) return false;
            foreach (var p in board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                if (!MeetsEnergy(p)) continue;
                if (GetState(p) != UnitState.Acted) return true;
            }
            return false;
        }

        /// <summary>取指定阵营第一个未行动单位（交替模式用）。</summary>
        public ChessPiece GetNextPendingUnit(ChessBoard board, Camp camp)
        {
            if (board == null) return null;
            foreach (var p in board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                if (!MeetsEnergy(p)) continue;
                if (GetState(p) != UnitState.Acted) return p;
            }
            return null;
        }

        /// <summary>
        /// 交替模式：双方都已无法行动（步数用尽或无兵可动）→ 该进新回合。
        /// 注意不是"所有单位都 Acted"：R1 下步数用尽时可能还有单位没动过，
        /// 那也算回合结束——不然玩家会被拖着继续操作。
        /// </summary>
        public bool IsRoundComplete(ChessBoard board)
        {
            return !CanAct(board, Camp.Player) && !CanAct(board, Camp.AI);
        }

        /// <summary>交替模式：进入新回合（回合数 +1，双方单位重置为 Ready，步数回满）。</summary>
        public void AdvanceRound(ChessBoard board)
        {
            TurnNumber++;
            CurrentPhase = PhaseKind.PlayerPhase;
            PhaseEnded = false;
            ResetCamp(board, Camp.Player);
            ResetCamp(board, Camp.AI);
            ResetActions();
        }
    }
}
