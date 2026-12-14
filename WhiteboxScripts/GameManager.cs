using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 战斗阶段。
    ///   Deploy = 战前布阵（玩家在关卡给定的布阵区内自由落子，回合尚未开始）
    ///   Player / AI = 正式回合
    /// </summary>
    public enum TurnPhase { Player, AI, Deploy }

    /// <summary>
    /// 战斗结果。与火纹式 BattleOutcome 保持同步（供旧 UI 兼容）。
    /// </summary>
    public enum GameResult { None, PlayerWin, AIWin }

    /// <summary>
    /// 总控（火纹式战棋）：持有 BattleSetup（地图+棋盘+回合管理器），
    /// 驱动"每单位每回合移动 1 次 + 行动 1 次"的回合流程。
    ///
    /// 与旧版的区别：
    ///   旧：全局行动点池 actionPoints，可任意分配
    ///   新：TurnManager 追踪每个单位的 UnitState（Ready/Moved/Acted）
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ===== 火纹式战斗运行时 =====
        /// <summary>本场战斗的完整状态（地图/棋盘/回合/胜利条件）。</summary>
        public BattleSetup Battle { get; private set; }

        /// <summary>棋盘（快捷访问，等同 Battle.Board）。</summary>
        public ChessBoard Board => Battle != null ? Battle.Board : null;

        /// <summary>战场地图（地形）。</summary>
        public BattleMap Map => Battle != null ? Battle.Map : null;

        /// <summary>回合管理器。</summary>
        public TurnManager Turn => Battle != null ? Battle.Turn : null;

        /// <summary>羁绊管理器。检测角色连通块并触发组合效果。</summary>
        public SynergyManager Synergies { get; private set; } = new SynergyManager();

        /// <summary>本局主君（场外）。为空则无主君光环。</summary>
        public LordDefinition Lord { get; set; }

        /// <summary>主君光环实现（快捷访问）。</summary>
        LordAura Aura => Lord != null ? Lord.auraLogic : null;

        [Header("棋盘尺寸（无关卡时的兜底）")]
        [Tooltip("列数。标准象棋=9")]
        public int boardCols = 9;
        [Tooltip("行数。标准象棋=10")]
        public int boardRows = 10;

        [Header("本局羁绊配置")]
        [Tooltip("本局生效的所有羁绊（可从 RunState 注入）")]
        public List<SynergyDefinition> synergies = new List<SynergyDefinition>();

        [Header("回合状态（只读，由 TurnManager 驱动）")]
        public TurnPhase phase = TurnPhase.Player;
        public int turnNumber = 1;

        /// <summary>兼容旧代码：本回合的"剩余可行动单位数"。</summary>
        public int actionPoints => Turn != null && Board != null ? Turn.GetPendingUnits(Board).Count : 0;

        /// <summary>兼容旧代码：每回合行动点数（已废弃，恒为 1）。</summary>
        public const int ActionPointsPerTurn = 1;

        [Header("气血统计（由棋盘棋子实时汇总，只读）")]
        public int playerQiBlood = 0;
        public int aiQiBlood = 0;

        public GameResult result = GameResult.None;

        /// <summary>兼容旧代码：额外行动点已废弃，恒为 0。</summary>
        public int bonusActionPoints = 0;

        public void AddBonusActionPoints(int delta)
        {
            // 火纹式模型下行动点已废弃，保留接口避免旧调用报错
            Debug.Log("[行动点] 火纹式模型下行动点已废弃，忽略");
        }

        // 事件
        public event Action OnBoardChanged;
        public event Action OnTurnChanged;
        public event Action OnActionPointsChanged;
        public event Action<GameResult> OnGameEnd;
        public event Action<ChessPiece> OnPieceCaptured;   // 被吃的子
        public event Action<ChessPiece, MoveInfo> OnMove;   // 任意移动

        ChessPiece selectedPiece;

        /// <summary>本回合玩家已移动但尚未行动的单位（等待"攻击/待机"指令）。</summary>
        ChessPiece pendingActor;

        /// <summary>
        /// 正在"查看"的敌方单位：只展示它的移动/攻击范围，不产生任何操作。
        /// 与我方选中互斥 —— 选我方单位、移动、攻击时都会清空。
        /// </summary>
        ChessPiece inspectedPiece;

        // ===== 战前布阵（玩家在关卡布阵区内自由落子）=====

        /// <summary>本关最多上阵人数（关卡 playerSlotLimit；&lt;=0 表示不限）。</summary>
        public int DeploySlotLimit { get; private set; }

        /// <summary>还没上阵、在右侧托盘里等待摆放的棋子。</summary>
        readonly List<ChessPiece> deployReserve = new List<ChessPiece>();

        /// <summary>本关可布阵的格子（由关卡 playerDeployRows 决定的区域）。</summary>
        readonly List<Coord> deployCells = new List<Coord>();

        /// <summary>当前被挑中、等待落子的待上阵棋子。</summary>
        ChessPiece deployPick;

        /// <summary>是否处于战前布阵阶段。</summary>
        public bool IsDeploying => phase == TurnPhase.Deploy;

        /// <summary>待上阵（尚未摆放）的棋子。</summary>
        public IReadOnlyList<ChessPiece> DeployReserve => deployReserve;

        /// <summary>当前挑中的待上阵棋子（为空表示没挑）。</summary>
        public ChessPiece DeployPick => deployPick;

        /// <summary>布阵区格子（不受地形/占用过滤，用于画区域）。</summary>
        public IReadOnlyList<Coord> DeployCells => deployCells;

        /// <summary>已在场的我方单位数。</summary>
        public int DeployedCount => Board != null ? Board.GetCamp(Camp.Player).Count : 0;

        /// <summary>是否还能确认出战（至少摆了 1 个，且托盘里没人了 —— 或实在没地方摆）。</summary>
        public bool CanConfirmDeployment
        {
            get
            {
                if (!IsDeploying) return false;
                if (DeployedCount <= 0) return false;
                if (deployReserve.Count == 0) return true;
                return GetDeployTargets().Count == 0;
            }
        }

        void Awake()
        {
            Instance = this;

            Synergies.allSynergies = synergies;

#if UNITY_EDITOR
            if (Synergies.allSynergies.Count == 0)
            {
                var guids = UnityEditor.AssetDatabase.FindAssets("t:SynergyDefinition",
                    new[] { "Assets/Resources/GameData/Synergies" });
                foreach (var g in guids)
                {
                    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                    var syn = UnityEditor.AssetDatabase.LoadAssetAtPath<SynergyDefinition>(path);
                    if (syn != null) Synergies.allSynergies.Add(syn);
                }
                if (Synergies.allSynergies.Count > 0)
                    Debug.Log($"[羁绊] 自动加载 {Synergies.allSynergies.Count} 个羁绊定义");
            }
#endif
        }

        void Start()
        {
            if (GameFlowController.Instance == null)
                StartLevel();
        }

        // ===== 开局 =====

        /// <summary>
        /// 开始当前关卡：按关卡构建 BattleSetup（地图+棋盘），布阵，初始化回合。
        /// </summary>
        public void StartLevel()
        {
            var run = RunState.Instance;
            var lv = run != null ? run.CurrentLevel : null;

            // 关卡为空时，用兜底尺寸造一个纯草地关卡
            if (lv == null)
                lv = CreateFallbackLevel();

            // 构建火纹式战斗运行时
            Battle = new BattleSetup(lv);
            Battle.Synergies = Synergies;   // 注入羁绊（影响移动力与走法扩展）

            Synergies.Clear();

            // 注入本局主君（场外光环）
            Lord = run != null ? run.lord : null;
            Aura?.OnLevelStart(this);

            // 上场阵容 = 菱形盘上的角色
            if (run != null && run.diamond != null)
            {
                run.currentDeployment = new List<CharacterDefinition>();
                foreach (var kv in run.diamond.Placements)
                    run.currentDeployment.Add(kv.Value);
            }

            // 部署敌方（读关卡配置，坐标写死）
            Battle.DeployEnemies();

            // 战前状态：回合还没开始，等玩家点「出战」再进 BeginBattle()
            turnNumber = 1;
            phase = TurnPhase.Deploy;
            result = GameResult.None;

            // 我方进入战前布阵：先自动摆好，玩家可以在布阵区内自由挪动
            PrepareDeployment(lv);

            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            // 羁绊评估（决定本关加成）
            if (run != null && run.diamond != null)
                Synergies.Reevaluate(run.diamond, this);

            RefreshQiBlood();

            if (BoardRenderer.Instance != null)
                BoardRenderer.Instance.RebuildBoard();

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
        }

        /// <summary>无关卡配置时的兜底关卡（全草地 9×10，歼灭）。</summary>
        LevelDefinition CreateFallbackLevel()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.boardCols = boardCols;
            lv.boardRows = boardRows;
            lv.terrainLayout = TerrainLayoutMode.AllGrass;
            return lv;
        }

        // ===== 战前布阵 =====

        /// <summary>
        /// 组装本关的上阵名单并画出布阵区，然后自动摆一遍。
        /// 名单来源：菱形盘 > 角色池 > 默认精锐小队；人数受关卡 playerSlotLimit 限制。
        /// </summary>
        void PrepareDeployment(LevelDefinition lv)
        {
            deployReserve.Clear();
            deployCells.Clear();
            deployPick = null;
            DeploySlotLimit = lv != null ? lv.playerSlotLimit : 0;

            // ① 名单：布阵盘上的角色顺序即默认上场顺序
            var run = RunState.Instance;
            var defs = new List<CharacterDefinition>();
            if (run != null && run.currentDeployment != null && run.currentDeployment.Count > 0)
            {
                defs.AddRange(run.currentDeployment);
            }
            else if (run != null && run.roster != null && run.roster.Entries.Count > 0)
            {
                foreach (var entry in run.roster.Entries) defs.Add(entry.def);
            }

            int limit = DeploySlotLimit > 0 ? DeploySlotLimit : int.MaxValue;
            foreach (var def in defs)
            {
                if (def == null) continue;
                if (deployReserve.Count >= limit)
                {
                    Debug.Log($"[布阵] 已达本关上阵上限 {limit}，「{def.displayName}」未上阵");
                    continue;
                }
                // 星级要落到气血/攻击上，否则"升星"奖励只是改个数字
                var entry = run != null && run.roster != null ? run.roster.Find(def) : null;
                deployReserve.Add(new ChessPiece(def, Camp.Player, new Coord(0, 0),
                    entry != null ? entry.star : 1));
            }

            // 无角色池：默认精锐小队（车/马/炮/士）
            if (deployReserve.Count == 0)
            {
                var fallback = new[] { PieceArchetype.Ju, PieceArchetype.Ma, PieceArchetype.Pao, PieceArchetype.Shi };
                foreach (var a in fallback)
                {
                    if (deployReserve.Count >= limit) break;
                    deployReserve.Add(new ChessPiece(0, a, Camp.Player, new Coord(0, 0)));
                }
            }

            // ② 布阵区：关卡配置的布阵行（没配则默认最底两行）
            var rows = lv != null ? lv.GetDeployRows() : new List<int> { Board.Rows - 1 };
            foreach (var r in rows)
            {
                if (r < 0 || r >= Board.Rows) continue;
                for (int c = 0; c < Board.Cols; c++)
                {
                    var at = new Coord(c, r);
                    if (!deployCells.Contains(at)) deployCells.Add(at);
                }
            }

            Debug.Log($"[布阵] 本关 {Board.Cols}x{Board.Rows}｜布阵区 {deployCells.Count} 格（行 {string.Join(",", rows)}）" +
                      $"｜候选 {deployReserve.Count} 人｜上限 {(DeploySlotLimit > 0 ? DeploySlotLimit.ToString() : "不限")}");

            // ③ 先自动摆好（不通知渲染层：此时棋盘对象还在重建）
            AutoDeploy(notify: false);
        }

        /// <summary>当前可落子的格子（按挑中的棋子过滤地形；没挑则给出整个空区域）。</summary>
        public List<Coord> GetDeployTargets()
        {
            var list = new List<Coord>();
            if (!IsDeploying || Board == null) return list;

            var probe = deployPick;
            foreach (var c in deployCells)
            {
                if (!Board.IsEmpty(c)) continue;
                if (probe != null && Map != null && !Map.IsPassable(c, probe.archetype)) continue;
                list.Add(c);
            }
            return list;
        }

        /// <summary>某格是否属于布阵区（画区域用，不考虑占用）。</summary>
        public bool IsDeployCell(Coord c) => IsDeploying && deployCells.Contains(c);

        /// <summary>挑中/取消挑中一个待上阵棋子（再点一次取消）。</summary>
        public void PickReserve(ChessPiece p)
        {
            if (!IsDeploying) return;
            deployPick = deployPick == p ? null : p;
            OnBoardChanged?.Invoke();
        }

        /// <summary>把挑中的棋子放到某个布阵格。</summary>
        public bool TryDeployAt(Coord at)
        {
            if (!IsDeploying || deployPick == null || Battle == null) return false;
            if (!deployCells.Contains(at)) return false;
            if (!Battle.DeployPlayer(deployPick, at)) return false;

            deployReserve.Remove(deployPick);
            deployPick = null;

            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            return true;
        }

        /// <summary>把已上阵的棋子收回托盘（收回后即挑中，方便换个位置重放）。</summary>
        public bool RecallPiece(ChessPiece p)
        {
            if (!IsDeploying || p == null || p.camp != Camp.Player || Board == null) return false;
            if (Board.GetAt(p.coord) != p) return false;

            Board.Remove(p.coord);
            if (!deployReserve.Contains(p)) deployReserve.Add(p);
            deployPick = p;

            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            return true;
        }

        /// <summary>全部收回托盘。</summary>
        public void RecallAll()
        {
            if (!IsDeploying || Board == null) return;

            foreach (var p in new List<ChessPiece>(Board.GetCamp(Camp.Player)))
            {
                Board.Remove(p.coord);
                if (!deployReserve.Contains(p)) deployReserve.Add(p);
            }
            deployPick = null;

            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
        }

        /// <summary>
        /// 自动布阵：把所有人收回，再从最底行中间向两侧铺开。
        /// notify=false 用于开局（棋盘还在重建，不惊动渲染层）。
        /// </summary>
        public void AutoDeploy(bool notify = true)
        {
            if (!IsDeploying || Board == null || Battle == null) return;

            // 1) 已在场的收回托盘
            foreach (var p in new List<ChessPiece>(Board.GetCamp(Camp.Player)))
            {
                Board.Remove(p.coord);
                if (!deployReserve.Contains(p)) deployReserve.Add(p);
            }
            deployPick = null;

            // 2) 落点优先级：先靠下、再靠中、最后靠左
            int mid = Board.Cols / 2;
            var candidates = new List<Coord>(deployCells);
            candidates.Sort((a, b) =>
            {
                if (a.row != b.row) return b.row.CompareTo(a.row);
                int da = Mathf.Abs(a.col - mid), db = Mathf.Abs(b.col - mid);
                if (da != db) return da.CompareTo(db);
                return a.col.CompareTo(b.col);
            });

            foreach (var p in new List<ChessPiece>(deployReserve))
            {
                bool ok = false;
                foreach (var c in candidates)
                {
                    if (!Battle.DeployPlayer(p, c)) continue;
                    deployReserve.Remove(p);
                    ok = true;
                    break;
                }
                if (!ok) Debug.LogWarning($"[布阵] 「{p.displayName}」在布阵区里找不到可站的地形");
            }

            if (!notify) return;
            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
        }

        /// <summary>出战：布阵确认，正式进入第一回合。</summary>
        public bool ConfirmDeployment()
        {
            if (!CanConfirmDeployment) return false;

            if (deployReserve.Count > 0)
                Debug.LogWarning($"[布阵] 还有 {deployReserve.Count} 人没位置摆放，直接出战");

            deployReserve.Clear();
            deployCells.Clear();
            deployPick = null;

            BeginBattle();
            return true;
        }

        /// <summary>布阵完成后的真正开局：初始化回合、触发光环与羁绊、刷新画面。</summary>
        void BeginBattle()
        {
            Battle.Begin();

            turnNumber = Turn.TurnNumber;
            phase = TurnPhase.Player;
            result = GameResult.None;
            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            RefreshQiBlood();

            // 主君光环：回合开始触发
            Aura?.OnPlayerTurnStart(this);
            Synergies.TickTurnStart(this);
            DispatchSkillTurnStart(Camp.Player);   // 角色技能：我方回合开始

            if (BoardRenderer.Instance != null)
                BoardRenderer.Instance.RebuildBoard();

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();

            Debug.Log($"[布阵] 出战：我方 {DeployedCount} 人 vs 敌方 {Board.GetCamp(Camp.AI).Count} 人");
        }

        // ===== 玩家行动（火纹式两段：移动 → 攻击/待机）=====

        public void SelectPiece(ChessPiece p)
        {
            if (phase != TurnPhase.Player) return;
            if (p == null || p.camp != Camp.Player) return;
            if (Turn != null && !Turn.CanBeSelected(p)) return;   // 已行动的单位不可选

            // 改选别的棋子时解除"待行动"锁定：
            // 高亮跟选中保持一致，避免出现"选中 A 却显示 B 的攻击范围"。
            // 那个已移动的单位仍处于 Moved 状态，随时可以再点它继续攻击。
            if (pendingActor != null && pendingActor != p)
                pendingActor = null;

            selectedPiece = p;
            inspectedPiece = null;          // 查看敌方与我方选中互斥
            OnBoardChanged?.Invoke();
        }

        public void Deselect()
        {
            selectedPiece = null;
            inspectedPiece = null;
            OnBoardChanged?.Invoke();
        }

        public ChessPiece GetSelected() => selectedPiece;

        /// <summary>当前等待"攻击/待机"指令的单位。</summary>
        public ChessPiece GetPendingActor() => pendingActor;

        /// <summary>
        /// 查看某个敌方单位的移动/攻击范围（只读，不消耗行动、不能操作它）。
        /// 传 null 或我方单位时等同于取消查看。
        /// </summary>
        public void InspectPiece(ChessPiece p)
        {
            if (p == null || p.camp == Camp.Player || p == inspectedPiece)
                inspectedPiece = null;
            else
                inspectedPiece = p;

            OnBoardChanged?.Invoke();
        }

        /// <summary>
        /// 查看任意棋子（我方/敌方都行），主要给**战前布阵**用：
        /// 布阵时敌人也站在棋盘上，玩家需要点它看职业、攻击距离、射程，
        /// 而不是只能靠人名瞎猜。传 null 或再点同一个 → 取消查看。
        /// 不产生任何操作，也不影响挑子/落子。
        /// </summary>
        public void InspectAny(ChessPiece p)
        {
            inspectedPiece = (p == null || p == inspectedPiece) ? null : p;
            OnBoardChanged?.Invoke();
        }

        public void ClearInspect()
        {
            if (inspectedPiece == null) return;
            inspectedPiece = null;
            OnBoardChanged?.Invoke();
        }

        /// <summary>
        /// 当前正在查看的敌方单位。已阵亡或已离场的会自动失效，
        /// 避免高亮一个已经不存在的棋子。
        /// </summary>
        public ChessPiece GetInspected()
        {
            if (inspectedPiece != null
                && (!inspectedPiece.IsAlive || Board == null || Board.GetAt(inspectedPiece.coord) != inspectedPiece))
                inspectedPiece = null;
            return inspectedPiece;
        }

        /// <summary>该单位本回合是否还能移动（火纹式）。</summary>
        public bool CanPieceMove(ChessPiece p) => Turn != null && Turn.CanMove(p);

        /// <summary>该单位本回合是否还能攻击。</summary>
        public bool CanPieceAttack(ChessPiece p) => Turn != null && Turn.CanAttack(p);

        /// <summary>
        /// 玩家执行移动到目标格（火纹式：一次移动消耗"移动"机会，之后可攻击或待机）。
        /// 返回是否成功。
        /// </summary>
        public bool PlayerMoveTo(Coord target)
        {
            if (phase != TurnPhase.Player || selectedPiece == null) return false;
            if (!CanPieceMove(selectedPiece)) return false;

            var piece = selectedPiece;

            // 必须走 GetMoveTargets（含士·近卫 + 羁绊 + 主君光环），
            // 与 UI 高亮用的是同一套计算，避免"高亮可走但实际走不了"。
            var targets = GetMoveTargets(piece);
            bool legal = targets.Contains(target);
            if (!legal) return false;

            // 执行移动（不结算伤害：火纹式移动与攻击分离）
            var from = piece.coord;
            Board.Move(piece, target);
            Turn.MarkMoved(piece);

            var move = new MoveInfo(from, target, MoveType.Move);

            // 移动后进入"待行动"状态，等待玩家点攻击目标或待机。
            // 必须在广播 OnBoardChanged 之前设置，否则渲染层拿不到 pendingActor，
            // 首帧不会画出攻击范围。
            pendingActor = piece;
            selectedPiece = piece;
            inspectedPiece = null;

            RefreshQiBlood();
            OnMove?.Invoke(piece, move);
            DispatchSkillMove(piece, move);   // 角色技能：移动后
            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();

            // 无攻击目标则自动待机结束该单位
            if (GetAttackTargets(piece).Count == 0)
            {
                Debug.Log($"[战斗] {piece.displayName} 移动后无攻击目标，自动待机");
                FinishUnit(piece);
            }
            else
            {
                Debug.Log($"[战斗] {piece.displayName} 已移动，可选择攻击目标（红格）或待机");
            }

            return true;
        }

        /// <summary>
        /// 玩家对目标格发起攻击（火纹式：移动后或原地攻击）。
        /// </summary>
        public bool PlayerAttack(Coord target)
        {
            if (phase != TurnPhase.Player) return false;

            var attacker = pendingActor != null ? pendingActor : selectedPiece;
            if (attacker == null || attacker.camp != Camp.Player) return false;
            if (!CanPieceAttack(attacker)) return false;

            var targets = GetAttackTargets(attacker);
            if (!targets.Contains(target)) return false;

            var victim = Board.GetAt(target);
            if (victim == null) return false;

            ExecuteAttack(attacker, victim);
            FinishUnit(attacker);
            return true;
        }

        /// <summary>玩家指令：该单位待机（结束本回合行动）。</summary>
        public void PlayerWait()
        {
            if (phase != TurnPhase.Player) return;
            var unit = pendingActor != null ? pendingActor : selectedPiece;
            if (unit == null) return;
            FinishUnit(unit);
        }

        /// <summary>该单位本回合可攻击的敌方目标格。</summary>
        public List<Coord> GetAttackTargets(ChessPiece p)
        {
            if (p == null || Battle == null) return new List<Coord>();
            return AttackCalculator.GetAttackableEnemyCoords(p, p.coord, Map, Board);
        }

        /// <summary>
        /// 该单位的**整片攻击覆盖格**（不论格子上有没有人）。
        /// 查看敌方时用它把射程形状画出来——车的一条直线、马的八个点之类。
        /// </summary>
        public List<Coord> GetAttackRangeCells(ChessPiece p)
        {
            if (p == null || Battle == null) return new List<Coord>();
            return AttackCalculator.GetAttackRange(p, p.coord, Map, Board);
        }

        /// <summary>
        /// 该单位本回合可移动到的格。加成来源：
        ///   ① 士·近卫（BattleSetup 内部处理）
        ///   ② 羁绊（BattleSetup 内部处理）
        ///   ③ 主君光环全局移动力（此处叠加，仅我方）
        /// </summary>
        public List<Coord> GetMoveTargets(ChessPiece p)
        {
            if (p == null || Battle == null) return new List<Coord>();

            // 光环全局移动力加成（仅玩家方）
            int auraBonus = (p.camp == Camp.Player && Aura != null) ? Aura.BonusMoveRange(this) : 0;
            if (auraBonus == 0)
                return Battle.GetMoveTargets(p);

            int saved = p.moveRange;
            int baseRange = p.moveRange > 0 ? p.moveRange
                          : MovementCalculator.DefaultMoveRange(p.archetype);
            p.moveRange = baseRange + auraBonus;
            var result = Battle.GetMoveTargets(p);
            p.moveRange = saved;
            return result;
        }

        /// <summary>结束某单位的本回合行动（标记 Acted）。</summary>
        void FinishUnit(ChessPiece unit)
        {
            if (unit == null) return;
            Turn.MarkActed(unit);
            if (pendingActor == unit) pendingActor = null;
            if (selectedPiece == unit) selectedPiece = null;
            if (inspectedPiece == unit) inspectedPiece = null;

            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();

            CheckVictory();
            if (result != GameResult.None) return;

            // 全员行动完 → 自动进入敌方阶段
            if (Turn.IsPhaseComplete(Board))
                EndPlayerPhase();
        }

        /// <summary>
        /// 玩家主动结束回合。
        /// </summary>
        public void EndPlayerPhase()
        {
            if (phase != TurnPhase.Player || result != GameResult.None) return;
            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;
            phase = TurnPhase.AI;
            Turn.AdvancePhase(Board);       // PlayerPhase → EnemyPhase
            turnNumber = Turn.TurnNumber;
            OnTurnChanged?.Invoke();
            StartCoroutine(AITurn());
        }

        // ===== 攻击结算 =====

        /// <summary>
        /// 执行一次攻击（火纹式：攻击者不移动，只造成伤害）。
        /// 伤害 = 攻击力 - 目标地形防御；受地形回避影响可能落空。
        /// </summary>
        void ExecuteAttack(ChessPiece attacker, ChessPiece victim)
        {
            int rawDamage = GetEffectiveAttack(attacker);

            // 目标地形防御减伤
            var terrain = Map != null ? Map.GetTerrainDef(victim.coord) : TerrainDef.Get(TerrainType.Grass);

            // 地形回避判定
            if (terrain.evadeBonus > 0 && UnityEngine.Random.Range(0, 100) < terrain.evadeBonus)
            {
                Debug.Log($"[交战] {attacker.displayName} 攻击 {victim.displayName}，被地形回避！");
                OnBoardChanged?.Invoke();
                return;
            }

            int damage = Mathf.Max(1, rawDamage - terrain.defenseBonus);
            bool killed = victim.TakeDamage(damage);

            Debug.Log($"[交战] {attacker.displayName}(攻{rawDamage}-防{terrain.defenseBonus}={damage}) → " +
                      $"{victim.displayName}({victim.currentHealth}/{victim.maxHealth}){(killed ? " 阵亡" : " 存活")}");

            if (killed)
            {
                Board.Remove(victim.coord);
                OnPieceCaptured?.Invoke(victim);

                if (attacker.camp == Camp.Player && Aura != null)
                    Aura.OnAllyCapture(attacker, victim, this);

                // 角色专属技能：吃子后
                DispatchSkillCapture(attacker, victim);
            }

            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            CheckVictory();
        }

        // ===== 角色专属技能分发 =====

        /// <summary>取得该棋子的技能实现（无则返回 null）。</summary>
        static CharacterSkill SkillOf(ChessPiece p)
        {
            var def = p != null ? p.characterDef : null;
            return def != null ? def.skillLogic : null;
        }

        /// <summary>技能钩子：某单位移动后。</summary>
        void DispatchSkillMove(ChessPiece unit, MoveInfo move)
        {
            var skill = SkillOf(unit);
            if (skill != null) skill.OnMove(unit, move, this);
        }

        /// <summary>技能钩子：某单位吃子后。</summary>
        void DispatchSkillCapture(ChessPiece attacker, ChessPiece victim)
        {
            var skill = SkillOf(attacker);
            if (skill != null) skill.OnCapture(attacker, victim, this);
        }

        /// <summary>技能钩子：回合开始（对所有在场单位）。</summary>
        void DispatchSkillTurnStart(Camp camp)
        {
            if (Board == null) return;
            foreach (var p in Board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                var skill = SkillOf(p);
                if (skill != null) skill.OnTurnStart(p, this);
            }
        }

        /// <summary>
        /// 玩家指令：发动某单位的主动技能。
        /// 消耗该单位本回合的「行动」机会。
        /// </summary>
        public bool ActivateSkill(ChessPiece unit)
        {
            if (phase != TurnPhase.Player || result != GameResult.None) return false;
            if (unit == null || unit.camp != Camp.Player) return false;
            if (!CanPieceAttack(unit)) return false;   // 复用"本回合行动机会"

            var skill = SkillOf(unit);
            if (skill == null) return false;
            if (!skill.CanActivate(unit, this)) return false;
            if (!skill.OnActivate(unit, this)) return false;

            Debug.Log($"[技能] {unit.displayName} 发动「{unit.characterDef.skillName}」");
            FinishUnit(unit);
            return true;
        }

        /// <summary>该单位是否有可发动的主动技能（供 UI 显示按钮）。</summary>
        public bool HasActivatableSkill(ChessPiece unit)
        {
            if (unit == null || unit.camp != Camp.Player) return false;
            if (!CanPieceAttack(unit)) return false;
            var skill = SkillOf(unit);
            return skill != null && skill.CanActivate(unit, this);
        }

        // ===== AI 回合 =====

        IEnumerator AITurn()
        {
            yield return new WaitForSeconds(0.4f);

            // 逐个 AI 单位行动（火纹式：每个单位移动 + 攻击）
            while (result == GameResult.None && phase == TurnPhase.AI)
            {
                var unit = Turn.GetNextPendingUnit(Board);
                if (unit == null) break;

                if (AIDecideAndAct(unit))
                {
                    yield return new WaitForSeconds(0.35f);
                }

                // 该单位无论如何都标记行动完，避免死循环
                Turn.MarkActed(unit);
                OnBoardChanged?.Invoke();
                CheckVictory();
            }

            yield return new WaitForSeconds(0.2f);

            if (result == GameResult.None)
                StartPlayerTurn();
        }

        /// <summary>让单个 AI 单位行动（移动 + 攻击）。返回是否执行了动作。</summary>
        bool AIDecideAndAct(ChessPiece unit)
        {
            if (unit == null || !unit.IsAlive) return false;

            var plan = SimpleAI.DecideUnit(unit, Map, Board);
            if (plan == null) return false;

            bool acted = false;

            // 1) 移动
            if (plan.HasMove)
            {
                var from = unit.coord;
                Board.Move(unit, plan.moveTo);
                var move = new MoveInfo(from, plan.moveTo, MoveType.Move);
                OnMove?.Invoke(unit, move);
                DispatchSkillMove(unit, move);   // 角色技能：移动后
                acted = true;
            }

            // 2) 攻击
            if (plan.HasAttack)
            {
                var victim = Board.GetAt(plan.attackAt);
                if (victim != null && victim.camp != unit.camp)
                {
                    ExecuteAttack(unit, victim);
                    acted = true;
                }
            }

            RefreshQiBlood();
            OnBoardChanged?.Invoke();
            return acted;
        }

        void StartPlayerTurn()
        {
            phase = TurnPhase.Player;
            Turn.AdvancePhase(Board);       // EnemyPhase → PlayerPhase（回合数 +1，我方重置）
            turnNumber = Turn.TurnNumber;
            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            Aura?.OnPlayerTurnStart(this);
            Synergies.TickTurnStart(this);
            DispatchSkillTurnStart(Camp.Player);   // 角色技能：我方回合开始

            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            OnBoardChanged?.Invoke();
        }

        // ===== 主君光环 / 羁绊 / 士近卫 攻击力汇总 =====

        /// <summary>
        /// 计算某棋子的最终攻击力（基础 + 羁绊 + 主君光环 + 士近卫）。
        /// </summary>
        public int GetEffectiveAttack(ChessPiece piece)
        {
            if (piece == null) return 0;

            int atk = Mathf.Max(1, piece.baseAttack);

            // 羁绊加成
            atk = Synergies.ApplyAttackModifiers(piece, atk);

            // 主君光环加成（仅玩家方）
            if (piece.camp == Camp.Player && Aura != null)
                atk += Aura.BonusAttack(this);

            // 士 · 近卫机制（与主将同斜线时 +1 攻击）
            if (Map != null)
                atk = ShiGuardBonus.EffectiveAttack(piece, Map, Board, atk);

            return Mathf.Max(1, atk);
        }

        /// <summary>恢复某棋子气血（供光环/技能调用）。</summary>
        public int HealPiece(ChessPiece piece, int amount)
        {
            if (piece == null || !piece.IsAlive) return 0;
            int healed = piece.Heal(amount);
            if (healed > 0)
            {
                RefreshQiBlood();
                OnBoardChanged?.Invoke();
                Debug.Log($"[气血] {piece.displayName} 恢复 {healed}（{piece.currentHealth}/{piece.maxHealth}）");
            }
            return healed;
        }

        void RefreshQiBlood()
        {
            int player = 0, ai = 0;
            if (Board == null) return;
            foreach (var p in Board.AllPieces)
            {
                if (p.camp == Camp.Player) player += p.currentHealth;
                else ai += p.currentHealth;
            }
            playerQiBlood = player;
            aiQiBlood = ai;
        }

        // ===== 胜负（火纹式多目标胜利条件）=====

        void CheckVictory()
        {
            if (Battle == null) return;

            var outcome = Battle.RefreshOutcome();
            if (outcome == BattleOutcome.PlayerWin)
                EndGame(GameResult.PlayerWin);
            else if (outcome == BattleOutcome.PlayerLose)
                EndGame(GameResult.AIWin);
        }

        /// <summary>供外部（如 UI 按钮）主动刷新胜负。</summary>
        public BattleOutcome RefreshOutcome()
        {
            if (Battle == null) return BattleOutcome.Ongoing;
            var outcome = Battle.RefreshOutcome();
            if (outcome == BattleOutcome.PlayerWin) EndGame(GameResult.PlayerWin);
            else if (outcome == BattleOutcome.PlayerLose) EndGame(GameResult.AIWin);
            return outcome;
        }

        void EndGame(GameResult r)
        {
            if (result != GameResult.None) return;
            result = r;
            OnGameEnd?.Invoke(r);

            if (r == GameResult.PlayerWin)
                GameFlowController.Instance?.OnBattleWon();
            else
                GameFlowController.Instance?.OnBattleLost();
        }

        // ===== 兼容旧测试：直接暴露 ExecuteMove =====
        internal void ExecuteMoveForTest(ChessPiece p, MoveInfo move) => ExecuteAttackOrMove(p, move);

        /// <summary>兼容旧调用：把一次移动/吃子作为单步操作执行。</summary>
        void ExecuteAttackOrMove(ChessPiece p, MoveInfo move)
        {
            if (move.type == MoveType.Capture)
            {
                var victim = Board.GetAt(move.to);
                if (victim != null) ExecuteAttack(p, victim);
            }
            else
            {
                Board.Move(p, move.to);
                RefreshQiBlood();
                OnMove?.Invoke(p, move);
                OnBoardChanged?.Invoke();
            }
        }

        // ===== 测试辅助 =====

        /// <summary>供离线测试构造（不经过 Unity 生命周期）。</summary>
        internal static GameManager CreateForTest()
        {
            var go = new GameObject("TestGM");
            return go.AddComponent<GameManager>();
        }
    }
}
