using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 结局面板（UI Toolkit）。通关最后一回时展示，代替「最终奖励」。
    ///
    /// 内容全部从 RunState 现场读取，不写死名单：
    ///   标题/副标题  ← 势力 + 最后一回的章回文本
    ///   正文        ← 最后一回的战后收束（epilogue）
    ///   最终阵容    ← run.roster（玩家这一局真正拿到的角色）
    ///   统计        ← levelSequence.Count / roster.Count
    ///
    /// 构建方式与 RewardPanel 一致：UIRoot.BuildWhenReady + OnEnable 重建兜底。
    /// </summary>
    public class EndingPanel : MonoBehaviour
    {
        VisualElement body;

        bool built;
        bool showPending;

        void Awake()
        {
            UIRoot.BuildWhenReady(this, 35, rootVe =>
            {
                BuildUI(rootVe);
                built = true;

                if (showPending)
                {
                    showPending = false;
                    Show(RunState.Instance);
                }
            });
        }

        void OnEnable()
        {
            // 面板被重新激活时 UIDocument 可能重建了 rootVisualElement，需重建 UI。
            if (!built) return;
            var doc = GetComponent<UIDocument>();
            var current = doc != null ? doc.rootVisualElement : null;
            if (current == null || current.childCount == 0)
            {
                built = false;
                body = null;
                Awake();
            }
        }

        void BuildUI(VisualElement rootVe)
        {
            rootVe.Add(UIStyles.MakeOverlay(new Color(0.05f, 0.05f, 0.075f, 0.99f)));

            var center = new VisualElement();
            center.Stretch();
            center.style.flexDirection = FlexDirection.Column;
            center.style.alignItems = Align.Center;
            center.style.justifyContent = Justify.Center;
            center.style.paddingTop = 36;
            center.style.paddingBottom = 36;
            center.style.paddingLeft = 60;
            center.style.paddingRight = 60;
            rootVe.Add(center);

            // 内容容器：每次 Show 时清空重建
            body = new VisualElement();
            body.style.maxWidth = 1080;
            body.style.flexGrow = 1;
            body.style.flexDirection = FlexDirection.Column;
            body.style.alignItems = Align.Center;
            body.style.justifyContent = Justify.Center;
            center.Add(body);
        }

        /// <summary>展示结局（进入结局阶段时调用）。UI 未建好则挂起，建好后补一次。</summary>
        public void Show(RunState run)
        {
            if (body == null)
            {
                showPending = true;
                return;
            }

            body.Clear();

            int total = run != null ? run.levelSequence.Count : 0;
            var chapter = run != null && run.campaign != null ? run.CurrentChapter : null;
            var faction = run != null ? run.PlayerFaction : Faction.Shu;

            // 大标题
            var title = UIStyles.MakePageTitle(EndingTitle(faction));
            title.style.fontSize = 52;
            title.style.marginTop = 8;
            body.Add(title);

            // 副标题
            string sub = chapter != null
                ? $"IF 线 · {chapter.FullTitle}"
                : $"本局 {total} 回全胜";
            var subLbl = UIStyles.MakeText(sub, 19, UIStyles.TextDim);
            subLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            subLbl.style.marginBottom = 10;
            body.Add(subLbl);

            body.Add(UIStyles.MakeDivider());

            // 正文：最后一回的战后收束 + 落点
            foreach (string para in BodyParagraphs(chapter, faction))
                body.Add(MakeParagraph(para));

            // 统计
            int chars = run != null ? run.roster.Count : 0;
            string lordName = run != null && run.lord != null ? run.lord.displayName : "—";
            var stats = UIStyles.MakeText(
                $"{UIStyles.Colored("通关章回", UIStyles.TextDim)} {UIStyles.Colored($"{total} / {total}", UIStyles.AccentGold)}"
                + $"　　{UIStyles.Colored("获得角色", UIStyles.TextDim)} {UIStyles.Colored(chars.ToString(), UIStyles.AccentGold)}"
                + $"　　{UIStyles.Colored("主君", UIStyles.TextDim)} {UIStyles.Colored(lordName, UIStyles.AccentGold)}",
                19);
            stats.style.unityTextAlign = TextAnchor.MiddleCenter;
            stats.style.marginTop = 18;
            body.Add(stats);

            // 最终阵容：从角色池读，按稀有度/星级排
            var rosterTitle = UIStyles.MakeSectionTitle("最终阵容", UIStyles.AccentGold);
            rosterTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            rosterTitle.style.marginTop = 18;
            body.Add(rosterTitle);

            body.Add(BuildRoster(run));

            // 按钮
            body.Add(MakeButtonRow());
        }

        static readonly Dictionary<Faction, string> Titles = new Dictionary<Faction, string>
        {
            { Faction.Shu, "汉室中兴" },
            { Faction.Wei, "魏业终章" },
            { Faction.Wu,  "江东一统" },
            { Faction.Qun, "群雄归心" },
        };

        static string EndingTitle(Faction f)
            => Titles.TryGetValue(f, out var t) ? t : "天下归一";

        static string[] BodyParagraphs(CampaignChapter chapter, Faction faction)
        {
            var list = new List<string>();

            if (chapter != null && !string.IsNullOrEmpty(chapter.epilogue))
                list.Add(chapter.epilogue);

            list.Add(faction == Faction.Shu
                ? "桃园的那一拜，白帝城的那一句托付，五丈原的那一盏灯——都有了回答。"
                : "棋盘落定，天下大势已分。这一路的相逢与别离，都留在了这盘棋上。");

            list.Add(faction == Faction.Shu
                ? "「出师未捷身先死」的下一句，这次由玩家来写。"
                : "下一局，换个写法。");

            return list.ToArray();
        }

        static Label MakeParagraph(string text)
        {
            var lbl = UIStyles.MakeText(text, 18, UIStyles.TextLight);
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.style.marginTop = 10;
            lbl.style.whiteSpace = WhiteSpace.Normal;
            lbl.style.maxWidth = 900;
            return lbl;
        }

        VisualElement BuildRoster(RunState run)
        {
            var wrap = new VisualElement();
            wrap.style.flexDirection = FlexDirection.Row;
            wrap.style.flexWrap = Wrap.Wrap;
            wrap.style.justifyContent = Justify.Center;
            wrap.style.marginTop = 8;

            var entries = run != null
                ? run.roster.Entries
                    .Where(e => e != null && e.def != null)
                    .OrderByDescending(e => e.def.rarity)
                    .ThenByDescending(e => e.star)
                    .ToList()
                : new List<Roster.Entry>();

            if (entries.Count == 0)
            {
                wrap.Add(UIStyles.MakeText("（本局没有招募到角色）", 17, UIStyles.TextDim));
                return wrap;
            }

            foreach (var e in entries)
                wrap.Add(MakeChip(e));

            return wrap;
        }

        static VisualElement MakeChip(Roster.Entry entry)
        {
            var chip = new VisualElement();
            chip.style.flexDirection = FlexDirection.Column;
            chip.style.alignItems = Align.Center;
            chip.style.marginTop = 6;
            chip.style.marginBottom = 6;
            chip.style.marginLeft = 5;
            chip.style.marginRight = 5;
            chip.style.paddingTop = 6;
            chip.style.paddingBottom = 6;
            chip.style.paddingLeft = 12;
            chip.style.paddingRight = 12;
            chip.style.backgroundColor = UIStyles.CardBg;
            chip.SetBorder(new Color(0.851f, 0.702f, 0.302f, 0.35f), 1);
            chip.SetRadius(6);

            var name = UIStyles.MakeText(entry.def.displayName, 18, UIStyles.FactionColor(entry.def.faction));
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            name.style.marginBottom = 0;
            chip.Add(name);

            string stars = entry.star > 1 ? new string('★', Mathf.Clamp(entry.star, 1, 6)) : "";
            var info = UIStyles.MakeText(
                $"{UIStyles.ArchetypeName(entry.def.archetype)}{(stars.Length > 0 ? " " + stars : "")}",
                14, UIStyles.TextDim);
            info.style.unityTextAlign = TextAnchor.MiddleCenter;
            info.style.marginBottom = 0;
            chip.Add(info);

            return chip;
        }

        VisualElement MakeButtonRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.Center;
            row.style.marginTop = 26;

            var again = UIStyles.MakeButton("再起", () =>
            {
                var flow = GameFlowController.Instance;
                if (flow != null) flow.OnEndingRestart();
            });
            again.style.width = 220;
            again.style.marginRight = 16;
            row.Add(again);

            var keep = UIStyles.MakeButton("留下这局", () =>
            {
                var flow = GameFlowController.Instance;
                if (flow != null) flow.OnEndingKeep();
            }, primary: false);
            keep.style.width = 220;
            row.Add(keep);

            return row;
        }
    }
}
