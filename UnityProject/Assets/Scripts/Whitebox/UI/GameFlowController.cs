using System.Collections.Generic;
using UnityEngine;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 游戏流程控制器（单场景 + 界面切换）。
    /// 管理五个阶段：选主君 → 布阵 → 战斗 → 奖励 →（最后一回）结局。
    /// 所有面板挂在同一个 Canvas 下，通过显隐切换。
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }

        public enum FlowStage { LordSelect, Deploy, Battle, Reward, Ending }

        [Header("当前阶段")]
        public FlowStage stage = FlowStage.LordSelect;

        [Tooltip("败北后停留多少秒再回到布阵（让玩家看清结果）")]
        public float loseDelay = 2.5f;

        [Header("军功（升星的货币）")]
        [Tooltip("普通关胜利获得多少军功")]
        public int renownPerWin = 2;

        [Tooltip("Boss 关胜利获得多少军功")]
        public int renownPerBossWin = 3;

        [Header("面板引用（留空则运行时自动创建）")]
        public LordSelectUI lordSelectPanel;
        public GameObject deployPanel;
        public GameObject battlePanel;
        public GameObject rewardPanel;
        public GameObject endingPanel;

        [Header("数据源")]
        [Tooltip("可选的主君列表")]
        public List<LordDefinition> availableLords = new List<LordDefinition>();
        [Tooltip("本局关卡序列（未启用势力故事线时使用）")]
        public List<LevelDefinition> levelSequence = new List<LevelDefinition>();

        [Tooltip("选主君后按势力自动加载故事线（如蜀汉六回）；关掉则回退到上面的关卡序列")]
        public bool useFactionStoryline = true;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsureEndingPanel();
        }

        /// <summary>
        /// 兜底：老场景里没有拖结局面板时，运行时补一个。
        /// UIDocument / PanelSettings 由 UIRoot 在构建时自动挂，不需要预制体。
        /// </summary>
        void EnsureEndingPanel()
        {
            if (endingPanel != null) return;
            var go = new GameObject("EndingPanel");
            go.transform.SetParent(transform, false);
            go.AddComponent<EndingPanel>();
            endingPanel = go;
        }

        void Start()
        {
            // 先全部激活，让各面板的 Awake 跑起来（UI Toolkit 的构建是协程重试，
            // 需等待 UIDocument.rootVisualElement 就绪），再进入首个阶段。
            SetPanels(lord: true, deploy: true, battle: true, reward: true, ending: true);

            // 等各面板（含战斗 HUD）真正建好再切阶段：
            // 战斗面板是 GameManager/HUD 的父物体，提前关掉会让 HUD 永远建不出来。
            StartCoroutine(EnterLordSelectWhenReady());
        }

        /// <summary>
        /// 等各面板（含战斗 HUD）建好后再进入选主君。
        /// 这些面板都靠 UIDocument 的 rootVisualElement，头几帧可能还没就绪；
        /// 若此时就切阶段把面板关掉，反而会让它永远建不出来。
        /// 最多等 3 秒兜底；等待期间若玩家已经操作、阶段已推进，立即放弃，
        /// 绝不能把流程拉回选主君（那就是"进了布阵又自己退回来"）。
        /// </summary>
        System.Collections.IEnumerator EnterLordSelectWhenReady()
        {
            float deadline = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (stage != FlowStage.LordSelect) yield break;
                if (AllPanelsBuilt()) break;
                yield return null;
            }

            if (stage != FlowStage.LordSelect) yield break;
            EnterLordSelect();
        }

        static bool PanelBuilt(GameObject go)
        {
            if (go == null) return true;   // 未配置的面板视为已就绪
            var doc = go.GetComponent<UnityEngine.UIElements.UIDocument>();
            if (doc == null) return true;  // 无 UIDocument 的面板（如战斗面板）没有可等的东西
            return doc.rootVisualElement != null;
        }

        bool AllPanelsBuilt()
        {
            return PanelBuilt(lordSelectPanel != null ? lordSelectPanel.gameObject : null)
                && PanelBuilt(deployPanel)
                && PanelBuilt(rewardPanel)
                && PanelBuilt(endingPanel)
                && HudBuilt();
        }

        /// <summary>
        /// 战斗 HUD 单独判定：它挂在 GameManager 上，而 GameManager 是 BattlePanel 的子物体，
        /// 面板本身没有 UIDocument，用 PanelBuilt 永远判不出来。
        /// 若不等它就关掉 BattlePanel，HUD 会因宿主失活而永远建不出来。
        /// </summary>
        static bool HudBuilt()
        {
            var gm = GameManager.Instance;
            if (gm == null) return false;   // GameManager 还没醒，肯定没好
            var hud = gm.GetComponent<GameUI>();
            return hud == null || hud.IsBuilt;
        }

        // ===== 空界面自愈 =====
        // UIDocument 在 SetActive(false)/(true) 时可能丢弃整棵 UI 树，
        // 一旦重建失败，玩家看到的就是"界面突然空了/黑屏"。
        // 这里每秒检查当前阶段面板：根节点存在但一个子元素都没有超过 1.5 秒，
        // 就重启一次该面板，触发其 OnEnable 中的重建逻辑。

        float emptySince = -1f;

        void Update()
        {
            var go = CurrentStagePanel();
            if (go == null) { emptySince = -1f; return; }

            int n = RootChildCount(go);

            // 战斗阶段：面板本身没有 UIDocument，HUD 挂在 GameManager 上，
            // 需要单独检查，否则"棋盘还在、HUD 空了"这种情况看门狗看不到。
            if (stage == FlowStage.Battle && n == -1)
            {
                var hud = GameManager.Instance != null ? GameManager.Instance.GetComponent<GameUI>() : null;
                if (hud != null)
                {
                    int hn = RootChildCount(hud.gameObject);
                    if (hn == 0)
                    {
                        if (emptySince < 0f) emptySince = Time.unscaledTime;
                        if (Time.unscaledTime - emptySince >= 1.5f)
                        {
                            emptySince = -1f;
                            Debug.LogWarning("[流程] 战斗 HUD 为空超过 1.5 秒，自动重建");
                            hud.ForceRebuild();
                        }
                    }
                    else emptySince = -1f;
                }
                else emptySince = -1f;
                return;
            }

            if (n != 0) { emptySince = -1f; return; }   // -1 = 无 UIDocument，不处理

            if (emptySince < 0f) emptySince = Time.unscaledTime;
            if (Time.unscaledTime - emptySince < 1.5f) return;

            emptySince = -1f;
            Debug.LogWarning($"[流程] 「{go.name}」界面为空超过 1.5 秒，自动重建");
            go.SetActive(false);
            go.SetActive(true);
        }

        GameObject CurrentStagePanel()
        {
            switch (stage)
            {
                case FlowStage.LordSelect: return lordSelectPanel != null ? lordSelectPanel.gameObject : null;
                case FlowStage.Deploy: return deployPanel;
                case FlowStage.Battle: return battlePanel;
                case FlowStage.Reward: return rewardPanel;
                case FlowStage.Ending: return endingPanel;
            }
            return null;
        }

        // ===== 阶段切换 =====

        /// <summary>阶段1：选主君。</summary>
        public void EnterLordSelect()
        {
            stage = FlowStage.LordSelect;
            SetPanels(lord: true, deploy: false, battle: false, reward: false, ending: false);
            Debug.Log("[流程] 进入：选主君");
        }

        /// <summary>阶段2：布阵（菱形羁绊盘）。玩家把角色摆到盘上。</summary>
        public void EnterDeploy()
        {
            stage = FlowStage.Deploy;
            SetPanels(lord: false, deploy: true, battle: false, reward: false, ending: false);
            Debug.Log("[流程] 进入：羁绊盘布阵");

            // 按本关档位收缩/扩张羁绊盘（随关卡推进逐档解锁；缩小档位时超出的角色自动回池）
            // 关卡配置里的 synergyTier 作为"手工放大"用：取两者较大值，默认 Tier1 不干扰进度曲线。
            var run = RunState.Instance;
            var lv = run != null ? run.CurrentLevel : null;
            if (run != null && run.diamond != null)
            {
                var tier = RunState.TierForLevel(run.currentLevelIndex);
                if (lv != null && lv.synergyTier > tier) tier = lv.synergyTier;
                run.diamond.SetTier(tier);
            }

            var db = deployPanel != null ? deployPanel.GetComponent<DiamondBoardUI>() : null;
            if (db != null) db.Refresh();
        }

        /// <summary>阶段3：战斗。启动棋盘。</summary>
        public void EnterBattle()
        {
            stage = FlowStage.Battle;
            SetPanels(lord: false, deploy: false, battle: true, reward: false, ending: false);
            Debug.Log("[流程] 进入：战斗");

            // 激活 GameManager 并初始化本关
            var gm = GameManager.Instance;
            if (gm != null) gm.StartLevel();
        }

        /// <summary>阶段4：奖励。战斗胜利后三选一。</summary>
        public void EnterReward()
        {
            stage = FlowStage.Reward;
            SetPanels(lord: false, deploy: false, battle: false, reward: true, ending: false);
            Debug.Log("[流程] 进入：奖励");
            var rp = rewardPanel != null ? rewardPanel.GetComponent<RewardPanel>() : null;
            if (rp != null) rp.GenerateChoices();
        }

        /// <summary>阶段5：结局。通关最后一回后展示，不再给最终奖励。</summary>
        public void EnterEnding()
        {
            stage = FlowStage.Ending;
            SetPanels(lord: false, deploy: false, battle: false, reward: false, ending: true);
            Debug.Log("[流程] 进入：结局");

            var ep = endingPanel != null ? endingPanel.GetComponent<EndingPanel>() : null;
            if (ep != null) ep.Show(RunState.Instance);
        }

        // ===== 由各面板回调 =====

        /// <summary>选主君完成回调。</summary>
        public void OnLordChosen(LordDefinition lord)
        {
            var run = RunState.Instance;
            if (run == null)
            {
                var go = new GameObject("RunState");
                run = go.AddComponent<RunState>();
            }

            // 势力故事线优先：同一势力固定一条按《三国演义》大事件推进的关卡序列
            CampaignStory story = useFactionStoryline ? CampaignStory.ForFaction(lord.faction) : null;
            List<LevelDefinition> levels = levelSequence;

            if (story != null && story.chapters.Count > 0)
            {
                levels = story.Levels();
                Debug.Log($"[故事线] {story.title}　共 {levels.Count} 回：" +
                    string.Join(" → ", story.chapters.ConvertAll(c => c.title)));
            }

            run.StartRun(lord, levels, story);
            EnterDeploy();
        }

        /// <summary>布阵完成回调。</summary>
        public void OnDeployConfirmed(List<CharacterDefinition> chosen)
        {
            var run = RunState.Instance;
            if (run != null)
            {
                run.currentDeployment = chosen;
                run.AutoSave();   // 布阵确认后自动存档
            }
            EnterBattle();
        }

        /// <summary>战斗结束回调（胜利）。最后一回直接进结局，不再给最终奖励。</summary>
        public void OnBattleWon()
        {
            var run = RunState.Instance;
            if (run != null)
            {
                // 军功：胜利奖励，Boss 关多给一点。升星要花它，所以每一个胜利都必须到账
                bool boss = run.CurrentLevel != null && run.CurrentLevel.victoryType == VictoryType.DefeatBoss;
                int gain = boss ? renownPerBossWin : renownPerWin;
                run.renown += gain;
                Debug.Log($"[军功] 战斗胜利 +{gain}（{(boss ? "Boss" : "普通")}关）→ 共 {run.renown}");
            }

            if (run != null && run.IsLastLevel)
            {
                Debug.Log("[流程] ★ 最后一回胜利 → 结局");
                EnterEnding();
                return;
            }
            EnterReward();
        }

        /// <summary>
        /// 战斗结束回调（败北）。
        /// 白盒阶段策略：延迟片刻让玩家看清"败北"提示，再重试本关。
        /// </summary>
        public void OnBattleLost()
        {
            Debug.Log("[流程] 战斗失败 → 稍后重试本关");
            CancelInvoke(nameof(RetryLevel));
            Invoke(nameof(RetryLevel), loseDelay);
        }

        /// <summary>败北后重试：保留主君与角色池，回到布阵阶段。</summary>
        void RetryLevel()
        {
            EnterDeploy();
        }

        /// <summary>
        /// 战斗中手动「重新开始」：停在战斗界面，把本关从布阵重跑一遍。
        /// 和败北重试不同——那个会退回羁绊盘，这个只重开棋盘，进度分文不动。
        /// </summary>
        public void RestartBattle()
        {
            if (stage != FlowStage.Battle) return;
            CancelInvoke(nameof(RetryLevel));
            Debug.Log("[流程] 重新开始本关");
            var gm = GameManager.Instance;
            if (gm != null) gm.RestartLevel();
        }

        /// <summary>奖励选择完成回调。</summary>
        public void OnRewardChosen()
        {
            var run = RunState.Instance;
            if (run != null && run.IsLastLevel)
            {
                // 正常流程下最后一回根本不进奖励；这里只作兜底。
                Debug.Log("[流程] ★ 通关全部关卡！");
                EnterEnding();
            }
            else
            {
                if (run != null) run.AdvanceLevel();
                EnterDeploy();
            }
        }

        // ===== 结局按钮 =====

        /// <summary>「再起」：删除本局存档，清空本局数据，回到选主君。</summary>
        public void OnEndingRestart()
        {
            RunState.DeleteSave();
            RunState.Instance?.EndRun();
            EnterLordSelect();
        }

        /// <summary>「留下这局」：保留存档文件，仅回到选主君（本局数据清空，避免带进下一局）。</summary>
        public void OnEndingKeep()
        {
            RunState.Instance?.EndRun();
            EnterLordSelect();
        }

        void SetPanels(bool lord, bool deploy, bool battle, bool reward, bool ending)
        {
            // 纯 UI 面板用 display 切换：SetActive(false)/(true) 会让 UIDocument
            // 丢弃整棵 UI 树，切回来必须重建，中间那一帧空屏就是"闪一下"。
            UIRoot.SetVisible(lordSelectPanel != null ? lordSelectPanel.gameObject : null, lord);
            UIRoot.SetVisible(deployPanel, deploy);
            UIRoot.SetVisible(rewardPanel, reward);
            UIRoot.SetVisible(endingPanel, ending);

            // 战斗面板里装着 3D 棋盘与取景对象，必须真正开关
            if (battlePanel != null) battlePanel.SetActive(battle);

            // 打印各面板 UIDocument 的子元素数：切换后若为 0，说明该面板没构建出来。
            Debug.Log($"[流程] 面板切换 → 选主君={lord} 布阵={deploy} 战斗={battle} 奖励={reward} 结局={ending}"
                + $" | lordUI={RootChildCount(lordSelectPanel != null ? lordSelectPanel.gameObject : null)}"
                + $" deployUI={RootChildCount(deployPanel)}"
                + $" battleUI={RootChildCount(battlePanel)}"
                + $" rewardUI={RootChildCount(rewardPanel)}"
                + $" endingUI={RootChildCount(endingPanel)}");
        }

        /// <summary>取某面板 UIDocument 根节点的子元素数量（-1 表示无 UIDocument）。</summary>
        static int RootChildCount(GameObject go)
        {
            if (go == null) return -1;
            var doc = go.GetComponent<UnityEngine.UIElements.UIDocument>();
            if (doc == null) return -1;
            var root = doc.rootVisualElement;
            return root != null ? root.childCount : -2;   // -2 = root 为 null
        }
    }
}
