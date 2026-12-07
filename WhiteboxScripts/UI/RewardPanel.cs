using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 奖励面板（UI Toolkit 实现）。战斗胜利后三选一：
    ///   ① 获得新角色（阵营限定）
    ///   ② 强化已有角色（升星）
    ///   ③ 阵营 buff（行动点 / 攻击强化）
    /// </summary>
    public class RewardPanel : MonoBehaviour
    {
        VisualElement root;
        VisualElement cardRow;
        Label titleText;

        readonly List<RewardOption> currentChoices = new List<RewardOption>();

        class RewardOption
        {
            public RewardType type;
            public CharacterDefinition character;
            public string buffName;
            public int buffValue;
        }

        // 记录"构建完成前收到过生成请求"，构建后补一次
        bool generatePending;
        bool built;

        void Awake()
        {
            UIRoot.BuildWhenReady(this, 30, rootVe =>
            {
                root = rootVe;
                BuildUI(rootVe);
                built = true;

                if (generatePending)
                {
                    generatePending = false;
                    GenerateChoices();
                }
            });
        }

        void OnEnable()
        {
            // 面板被重新激活时，UIDocument 可能重建了 rootVisualElement，需重建 UI。
            if (!built) return;
            var doc = GetComponent<UIDocument>();
            var current = doc != null ? doc.rootVisualElement : null;
            if (current == null || current.childCount == 0)
            {
                built = false;
                root = null;
                cardRow = null;
                titleText = null;
                Awake();
            }
        }

        void BuildUI(VisualElement rootVe)
        {
            rootVe.Add(UIStyles.MakeOverlay(new Color(0.06f, 0.06f, 0.09f, 0.98f)));

            var content = new VisualElement();
            content.Stretch();
            content.style.flexDirection = FlexDirection.Column;
            content.style.alignItems = Align.Center;
            rootVe.Add(content);

            titleText = UIStyles.MakePageTitle("胜利！选择你的奖励");
            content.Add(titleText);

            // 卡片行容器（每次生成时重建内容）
            cardRow = new VisualElement();
            cardRow.style.flexDirection = FlexDirection.Row;
            cardRow.style.flexWrap = Wrap.Wrap;
            cardRow.style.justifyContent = Justify.Center;
            cardRow.style.alignItems = Align.FlexStart;
            content.Add(cardRow);
        }

        /// <summary>
        /// 生成三选一奖励（进入奖励阶段时调用）。
        /// 若 UI 尚未构建完成，先挂起，构建后自动补生成。
        /// </summary>
        public void GenerateChoices()
        {
            if (cardRow == null)
            {
                generatePending = true;
                return;
            }

            currentChoices.Clear();
            cardRow.Clear();

            var run = RunState.Instance;
            int choiceCount = run != null && run.CurrentLevel != null ? run.CurrentLevel.rewardChoices : 3;

            currentChoices.AddRange(BuildCandidates(run, choiceCount));

            foreach (var opt in currentChoices)
                cardRow.Add(BuildRewardCard(opt));
        }

        List<RewardOption> BuildCandidates(RunState run, int count)
        {
            var options = new List<RewardOption>();
            if (run == null) return options;

            // ① 新角色：同阵营、未拥有
            var owned = new HashSet<CharacterDefinition>(run.roster.Entries.Select(e => e.def));
            var newChars = LoadAllCharacters()
                .Where(c => c.faction == run.PlayerFaction && !owned.Contains(c))
                .OrderBy(c => Random.value).Take(count).ToList();

            // ② 升星：已有且未满星
            var upgradable = run.roster.Entries.Where(e => e.CanUpgrade).Select(e => e.def).ToList();

            // ③ buff
            var buffs = new List<(string, int)> { ("行动点 +1", 1), ("攻击强化 +1", 1) };

            if (newChars.Count > 0) options.Add(new RewardOption { type = RewardType.NewCharacter, character = newChars[0] });
            if (upgradable.Count > 0) options.Add(new RewardOption { type = RewardType.Upgrade, character = upgradable[0] });
            options.Add(new RewardOption { type = RewardType.Buff, buffName = buffs[0].Item1, buffValue = buffs[0].Item2 });

            int idx = 1;
            while (options.Count < count && idx < newChars.Count)
                options.Add(new RewardOption { type = RewardType.NewCharacter, character = newChars[idx++] });

            return options;
        }

        VisualElement BuildRewardCard(RewardOption opt)
        {
            var captured = opt;
            var card = UIStyles.MakeCard(() => OnChoicePicked(captured));
            card.style.width = 340;

            string typeLabel, mainLabel, subLabel;
            Color accent;
            switch (opt.type)
            {
                case RewardType.NewCharacter:
                    typeLabel = "新角色";
                    accent = UIStyles.FactionColor(opt.character.faction);
                    mainLabel = opt.character.displayName;
                    subLabel = $"{UIStyles.ArchetypeName(opt.character.archetype)}\n【{opt.character.skillName}】\n{opt.character.skillDescription}";
                    break;
                case RewardType.Upgrade:
                    typeLabel = "升星";
                    accent = new Color(0.85f, 0.65f, 0.25f);
                    mainLabel = opt.character.displayName + " 强化";
                    subLabel = "星级 +1，属性提升";
                    break;
                default:
                    typeLabel = "阵营增益";
                    accent = new Color(0.45f, 0.70f, 0.85f);
                    mainLabel = opt.buffName;
                    subLabel = "永久生效";
                    break;
            }

            var bar = new VisualElement();
            bar.style.height = 6;
            bar.style.marginBottom = 12;
            bar.style.backgroundColor = accent;
            bar.SetRadius(3);
            card.Add(bar);

            var typeLbl = UIStyles.MakeText(typeLabel, 16, accent);
            typeLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            card.Add(typeLbl);

            var mainLbl = UIStyles.MakeText(mainLabel, 26);
            mainLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            mainLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            mainLbl.style.color = new Color(0.98f, 0.95f, 0.88f);
            mainLbl.style.marginBottom = 12;
            mainLbl.style.whiteSpace = WhiteSpace.Normal;
            card.Add(mainLbl);

            card.Add(UIStyles.MakeText(subLabel, 15, new Color(0.8f, 0.8f, 0.8f)));

            return card;
        }

        void OnChoicePicked(RewardOption opt)
        {
            var run = RunState.Instance;
            if (run == null) { GameFlowController.Instance?.OnRewardChosen(); return; }

            switch (opt.type)
            {
                case RewardType.NewCharacter:
                    run.roster.AddOrUpgrade(opt.character);
                    Debug.Log($"[奖励] 获得新角色：{opt.character.displayName}");
                    break;
                case RewardType.Upgrade:
                    run.roster.AddOrUpgrade(opt.character);
                    Debug.Log($"[奖励] {opt.character.displayName} 升星");
                    break;
                case RewardType.Buff:
                    var gm = GameManager.Instance;
                    if (gm != null && opt.buffName.Contains("行动点")) gm.AddBonusActionPoints(opt.buffValue);
                    Debug.Log($"[奖励] 获得增益：{opt.buffName}");
                    break;
            }

            GameFlowController.Instance?.OnRewardChosen();
        }

        List<CharacterDefinition> LoadAllCharacters()
        {
#if UNITY_EDITOR
            var result = new List<CharacterDefinition>();
            var guids = UnityEditor.AssetDatabase.FindAssets("t:CharacterDefinition",
                new[] { "Assets/Resources/GameData/Characters" });
            foreach (var g in guids)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
                var c = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                if (c != null) result.Add(c);
            }
            return result;
#else
            return new List<CharacterDefinition>();
#endif
        }
    }
}
