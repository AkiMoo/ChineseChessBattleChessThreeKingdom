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

        /// <summary>本局走的势力故事线（为空则用场景里配置的关卡序列）。</summary>
        public CampaignStory campaign;

        /// <summary>当前章回（无故事线时为 null）。</summary>
        public CampaignChapter CurrentChapter => campaign != null ? campaign.ChapterAt(currentLevelIndex) : null;

        /// <summary>菱形羁绊盘（备战席）。盘上角色决定本关上场阵容与羁绊。</summary>
        public DiamondBoard diamond = new DiamondBoard();

        /// <summary>本关实际选择上阵的角色（由菱形盘决定）。</summary>
        public List<CharacterDefinition> currentDeployment = new List<CharacterDefinition>();

        public Faction PlayerFaction => lord != null ? lord.faction : Faction.Shu;

        public LevelDefinition CurrentLevel =>
            (currentLevelIndex >= 0 && currentLevelIndex < levelSequence.Count)
                ? levelSequence[currentLevelIndex] : null;

        public bool IsLastLevel => currentLevelIndex >= levelSequence.Count - 1;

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

            // 菱形盘：中心放主君
            diamond.Clear();
            diamond.Lord = lord;

            // 主君的初始角色入池，并自动布到盘上
            foreach (var c in lord.startingCharacters)
            {
                roster.AddOrUpgrade(c);
                diamond.PlaceFirstEmpty(c);
            }

            Debug.Log($"[本局] 主君={lord.displayName} 阵营={PlayerFaction} 关卡数={levelSequence.Count}");
        }

        /// <summary>进入下一关。返回是否还有下一关。</summary>
        public bool AdvanceLevel()
        {
            currentLevelIndex++;
            AutoSave();
            return currentLevelIndex < levelSequence.Count;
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
