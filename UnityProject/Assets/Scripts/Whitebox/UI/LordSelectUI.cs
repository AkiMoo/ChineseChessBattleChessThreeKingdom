using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 开局选主君界面（UI Toolkit 实现）。
    ///
    /// 布局：卡片横排 + flex-wrap，窄屏自动折行；不再手算 startX/总宽度。
    /// </summary>
    public class LordSelectUI : MonoBehaviour
    {
        [Header("可选的 4 个主君")]
        public List<LordDefinition> lords = new List<LordDefinition>();

        [Header("本局的关卡序列")]
        public List<LevelDefinition> levelSequence = new List<LevelDefinition>();

        VisualElement root;
        bool built;

        void Awake()
        {
            UIRoot.BuildWhenReady(this, 40, rootVe =>
            {
                root = rootVe;
                BuildUI(rootVe);
                built = true;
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
                Awake();
            }
        }

        void BuildUI(VisualElement rootVe)
        {
            // 全屏遮罩
            rootVe.Add(UIStyles.MakeOverlay());

            // 内容列（垂直居中）
            var content = new VisualElement();
            content.Stretch();
            content.style.flexDirection = FlexDirection.Column;
            content.style.alignItems = Align.Center;
            rootVe.Add(content);

            content.Add(UIStyles.MakePageTitle("选择你的主君"));

            var subtitle = UIStyles.MakeText("每位主君提供独特的光环与初始阵容", 17, UIStyles.TextDim);
            subtitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            subtitle.style.marginBottom = 20;
            content.Add(subtitle);

            // 卡片行（自动折行，居中）
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.FlexStart;
            content.Add(row);

            foreach (var lord in lords)
            {
                if (lord == null) continue;
                row.Add(BuildLordCard(lord));
            }
        }

        VisualElement BuildLordCard(LordDefinition lord)
        {
            var captured = lord;
            var card = UIStyles.MakeCard(() => OnLordChosen(captured));
            card.style.width = 300;

            // 派系色条
            var bar = new VisualElement();
            bar.style.height = 6;
            bar.style.marginBottom = 12;
            bar.style.backgroundColor = UIStyles.FactionColor(lord.faction);
            bar.SetRadius(3);
            card.Add(bar);

            // 势力名
            var factionLbl = UIStyles.MakeText(UIStyles.FactionName(lord.faction) + " 势力", 16,
                UIStyles.FactionColor(lord.faction));
            factionLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            card.Add(factionLbl);

            // 主君名
            var nameLbl = UIStyles.MakeText(lord.displayName, 30);
            nameLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            nameLbl.style.color = new Color(0.98f, 0.95f, 0.88f);
            nameLbl.style.marginBottom = 12;
            card.Add(nameLbl);

            // 简介
            card.Add(UIStyles.MakeText(lord.description, 15, UIStyles.TextDim));

            // 光环
            card.Add(UIStyles.MakeDivider());
            var auraLbl = UIStyles.MakeText("【" + lord.auraName + "】", 17, UIStyles.AccentGold);
            card.Add(auraLbl);
            card.Add(UIStyles.MakeText(lord.auraDescription, 15, new Color(0.85f, 0.83f, 0.78f)));

            // 初始角色
            card.Add(UIStyles.MakeDivider());
            card.Add(UIStyles.MakeText("初始角色", 14, new Color(0.6f, 0.6f, 0.6f)));

            var starters = "";
            foreach (var c in lord.startingCharacters)
                starters += $"{c.displayName}({UIStyles.ArchetypeName(c.archetype)})  ";

            var starterLbl = UIStyles.MakeText(starters.Trim(), 16, new Color(0.9f, 0.88f, 0.82f));
            starterLbl.style.whiteSpace = WhiteSpace.Normal;
            card.Add(starterLbl);

            return card;
        }

        void OnLordChosen(LordDefinition lord)
        {
            Debug.Log($"[选主君] 你选择了 {lord.displayName}（{UIStyles.FactionName(lord.faction)}）");

            var flow = GameFlowController.Instance;
            if (flow != null)
            {
                flow.OnLordChosen(lord);
            }
            else
            {
                // 无流程控制器时，退化为旧行为（但仍优先走势力故事线）
                var runGo = new GameObject("RunState");
                var run = runGo.AddComponent<RunState>();

                var story = CampaignStory.ForFaction(lord.faction);
                run.StartRun(lord, story != null && story.chapters.Count > 0 ? story.Levels() : levelSequence, story);

                if (root != null) root.style.display = DisplayStyle.None;
            }
        }
    }
}
