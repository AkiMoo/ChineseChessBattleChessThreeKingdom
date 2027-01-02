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

        /// <summary>本局主君定义。为空则无主君光环。</summary>
        public LordDefinition Lord { get; set; }

        /// <summary>
        /// 本局主君是否真的以棋子形态上了棋盘。
        ///
        /// 用途：判断"光环该不该因为主君不在场而失效"。
        /// 没有主君棋子的关卡（旧关卡、直接进战斗的测试场景）不能因为找不到 isLord 就把光环关掉，
        /// 所以这里用一个显式标记区分"主君没上阵"和"主君上阵后被打死了"。
        /// </summary>
        bool lordWasDeployed;

        /// <summary>
        /// 主君光环。主君本人是棋盘上的一枚棋子（§8.1），他阵亡则光环当场失效（§8.2/8.3）。
        /// 规则上这就是"保护主君"的唯一直接代价——不需要再加额外惩罚。
        /// </summary>
        LordAura Aura
        {
            get
            {
                if (Lord == null) return null;
                if (!lordWasDeployed) return Lord.auraLogic;   // 没有主君棋子的局：光环照常

                var allies = Board != null ? Board.GetCamp(Camp.Player) : null;
                if (allies == null) return Lord.auraLogic;
                bool lordAlive = allies.Exists(p => p != null && p.isLord && p.IsAlive);
                return lordAlive ? Lord.auraLogic : null;
            }
        }

        [Header("棋盘尺寸（无关卡时的兜底）")]
        [Tooltip("列数（短边）。固定 9，与标准象棋盘同宽，配别的值会被夹回 9")]
        public int boardCols = LevelDefinition.MinCols;
        [Tooltip("行数（纵深）。标准象棋=10，上限 12")]
        public int boardRows = LevelDefinition.MinRows;

        [Header("本局羁绊配置")]
        [Tooltip("本局生效的所有羁绊（可从 RunState 注入）")]
        public List<SynergyDefinition> synergies = new List<SynergyDefinition>();

        [Header("回合制")]
        [Tooltip("Phased = 旧式（我方全员行动完 → 敌方全员行动）；" +
                 "Alternating = 交替行动（双方轮流动 1 个单位，默认）")]
        public TurnOrder turnOrder = TurnOrder.Alternating;

        [Header("回合状态（只读，由 TurnManager 驱动）")]
        public TurnPhase phase = TurnPhase.Player;
        public int turnNumber = 1;

        /// <summary>当前是否走交替行动（默认开；Phased 为旧式整阶段制，保留但默认不用）。</summary>
        public bool Alternating => turnOrder == TurnOrder.Alternating;

        /// <summary>兼容旧代码：本回合的"剩余可行动单位数"。</summary>
        public int actionPoints => Turn != null && Board != null ? Turn.GetPendingUnits(Board).Count : 0;

        /// <summary>本回合还在攒行动力的我方单位数（UI 提示用，别让玩家以为棋子坏了）。</summary>
        public int ChargingCount
        {
            get
            {
                if (Board == null || Turn == null || !Turn.UseEnergy) return 0;   // 旧回合制没有"蓄力"这回事
                int n = 0;
                foreach (var p in Board.GetCamp(Camp.Player))
                    if (p.IsAlive && !p.CanAfford) n++;
                return n;
            }
        }

        /// <summary>兼容旧代码：每回合行动点数（已废弃，恒为 1）。</summary>
        public const int ActionPointsPerTurn = 1;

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

        /// <summary>回合中途增援进场（提示文字, 本波进场的棋子）。</summary>
        public event Action<string, List<ChessPiece>> OnReinforcementArrived;

        /// <summary>最近一次增援提示（空 = 本回合没有增援），换回合时清空。</summary>
        public string ReinforcementNotice { get; private set; }

        ChessPiece selectedPiece;

        /// <summary>本回合玩家已移动但尚未行动的单位（等待"攻击/待机"指令）。</summary>
        ChessPiece pendingActor;

        public SoldierAura SoldierAuras { get; internal set; }
        public ChessPiece PromotionCandidate { get; private set; }
        public IReadOnlyList<PieceArchetype> PromotionOptions => promotionOptions;
        readonly List<PieceArchetype> promotionOptions = new List<PieceArchetype>();
        Action resumeAfterPromotion;
        static readonly PieceArchetype[] promotionRoles = {
            PieceArchetype.Ju, PieceArchetype.Ma, PieceArchetype.Pao,
            PieceArchetype.Shi, PieceArchetype.Xiang
        };

        bool HasSoldierAura(ChessPiece unit, SoldierAura aura) =>
            (SoldierAuras & aura) != 0 && unit != null && unit.camp == Camp.Player &&
            unit.IsAlive && unit.archetype == PieceArchetype.Bing && !unit.promotedThisBattle;

        // 行动结束、移交敌方前结算。抵线与夺职同时满足时只弹一次。
        bool OfferPromotion(ChessPiece unit, PieceArchetype? captured, Action resume)
        {
            if (result != GameResult.None || PromotionCandidate != null) return false;
            if (unit.reachedEnemyRank && HasSoldierAura(unit, SoldierAura.Breach))
                promotionOptions.AddRange(promotionRoles);
            else if (captured.HasValue && HasSoldierAura(unit, SoldierAura.Conquest)
                     && Array.IndexOf(promotionRoles, captured.Value) >= 0)
                promotionOptions.Add(captured.Value);
            if (promotionOptions.Count == 0) return false;
            unit.reachedEnemyRank = false;
            PromotionCandidate = unit;
            resumeAfterPromotion = resume;
            OnBoardChanged?.Invoke();
            return true;
        }

        public bool ResolvePromotion(PieceArchetype? choice)
        {
            var soldier = PromotionCandidate;
            if (soldier == null || (choice.HasValue && !promotionOptions.Contains(choice.Value))) return false;
            var resume = resumeAfterPromotion;
            PromotionCandidate = null;
            promotionOptions.Clear();
            resumeAfterPromotion = null;
            if (choice.HasValue) soldier.PromoteSoldier(choice.Value);
            OnBoardChanged?.Invoke();
            resume();
            return true;
        }

        /// <summary>
        /// 本次攻击是否由技能奖励了额外行动（武圣·连斩）。
        /// 置位后 PlayerAttack 不再把攻击者标记为「已行动」，而是回到「已移动」。
        /// </summary>
        bool extraActionGranted;

        /// <summary>
        /// 正在"查看"的敌方单位：只展示它的移动/攻击范围，不产生任何操作。
        /// 与我方选中互斥 —— 选我方单位、移动、攻击时都会清空。
        /// </summary>
        ChessPiece inspectedPiece;

        // ===== 战前布阵（玩家在关卡布阵区内自由落子）=====

        /// <summary>本关最多上阵人数（关卡 playerSlotLimit；&lt;=0 表示不限）。</summary>
        public int DeploySlotLimit { get; private set; }

        /// <summary>本关编成 cost 上限（关卡 costLimit；&lt;=0 表示不启用，退回纯名额制）。</summary>
        public int DeployCostLimit { get; private set; }

        /// <summary>
        /// 已占用的编成 cost：**只算盘面上的人**。
        ///
        /// 托盘里躺着的候选不算钱——摆上去才付账。这样玩家可以把名将先全挑进来慢慢试位置，
        /// 试到预算见底再决定"要不要拿兵填缝"；而不是像以前那样，一进布阵界面钱就被
        /// 仓库里所有候选预先扣光，托盘等于一张已经付过款的账单。
        /// </summary>
        public int DeployCostUsed
        {
            get
            {
                if (Board == null) return 0;
                int sum = 0;
                foreach (var p in Board.GetCamp(Camp.Player))
                    sum += CostOf(p);
                return sum;
            }
        }

        /// <summary>剩余编成预算（按盘面算；兵就是靠它一个个补上的）。</summary>
        public int DeployCostRemain => DeployCostLimit > 0 ? Mathf.Max(0, DeployCostLimit - DeployCostUsed) : 0;

        /// <summary>
        /// 这枚棋子现在还塞不塞得进预算（盘面已用 + 它的价 ≤ 上限）。
        /// 托盘的置灰提示、落子校验、自动布阵的取舍都走这一个判断。
        /// </summary>
        public bool CanAffordDeploy(ChessPiece p) => p != null && CanAffordCost(CostOf(p));

        /// <summary>盘面已用 + 某个价格，还塞得进预算吗。</summary>
        public bool CanAffordCost(int cost) => DeployCostLimit <= 0 || DeployCostUsed + cost <= DeployCostLimit;

        /// <summary>
        /// 一枚棋子的编成价：角色卡自己配了价就用卡上的，否则按棋职默认
        /// （兵1 / 将4 / 车3 / 马炮士象2）。界面显示与预算结算共用这一个口径。
        /// </summary>
        public static int CostOf(ChessPiece p)
        {
            if (p == null) return 0;
            return p.characterDef != null
                ? p.characterDef.Cost
                : CharacterDefinition.DefaultCostFor(p.archetype);
        }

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

        /// <summary>
        /// 是否还能确认出战：至少摆了 1 个，且托盘清空——
        /// 或者剩下的人确实没法上场（布阵区没空格 / 预算装不下任何一个）。
        /// 后两条是防呆：预算按盘面结算后，"带不起的人"会一直躺在托盘里，
        /// 若还要求托盘清空，玩家就会被卡在布阵界面出不去。
        /// </summary>
        public bool CanConfirmDeployment
        {
            get
            {
                if (!IsDeploying) return false;
                if (DeployedCount <= 0) return false;
                if (deployReserve.Count == 0) return true;

                if (FreeDeployCellCount() <= 0) return true;

                if (DeployCostLimit > 0)
                {
                    int cheapest = int.MaxValue;
                    foreach (var p in deployReserve)
                        if (p != null) cheapest = Mathf.Min(cheapest, CostOf(p));
                    if (cheapest != int.MaxValue && !CanAffordCost(cheapest)) return true;
                }
                return false;
            }
        }

        /// <summary>布阵区里还空着的格子数（不考虑挑中谁、也不考虑深度限制）。</summary>
        int FreeDeployCellCount()
        {
            if (Board == null) return 0;
            int n = 0;
            foreach (var c in deployCells)
                if (Board.IsEmpty(c)) n++;
            return n;
        }

        void Awake()
        {
            Instance = this;

            // 复制一份：下面可能往列表里补默认羁绊，不能改到 Inspector 上的序列化列表
            Synergies.allSynergies = new List<SynergyDefinition>(synergies ?? new List<SynergyDefinition>());

            // 没在 Inspector 里挂羁绊时走目录兜底（同一份 Resources 目录，打包后也有效；
            // 原先这里用 AssetDatabase，只有编辑器里能加载）
            if (Synergies.allSynergies.Count == 0 && SynergyCatalog.All.Count > 0)
            {
                Synergies.allSynergies.AddRange(SynergyCatalog.All);
                Debug.Log($"[羁绊] 自动加载 {Synergies.allSynergies.Count} 个羁绊定义");
            }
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
            SoldierAuras = run != null ? run.soldierAuras : SoldierAura.None;
            PromotionCandidate = null;
            promotionOptions.Clear();
            resumeAfterPromotion = null;
            var lv = run != null ? run.CurrentLevel : null;

            // 关卡为空时，用兜底尺寸造一个纯草地关卡
            if (lv == null)
                lv = CreateFallbackLevel();

            // 构建火纹式战斗运行时
            Battle = new BattleSetup(lv);
            Battle.Synergies = Synergies;   // 注入羁绊（影响移动力与走法扩展）

            // 行动力（AP）已废弃：R1 用"每方每回合 3 步"取代它。
            // 两套同时生效会互相打架——步数还剩却因为 AP 不够动不了，玩家会以为卡死了。
            // 这里显式关掉，MeetsEnergy 恒为 true，行动判定只看步数。
            // （字段保留是为了不动 ChessPiece.energy 的序列化与旧存档；删代码见规则文档 §10.3）
            Battle.Turn.UseEnergy = false;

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
            ReinforcementNotice = null;

            // 我方进入战前布阵：先自动摆好，玩家可以在布阵区内自由挪动
            PrepareDeployment(lv);

            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            // 羁绊评估（决定本关加成）
            if (run != null && run.diamond != null)
                Synergies.Reevaluate(run.diamond, this);


            if (BoardRenderer.Instance != null)
                BoardRenderer.Instance.RebuildBoard();

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
        }

        /// <summary>
        /// 战斗中「重新开始」：把本关从零再跑一遍。
        /// 必须停掉还在跑的流程协程——敌方阶段是按帧推进的，不停会和重建后的棋盘打架，
        /// 出现"鬼影敌人"或者明明重开了还在自己动。然后走与进关完全相同的 StartLevel，
        /// 布阵、敌军、回合数、结果全部归位。
        /// </summary>
        public void RestartLevel()
        {
            StopAllCoroutines();
            pendingActor = null;
            selectedPiece = null;
            inspectedPiece = null;
            StartLevel();
        }

        /// <summary>无关卡配置时的兜底关卡（全草地 9×10，歼灭）。</summary>
        LevelDefinition CreateFallbackLevel()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.boardCols = boardCols;
            lv.boardRows = boardRows;
            lv.ClampBoardSize();   // 兜底关卡同样受"短边 9、长边 10–12"约束
            lv.terrainLayout = TerrainLayoutMode.AllGrass;
            return lv;
        }

        // ===== 战前布阵 =====

        /// <summary>
        /// 组装本关的上阵名单并画出布阵区。**不自动摆盘**：棋子全部留在右侧托盘，
        /// 等玩家自己挑、自己放（想省事的可以点「自动布阵 ⟳」）。
        /// 名单来源：菱形盘 > 角色池 > 默认精锐小队；人数受关卡 playerSlotLimit 限制。
        /// </summary>
        void PrepareDeployment(LevelDefinition lv)
        {
            deployReserve.Clear();
            deployCells.Clear();
            deployPick = null;
            lordWasDeployed = false;   // 每关重新判定：上一关主君阵亡不该影响这一关的光环
            DeploySlotLimit = lv != null ? lv.playerSlotLimit : 0;
            DeployCostLimit = lv != null ? lv.costLimit : 0;
            // 不需要清零 DeployCostUsed：它是按盘面实时算的，棋盘此刻本来就是空的

            // ① 名单：布阵盘上的角色顺序即默认上场顺序
            var run = RunState.Instance;
            var lordPiece = run != null ? run.LordPiece : null;

            // 名单来源：
            //   锁名单的关卡（fixedParty）—— 只认关卡写死的那几个人，
            //   读档带回来的 currentDeployment 与角色池一律不看，否则"限定三兄弟"能被绕开；
            //   其余关卡 —— 菱形盘 > 角色池，主君插到最前。
            var owned = new List<CharacterDefinition>();
            if (run != null && run.currentDeployment != null && run.currentDeployment.Count > 0)
                owned.AddRange(run.currentDeployment);
            else if (run != null && run.roster != null)
                foreach (var entry in run.roster.Entries) owned.Add(entry.def);

            var defs = LevelDefinition.BuildRoster(lv, owned, lordPiece);
            if (lv != null && lv.HasFixedParty)
            {
                var names = new List<string>();
                foreach (var d in defs) if (d != null) names.Add(d.displayName);
                Debug.Log($"[布阵] 本关限定上阵：{string.Join("、", names)}");
            }

            int limit = DeploySlotLimit > 0 ? DeploySlotLimit : int.MaxValue;
            // 锁名单时不能按名额截断：名单上每一条都是必上的，截掉谁这关就没人可摆
            if (lv != null && lv.HasFixedParty) limit = int.MaxValue;
            int nonLordCount = 0;   // 主君不占名额，单独计数
            foreach (var def in defs)
            {
                if (def == null) continue;
                if (deployReserve.Exists(p => p.characterDef == def)) continue;   // 同一角色只上一枚

                bool isLordPiece = def == lordPiece;
                if (!isLordPiece && nonLordCount >= limit)
                {
                    Debug.Log($"[布阵] 已达本关上阵上限 {limit}，「{def.displayName}」未上阵");
                    continue;
                }

                // 编成预算不在这里扣：钱按**盘面**结算，托盘里的候选一分不算，
                // 摆上棋盘那一刻才校验（见 CanAffordDeploy / TryDeployAt）。
                // 所以这里只有名额这一个门槛，预算不够的角色照样进托盘，玩家自己取舍。

                // 星级要落到气血/攻击上，否则"升星"奖励只是改个数字
                var entry = run != null && run.roster != null ? run.roster.Find(def) : null;
                var deployed = new ChessPiece(def, Camp.Player, new Coord(0, 0),
                    entry != null ? entry.star : 1);
                // 打上主君标记：光环归属、士的近卫判定都靠它，不能靠棋职猜
                if (isLordPiece)
                {
                    deployed.isLord = true;
                    lordWasDeployed = true;
                }
                deployReserve.Add(deployed);

                if (!isLordPiece) nonLordCount++;
            }

            if (lordPiece != null && deployReserve.Exists(p => p.isLord))
                Debug.Log($"[布阵] 主君「{lordPiece.displayName}」进候选（不占名额；摆上场才付 {lordPiece.Cost} 点编成）");

            // 无角色池：默认精锐小队（车/马/炮/士）。
            // 锁名单的关卡不走这条——那等于把限制换成四个陌生棋子塞给玩家。
            if (deployReserve.Count == 0 && !(lv != null && lv.HasFixedParty))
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

            // ② 兵不再自动补：预算整块留给玩家，「征兵 +1」爱补几个补几个。
            //    以前开局自动塞 3 个兵，等于替玩家把"省下的点数换不换成兵"这个决定做掉了，
            //    而且第一关预算刚好被填满，征兵键一进界面就是灰的。

            int reserveCost = 0;
            foreach (var rp in deployReserve) reserveCost += CostOf(rp);

            Debug.Log($"[布阵] 本关 {Board.Cols}x{Board.Rows}｜布阵区 {deployCells.Count} 格（行 {string.Join(",", rows)}）" +
                      $"｜候选 {deployReserve.Count} 人｜名额 {(DeploySlotLimit > 0 ? DeploySlotLimit.ToString() : "不限")}" +
                      (DeployCostLimit > 0 ? $"｜预算 {DeployCostLimit} 点（按盘面结算，候选全额 {reserveCost}）" : ""));

            // ③ 不自动摆盘：开局棋盘上只有敌军，我方全部棋子停在右侧托盘。
            //    自动铺开会替玩家决定站位（谁卡前排、谁留后排），布阵这一环等于被跳过；
            //    想要一键铺开的玩家自己点「自动布阵 ⟳」即可，走 AutoDeploy()。
        }

        /// <summary>
        /// 某棋职能否摆在指定格：布阵区之内 + 不超过该棋职的部署深度。
        /// 深度从己方最底行往数（0 = 最后一行）。
        /// </summary>
        public bool CanDeployAt(PieceArchetype archetype, Coord c)
        {
            if (Board == null) return false;

            int depth = Board.Rows - 1 - c.row;
            var (min, max) = PieceInfo.DeployDepth(archetype);
            return depth >= min && depth <= max;
        }

        /// <summary>当前可落子的格子（按挑中的棋子过滤地形与部署深度；没挑则给出整个空区域）。</summary>
        public List<Coord> GetDeployTargets()
        {
            var list = new List<Coord>();
            if (!IsDeploying || Board == null) return list;

            var probe = deployPick;
            // 挑中的这个买不起：一格都不亮，比"亮一片但点哪都不行"更诚实
            if (probe != null && !CanAffordDeploy(probe)) return list;

            foreach (var c in deployCells)
            {
                if (!Board.IsEmpty(c)) continue;
                if (probe != null && Map != null && !Map.IsPassable(c, probe.archetype)) continue;
                if (probe != null && !CanDeployAt(probe.archetype, c)) continue;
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
            // 已经被右键删掉的兵不能还被"挑中"（UI 的 Click 事件可能晚于删除回调）
            if (p != null && !deployReserve.Contains(p)) { deployPick = null; OnBoardChanged?.Invoke(); return; }

            deployPick = deployPick == p ? null : p;
            OnBoardChanged?.Invoke();
        }

        /// <summary>把挑中的棋子放到某个布阵格。</summary>
        public bool TryDeployAt(Coord at)
        {
            if (!IsDeploying || deployPick == null || Battle == null) return false;
            if (!deployCells.Contains(at)) return false;
            if (!CanDeployAt(deployPick.archetype, at)) return false;   // 职业深度限制
            // 预算按盘面结：这里才是"付钱"的那一刻，摆不上就不摆
            if (!CanAffordDeploy(deployPick))
            {
                Debug.Log($"[布阵] 预算不足：盘面 {DeployCostUsed} + 「{deployPick.displayName}」" +
                          $"{CostOf(deployPick)} > {DeployCostLimit}");
                return false;
            }
            if (!Battle.DeployPlayer(deployPick, at)) return false;

            deployReserve.Remove(deployPick);
            deployPick = null;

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

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// 本关兵上限：只有关卡手工写了 maxSoldiers 才封顶，没写就是不限。
        /// 兵 1 cost/个，编成预算本身就是上限；再叠一层数字只会让"想多带两个"变成点不动。
        /// 真正的约束交给预算和布阵区空格（见 CanAddSoldier）。
        /// </summary>
        public int SoldierCap
        {
            get
            {
                if (Battle == null || Battle.Level == null || DeployCostLimit <= 0) return 0;
                var lv = Battle.Level;
                return lv.maxSoldiers > 0 ? lv.maxSoldiers : int.MaxValue;
            }
        }

        /// <summary>本关是否手工设了兵上限（没设 = 预算内想带几个带几个）。</summary>
        public bool HasSoldierCap => Battle != null && Battle.Level != null && Battle.Level.maxSoldiers > 0;

        /// <summary>池里的兵数量（含已上阵的——撤回只是不摆，人还在）。</summary>
        int SoldierCount()
        {
            int n = 0;
            if (deployReserve != null)
                foreach (var p in deployReserve)
                    if (p != null && p.archetype == PieceArchetype.Bing) n++;
            if (Board != null)
                foreach (var p in Board.GetCamp(Camp.Player))
                    if (p != null && p.archetype == PieceArchetype.Bing) n++;
            return n;
        }

        /// <summary>
        /// 布阵期能不能再补一个兵：盘面还有余额（兵 1 点/个）、没超兵上限、布阵区还有空位。
        /// 补到托盘本身不花钱——钱在他被摆上棋盘的那一刻才扣。
        /// </summary>
        public bool CanAddSoldier =>
            IsDeploying && DeployCostLimit > 0 && DeployCostRemain >= 1
            && deployReserve != null && deployCells != null
            && DeployedCount + deployReserve.Count < deployCells.Count
            && SoldierCount() < SoldierCap
            && !IsPartyLocked;   // 锁名单的关（三英战吕布）不许补兵，否则"限定三人"名不副实

        /// <summary>本关是否锁死了上阵名单（只许关卡指定的那几个人上）。</summary>
        public bool IsPartyLocked => Battle != null && Battle.Level != null && Battle.Level.HasFixedParty;

        /// <summary>
        /// 布阵期补一个兵到托盘：不占角色名额，此时也不扣预算（按盘面结算）。
        /// 兵是这套编成体系里的"填缝料"——名将带不满预算时，剩下的点数就换成兵。
        /// </summary>
        public bool AddSoldier()
        {
            if (!CanAddSoldier) return false;

            deployReserve.Add(new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(0, 0)));

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// 布阵期从托盘中移除一个兵（右键）。兵是耗材，不是队伍成员：
        /// 补多了会把托盘撑得老长、挤掉名将的显示空间，所以允许删掉重补。
        /// 名将/角色卡不能删——他们是从羁绊盘上带过来的，删了就再也摆不回来了。
        /// </summary>
        public bool RemoveSoldier(ChessPiece p)
        {
            if (!IsDeploying || p == null) return false;
            if (p.archetype != PieceArchetype.Bing) return false;
            if (!deployReserve.Remove(p)) return false;

            if (deployPick == p) deployPick = null;
            Debug.Log($"[布阵] 移除一个兵，托盘剩 {deployReserve.Count} 人");

            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
            return true;
        }

        public void RecallAll()
        {
            if (!IsDeploying || Board == null) return;

            foreach (var p in new List<ChessPiece>(Board.GetCamp(Camp.Player)))
            {
                Board.Remove(p.coord);
                if (!deployReserve.Contains(p)) deployReserve.Add(p);
            }
            deployPick = null;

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

            // 3) 先放"最受限"的棋子：将/车只能摆最底行，若让兵先占位，它们就无处可站。
            //    按部署深度上限升序摆放，受限最严的先落地。
            var ordered = new List<ChessPiece>(deployReserve);
            ordered.Sort((a, b) =>
                PieceInfo.DeployDepth(a.archetype).max.CompareTo(PieceInfo.DeployDepth(b.archetype).max));

            foreach (var p in ordered)
            {
                // 预算按盘面结：装不下的人留在托盘（不清空），别让自动布阵把预算冲爆
                if (!CanAffordDeploy(p))
                {
                    Debug.Log($"[布阵] 自动布阵：预算不够，「{p.displayName}」留在托盘");
                    continue;
                }

                bool ok = false;
                foreach (var c in candidates)
                {
                    if (!CanDeployAt(p.archetype, c)) continue;
                    if (!Battle.DeployPlayer(p, c)) continue;
                    deployReserve.Remove(p);
                    ok = true;
                    break;
                }
                if (!ok) Debug.LogWarning($"[布阵] 「{p.displayName}」在布阵区里没有合规的落点");
            }

            if (!notify) return;
            OnBoardChanged?.Invoke();
            OnTurnChanged?.Invoke();
        }

        /// <summary>出战：布阵确认，正式进入第一回合。</summary>
        public bool ConfirmDeployment()
        {
            if (!CanConfirmDeployment) return false;

            if (DeployCostLimit > 0 && DeployCostUsed > DeployCostLimit)
            {
                // 理论上进不来（落子时已经拦过），留一道保险
                Debug.LogError($"[布阵] 盘面编成 {DeployCostUsed} 超过上限 {DeployCostLimit}，拒绝出战");
                return false;
            }

            if (deployReserve.Count > 0)
                Debug.LogWarning($"[布阵] {deployReserve.Count} 人留营（没位置或预算不够），直接出战　" +
                                 $"｜盘面编成 {DeployCostUsed}/{DeployCostLimit}");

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


            // 主君光环：回合开始触发
            Aura?.OnPlayerTurnStart(this);
            Synergies.TickTurnStart(this);
            DispatchSkillTurnStart();   // 角色技能：回合开始（敌我双方）

            DispatchReinforcements();   // 配在第 1 回合的增援（出战即进场）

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
            if (PromotionCandidate != null || phase != TurnPhase.Player) return;
            if (p == null || p.camp != Camp.Player) return;
            if (Turn != null && Turn.ActionsLeft(Camp.Player) <= 0) return;   // R1：步数用尽，不能再操作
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

        // ===== R1：步数（供界面显示）=====

        /// <summary>我方本回合剩余步数。</summary>
        public int ActionsLeft => Turn != null ? Turn.ActionsLeft(Camp.Player) : 0;

        /// <summary>敌方本回合剩余步数。</summary>
        public int AiActionsLeft => Turn != null ? Turn.ActionsLeft(Camp.AI) : 0;

        /// <summary>每回合步数上限。</summary>
        public int ActionsPerTurn => Turn != null ? Turn.ActionsPerTurn : 3;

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
            if (PromotionCandidate != null || phase != TurnPhase.Player || selectedPiece == null) return false;
            if (!CanPieceMove(selectedPiece)) return false;

            var piece = selectedPiece;

            // 余击是"原地追击"：拿到余击的这一手**只能攻击，不能移动/吃子移动**。
            // GetMoveTargets 在余击状态直接返回空表，UI 不会画可走格；这里再挡一次，
            // 防止绕过 UI 的调用把它变成"移动 + 白打"的连斩。
            if (piece.wushengStrike)
            {
                Debug.Log($"[武圣] {piece.displayName} 正在余击，这一手不能再移动");
                return false;
            }

            // 必须走 GetMoveTargets（含士·近卫 + 羁绊 + 主君光环），
            // 与 UI 高亮用的是同一套计算，避免"高亮可走但实际走不了"。
            var targets = GetMoveTargets(piece);
            bool legal = targets.Contains(target);
            if (!legal) return false;

            // 执行移动（不结算伤害：火纹式移动与攻击分离）
            var from = piece.coord;
            Board.Move(piece, target);
            Turn.MarkMoved(piece);
            piece.reachedEnemyRank = from.row != 0 && target.row == 0 && HasSoldierAura(piece, SoldierAura.Breach);

            var move = new MoveInfo(from, target, MoveType.Move);

            // 移动后进入"待行动"状态，等待玩家点攻击目标或待机。
            // 必须在广播 OnBoardChanged 之前设置，否则渲染层拿不到 pendingActor，
            // 首帧不会画出攻击范围。
            pendingActor = piece;
            selectedPiece = piece;
            inspectedPiece = null;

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
            if (PromotionCandidate != null || phase != TurnPhase.Player) return false;

            var attacker = pendingActor != null ? pendingActor : selectedPiece;
            if (attacker == null || attacker.camp != Camp.Player) return false;
            if (!CanPieceAttack(attacker)) return false;

            var targets = GetAttackTargets(attacker);
            if (!targets.Contains(target)) return false;

            var victim = Board.GetAt(target);
            if (victim == null) return false;

            // 先把手上的余击用掉：ExecuteAttack 里若击杀，会重新挂一次（链式连斩）
            attacker.wushengStrike = false;
            extraActionGranted = false;
            ExecuteAttack(attacker, victim);

            // 武圣：斩杀后回一次行动，本回合还能再攻击（不进入「已行动」）
            if (extraActionGranted)
            {
                extraActionGranted = false;
                selectedPiece = null;
                pendingActor = null;
                OnBoardChanged?.Invoke();
                OnActionPointsChanged?.Invoke();
                return true;
            }

            FinishUnit(attacker, captured: victim.IsAlive ? (PieceArchetype?)null : victim.archetype);
            return true;
        }

        /// <summary>
        /// R6：吃掉目标并占据它所在的格子（象棋式"吃子即落子"）。
        ///
        /// 与 PlayerAttack 的区别：
        ///   PlayerAttack —— 原地打，攻击者不动；
        ///   PlayerDevour —— 走过去吃掉，攻击者占据目标格，一步完成。
        /// 前提是 CanDevour 为真。既然"确定能击杀"是入口条件，这里就**不掷地形回避**，
        /// 否则会出现"标着能吃、点了却落空"的矛盾。
        /// </summary>
        public bool PlayerDevour(Coord target)
        {
            if (PromotionCandidate != null || phase != TurnPhase.Player) return false;

            var attacker = pendingActor != null ? pendingActor : selectedPiece;
            if (attacker == null || attacker.camp != Camp.Player) return false;
            if (!CanPieceAttack(attacker)) return false;

            // 走 GetDevourTargets 而不是直接判 CanDevour：
            // 那里还带着"已移动的单位不能再吃"这条约束，两边用同一套判定才不会出现
            // "高亮可吃但点下去无效"。
            if (!GetDevourTargets(attacker).Contains(target)) return false;
            var victim = Board.GetAt(target);
            if (victim == null) return false;

            attacker.wushengStrike = false;   // 余击在出手前作废；若这一吃又杀敌，OnCapture 会重新挂
            extraActionGranted = false;

            var from = attacker.coord;
            int damage = PredictedDamage(attacker, victim);

            victim.TakeDamage(damage);
            Board.Remove(victim.coord);
            Debug.Log($"[交战] {attacker.displayName} 吃掉 {victim.displayName}" +
                      $"（{damage} 伤害），占据 ({target.col},{target.row})");
            OnPieceCaptured?.Invoke(victim);

            // 占据目标格
            Board.Move(attacker, target);
            attacker.reachedEnemyRank = from.row != 0 && target.row == 0 && HasSoldierAura(attacker, SoldierAura.Breach);

            if (attacker.camp == Camp.Player && Aura != null)
                Aura.OnAllyCapture(attacker, victim, this);

            DispatchSkillCapture(attacker, victim);
            DispatchSkillAttackResolved(attacker, victim);

            OnMove?.Invoke(attacker, new MoveInfo(from, target, MoveType.Move));

            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            CheckVictory();
            if (result != GameResult.None) return true;

            // 武圣·连斩：斩杀后回一次行动，本回合还能再动
            if (extraActionGranted)
            {
                extraActionGranted = false;
                return true;
            }

            FinishUnit(attacker, captured: victim.archetype);
            return true;
        }

        /// <summary>玩家指令：该单位待机（结束本回合行动，但不消耗行动力）。</summary>
        public void PlayerWait()
        {
            if (PromotionCandidate != null || phase != TurnPhase.Player) return;
            var unit = pendingActor != null ? pendingActor : selectedPiece;
            if (unit == null) return;
            FinishUnit(unit, spentAction: false);
        }

        /// <summary>该单位本回合可攻击的敌方目标格。</summary>
        public List<Coord> GetAttackTargets(ChessPiece p)
        {
            if (p == null || Battle == null) return new List<Coord>();

            // 武圣余击：这一次出手的射程被临时换成"正交十字 2 格"，
            // 而不是车自己的 1 格。UI 红框与 PlayerAttack 都问这一个入口，
            // 所以只要在这里换，高亮和判定就不会打架。
            if (p.wushengStrike)
                return AttackCalculator.GetWushengStrikeTargets(p, p.coord, Map, Board);

            return AttackCalculator.GetAttackableEnemyCoords(p, p.coord, Map, Board);
        }

        // ===== R6：吃子（移动 + 攻击合一）=====
        //
        // 火纹式"移动与攻击分离"是默认规则，但它有个反直觉的后果：
        // 敌方单位站着的格子永远进不去，哪怕一刀就能砍死——象棋里"吃子即落子"的爽感完全消失。
        //
        // 所以加一条例外：**确定能击杀**（这一刀必然打穿它的血量）时，
        // 允许把移动与攻击合并成一个动作，直接占据目标格。
        // 打不死就还是老规矩——先移动、再原地攻击，分两步。

        /// <summary>
        /// 这一刀落在目标身上是多少伤害（不含回避判定）。
        /// 用目标脚下的地形防御修正，和 ExecuteAttack 的算法保持同一套。
        /// </summary>
        public int PredictedDamage(ChessPiece attacker, ChessPiece victim)
        {
            if (attacker == null || victim == null) return 0;
            var terrain = Map != null ? Map.GetTerrainDef(victim.coord) : TerrainDef.Get(TerrainType.Grass);
            return Mathf.Max(1, GetEffectiveAttack(attacker) - terrain.defenseBonus);
        }

        /// <summary>
        /// R6：能不能"吃掉"目标——即伤害 ≥ 目标当前生命，一刀确定击杀。
        /// （将来单位有护盾时在这里加上 目标护盾值。）
        /// </summary>
        public bool CanDevour(ChessPiece attacker, ChessPiece victim)
        {
            if (attacker == null || victim == null || !victim.IsAlive) return false;
            if (attacker.camp == victim.camp) return false;
            return PredictedDamage(attacker, victim) >= victim.currentHealth;
        }

        /// <summary>
        /// R6：该单位一步之内能吃掉（并可占位）的敌方格。
        ///
        /// 判定入口是**移动落点里的敌方格**，不是攻击范围——这就是象棋的吃子直觉：
        /// 走法能踩到敌人，就吃；踩不到（射界覆盖但走不过去），只能原地打。
        /// 打不死时那个子就是普通路障，不能停也不能穿。
        /// </summary>
        public List<Coord> GetDevourTargets(ChessPiece p)
        {
            var list = new List<Coord>();
            if (p == null || Board == null) return list;

            // 炮不能靠移动吃子：它的吃法是原地隔子打，走法只是滑行到位。
            if (p.archetype == PieceArchetype.Pao) return list;

            // 吃子本身包含移动：已经移动过的单位只能"原地打"，不能再吃一次，
            // 否则一个单位一回合会移动两次（先走一步，再走过去吃）。
            if (pendingActor != null && pendingActor == p) return list;

            // 武圣余击＝**原地补刀**：只能打，不能借机吃子占位（否则又变成"一路无伤砍"）。
            if (p.wushengStrike) return list;

            foreach (var step in MovementCalculator.GetReachable(p, Map, Board))
            {
                if (!step.isCapture) continue;

                var victim = Board.GetAt(step.coord);
                if (victim == null) continue;
                if (CanDevour(p, victim)) list.Add(step.coord);
            }
            return list;
        }

        /// <summary>
        /// 该单位的**整片攻击覆盖格**（不论格子上有没有人）。
        /// 查看敌方时用它把射程形状画出来——车的一条直线、马的八个点之类。
        /// </summary>
        public List<Coord> GetAttackRangeCells(ChessPiece p)
        {
            if (p == null || Battle == null) return new List<Coord>();

            // 武圣余击期间，把射界画成它真正能打到的样子（正交十字 2 格）
            if (p.wushengStrike)
                return AttackCalculator.GetWushengRange(p, p.coord, Map, Board);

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

            // 余击是"原地追击"：这一手只能打，不能再挪窝——否则又会变回
            // "先走两步再拿 2 格余击白打一发"的连斩。
            if (p.wushengStrike) return new List<Coord>();

            // 光环全局移动力加成（仅玩家方）。
            // 跳跃型（马/象）不吃：它们的移动力是跳数，+1 等于多跳一次，等于把光环翻倍。
            int auraBonus = (p.camp == Camp.Player && Aura != null
                             && !MovementCalculator.IsJumpType(p.archetype))
                          ? Aura.BonusMoveRange(this) : 0;
            int saved = p.moveRange;
            int baseRange = p.moveRange > 0 ? p.moveRange
                          : MovementCalculator.DefaultMoveRange(p.archetype);
            if (auraBonus != 0) p.moveRange = baseRange + auraBonus;
            var result = Battle.GetMoveTargets(p);
            p.moveRange = saved;
            if (HasSoldierAura(p, SoldierAura.Advance) && p.coord.row >= 2)
            {
                var mid = new Coord(p.coord.col, p.coord.row - 1);
                var dest = new Coord(p.coord.col, p.coord.row - 2);
                if (Board.IsEmpty(mid) && Board.IsEmpty(dest) &&
                    Map.IsPassable(mid, p.archetype) && Map.IsPassable(dest, p.archetype)
                    && !result.Contains(dest)) result.Add(dest);
            }
            return result;
        }

        /// <summary>
        /// 结束某单位的本回合行动（标记 Acted）。
        /// spentAction：真的做了事（移动/攻击）才扣行动力；"待机"是主动放弃，不扣——
        /// 否则玩家想攒大招也没法攒，行动力就又被压成"每回合一次"。
        /// </summary>
        void FinishUnit(ChessPiece unit, bool spentAction = true, PieceArchetype? captured = null)
        {
            if (unit == null) return;
            unit.wushengStrike = false;   // 行动结束，没用掉的余击作废（不跨回合留着）
            if (spentAction)
            {
                unit.SpendEnergy();
                Turn.SpendAction(unit.camp);   // R1：这一手消耗 1 步
            }
            Turn.MarkActed(unit);
            if (pendingActor == unit) pendingActor = null;
            if (selectedPiece == unit) selectedPiece = null;
            if (inspectedPiece == unit) inspectedPiece = null;

            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();

            CheckVictory();
            if (result != GameResult.None) return;

            if (OfferPromotion(unit, captured, ContinueAfterUnit)) return;
            ContinueAfterUnit();
        }

        void ContinueAfterUnit()
        {
            if (Turn.ActionsLeft(Camp.Player) == 0 && OfferUnfinishedBreach(ContinueAfterUnit)) return;
            if (Alternating)
            {
                // 整回合交替：我方把手上的步数走完（或用完可动单位）才换敌方，
                // 不是我走一个他走一个——那样每一步都要等对面一次，节奏太碎。
                if (Turn.IsRoundComplete(Board))
                {
                    StartCoroutine(NextRoundRoutine());
                    return;
                }
                // 我方步数还没用完，且还有能动的单位 → 继续由我方走
                if (Turn.CanAct(Board, Camp.Player)) return;
                // 我方这一轮结束了 → 敌方把它的步数走完
                if (Turn.CanAct(Board, Camp.AI))
                {
                    StartCoroutine(EnemyAlternatingRoutine());
                    return;
                }
                return;
            }

            // 全员行动完 → 自动进入敌方阶段
            if (Turn.IsPhaseComplete(Board))
                EndPlayerPhase();
        }

        /// <summary>交替模式：走完一个回合（双方都动完）→ 结算回合开始效果、刷新画面。</summary>
        IEnumerator NextRoundRoutine()
        {
            phase = TurnPhase.AI;
            OnTurnChanged?.Invoke();
            yield return new WaitForSeconds(0.15f);

            if (result != GameResult.None) yield break;

            StartNewRound();
        }

        bool OfferUnfinishedBreach(Action resume)
        {
            foreach (var p in Board.GetCamp(Camp.Player))
                if (p.reachedEnemyRank && OfferPromotion(p, null, resume)) return true;
            return false;
        }

        /// <summary>
        /// 玩家主动结束回合。
        /// 交替模式下等于"我方剩下的人全部选择待机"，然后由敌方补足行动。
        /// </summary>
        public void EndPlayerPhase()
        {
            if (PromotionCandidate != null || phase != TurnPhase.Player || result != GameResult.None) return;

            if (OfferUnfinishedBreach(EndPlayerPhase)) return;

            // 存活/防守类关卡：玩家把第 N 个回合打完就算撑过去了，就地判胜。
            // 不然要等下一个我方回合开始才判（中间还得看敌方行动一整轮），
            // 加上以前 StartPlayerTurn 里没有判定，玩家会以为卡死在第 N 回合。
            var lv = Battle != null ? Battle.Level : null;
            if (lv != null && (lv.victoryType == VictoryType.Defend || lv.victoryType == VictoryType.Survive)
                && lv.turnLimit > 0 && turnNumber >= lv.turnLimit)
            {
                Debug.Log($"[战斗] 已撑过 {lv.turnLimit} 回合，达成「{lv.VictoryDescription()}」");
                EndGame(GameResult.PlayerWin);
                return;
            }

            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;

            if (Alternating)
            {
                // 剩下的我方单位视为待机，敌方补足它这一回合的行动
                foreach (var p in Turn.GetPendingUnits(Board))
                    Turn.MarkActed(p);

                OnBoardChanged?.Invoke();
                OnActionPointsChanged?.Invoke();

                if (Turn.IsRoundComplete(Board))
                {
                    StartCoroutine(NextRoundRoutine());
                    return;
                }

                StartCoroutine(EnemyAlternatingRoutine());
                return;
            }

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

                // 主君阵亡：光环当场失效（§8.3）。这里只留一条日志，不判负——
                // 判负交给关卡目标自己声明（护送/防守等）。
                if (victim.isLord)
                    Debug.Log($"[主君] 「{victim.displayName}」阵亡，主君光环失效");

                if (attacker.camp == Camp.Player && Aura != null)
                    Aura.OnAllyCapture(attacker, victim, this);

                // 角色专属技能：吃子后
                DispatchSkillCapture(attacker, victim);
            }

            // 角色专属技能：攻击结算后（吕布的横扫挂在这里，击杀与否都要扫）
            DispatchSkillAttackResolved(attacker, victim);

            OnBoardChanged?.Invoke();
            CheckVictory();
        }

        // ===== 角色专属技能分发 =====

        /// <summary>
        /// 取得该棋子的技能实现（无则返回 null）。
        /// 优先级：角色资产上手动配的 skillLogic → 按 skillName 在 SkillLibrary 里解析。
        /// 后者让 53 个角色的技能不必依赖美术/资产就能跑起来。
        /// </summary>
        static ISkillLogic SkillOf(ChessPiece p)
        {
            var def = p != null ? p.characterDef : null;
            if (def == null) return null;
            if (def.skillLogic != null) return def.skillLogic;
            return SkillLibrary.Resolve(def.skillName);
        }

        /// <summary>该棋子当前是否挂了技能（供 UI 显示技能按钮/说明）。</summary>
        public bool HasSkill(ChessPiece p) => SkillOf(p) != null;

        /// <summary>技能生效提示（供 UI/日志显示）。</summary>
        public void NotifySkillTriggered(ChessPiece unit, string message)
        {
            if (unit == null) return;
            Debug.Log($"[技能] {unit.displayName} 「{message}」");
            OnBoardChanged?.Invoke();
        }

        /// <summary>
        /// 额外行动机会（武圣）：把该单位从「已行动」拉回「已移动」，
        /// 于是本回合还能再攻击一次，但不能再移动。
        /// </summary>
        public void GrantExtraAction(ChessPiece unit)
        {
            if (unit == null || !unit.IsAlive) return;
            if (result != GameResult.None) return;
            // 只给我的单位补行动；敌方回合的结算由 AI 自己驱动，插一脚会打乱待行动队列
            if (unit.camp != Camp.Player) return;

            extraActionGranted = true;
            if (Turn != null) Turn.SetState(unit, UnitState.Moved);
            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            Debug.Log($"[技能] {unit.displayName} 连斩！本回合可再攻击一次");
        }

        /// <summary>
        /// 关羽「武圣」：授予一次"余击"——下一次出手的射程换成**正交十字 2 格**。
        ///
        /// 与 GrantExtraAction 的分工：
        ///   GrantExtraAction   只负责"这一手不结束行动"（通用续刀）；
        ///   GrantWushengStrike 额外把射程换掉，这才是「武圣」和普通续刀的区别。
        ///
        /// 2 格内没人就不挂：留着会变成"随时可用的 2 格攻击"，等于永久 +1 射程。
        /// </summary>
        public void GrantWushengStrike(ChessPiece unit)
        {
            if (unit == null || !unit.IsAlive) return;
            if (result != GameResult.None) return;
            // 只给我的单位补行动；敌方回合的结算由 AI 自己驱动，插一脚会打乱待行动队列
            if (unit.camp != Camp.Player) return;

            // 一回合只给一次：余击里再杀人也不再续，杜绝"一路无伤砍穿全场"
            if (unit.wushengStrikeUsed)
            {
                Debug.Log($"[武圣] {unit.displayName} 本回合的余击已用完，不再续刀");
                return;
            }

            if (AttackCalculator.GetWushengStrikeTargets(unit, unit.coord, Map, Board).Count == 0)
            {
                Debug.Log($"[武圣] {unit.displayName} 正交十字 2 格内无敌军，余击不生效");
                return;
            }

            unit.wushengStrike = true;
            unit.wushengStrikeUsed = true;      // 领过就不再补发（本回合）
            extraActionGranted = true;
            if (Turn != null) Turn.SetState(unit, UnitState.Moved);
            OnBoardChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            Debug.Log($"[武圣] {unit.displayName} 获得余击：可再攻击正交十字 2 格内的一名敌军（本回合仅一次）");
        }

        /// <summary>
        /// 技能造成的直接伤害：不走攻击流程（不吃地形减伤、不触发减伤/反击/技能），只结算伤害与阵亡。
        /// 供「咆哮」（退无可退撞伤）、「方天画戟」（贯穿）这类技能使用。返回是否击杀。
        /// </summary>
        public bool DamageBySkill(ChessPiece target, int damage, string reason)
        {
            if (target == null || !target.IsAlive || Board == null || damage <= 0) return false;

            bool killed = target.TakeDamage(damage);
            Debug.Log($"[{reason}] {target.displayName}({target.currentHealth}/{target.maxHealth})" +
                      (killed ? " 阵亡" : ""));

            if (killed)
            {
                Board.Remove(target.coord);
                OnPieceCaptured?.Invoke(target);
            }

            OnBoardChanged?.Invoke();
            CheckVictory();
            return killed;
        }

        /// <summary>技能造成的位移（击退）。目标格不合法或已被占用则不移动，返回 false。</summary>
        public bool RelocatePiece(ChessPiece p, Coord to)
        {
            if (p == null || Board == null) return false;
            if (!Board.IsValid(to) || !Board.IsEmpty(to)) return false;

            Board.Move(p, to);
            OnBoardChanged?.Invoke();
            return true;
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

        /// <summary>技能钩子：一次攻击结算完后（含未击杀）。</summary>
        void DispatchSkillAttackResolved(ChessPiece attacker, ChessPiece victim)
        {
            var skill = SkillOf(attacker);
            if (skill != null) skill.OnAttackResolved(attacker, victim, this);
        }

        /// <summary>
        /// 技能钩子：回合开始（对所有在场单位，敌我双方都算）。
        ///
        /// 两方都派发，是因为"回合"是全局的一轮：吕布的成长、张飞的怒吼次数都按轮数走，
        /// 而 AI 一方没有独立的回合开始回调，只有玩家回合开始这一个稳定的轮次刻度。
        /// </summary>
        void DispatchSkillTurnStart()
        {
            if (Board == null) return;
            DispatchSkillTurnStartFor(Camp.Player);
            DispatchSkillTurnStartFor(Camp.AI);
        }

        void DispatchSkillTurnStartFor(Camp camp)
        {
            foreach (var p in Board.GetCamp(camp))
            {
                if (!p.IsAlive) continue;
                p.skillTurnStamp = -1;          // 每回合重置「本回合是否已用过技能」（咆哮）
                p.wushengStrikeUsed = false;    // 「武圣」的余击每回合只领一次（见 ChessPiece.wushengStrikeUsed）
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
            if (PromotionCandidate != null || phase != TurnPhase.Player || result != GameResult.None) return false;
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
                    unit.SpendEnergy();   // 行动力对双方一视同仁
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

        /// <summary>
        /// 敌方阶段：敌方把自己的 3 步连续走完（或无人可动为止），中途不交还控制权。
        ///
        /// 旧的 quota 实现（你动几个敌人动几个）不可预测，而且你动完后敌方配额
        /// 还没用完时，玩家会面对"所有棋子灰掉、只能连点结束回合"的界面。
        /// 现在双方各自 3 步、整轮交替，回合结构干净：我方 3 步 → 敌方 3 步 → 新回合。
        /// </summary>
        IEnumerator EnemyAlternatingRoutine()
        {
            phase = TurnPhase.AI;
            OnTurnChanged?.Invoke();
            yield return new WaitForSeconds(0.3f);

            while (result == GameResult.None && phase == TurnPhase.AI && Turn.CanAct(Board, Camp.AI))
            {
                var unit = Turn.GetNextPendingUnit(Board, Camp.AI);
                if (unit == null) break;

                if (AIDecideAndAct(unit))
                {
                    unit.SpendEnergy();
                    Turn.SpendAction(Camp.AI);
                    yield return new WaitForSeconds(0.25f);
                }

                Turn.MarkActed(unit);
                OnBoardChanged?.Invoke();
                CheckVictory();
                if (result != GameResult.None) yield break;

                yield return new WaitForSeconds(0.1f);
            }

            if (result != GameResult.None) yield break;

            if (Turn.IsRoundComplete(Board))
            {
                StartNewRound();
                yield break;
            }

            phase = TurnPhase.Player;
            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            OnBoardChanged?.Invoke();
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
                    extraActionGranted = false;
                    ExecuteAttack(unit, victim);
                    extraActionGranted = false;   // 敌方不享受连斩，避免污染下次玩家攻击
                    acted = true;
                }
            }

            OnBoardChanged?.Invoke();
            return acted;
        }

        /// <summary>Phased 模式的回合切换：敌方阶段走完 → 回到我方阶段（回合数 +1）。</summary>
        void StartPlayerTurn()
        {
            phase = TurnPhase.Player;
            Turn.AdvancePhase(Board);       // EnemyPhase → PlayerPhase（回合数 +1，我方重置）
            BeginPlayerTurnCommon();
        }

        /// <summary>交替模式的回合切换：双方都行动完 → 新回合（回合数 +1，双方重置）。</summary>
        void StartNewRound()
        {
            phase = TurnPhase.Player;
            Turn.AdvanceRound(Board);
            BeginPlayerTurnCommon();
        }

        /// <summary>回合开始的统一结算（两种回合制共用）。</summary>
        void BeginPlayerTurnCommon()
        {
            turnNumber = Turn.TurnNumber;
            selectedPiece = null;
            pendingActor = null;
            inspectedPiece = null;
            Turn.ResetActions();        // R1：双方步数回满
            ReinforcementNotice = null;

            Aura?.OnPlayerTurnStart(this);
            Synergies.TickTurnStart(this);
            DispatchSkillTurnStart();   // 角色技能：回合开始（敌我双方）

            DispatchReinforcements();   // 敌方增援：按关卡波次，在本回合开始时进场

            OnTurnChanged?.Invoke();
            OnActionPointsChanged?.Invoke();
            OnBoardChanged?.Invoke();

            // 回合数已 +1：这里再判一次，
            // 「存活/防守 N 回合」才能在第 N+1 回合开始时正常结算。
            // 之前只有 AI 每步之后和玩家单位行动完才判，回合切回来时不判，
            // 撑满回合的关卡会一直打下去，看着像卡死。
            CheckVictory();

            // 我方已经无法行动（R1 步数用尽，或无人可动）→ 别让玩家面对"全员灰掉、点不动"的界面，
            // 直接把这一手交给敌方；双方都不行时直接进下一回合。
            if (result == GameResult.None && Alternating && Turn != null
                && !Turn.CanAct(Board, Camp.Player))
            {
                Debug.Log("[步数] 我方本回合已无法行动，跳过");
                if (Turn.CanAct(Board, Camp.AI))
                    StartCoroutine(EnemyAlternatingRoutine());
                else
                    StartCoroutine(NextRoundRoutine());
            }
        }

        /// <summary>
        /// 回合中途增援：按关卡的 reinforcementWaves，在本回合开始时从敌方上沿投放。
        /// 守城/存活关靠它把压力往后推——开局一次摆满只会被一个门口卡成单列。
        /// </summary>
        void DispatchReinforcements()
        {
            if (Battle == null) return;

            var waves = Battle.DeployWavesAt(turnNumber);
            if (waves == null || waves.Count == 0) return;

            foreach (var w in waves)
            {
                if (w == null || w.spawned == null || w.spawned.Count == 0) continue;

                string label = w.wave != null && !string.IsNullOrEmpty(w.wave.label)
                    ? w.wave.label : "敌军增援抵达";
                string text = $"第 {turnNumber} 回合 · {label}（{w.spawned.Count} 人进场）";

                ReinforcementNotice = string.IsNullOrEmpty(ReinforcementNotice)
                    ? text : ReinforcementNotice + "　│　" + text;

                Debug.Log($"[增援] {text}");
                OnReinforcementArrived?.Invoke(label, w.spawned);
            }

        }

        // ===== 主君光环 / 羁绊 / 士近卫 攻击力汇总 =====

        /// <summary>
        /// 计算某棋子的最终攻击力（基础 + 羁绊 + 主君光环 + 士近卫 + 角色技能）。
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

            // 奖励卡「攻击强化」：全队永久 +N（仅我方）
            if (piece.camp == Camp.Player && RunState.Instance != null)
                atk += RunState.Instance.teamAttackBonus;

            // 士 · 近卫机制（与主将同斜线时 +1 攻击）
            if (Map != null)
                atk = ShiGuardBonus.EffectiveAttack(piece, Map, Board, atk);

            // 士 · 说客（简雍）：被它贴身相邻的敌军攻击力 -1
            atk -= ShuokeAura.PenaltyOn(piece, Board);

            // 角色专属技能：留给"按场上局势临时改数值"的技能
            // （现有三个技能——武圣续刀、咆哮震退、方天画戟贯穿——都是触发型，不在这里改数值）
            var skill = SkillOf(piece);
            if (skill != null) atk = skill.ModifyAttack(piece, this, atk);

            return Mathf.Max(1, atk);
        }

        /// <summary>恢复某棋子气血（供光环/技能调用）。</summary>
        public int HealPiece(ChessPiece piece, int amount)
        {
            if (piece == null || !piece.IsAlive) return 0;
            int healed = piece.Heal(amount);
            if (healed > 0)
            {
                OnBoardChanged?.Invoke();
                Debug.Log($"[气血] {piece.displayName} 恢复 {healed}（{piece.currentHealth}/{piece.maxHealth}）");
            }
            return healed;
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
