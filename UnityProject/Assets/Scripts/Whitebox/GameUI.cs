using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 战斗 HUD（UI Toolkit 实现）。
    ///
    /// 相比旧 uGUI 版本的核心改进：
    ///   1. 三栏用 Flexbox 百分比布局 —— 不再有"写死 320px 宽度比侧栏还宽"导致的溢出
    ///   2. 文字默认 white-space: normal —— 自动换行，不再横穿屏幕
    ///   3. 中文字体统一由 UIFonts 注入 —— 不再显示方框
    ///   4. 棋子列表用结构化子元素逐行渲染 —— 不再靠 "\n" 拼接富文本
    ///
    /// 对外接口（事件订阅、GetComponent&lt;GameManager&gt;）与旧版保持一致。
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class GameUI : MonoBehaviour
    {
        // ===== UI 元素引用 =====
        VisualElement root;

        Label lblTurn, lblPhase, lblActionPoints;
        Label lblChapter;
        Label lblEnemyCount;
        Label lblLordAura;

        VisualElement playerPieceList, enemyPieceList;
        Label lblDetail;
        RangeDiagram rangeNormal;       // 正式回合详情面板的射程图示

        // 战前布阵
        VisualElement rightNormal;      // 正式回合用的右栏内容
        VisualElement deployBox;        // 布阵阶段的右栏内容
        VisualElement deployList;       // 待上阵托盘
        Label lblDeployInfo;
        VisualElement deployCostRow;    // 编成预算的大字条（无 budget 的旧关卡整条隐藏）
        Label lblDeployCost;            // 编成预算的大字readout（布阵期最该看见的数字）
        Label lblDeployDetail;          // 布阵阶段的"单位详情"（右侧正式回合用的 lblDetail 此时是隐藏的）
        RangeDiagram rangeDeploy;       // 布阵阶段详情面板的射程图示
        Button confirmDeployBtn;
        Button addSoldierBtn;           // 布阵期"征兵 +1"（兵只占编成预算，不占角色名额）

        Label hintText;
        Button endTurnBtn, skillBtn, waitBtn, restartBtn;

        // 羁绊窗口
        VisualElement synergyOverlay;
        VisualElement synergyList;

        bool built;

        void Awake()
        {
            // UIDocument 的 rootVisualElement 在 Awake 时可能尚未创建，
            // 因此用延迟构建（协程重试）确保拿到有效根节点。
            UIRoot.BuildWhenReady(this, 10, rootVe =>
            {
                root = rootVe;
                BuildUI(root);
                built = true;
                // 首次填充数据（此时棋盘可能还没初始化，UpdateUI 内部有守卫）
                UpdateUI();
            });
        }

        void OnEnable()
        {
            var gm = GetComponent<GameManager>();
            if (gm == null) return;
            gm.OnTurnChanged += UpdateUI;
            gm.OnActionPointsChanged += UpdateUI;
            gm.OnGameEnd += ShowResult;
            gm.OnBoardChanged += OnBoardChangedHandler;

            // GameObject 被 GameFlowController 重新激活时，UIDocument 可能重建了
            // rootVisualElement，导致之前构建的 UI 树丢失。这里检测并重建。
            if (built)
            {
                var doc = GetComponent<UnityEngine.UIElements.UIDocument>();
                var current = doc != null ? doc.rootVisualElement : null;
                if (current == null || current.childCount == 0)
                {
                    built = false;
                    root = null;
                    Awake();
                }
            }
        }

        /// <summary>HUD 是否已经真正建好（有可见内容）。</summary>
        public bool IsBuilt => built && root != null && root.childCount > 0;

        /// <summary>
        /// 强制重建整个 HUD。
        /// 由流程层的看门狗调用：若 UIDocument 的根节点被清空（内容丢失），
        /// 直接重建一次，避免玩家看到"界面突然空了"。
        /// </summary>
        public void ForceRebuild()
        {
            built = false;
            root = null;
            Awake();
        }

        /// <summary>棋盘重建（开局/换关）后：重新适配相机并刷新数据。</summary>
        void OnBoardChangedHandler()
        {
            FitCamera();
            UpdateUI();
        }

        void OnDisable()
        {
            var gm = GetComponent<GameManager>();
            if (gm == null) return;
            gm.OnTurnChanged -= UpdateUI;
            gm.OnActionPointsChanged -= UpdateUI;
            gm.OnGameEnd -= ShowResult;
            gm.OnBoardChanged -= OnBoardChangedHandler;
        }

        int fitCols, fitRows;

        /// <summary>
        /// 棋盘尺寸真的变化（换关/重建）时才重算相机。
        /// OnBoardChanged 每次吃子都会触发，若无条件重算等于每次吃子都动一次相机，
        /// 白白增加黑屏风险。
        /// </summary>
        void FitCamera()
        {
            var gm = GetComponent<GameManager>();
            if (gm == null || gm.Board == null) return;

            if (gm.Board.Cols == fitCols && gm.Board.Rows == fitRows && fitCols > 0) return;
            fitCols = gm.Board.Cols;
            fitRows = gm.Board.Rows;

            var fitter = Camera.main != null ? Camera.main.GetComponent<BoardCameraFitter>() : null;
            if (fitter != null) fitter.Fit();
        }

        // ===== 构建 UI =====

        void BuildUI(VisualElement rootVe)
        {
            root = rootVe;

            // 三栏容器
            var hud = new VisualElement();
            hud.Stretch();
            hud.style.flexDirection = FlexDirection.Row;
            root.Add(hud);

            hud.Add(BuildLeftPanel());
            hud.Add(BuildCenterPanel());
            hud.Add(BuildRightPanel());

            // 底部提示条（挂在根上，横跨中央区域）
            hintText = UIStyles.MakeText("", 16);
            hintText.style.position = Position.Absolute;
            hintText.style.left = Length.Percent(19);
            hintText.style.right = Length.Percent(22);
            hintText.style.bottom = 14;
            hintText.style.height = 48;
            hintText.style.paddingTop = 12;
            hintText.style.paddingLeft = 16;
            hintText.style.paddingRight = 16;
            hintText.style.backgroundColor = new Color(0.10f, 0.10f, 0.12f, 0.9f);
            hintText.style.unityTextAlign = TextAnchor.MiddleCenter;
            hintText.SetRadius(6);
            root.Add(hintText);

            // 羁绊窗口（默认隐藏，覆盖全屏）
            BuildSynergyWindow();
            promotionOverlay = UIStyles.MakeOverlay(new Color(0.02f, 0.03f, 0.06f, 0.84f));
            promotionOverlay.RemoveFromClassList("fullscreen-overlay");
            promotionOverlay.style.alignItems = Align.Center;
            promotionOverlay.style.justifyContent = Justify.Center;
            promotionOverlay.style.display = DisplayStyle.None;
            root.Add(promotionOverlay);
        }

        VisualElement promotionOverlay;
        ChessPiece displayedCandidate;

        void UpdatePromotion(GameManager gm)
        {
            var soldier = gm.PromotionCandidate;
            if (promotionOverlay == null) return;
            promotionOverlay.style.display = soldier == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (soldier == null) { displayedCandidate = null; return; }
            if (soldier == displayedCandidate && promotionOverlay.childCount > 0) return;
            displayedCandidate = soldier;
            promotionOverlay.Clear();
            var box = UIStyles.MakePanel();
            box.style.width = 440;
            promotionOverlay.Add(box);
            string title = gm.PromotionOptions.Count > 1 ? "小卒封将" : "战功夺职";
            box.Add(UIStyles.MakeText(title + " · " + soldier.displayName, 24, UIStyles.AccentGold));
            box.Add(UIStyles.MakeText("仅本战生效，保留技能与成长，不恢复行动。", 16));
            foreach (var role in gm.PromotionOptions)
            {
                int atk = soldier.baseAttack + StatModel.ArchetypeAttack(role) - StatModel.ArchetypeAttack(PieceArchetype.Bing);
                int gain = StatModel.ArchetypeHealth(role) - StatModel.ArchetypeHealth(PieceArchetype.Bing);
                string caption = $"{PieceInfo.ArchetypeName(role)}　基础攻击 {atk}　气血 {soldier.currentHealth + gain}/{soldier.maxHealth + gain}";
                box.Add(UIStyles.MakeButton(caption, () => gm.ResolvePromotion(role)));
            }
            box.Add(UIStyles.MakeButton("暂不升变", () => gm.ResolvePromotion(null), primary: false));
        }

        // ===== 羁绊窗口 =====

        void BuildSynergyWindow()
        {
            synergyOverlay = new VisualElement();
            synergyOverlay.Stretch();
            synergyOverlay.style.position = Position.Absolute;
            synergyOverlay.style.left = 0; synergyOverlay.style.top = 0;
            synergyOverlay.style.right = 0; synergyOverlay.style.bottom = 0;
            synergyOverlay.style.backgroundColor = new Color(0f, 0f, 0f, 0.72f);
            synergyOverlay.style.alignItems = Align.Center;
            synergyOverlay.style.justifyContent = Justify.Center;
            synergyOverlay.style.display = DisplayStyle.None;
            // 点击遮罩空白处关闭
            synergyOverlay.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target == synergyOverlay) ToggleSynergyWindow();
            });
            root.Add(synergyOverlay);

            var box = UIStyles.MakePanel();
            box.style.width = Length.Percent(70);
            box.style.maxWidth = 900;
            box.style.maxHeight = Length.Percent(80);
            box.style.paddingTop = 18;
            box.style.paddingBottom = 18;
            box.style.paddingLeft = 24;
            box.style.paddingRight = 24;
            synergyOverlay.Add(box);

            box.Add(UIStyles.MakePageTitle("羁 绊 一 览"));
            box.Add(UIStyles.MakeDivider());

            var scroll = new ScrollView();
            scroll.style.maxHeight = 460;
            box.Add(scroll);

            synergyList = new VisualElement();
            synergyList.style.flexDirection = FlexDirection.Column;
            scroll.Add(synergyList);

            var closeBtn = UIStyles.MakeButton("关闭 ✕", ToggleSynergyWindow, primary: false);
            closeBtn.style.marginTop = 12;
            closeBtn.style.width = 160;
            box.Add(closeBtn);
        }

        /// <summary>切换羁绊窗口显隐；打开时重建内容。</summary>
        void ToggleSynergyWindow()
        {
            if (synergyOverlay == null) return;

            bool showing = synergyOverlay.style.display == DisplayStyle.Flex;
            if (showing)
            {
                synergyOverlay.style.display = DisplayStyle.None;
            }
            else
            {
                RefreshSynergyList();
                synergyOverlay.style.display = DisplayStyle.Flex;
            }
        }

        /// <summary>重建羁绊列表：显示每个羁绊的成员与激活状态。</summary>
        /// <summary>
        /// 重建羁绊列表：按势力分区，未解锁的显示成「？？？」。
        ///
        /// 图鉴用 SynergyCatalog.All（全部羁绊资产）而不是本局已装配的列表：
        /// "还没参悟"的羁绊也要占一个位置，否则玩家根本不知道有东西可解锁。
        /// </summary>
        void RefreshSynergyList()
        {
            if (synergyList == null) return;
            synergyList.Clear();

            var gm = GetComponent<GameManager>();
            var mgr = gm != null ? gm.Synergies : null;

            var all = SynergyCatalog.All;
            if (all == null || all.Count == 0)
            {
                synergyList.Add(UIStyles.MakeText("还没有配置任何羁绊。", 17, UIStyles.TextDim));
                return;
            }

            // 当前主君势力：未解锁的也全部列出，让玩家知道有东西可挖；
            // 其他势力只在已经参悟过某些羁绊时才出现，避免开局一堆陌生栏位。
            var run = RunState.Instance;
            Faction homeFaction = run != null ? run.PlayerFaction : Faction.Shu;

            foreach (var faction in FactionGroupOrder)
            {
                var group = new List<SynergyDefinition>();
                foreach (var syn in all)
                    if (syn != null && syn.faction == faction) group.Add(syn);
                if (group.Count == 0) continue;

                SynergyDiscovery.FactionProgress(faction, out int found, out int total);
                if (faction != homeFaction && found == 0) continue;

                var header = UIStyles.MakeText(
                    $"{FactionLabel(faction)} · 已参悟 {found}/{total}", 18, UIStyles.AccentGold);
                header.style.unityFontStyleAndWeight = FontStyle.Bold;
                header.style.marginTop = 10;
                synergyList.Add(header);

                foreach (var syn in group)
                    synergyList.Add(BuildSynergyRow(syn, mgr != null && mgr.IsActive(syn)));
            }
        }

        static readonly Faction[] FactionGroupOrder =
            { Faction.Shu, Faction.Wei, Faction.Wu, Faction.Qun };

        static string FactionLabel(Faction f)
        {
            switch (f)
            {
                case Faction.Shu: return "蜀";
                case Faction.Wei: return "魏";
                case Faction.Wu:  return "吴";
                default:          return "群雄";
            }
        }

        VisualElement BuildSynergyRow(SynergyDefinition syn, bool active)
        {
            bool discovered = SynergyDiscovery.IsDiscovered(syn);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Column;
            row.style.marginTop = 8;
            row.style.marginBottom = 8;
            row.style.paddingTop = 10;
            row.style.paddingBottom = 10;
            row.style.paddingLeft = 14;
            row.style.paddingRight = 14;
            row.style.backgroundColor = active
                ? new Color(0.22f, 0.19f, 0.10f, 0.95f)
                : new Color(0.13f, 0.13f, 0.16f, 0.95f);
            row.style.borderLeftWidth = 4;
            row.style.borderLeftColor = active
                ? syn.highlightColor
                : (discovered ? new Color(0.35f, 0.35f, 0.4f) : new Color(0.24f, 0.24f, 0.28f));
            row.SetRadius(6);

            // 标题行：羁绊名 + 状态
            var titleRow = new VisualElement();
            titleRow.style.flexDirection = FlexDirection.Row;
            titleRow.style.alignItems = Align.Center;
            row.Add(titleRow);

            string title = discovered ? syn.synergyName : "？？？";
            var nameLbl = UIStyles.MakeText(title, 22, active
                ? syn.highlightColor
                : (discovered ? UIStyles.TextLight : UIStyles.TextDim));
            nameLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            nameLbl.style.flexGrow = 1;
            titleRow.Add(nameLbl);

            string stateText = !discovered ? "○ 未参悟" : (active ? "● 已激活" : "○ 未激活");
            var stateLbl = UIStyles.MakeText(stateText, 16,
                active ? UIStyles.AccentGold : UIStyles.TextDim);
            titleRow.Add(stateLbl);

            // 未解锁：只留一句提示，成员/条件/效果全部藏起来
            if (!discovered)
            {
                var hint = UIStyles.MakeText(
                    "尚未参悟——在羁绊盘上凑出对应组合即可解锁", 15, UIStyles.TextDim);
                hint.style.whiteSpace = WhiteSpace.Normal;
                hint.style.marginTop = 4;
                row.Add(hint);
                return row;
            }

            // 描述
            if (!string.IsNullOrEmpty(syn.description))
            {
                var descLbl = UIStyles.MakeText(syn.description, 15, UIStyles.TextDim);
                descLbl.style.whiteSpace = WhiteSpace.Normal;
                descLbl.style.marginTop = 4;
                row.Add(descLbl);
            }

            // 成员
            var names = new StringBuilder();
            if (syn.requiredCharacters != null)
            {
                for (int i = 0; i < syn.requiredCharacters.Count; i++)
                {
                    var c = syn.requiredCharacters[i];
                    if (c == null) continue;
                    if (names.Length > 0) names.Append("　+　");
                    names.Append(c.displayName);
                }
            }
            var memberLbl = UIStyles.MakeText($"成员：{names}", 16, UIStyles.TextLight);
            memberLbl.style.whiteSpace = WhiteSpace.Normal;
            memberLbl.style.marginTop = 6;
            row.Add(memberLbl);

            // 触发条件
            string cond = syn.requireAdjacent ? "需在羁绊盘上相邻" : "只需同在羁绊盘上";
            if (syn.requireAdjacentToLord) cond += "，且都与主君相邻";
            var condLbl = UIStyles.MakeText($"条件：{cond}", 15, UIStyles.TextDim);
            condLbl.style.whiteSpace = WhiteSpace.Normal;
            condLbl.style.marginTop = 2;
            row.Add(condLbl);

            // 效果
            if (syn.effects != null && syn.effects.Count > 0)
            {
                var sb = new StringBuilder();
                foreach (var e in syn.effects)
                {
                    if (e == null || string.IsNullOrEmpty(e.description)) continue;
                    if (sb.Length > 0) sb.Append("；");
                    sb.Append(e.description);
                }
                if (sb.Length > 0)
                {
                    var effLbl = UIStyles.MakeText($"效果：{sb}", 15,
                        active ? UIStyles.AccentGold : UIStyles.TextDim);
                    effLbl.style.whiteSpace = WhiteSpace.Normal;
                    effLbl.style.marginTop = 2;
                    row.Add(effLbl);
                }
            }

            return row;
        }

        // ----- 左栏：回合 / 资源 / 气血 / 主君光环 -----

        VisualElement BuildLeftPanel()
        {
            var panel = UIStyles.MakePanel();
            panel.style.width = Length.Percent(17);
            panel.style.minWidth = 210;
            panel.style.maxWidth = 330;
            panel.SetMargin(10, 0, 10, 10);
            panel.SetPadding(12);
            panel.style.flexDirection = FlexDirection.Column;
            panel.style.flexShrink = 0;

            // 章回（本关属于故事线的哪一段）
            lblChapter = UIStyles.MakeText("", 15, UIStyles.AccentGold);
            lblChapter.style.whiteSpace = WhiteSpace.Normal;
            lblChapter.style.display = DisplayStyle.None;
            panel.Add(lblChapter);
            panel.Add(UIStyles.MakeDivider());

            // 回合
            panel.Add(UIStyles.MakeSectionTitle("回 合"));
            lblTurn  = UIStyles.MakeText("", 18);
            lblPhase = UIStyles.MakeText("", 17);
            panel.Add(lblTurn);
            panel.Add(lblPhase);

            // 资源
            panel.Add(UIStyles.MakeDivider());
            panel.Add(UIStyles.MakeSectionTitle("资 源", UIStyles.AccentGold));
            lblActionPoints = UIStyles.MakeText("", 17);
            panel.Add(lblActionPoints);

            // 战况（兵力对比，标准战棋不统计总血量）
            panel.Add(UIStyles.MakeDivider());
            panel.Add(UIStyles.MakeSectionTitle("战 况", UIStyles.AccentRed));
            lblEnemyCount = UIStyles.MakeText("", 17);
            panel.Add(lblEnemyCount);

            // 主君光环
            panel.Add(UIStyles.MakeDivider());
            panel.Add(UIStyles.MakeSectionTitle("主 君 光 环", UIStyles.AccentGold));
            lblLordAura = UIStyles.MakeText("", 16);
            lblLordAura.style.whiteSpace = WhiteSpace.Normal;
            panel.Add(lblLordAura);

            // 底部按钮区（弹性占位把按钮推到底）
            panel.Add(UIStyles.MakeFlexSpacer());

            skillBtn = UIStyles.MakeButton("发动技能 ✦", OnSkillClicked);
            skillBtn.style.display = DisplayStyle.None;   // 默认隐藏
            panel.Add(skillBtn);

            waitBtn = UIStyles.MakeButton("待机 ⏸", OnWaitClicked, primary: false);
            waitBtn.style.display = DisplayStyle.None;   // 仅在移动后可攻击/待机时出现
            panel.Add(waitBtn);

            endTurnBtn = UIStyles.MakeButton("结束回合 ▶", OnEndTurnClicked);
            panel.Add(endTurnBtn);

            // 随时重打本关：不用退出重进，也不用等败北那 2.5 秒自动重试
            restartBtn = UIStyles.MakeButton("重新开始 ⟲", OnRestartClicked, primary: false);
            restartBtn.style.marginTop = 6;
            panel.Add(restartBtn);

            // 查看羁绊（次级按钮）
            var synergyBtn = UIStyles.MakeButton("羁绊一览 ❖", ToggleSynergyWindow, primary: false);
            synergyBtn.style.marginTop = 6;
            panel.Add(synergyBtn);

            return panel;
        }

        // ----- 中栏：留给棋盘渲染（相机可见区域） -----

        VisualElement BuildCenterPanel()
        {
            var center = new VisualElement();
            center.style.flexGrow = 1;
            center.SetMargin(10);
            center.style.backgroundColor = new Color(0, 0, 0, 0);   // 透明，棋盘由相机渲染
            // 让出底部提示条空间
            center.style.marginBottom = 70;
            return center;
        }

        // ----- 右栏：棋子列表 + 单位详情 -----

        VisualElement BuildRightPanel()
        {
            var panel = UIStyles.MakePanel();
            panel.style.width = Length.Percent(20);
            panel.style.minWidth = 250;
            panel.style.maxWidth = 390;
            panel.SetMargin(10, 10, 10, 0);
            panel.SetPadding(12);
            panel.style.flexDirection = FlexDirection.Column;
            panel.style.flexShrink = 0;

            // 两块内容互斥：战前布阵显示待上阵托盘，正式回合显示棋子列表
            deployBox = BuildDeployBox();
            panel.Add(deployBox);

            rightNormal = new VisualElement();
            rightNormal.style.flexGrow = 1;
            rightNormal.style.flexDirection = FlexDirection.Column;
            panel.Add(rightNormal);

            // 我方棋子
            rightNormal.Add(UIStyles.MakeSectionTitle("我 方 棋 子", UIStyles.AccentGold));
            var legend = UIStyles.MakeText("· 待命   ▶ 待行动   ✓ 已行动", 13, UIStyles.TextDim);
            rightNormal.Add(legend);

            var playerScroll = MakeScroll(150);
            playerPieceList = new VisualElement();
            playerPieceList.style.flexDirection = FlexDirection.Column;
            playerScroll.Add(playerPieceList);
            rightNormal.Add(playerScroll);

            // 敌方棋子
            rightNormal.Add(UIStyles.MakeSectionTitle("敌 方 棋 子", UIStyles.AccentRed));
            var enemyScroll = MakeScroll(150);
            enemyPieceList = new VisualElement();
            enemyPieceList.style.flexDirection = FlexDirection.Column;
            enemyScroll.Add(enemyPieceList);
            rightNormal.Add(enemyScroll);

            // 单位详情
            rightNormal.Add(UIStyles.MakeDivider());
            rightNormal.Add(UIStyles.MakeSectionTitle("单 位 详 情", UIStyles.AccentGold));

            var detailScroll = MakeScroll(-1);   // flex-grow 占满剩余
            // 图示放文字上面：选中棋子第一眼要看到"打得到哪"，而不是先读一段射程文字
            rangeNormal = new RangeDiagram();
            detailScroll.Add(rangeNormal);
            lblDetail = UIStyles.MakeText("", 15);
            lblDetail.style.whiteSpace = WhiteSpace.Normal;
            detailScroll.Add(lblDetail);
            rightNormal.Add(detailScroll);

            return panel;
        }

        /// <summary>战前布阵的右栏：待上阵托盘 + 自动布阵/全部撤回/出战。</summary>
        VisualElement BuildDeployBox()
        {
            var box = new VisualElement();
            box.style.flexGrow = 1;
            box.style.flexDirection = FlexDirection.Column;
            box.style.display = DisplayStyle.None;

            box.Add(UIStyles.MakeSectionTitle("战 前 布 阵", UIStyles.AccentBlue));

            // 编成预算：布阵期最该一眼看清的数字，单独做成一条大字 readout。
            // 以前它混在 14 号灰字里，玩家摆到预算见底才发现加不了人。
            deployCostRow = new VisualElement();
            deployCostRow.style.flexDirection = FlexDirection.Row;
            deployCostRow.style.alignItems = Align.Center;
            deployCostRow.style.justifyContent = Justify.SpaceBetween;
            deployCostRow.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
            deployCostRow.SetBorder(new Color(0.95f, 0.78f, 0.30f, 0.35f), 1);
            deployCostRow.SetRadius(5);
            deployCostRow.SetPadding(10, 12, 10, 12);
            deployCostRow.style.marginTop = 2;
            deployCostRow.style.marginBottom = 4;

            var costCaption = UIStyles.MakeText("盘 面 编 成", 14, UIStyles.TextDim);
            costCaption.style.marginBottom = 0;
            costCaption.style.flexShrink = 0;
            deployCostRow.Add(costCaption);

            lblDeployCost = UIStyles.MakeText("", 30, UIStyles.AccentGold);
            lblDeployCost.style.unityFontStyleAndWeight = FontStyle.Bold;
            lblDeployCost.style.marginBottom = 0;
            lblDeployCost.style.flexShrink = 0;
            deployCostRow.Add(lblDeployCost);

            box.Add(deployCostRow);

            lblDeployInfo = UIStyles.MakeText("", 14, UIStyles.TextDim);
            lblDeployInfo.style.whiteSpace = WhiteSpace.Normal;
            box.Add(lblDeployInfo);

            box.Add(UIStyles.MakeDivider());
            box.Add(UIStyles.MakeSectionTitle("待 上 阵", UIStyles.AccentGold));

            var scroll = MakeScroll(-1);   // 占满剩余高度，按钮留在底部
            deployList = new VisualElement();
            deployList.style.flexDirection = FlexDirection.Column;
            scroll.Add(deployList);
            box.Add(scroll);

            // 布阵阶段也要能看详情：点棋盘上的敌方棋子 → 职业/走法/射程（命名角色光看名字看不出棋职）
            box.Add(UIStyles.MakeDivider());
            box.Add(UIStyles.MakeSectionTitle("单 位 详 情", UIStyles.AccentGold));
            var detailBox = MakeScroll(230);
            rangeDeploy = new RangeDiagram();
            detailBox.Add(rangeDeploy);
            lblDeployDetail = UIStyles.MakeText("", 14, UIStyles.TextDim);
            lblDeployDetail.style.whiteSpace = WhiteSpace.Normal;
            detailBox.Add(lblDeployDetail);
            box.Add(detailBox);

            box.Add(UIStyles.MakeButton("自动布阵 ⟳", () => GameManager.Instance?.AutoDeploy(), primary: false));
            box.Add(UIStyles.MakeButton("全部撤回 ↺", () => GameManager.Instance?.RecallAll(), primary: false));

            // 征兵：兵不占角色名额，只占编成预算（1 点/个）
            addSoldierBtn = UIStyles.MakeButton("征兵 +1 ⚔", () =>
            {
                GameManager.Instance?.AddSoldier();
                UpdateUI();
            }, primary: false);
            // 悬停配色自己接管：MakeButton 内置的悬停回调捕获的是它创建时的灰底，
            // 会把"有余额→金色"的高亮覆盖回去，所以这里在它之后再注册一遍。
            addSoldierBtn.RegisterCallback<MouseEnterEvent>(_ => ApplySoldierBtnStyle(hover: true));
            addSoldierBtn.RegisterCallback<MouseLeaveEvent>(_ => ApplySoldierBtnStyle(hover: false));
            box.Add(addSoldierBtn);

            confirmDeployBtn = UIStyles.MakeButton("出 战 ✔", OnConfirmDeployClicked);
            box.Add(confirmDeployBtn);

            return box;
        }

        /// <summary>
        /// 征兵键的配色：预算还有余额就整块染金（"这里还能再塞一个兵"），
        /// 否则维持灰底。禁用态由 SetEnabled 控点击，配色仍按可补与否给。
        /// </summary>
        void ApplySoldierBtnStyle(bool hover)
        {
            if (addSoldierBtn == null) return;

            var gm = GameManager.Instance;
            bool hot = gm != null && gm.IsDeploying && gm.CanAddSoldier;

            Color bg = hot ? UIStyles.AccentGold : new Color(0.28f, 0.28f, 0.34f);
            if (hover) bg = UIStyles.Lighten(bg, 0.16f);

            addSoldierBtn.style.backgroundColor = bg;
            addSoldierBtn.style.color = hot ? new Color(0.10f, 0.08f, 0.06f) : UIStyles.TextLight;
        }

        /// <summary>征兵键文案：能补就说"还剩几点"，不能补就说清楚卡在哪一条。</summary>
        string SoldierBtnText(GameManager gm)
        {
            if (gm.IsPartyLocked) return "征兵 +1（本关限定上阵，不能补兵）";
            if (gm.DeployCostLimit <= 0) return "征兵 +1 ⚔（本关不启用编成预算）";
            if (gm.CanAddSoldier)
                return gm.HasSoldierCap
                    ? $"征兵 +1 ⚔　剩 {gm.DeployCostRemain} 点可补（兵上限 {gm.SoldierCap}）"
                    : $"征兵 +1 ⚔　剩 {gm.DeployCostRemain} 点可补";

            // 走不到 CanAddSoldier 的三条：预算 / 兵上限 / 布阵区空位
            if (gm.DeployCostRemain < 1) return "征兵 +1（预算已用尽）";
            if (gm.HasSoldierCap) return $"征兵 +1（已达兵上限 {gm.SoldierCap}）";
            return "征兵 +1（布阵区已满）";
        }

        void OnConfirmDeployClicked()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!gm.ConfirmDeployment()) return;
            UpdateUI();
        }

        /// <summary>刷新待上阵托盘（每个棋子一行，点一下挑中）。</summary>
        void FillDeployList(GameManager gm)
        {
            if (deployList == null) return;
            deployList.Clear();

            if (gm.DeployReserve.Count == 0)
            {
                var done = UIStyles.MakeText("已全部上阵 → 点「出战 ✔」开始", 15, UIStyles.AccentGreen);
                done.style.whiteSpace = WhiteSpace.Normal;
                deployList.Add(done);
                return;
            }

            foreach (var p in gm.DeployReserve)
            {
                var piece = p;
                bool picked = gm.DeployPick == piece;

                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.SetPadding(6, 6, 6, 6);
                row.style.marginBottom = 3;
                row.SetRadius(4);
                row.style.backgroundColor = picked
                    ? new Color(0.95f, 0.78f, 0.30f, 0.28f)
                    : new Color(1f, 1f, 1f, 0.05f);
                row.RegisterCallback<ClickEvent>(_ => gm.PickReserve(piece));

                // 兵是耗材：右键直接删掉。补多了会把托盘撑成长条、把名将挤出可视区，
                // 而兵随时能靠「征兵 +1」补回来，删了不心疼。名将/角色卡不给删。
                if (piece.archetype == PieceArchetype.Bing)
                {
                    row.tooltip = "右键移除这个兵";
                    row.RegisterCallback<PointerDownEvent>(evt =>
                    {
                        if (evt.button != 1) return;
                        evt.StopPropagation();
                        if (gm.RemoveSoldier(piece)) UpdateUI();
                    });
                }

                var nameLbl = UIStyles.MakeText(picked ? $"▸ {piece.displayName}" : piece.displayName, 16,
                    picked ? UIStyles.AccentGold : UIStyles.TextLight);
                nameLbl.style.flexGrow = 1;
                row.Add(nameLbl);

                var statLbl = UIStyles.MakeText(
                    $"{UIStyles.ArchetypeName(piece.archetype)} 攻{piece.baseAttack} 血{piece.maxHealth}",
                    13, UIStyles.TextDim);
                statLbl.style.flexShrink = 0;
                row.Add(statLbl);

                // 编成价：托盘里就要看得见"这个人要花几点"，不然预算一算就蒙。
                // 按盘面余额判：摆上去会超支的，价签直接转红写"不足"，省得点了没反应。
                int cost = GameManager.CostOf(piece);
                bool afford = gm.CanAffordDeploy(piece);
                var costLbl = UIStyles.MakeText(afford ? $"{cost}费" : $"{cost}费·不足", 14,
                    afford ? UIStyles.AccentGold : UIStyles.AccentRed);
                costLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
                costLbl.style.flexShrink = 0;
                costLbl.style.marginLeft = 6;
                row.Add(costLbl);

                if (!afford && !picked) nameLbl.style.color = UIStyles.TextDim;

                deployList.Add(row);
            }
        }

        /// <summary>创建可滚动区域。height &lt; 0 表示弹性占满剩余空间。</summary>
        ScrollView MakeScroll(float height)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical);
            if (height > 0) sv.style.height = height;
            else sv.style.flexGrow = 1;
            sv.style.marginTop = 4;
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            sv.verticalScrollerVisibility = ScrollerVisibility.Auto;
            return sv;
        }

        // ===== 更新 =====

        void UpdateUI()
        {
            var gm = GetComponent<GameManager>();
            if (gm == null || root == null) return;

            // 控件尚未构建完成（BuildWhenReady 仍在重试）时直接返回，
            // 构建完成后会再调用一次 UpdateUI。
            if (lblTurn == null || endTurnBtn == null) return;

            UpdatePromotion(gm);

            // 左栏：章回（有故事线时才显示）
            var chapter = RunState.Instance != null ? RunState.Instance.CurrentChapter : null;
            if (lblChapter != null)
            {
                if (chapter != null)
                {
                    lblChapter.style.display = DisplayStyle.Flex;
                    lblChapter.text = $"{chapter.chapterNo}·{chapter.title}\n{chapter.level.levelName}";
                }
                else
                {
                    lblChapter.style.display = DisplayStyle.None;
                }
            }

            bool deploying = gm.IsDeploying;

            lblTurn.text = deploying ? "战 前 准 备" : $"第 {gm.turnNumber} 回合";
            if (deploying)
            {
                lblPhase.text = "● 布阵阶段";
                lblPhase.style.color = UIStyles.AccentBlue;
            }
            else if (gm.Alternating)
            {
                // R1：交替行动下最重要的信息是"还剩几步"，另外双方步数都亮出来，
                // 玩家才能算清"我这步走完，他还有没有机会动"。
                lblPhase.text = gm.phase == TurnPhase.Player
                    ? $"● 轮到你　　步数 {gm.ActionsLeft}/{gm.ActionsPerTurn}　敌 {gm.AiActionsLeft}"
                    : $"● 敌方行动中　步数 {gm.AiActionsLeft}/{gm.ActionsPerTurn}";
                lblPhase.style.color = gm.phase == TurnPhase.Player ? UIStyles.AccentGold : UIStyles.AccentRed;
            }
            else
            {
                lblPhase.text = gm.phase == TurnPhase.Player ? "● 你的行动阶段" : "● 敌方行动阶段";
                lblPhase.style.color = gm.phase == TurnPhase.Player ? UIStyles.AccentGold : UIStyles.AccentRed;
            }

            int pending = gm.actionPoints;
            if (deploying)
            {
                lblActionPoints.text = $"已上阵 {gm.DeployedCount} 人";
                lblActionPoints.style.color = UIStyles.AccentBlue;
            }
            else
            {
                // 步数用尽就是"本回合到此为止"，而不是"还有 N 个单位能动"
                lblActionPoints.text = $"剩余步数 {gm.ActionsLeft}/{gm.ActionsPerTurn}　（可动 {pending} 人）";
                lblActionPoints.style.color = gm.ActionsLeft > 0 ? UIStyles.AccentGold : UIStyles.TextDim;
            }

            // 战况只报"还剩几个单位"——标准战棋的胜负靠达成目标，不看血量总和
            if (gm.Board != null)
            {
                int ally = 0, foe = 0;
                foreach (var p in gm.Board.GetCamp(Camp.Player)) if (p.IsAlive) ally++;
                foreach (var p in gm.Board.GetCamp(Camp.AI)) if (p.IsAlive) foe++;

                lblEnemyCount.text = $"我方 {ally} 人　│　敌方 {foe} 人";
                lblEnemyCount.style.color = ally > foe ? UIStyles.AccentGreen
                    : (ally == foe ? UIStyles.AccentGold : UIStyles.AccentRed);
            }
            else
            {
                lblEnemyCount.text = "";
            }

            // 主君光环
            if (gm.Lord != null)
            {
                lblLordAura.text = $"{gm.Lord.displayName}\n【{gm.Lord.auraName}】\n{gm.Lord.auraDescription}";
            }
            else
            {
                lblLordAura.text = "（无主君）";
            }

            if ((gm.SoldierAuras & SoldierAura.Advance) != 0) lblLordAura.text += "　拱卒";
            if ((gm.SoldierAuras & SoldierAura.Breach) != 0) lblLordAura.text += "　小卒封将";
            if ((gm.SoldierAuras & SoldierAura.Conquest) != 0) lblLordAura.text += "　战功夺职";

            // 右栏：布阵托盘 / 棋子列表 二选一
            if (deployBox != null)
                deployBox.style.display = deploying ? DisplayStyle.Flex : DisplayStyle.None;
            if (rightNormal != null)
                rightNormal.style.display = deploying ? DisplayStyle.None : DisplayStyle.Flex;

            if (deploying)
            {
                FillDeployList(gm);

                if (lblDeployInfo != null)
                {
                    string limitTxt = gm.DeploySlotLimit > 0 ? gm.DeploySlotLimit.ToString() : "不限";
                    string costTxt = gm.DeployCostLimit > 0
                        ? $"　剩 {gm.DeployCostRemain} 点预算"
                        : "";
                    string lockTxt = gm.IsPartyLocked ? "　<b>本关限定上阵</b>（不能换人、不能补兵）" : "";
                    lblDeployInfo.text = $"已上阵 {gm.DeployedCount} 人（名额 {limitTxt}）{costTxt}　待上阵 {gm.DeployReserve.Count} 人{lockTxt}\n" +
                                         "点下面挑一个棋子 → 点棋盘蓝色区放下；点已上阵的我方棋子可收回；" +
                                         "兵可右键移除（补多了别占着托盘）；点棋盘上任意棋子可在下方查看职业/走法/射程。";
                }

                // 大字预算：超支（不可能，但留个保险）或见底时转红，提示"再加人就装不下了"
                if (deployCostRow != null && lblDeployCost != null)
                {
                    bool hasCost = gm.DeployCostLimit > 0;
                    deployCostRow.style.display = hasCost ? DisplayStyle.Flex : DisplayStyle.None;
                    if (hasCost)
                    {
                        lblDeployCost.text = $"{gm.DeployCostUsed} / {gm.DeployCostLimit}";
                        // 有余额→金；正好吃满→橙（不是错，只是"加不了人了"）；超支→红
                        lblDeployCost.style.color = gm.DeployCostRemain > 0
                            ? UIStyles.AccentGold
                            : (gm.DeployCostUsed <= gm.DeployCostLimit ? UIStyles.AccentOrange : UIStyles.AccentRed);
                    }
                }
                if (confirmDeployBtn != null)
                {
                    bool canGo = gm.CanConfirmDeployment;
                    confirmDeployBtn.SetEnabled(canGo);
                    // 有人留营（没位置或预算不够）时把话说在前面，别让玩家以为是 bug
                    confirmDeployBtn.text = canGo && gm.DeployReserve.Count > 0
                        ? $"出 战 ✔（{gm.DeployReserve.Count} 人留营）"
                        : "出 战 ✔";
                }

                // 征兵按钮：预算有余额就染金高亮，补不了就灰掉并把卡住的原因写清楚
                if (addSoldierBtn != null)
                {
                    addSoldierBtn.SetEnabled(gm.CanAddSoldier);
                    addSoldierBtn.text = SoldierBtnText(gm);
                    ApplySoldierBtnStyle(hover: false);
                }
            }
            else
            {
                // 右栏棋子列表
                FillPieceList(playerPieceList, gm, Camp.Player);
                FillPieceList(enemyPieceList, gm, Camp.AI);
            }


            // 底部提示
            UpdateHint(gm);

            // 按钮
            endTurnBtn.style.display = (gm.phase == TurnPhase.Player && gm.result == GameResult.None)
                ? DisplayStyle.Flex : DisplayStyle.None;

            // 交替模式下这个按钮不是"结束整回合"，而是"我方其余人全部待机"
            endTurnBtn.text = "结束回合 ▶";

            // "待机"：仅当有已移动、待攻击/待机的单位时出现
            if (waitBtn != null)
                waitBtn.style.display = (gm.phase == TurnPhase.Player && gm.result == GameResult.None
                    && gm.GetPendingActor() != null)
                    ? DisplayStyle.Flex : DisplayStyle.None;

            RefreshSkillButton(gm);
            RefreshDetail(gm);
        }

        void UpdateHint(GameManager gm)
        {
            if (gm.result != GameResult.None)
            {
                hintText.text = gm.result == GameResult.PlayerWin
                    ? "胜 利   " + VictoryHint(gm)
                    : "败 北   我方棋子已全部阵亡";
                hintText.style.color = gm.result == GameResult.PlayerWin
                    ? UIStyles.AccentGreen : UIStyles.AccentRed;
                return;
            }

            hintText.style.color = UIStyles.TextLight;

            // 战前布阵
            if (gm.IsDeploying)
            {
                var pick = gm.DeployPick;
                if (pick != null && !gm.CanAffordDeploy(pick))
                {
                    hintText.text = $"预算不足：「{pick.displayName}」要 {GameManager.CostOf(pick)} 点，" +
                                    $"盘面已用 {gm.DeployCostUsed}/{gm.DeployCostLimit} → 先收回一个，或换便宜的人";
                    hintText.style.color = UIStyles.AccentRed;
                }
                else if (pick != null)
                {
                    hintText.text = $"已挑中「{pick.displayName}」（{GameManager.CostOf(pick)} 点）→ 点棋盘蓝格放置　│　再点它一次取消";
                    hintText.style.color = UIStyles.AccentGold;
                }
                else
                {
                    hintText.text = "布阵阶段：点右侧「待上阵」挑棋子 → 点蓝格放下（预算只算已摆上盘的人，托盘里的不扣钱）" +
                                    "　│　兵的右键可移除　│　摆好后点「出 战 ✔」";
                    hintText.style.color = UIStyles.AccentBlue;
                }
                return;
            }

            if (gm.phase == TurnPhase.Player)
            {
                // 正在查看敌方单位：优先提示它的威胁范围
                var inspected = gm.GetInspected();
                if (inspected != null)
                {
                    int moves = gm.GetMoveTargets(inspected).Count;
                    int hits = gm.GetAttackTargets(inspected).Count;
                    hintText.text = $"【查看敌方】「{inspected.displayName}」可移动 {moves} 格　·　能打到我方 {hits} 个"
                                  + "　│　再点它或点空地取消";
                    hintText.style.color = UIStyles.AccentBlue;
                    return;
                }

                var pending = gm.GetPendingActor();
                if (pending != null)
                {
                    int n = gm.GetAttackTargets(pending).Count;
                    if (n > 0)
                    {
                        hintText.text = $"「{pending.displayName}」已移动　→　点【红框】敌人攻击，或点「待机　⏸」结束　│　可攻击目标 {n} 个";
                        hintText.style.color = UIStyles.AccentGold;
                    }
                    else
                    {
                        hintText.text = $"「{pending.displayName}」已移动，无可攻击目标 → 点「待机　⏸」结束";
                        hintText.style.color = UIStyles.TextDim;
                    }
                }
                else
                {
                    var sel = gm.GetSelected();
                    string moveHint = sel == null ? "" : $"　已选「{sel.displayName}」";
                    bool hasWave = !string.IsNullOrEmpty(gm.ReinforcementNotice);
                    string orderHint = gm.Alternating
                        ? $"　│　整轮交替 · 我方 {gm.ActionsLeft}/{gm.ActionsPerTurn} 步"
                        : "";
                    hintText.text = (hasWave ? $"【增援】{gm.ReinforcementNotice}　│　" : "")
                                  + $"选中 → 绿格移动 → 粉格一击必杀（走过去吃掉并占位）→ 红框敌人原地攻击{moveHint}"
                                  + $"　│　目标：{VictoryHint(gm)}{orderHint}　│　滚轮缩放 · 按住拖动移视角 · Tab 全盘";
                    if (hasWave) hintText.style.color = UIStyles.AccentRed;
                }
            }
            else
            {
                hintText.text = "对手正在行动……";
                hintText.style.color = UIStyles.TextDim;
            }
        }

        /// <summary>
        /// 渲染棋子列表：每个棋子一个横向行元素，不再用 "\n" 拼接长富文本。
        /// 这样即使名字很长也会自然换行，且行与行之间不会互相重叠。
        /// </summary>
        void FillPieceList(VisualElement container, GameManager gm, Camp camp)
        {
            if (container == null) return;
            container.Clear();

            // 棋盘可能尚未初始化（Awake 阶段首次刷新时），此时显示占位文字而非崩溃
            if (gm == null || gm.Board == null)
            {
                container.Add(UIStyles.MakeText("（载入中…）", 15, UIStyles.TextDim));
                return;
            }

            var pieces = gm.Board.GetCamp(camp);
            if (pieces.Count == 0)
            {
                container.Add(UIStyles.MakeText("（无）", 15, UIStyles.TextDim));
                return;
            }

            foreach (var p in pieces)
            {
                int atk = gm.GetEffectiveAttack(p);

                Color hpColor = p.currentHealth >= p.maxHealth ? UIStyles.AccentGreen
                    : (p.currentHealth > 1 ? UIStyles.AccentGold : UIStyles.AccentRed);

                string mark = "·";
                Color markColor = new Color(0.4f, 0.4f, 0.4f);
                if (gm.Turn != null)
                {
                    var st = gm.Turn.GetState(p);
                    if (st == UnitState.Acted) { mark = "✓"; markColor = UIStyles.TextDim; }
                    else if (st == UnitState.Moved) { mark = "▶"; markColor = UIStyles.AccentGold; }
                }

                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.marginBottom = 2;

                var markLbl = UIStyles.MakeText(mark, 15, markColor);
                markLbl.style.width = 18;
                markLbl.style.flexShrink = 0;
                row.Add(markLbl);

                var nameLbl = UIStyles.MakeText(p.displayName, 16);
                nameLbl.style.flexGrow = 1;
                nameLbl.style.flexShrink = 1;
                row.Add(nameLbl);

                var statLbl = UIStyles.MakeText($"{atk}  {p.currentHealth}/{p.maxHealth}", 15, hpColor);
                statLbl.style.flexShrink = 0;
                row.Add(statLbl);

                container.Add(row);
            }
        }

        /// <summary>刷新"单位详情 / 战斗预览"面板。</summary>
        void RefreshDetail(GameManager gm)
        {
            if (lblDetail == null) return;

            if (gm.Board == null)
            {
                SetDetail("载入中…", UIStyles.TextDim);
                return;
            }

            // 布阵阶段：先看"点开的棋子"（多半是敌方角色），再看"托盘里挑中的棋子"
            if (gm.IsDeploying)
            {
                var watching = gm.GetInspected();
                if (watching != null) { FillInspectDetail(gm, watching, true); return; }

                var pick = gm.DeployPick;
                if (pick != null) { FillInspectDetail(gm, pick, false); return; }

                SetDetail("布阵：点托盘挑子放下，点棋盘上的棋子查看职业/走法/射程；" +
                          "预算有剩时「征兵 +1」会亮起，可再补兵", UIStyles.TextDim);
                return;
            }

            var sel = gm.GetSelected();
            if (sel == null)
            {
                var inspected = gm.GetInspected();
                if (inspected != null)
                {
                    FillInspectDetail(gm, inspected, true);
                    return;
                }

                SetDetail("选中一个单位查看详情与战斗预览", UIStyles.TextDim);
                return;
            }

            var sb = new StringBuilder();
            var def = sel.characterDef;

            // ① 基础信息（职业写中文：格子上的名字是角色名，看不出棋职）
            string faction = def != null ? UIStyles.FactionName(def.faction) : "";
            sb.AppendLine($"{sel.displayName}　【{PieceInfo.ArchetypeName(sel.archetype)}·{PieceInfo.KindText(sel.archetype)}】　{faction}".TrimEnd());
            sb.AppendLine($"攻 {gm.GetEffectiveAttack(sel)}　移动 {sel.EffectiveMoveRange} 格　血 {sel.currentHealth}/{sel.maxHealth}");
            sb.AppendLine($"攻击距离 {PieceInfo.RangeText(sel.archetype)}　打得到 {gm.GetAttackRangeCells(sel).Count} 格");

            // ② 技能
            if (def != null && !string.IsNullOrEmpty(def.skillName))
            {
                string type = def.skillType == SkillType.Active ? "主动" : "被动";
                sb.AppendLine($"【{def.skillName}】({type})");
                sb.AppendLine(def.skillDescription);
            }

            // ③ 士·近卫状态
            if (sel.archetype == PieceArchetype.Shi && gm.Battle != null)
            {
                bool guard = gm.Battle.IsShiGuardActive(sel);
                sb.AppendLine(guard ? "◆ 近卫激活：与主将同斜线（移+1 攻+1）" : "◇ 近卫未激活");
            }

            // ④ 地形
            if (gm.Map != null)
            {
                var t = gm.Map.GetTerrainDef(sel.coord);
                sb.AppendLine($"地形 {t.type}　防{t.defenseBonus} 闪{t.evadeBonus}% 耗{t.moveCost}");
            }

            // ⑤ 战斗预览
            var targets = gm.GetAttackTargets(sel);
            if (targets.Count > 0)
            {
                sb.AppendLine("— 战斗预览 —");
                int shown = 0;
                foreach (var c in targets)
                {
                    if (shown++ >= 3) { sb.AppendLine("…"); break; }

                    var victim = gm.Board.GetAt(c);
                    if (victim == null) continue;

                    var vTerrain = gm.Map != null ? gm.Map.GetTerrainDef(victim.coord) : null;
                    int defBonus = vTerrain != null ? vTerrain.defenseBonus : 0;
                    int evade = vTerrain != null ? vTerrain.evadeBonus : 0;
                    int dmg = Mathf.Max(1, gm.GetEffectiveAttack(sel) - defBonus);
                    // R6：这一刀能打死 → 可以直接走过去吃掉并占据它的格子（粉色格）
                    string mark = gm.CanDevour(sel, victim) ? "可吃·占位" : "磨血";

                    sb.AppendLine($"→ {victim.displayName} 伤{dmg}({mark})  敌血{victim.currentHealth} 防{defBonus} 闪{evade}%");
                }
            }
            else
            {
                sb.AppendLine("（当前无可攻击目标）");
            }

            SetDetail(sb.ToString(), UIStyles.TextLight, sel);
        }

        /// <summary>
        /// 详情面板有两个实例：正式回合在右栏底部（lblDetail），布阵阶段在托盘下方（lblDeployDetail）。
        /// 同一份文字两边都写，只有当前显示的那个看得见 —— 省得每个调用点都判断阶段。
        /// focus 非空时同步刷新射程图示；传 null 表示这条信息没有对应的棋子，图示一并收起。
        /// </summary>
        void SetDetail(string text, Color color, ChessPiece focus = null)
        {
            if (lblDetail != null)
            {
                lblDetail.text = text;
                lblDetail.style.color = color;
            }
            if (lblDeployDetail != null)
            {
                lblDeployDetail.text = text;
                lblDeployDetail.style.color = color;
            }

            var gm = GetComponent<GameManager>();
            UpdateRangeDiagram(rangeNormal, focus, gm);
            UpdateRangeDiagram(rangeDeploy, focus, gm);
        }

        void UpdateRangeDiagram(RangeDiagram diagram, ChessPiece focus, GameManager gm)
        {
            if (diagram == null) return;
            if (focus == null || gm == null) diagram.Hide();
            else diagram.Show(focus, gm);
        }

        /// <summary>
        /// 刷新"查看单位"面板（只读）：职业、走法、攻击方式、攻击距离、范围格数。
        /// 两个场合都靠它：
        ///   ① 布阵时点棋盘上的敌方棋子 —— 命名角色格子上只写人名，
        ///      不看这块根本不知道它是车还是马、能打多远；
        ///   ② 战斗中点敌方 —— 预判它下一步能走到哪、能打到谁。
        /// onBoard=false 用于托盘里还没上阵的棋子（没有格子，就不算格数）。
        /// </summary>
        void FillInspectDetail(GameManager gm, ChessPiece p, bool onBoard)
        {
            var sb = new StringBuilder();
            var def = p.characterDef;
            string faction = def != null ? UIStyles.FactionName(def.faction) : "";
            string tag = gm.IsDeploying ? (p.camp == Camp.Player ? "布阵·待上阵" : "布阵·查看敌方")
                                        : (p.camp == Camp.Player ? "查看" : "查看敌方");

            sb.AppendLine($"【{tag}】{p.displayName}　{faction}".TrimEnd());
            sb.AppendLine($"职业 {PieceInfo.ArchetypeName(p.archetype)}（{PieceInfo.KindText(p.archetype)}）　"
                          + $"攻 {gm.GetEffectiveAttack(p)}　移动 {p.EffectiveMoveRange} 格　血 {p.currentHealth}/{p.maxHealth}");
            sb.AppendLine($"走法：{PieceInfo.MoveStyle(p.archetype)}");
            sb.AppendLine($"攻击：{PieceInfo.AttackStyle(p.archetype)}");
            sb.AppendLine($"攻击距离 {PieceInfo.RangeText(p.archetype)}");

            if (onBoard && gm.Board != null && gm.Board.IsValid(p.coord))
            {
                sb.AppendLine($"打得到 {gm.GetAttackRangeCells(p).Count} 格　可走到 {gm.GetMoveTargets(p).Count} 格");
            }

            if (def != null && !string.IsNullOrEmpty(def.skillName))
                sb.AppendLine($"【{def.skillName}】{def.skillDescription}");

            if (onBoard && gm.Map != null && gm.Board != null && gm.Board.IsValid(p.coord))
            {
                var t = gm.Map.GetTerrainDef(p.coord);
                sb.AppendLine($"所在 {t.type}　防{t.defenseBonus} 闪{t.evadeBonus}%");
            }

            // 能打到我方谁（布阵阶段我方还没上人，不显示这块）
            if (!onBoard || gm.IsDeploying)
            {
                SetDetail(sb.ToString(), UIStyles.TextLight, p);
                return;
            }

            var targets = gm.GetAttackTargets(p);
            if (targets.Count > 0)
            {
                sb.AppendLine("— 可攻击我方 —");
                int shown = 0;
                foreach (var c in targets)
                {
                    if (shown++ >= 4) { sb.AppendLine("…"); break; }

                    var victim = gm.Board.GetAt(c);
                    if (victim == null) continue;

                    var vTerrain = gm.Map != null ? gm.Map.GetTerrainDef(victim.coord) : null;
                    int defBonus = vTerrain != null ? vTerrain.defenseBonus : 0;
                    int evade = vTerrain != null ? vTerrain.evadeBonus : 0;
                    int dmg = Mathf.Max(1, gm.GetEffectiveAttack(p) - defBonus);
                    string mark = victim.currentHealth <= dmg ? "危险" : "受创";

                    sb.AppendLine($"→ {victim.displayName} 伤{dmg}({mark})  我血{victim.currentHealth} 防{defBonus} 闪{evade}%");
                }
            }
            else
            {
                sb.AppendLine("（当前打不到我方任何单位）");
            }

            SetDetail(sb.ToString(), UIStyles.TextLight, p);
        }

        /// <summary>本关胜利条件文字。</summary>
        string VictoryHint(GameManager gm)
        {
            var lv = RunState.Instance != null ? RunState.Instance.CurrentLevel : null;
            if (lv == null) return "歼灭全部敌军";

            string text = lv.VictoryDescription();

            // 存活/防守类关卡把进度写出来：玩家能看见"还差几回合"，
            // 否则撑满回合前完全没有反馈，很容易以为卡死了。
            if ((lv.victoryType == VictoryType.Defend || lv.victoryType == VictoryType.Survive)
                && lv.turnLimit > 0 && gm != null)
            {
                int done = Mathf.Clamp(gm.turnNumber, 1, lv.turnLimit);
                text += $"（{done}/{lv.turnLimit}）";
            }
            return text;
        }

        void OnEndTurnClicked()
        {
            var gm = GetComponent<GameManager>();
            if (gm != null && gm.phase == TurnPhase.Player)
                gm.EndPlayerPhase();
        }

        /// <summary>点击「重新开始」：本关从布阵重来（不动角色池与关卡进度）。</summary>
        void OnRestartClicked()
        {
            var flow = GameFlowController.Instance;
            if (flow != null) flow.RestartBattle();
            else GetComponent<GameManager>()?.RestartLevel();   // 没有流程控制器时也能单独跑战斗
        }

        /// <summary>点击"待机"：结束该单位本回合行动（放弃攻击）。</summary>
        void OnWaitClicked()
        {
            var gm = GetComponent<GameManager>();
            if (gm != null && gm.phase == TurnPhase.Player)
                gm.PlayerWait();
        }

        /// <summary>点击"发动技能"：对当前选中/待行动的单位释放主动技能。</summary>
        void OnSkillClicked()
        {
            var gm = GetComponent<GameManager>();
            if (gm == null || gm.phase != TurnPhase.Player) return;

            var unit = gm.GetPendingActor() ?? gm.GetSelected();
            if (unit == null) return;

            gm.ActivateSkill(unit);
            RefreshSkillButton(gm);
        }

        /// <summary>按当前选中单位刷新技能按钮的可见性与文案。</summary>
        void RefreshSkillButton(GameManager gm)
        {
            if (skillBtn == null) return;

            if (gm.Board == null || gm.phase != TurnPhase.Player || gm.result != GameResult.None)
            {
                skillBtn.style.display = DisplayStyle.None;
                return;
            }

            var unit = gm.GetPendingActor() ?? gm.GetSelected();
            var def = unit != null ? unit.characterDef : null;

            if (def == null || def.skillType != SkillType.Active || string.IsNullOrEmpty(def.skillName))
            {
                skillBtn.style.display = DisplayStyle.None;
                return;
            }

            bool can = gm.HasActivatableSkill(unit);
            skillBtn.style.display = DisplayStyle.Flex;
            skillBtn.SetEnabled(can);
            skillBtn.text = can ? $"发动「{def.skillName}」✦" : $"「{def.skillName}」(不可用)";
        }

        void ShowResult(GameResult r)
        {
            UpdateUI();
        }
    }
}
