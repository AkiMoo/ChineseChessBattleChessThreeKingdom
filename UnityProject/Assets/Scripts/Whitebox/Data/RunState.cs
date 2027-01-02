using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 单局游戏状态。一次"闯关"从头到尾的数据：选定的主君、角色池、关卡进度。
    /// 静态单例，跨场景保留（阶段B选主君后创建，直到本局结束）。
    /// </summary>
    public class RunState : MonoBehaviour
    {
        public static RunState Instance { get; private set; }

        [Header("本局进度")]
        public LordDefinition lord;              // 选定的主君
        public Roster roster = new Roster();     // 角色池（所有已获得角色）
        public List<LevelDefinition> levelSequence = new List<LevelDefinition>();
        public int currentLevelIndex = 0;

        [Header("资源")]
        /// <summary>
        /// 军功：本局唯一的"钱"。
        ///
        /// 来源只有战斗胜利（每胜一场 +2，Boss 关 +3）和奖励卡「军功 +2」；
        /// 用途目前只有一个——**升星强化要花军功**。
        /// 之前升星是白送的奖励卡，三选一里永远最优，等于每关必升；
        /// 有了价格之后，"升星 vs 换新角色"才真正是个选择。
        /// </summary>
        public int renown = 0;

        /// <summary>
        /// 奖励卡「攻击强化 +1」累计的全队攻击加成：永久、跨关生效、只惠及我方。
        /// （旧版这类奖励发的是"行动点 +1"，而行动点模型早已废弃，选了根本不生效。）
        /// </summary>
        public int teamAttackBonus = 0;
        public SoldierAura soldierAuras;

        /// <summary>本局走的势力故事线（为空则用场景里配置的关卡序列）。</summary>
        public CampaignStory campaign;

        /// <summary>当前章回（无故事线时为 null）。</summary>
        public CampaignChapter CurrentChapter => campaign != null ? campaign.ChapterAt(currentLevelIndex) : null;

        /// <summary>菱形羁绊盘（备战席）。盘上角色决定本关上场阵容与羁绊。</summary>
        public DiamondBoard diamond = new DiamondBoard();

        /// <summary>本关实际选择上阵的角色（由菱形盘决定）。</summary>
        public List<CharacterDefinition> currentDeployment = new List<CharacterDefinition>();

        public Faction PlayerFaction => lord != null ? lord.faction : Faction.Shu;

        /// <summary>
        /// 主君亲自上阵用的角色卡。
        ///
        /// 优先 LordDefinition.pieceDef；没配就按 displayName 去角色库找同名卡
        /// （4 位主君都配了 Character_同名 资产）；再找不到返回 null ——
        /// 那种情况下主君只有场外光环，不生成棋子。
        /// </summary>
        public CharacterDefinition LordPiece
        {
            get
            {
                if (lord == null) return null;
                if (lord.pieceDef != null) return lord.pieceDef;
                return GameDataLibrary.Instance.FindCharacter(lord.displayName);
            }
        }

        public LevelDefinition CurrentLevel =>
            (currentLevelIndex >= 0 && currentLevelIndex < levelSequence.Count)
                ? levelSequence[currentLevelIndex] : null;

        public bool IsLastLevel => currentLevelIndex >= levelSequence.Count - 1;

        /// <summary>
        /// 按关卡推进解锁羁绊盘档位（0 基序号）。
        ///
        /// 开局给满盘（13 格）会有两个问题：格子大半空着显得没内容；
        /// 羁绊太好凑，等于第一关就把系统玩完了。所以前几关只开 5 格，
        /// 玩家的角色数量与盘面一起长。
        ///
        /// 第 1–2 关   Tier1  2-1-2    （5 格，可放 4 人）
        /// 第 3–5 关   Tier2  2-3-2    （7 格，可放 6 人）
        /// 第 6–9 关   Tier3  1-2-3-2-1（9 格，可放 8 人）
        /// 第 10+ 关   Tier4  3-2-3-2-3（13 格，可放 12 人）
        /// </summary>
        public static SynergyBoardTier TierForLevel(int levelIndex)
        {
            if (levelIndex <= 1) return SynergyBoardTier.Tier1;
            if (levelIndex <= 4) return SynergyBoardTier.Tier2;
            if (levelIndex <= 8) return SynergyBoardTier.Tier3;
            return SynergyBoardTier.Tier4;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>开局：选定主君，初始化角色池。</summary>
        public void StartRun(LordDefinition chosenLord, List<LevelDefinition> levels)
            => StartRun(chosenLord, levels, null);

        /// <summary>开局（带势力故事线）：关卡序列与章回文本都来自故事线。</summary>
        public void StartRun(LordDefinition chosenLord, List<LevelDefinition> levels, CampaignStory story)
        {
            lord = chosenLord;
            roster.Clear();
            campaign = story;
            levelSequence = levels ?? new List<LevelDefinition>();
            currentLevelIndex = 0;
            renown = 0;
            teamAttackBonus = 0;
            soldierAuras = SoldierAura.None;

            // 菱形盘：中心放主君
            diamond.Clear();
            diamond.Lord = lord;

            // 主君的初始角色入池，但**不自动上盘**：
            // 开局盘面留空，由玩家从下方角色池点选 → 点格放置。
            // 自动布盘等于替玩家决定了"谁和谁相邻"，第一次进盘就已经凑好羁绊，
            // 摆阵这一环就没有可玩的了。
            foreach (var c in lord.startingCharacters)
            {
                if (c == null) continue;
                if (IsLordCharacter(c))
                {
                    Debug.Log($"[本局] 「{c.displayName}」就是主君本人，固定在场外光环位，不入角色池");
                    continue;
                }
                roster.AddOrUpgrade(c);
            }

            // 敌将缺资产的提示汇总成一条（明细在 CampaignKit.MissingHeroes）
            CampaignKit.LogMissingHeroSummary();

            Debug.Log($"[本局] 主君={lord.displayName} 阵营={PlayerFaction} 关卡数={levelSequence.Count}");
        }

        /// <summary>
        /// 这张角色卡是否就是主君本人。
        ///
        /// 主君固定在菱形盘中心，不占外围格、也不进角色池与羁绊盘
        /// （否则盘上会出现第二个「刘备」，还能被玩家挪来挪去）。
        /// 但他会**作为一枚棋子亲自上战场**，那枚棋子由 LordPiece 提供，
        /// 在战斗布阵阶段进托盘、可自由摆放。
        /// 主君卡与角色卡是两套 ScriptableObject，类型对不上，按显示名判定。
        /// </summary>
        public bool IsLordCharacter(CharacterDefinition def)
        {
            if (def == null || lord == null) return false;
            return def.displayName == lord.displayName;
        }

        /// <summary>进入下一关。返回是否还有下一关。</summary>
        public bool AdvanceLevel()
        {
            currentLevelIndex++;
            AutoSave();
            return currentLevelIndex < levelSequence.Count;
        }

        /// <summary>
        /// 结束本局（通关、重开时调用）：清空主君、角色池、关卡进度与布阵，
        /// 避免上一局的角色/进度被带进下一局。单例本身保留，存档另行处理。
        /// </summary>
        public void EndRun()
        {
            lord = null;
            roster.Clear();
            levelSequence = new List<LevelDefinition>();
            currentLevelIndex = 0;
            campaign = null;
            currentDeployment = new List<CharacterDefinition>();
            renown = 0;
            teamAttackBonus = 0;
            soldierAuras = SoldierAura.None;
            diamond.Clear();
            diamond.Lord = null;
            Debug.Log("[本局] 已重置");
        }

        // ===== 存档 =====

        /// <summary>手动保存本局。</summary>
        public bool SaveGame() => SaveSystem.Save(this);

        /// <summary>尝试读取存档。成功返回 true。</summary>
        public bool LoadGame() => SaveSystem.Load(this, GameDataLibrary.Instance);

        /// <summary>是否存在存档。</summary>
        public static bool HasSave() => SaveSystem.HasSave();

        /// <summary>删除存档。</summary>
        public static void DeleteSave() => SaveSystem.DeleteSave();

        /// <summary>关键节点自动存档（进入下一关、布阵确认后）。</summary>
        public void AutoSave()
        {
            if (lord == null) return;   // 本局还没开始
            SaveSystem.Save(this);
        }
    }
}
