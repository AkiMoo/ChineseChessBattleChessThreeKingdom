using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 菱形羁绊盘 UI（UI Toolkit 实现）。
    ///
    /// 菱形盘采用"中心点 + 坐标偏移"绝对定位：
    ///   UI Toolkit 的 absolute 定位以父容器左上角为原点，
    ///   因此把格子坐标 (col, row) 换算为： left = 中心 + col*间距 - 半格宽。
    ///   连线同理：先算中点，再算角度，用 rotate 旋转。
    ///
    /// 交互：点角色池卡片选中 → 点盘上空格放置；点盘上角色 → 取回池中。
    /// </summary>
    public class DiamondBoardUI : MonoBehaviour
    {
        VisualElement root;
        VisualElement boardRoot;
        VisualElement edgeLayer;
        VisualElement slotLayer;
        VisualElement poolRoot;
        Label infoText;
        Label storyTitle;   // 章回标题（第一回·桃园结义 中平元年 184）
        Label storyText;    // 战前剧情 + 本关目标

        // 格子坐标 → 格子元素
        readonly Dictionary<Coord, VisualElement> slotViews = new Dictionary<Coord, VisualElement>();
        readonly Dictionary<Coord, Label> slotLabels = new Dictionary<Coord, Label>();
        // 连线：相邻格子对 → 连线元素
        readonly List<(VisualElement ve, Coord a, Coord b)> edgeViews = new List<(VisualElement, Coord, Coord)>();

        CharacterDefinition selectedFromPool;
        Coord? hoveredSlot;

        const float SlotSize  = 92f;
        const float SlotGap   = 108f;   // 格子中心间距
        const float EdgeWidth = 8f;     // 连线粗细
        const float BoardSize = 640f;   // 盘容器边长

        // ===== 配色 =====
        static readonly Color EdgeIdle     = new Color(0.30f, 0.30f, 0.38f, 0.75f);
        static readonly Color EdgeOccupied = new Color(0.55f, 0.55f, 0.65f, 0.85f);
        static readonly Color EdgeActive   = new Color(1.00f, 0.82f, 0.30f, 1.00f);
        static readonly Color EdgeHover    = new Color(0.45f, 0.90f, 1.00f, 1.00f);
        static readonly Color EdgeDim      = new Color(0.18f, 0.18f, 0.22f, 0.35f);
        static readonly Color SlotEmpty    = new Color(0.20f, 0.20f, 0.26f, 0.90f);
        static readonly Color SlotCenter   = new Color(0.85f, 0.65f, 0.25f, 0.90f);

        // 记录"构建完成前收到过 Refresh 请求"，构建后补一次
        bool refreshPending;
        bool built;

        void Awake()
        {
            UIRoot.BuildWhenReady(this, 25, rootVe =>
            {
                root = rootVe;
                BuildUI(rootVe);
                built = true;

                // 若在构建完成前就被要求刷新，这里补上
                if (refreshPending)
                {
                    refreshPending = false;
                    Refresh();
                }
            });
        }

        void OnEnable()
        {
            // GameObject 被 GameFlowController 重新激活时，UIDocument 可能重建了
            // rootVisualElement，导致之前构建的 UI 树丢失。这里检测并重建。
            if (!built) return;

            var doc = GetComponent<UnityEngine.UIElements.UIDocument>();
            if (doc == null) return;

            var current = doc.rootVisualElement;
            if (current == null || current.childCount == 0)
            {
                built = false;
                root = null;
                boardRoot = null;
                slotViews.Clear();
                slotLabels.Clear();
                edgeViews.Clear();
                Awake();
            }
        }

        void BuildUI(VisualElement rootVe)
        {
            rootVe.Add(UIStyles.MakeOverlay(new Color(0.07f, 0.07f, 0.10f, 0.98f)));

            var content = new VisualElement();
            content.Stretch();
            content.style.flexDirection = FlexDirection.Column;
            content.style.alignItems = Align.Center;
            rootVe.Add(content);

            content.Add(UIStyles.MakePageTitle("羁绊盘 — 摆阵"));

            // ===== 章回：这一仗在《三国演义》的哪一段、为何而打 =====
            storyTitle = UIStyles.MakeText("", 18, UIStyles.AccentGold);
            storyTitle.style.unityTextAlign = TextAnchor.MiddleCenter;
            storyTitle.style.marginBottom = 2;
            content.Add(storyTitle);

            storyText = UIStyles.MakeText("", 14, UIStyles.TextDim);
            storyText.style.unityTextAlign = TextAnchor.MiddleCenter;
            storyText.style.whiteSpace = WhiteSpace.Normal;
            storyText.style.maxWidth = 980;
            storyText.style.marginBottom = 4;
            content.Add(storyText);

            infoText = UIStyles.MakeText("", 17, new Color(0.85f, 0.85f, 0.85f));
            infoText.style.unityTextAlign = TextAnchor.MiddleCenter;
            infoText.style.marginBottom = 6;
            content.Add(infoText);

            // ===== 菱形盘 =====
            boardRoot = new VisualElement();
            boardRoot.style.width = BoardSize;
            boardRoot.style.height = BoardSize;
            boardRoot.style.marginTop = 4;
            boardRoot.style.marginBottom = 8;
            // 定位参照：子元素用 absolute 相对本容器
            boardRoot.style.position = Position.Relative;
            content.Add(boardRoot);

            // 连线层（在格子层之下）
            edgeLayer = new VisualElement();
            edgeLayer.Stretch();
            edgeLayer.pickingMode = PickingMode.Ignore;   // 不拦截点击
            boardRoot.Add(edgeLayer);

            // 格子层
            slotLayer = new VisualElement();
            slotLayer.Stretch();
            slotLayer.pickingMode = PickingMode.Ignore;
            boardRoot.Add(slotLayer);

            // ===== 角色池 =====
            content.Add(UIStyles.MakeText("角色池（点击选中 → 点击盘上空格放置）", 15,
                new Color(0.6f, 0.6f, 0.6f)));

            poolRoot = new VisualElement();
            poolRoot.style.flexDirection = FlexDirection.Row;
            poolRoot.style.flexWrap = Wrap.Wrap;
            poolRoot.style.justifyContent = Justify.Center;
            poolRoot.style.maxWidth = 1100;
            poolRoot.style.marginTop = 6;
            poolRoot.style.marginBottom = 10;
            content.Add(poolRoot);

            // ===== 开始战斗按钮 =====
            var confirmBtn = UIStyles.MakeButton("开始战斗", OnConfirm);
            confirmBtn.style.width = 260;
            content.Add(confirmBtn);
        }

        /// <summary>
        /// 刷新菱形盘与角色池（进入布阵时调用）。
        /// 若 UI 尚未构建完成（BuildWhenReady 仍在重试），先挂起，构建后自动补刷。
        /// </summary>
        public void Refresh()
        {
            if (boardRoot == null)
            {
                refreshPending = true;
                return;
            }

            BuildBoardSlots();
            RefreshSlots();
            RefreshEdges();
            RefreshPool();
            UpdateStory();
            UpdateInfo();
        }

        /// <summary>
        /// 刷新章回剧情。没有故事线时（如群雄/吴/魏暂未编写）清空这行，
        /// 界面回落到只有"羁绊盘 — 摆阵"的旧样子。
        /// </summary>
        void UpdateStory()
        {
            if (storyTitle == null || storyText == null) return;

            var run = RunState.Instance;
            var ch = run != null ? run.CurrentChapter : null;

            if (ch == null)
            {
                storyTitle.text = "";
                storyText.text = "";
                return;
            }

            storyTitle.text = ch.FullTitle;

            var sb = new System.Text.StringBuilder();
            sb.Append(ch.scene);

            if (ch.level != null)
            {
                sb.Append("\n目标：").Append(ch.level.VictoryDescription());
                if (!string.IsNullOrEmpty(ch.enemyLeader))
                    sb.Append("　│　敌方主将：").Append(ch.enemyLeader);
            }

            storyText.text = sb.ToString();
        }

        // ===== 菱形盘构建 =====

        void BuildBoardSlots()
        {
            if (slotViews.Count > 0) return;   // 只建一次

            BuildEdges();

            foreach (var slot in DiamondBoard.AllSlots)
            {
                bool isCenter = DiamondBoard.IsCenter(slot);

                var ve = new VisualElement();
                ve.style.position = Position.Absolute;
                ve.style.width = SlotSize;
                ve.style.height = SlotSize;
                ve.style.backgroundColor = isCenter ? SlotCenter : SlotEmpty;
                ve.SetRadius(10);
                ve.style.unityTextAlign = TextAnchor.MiddleCenter;
                ve.style.justifyContent = Justify.Center;
                ve.style.alignItems = Align.Center;

                // 坐标换算：盘中心 + col/row 偏移
                ve.style.left = BoardSize * 0.5f + slot.col * SlotGap - SlotSize * 0.5f;
                ve.style.top  = BoardSize * 0.5f + slot.row * SlotGap - SlotSize * 0.5f;

                // 中心格固定显示主君，且不可点击
                var label = UIStyles.MakeText(isCenter ? "主君" : "", 15,
                    isCenter ? Color.black : Color.white);
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.whiteSpace = WhiteSpace.Normal;
                ve.Add(label);

                if (!isCenter)
                {
                    var captured = slot;
                    ve.RegisterCallback<ClickEvent>(_ => OnSlotClicked(captured));

                    // 悬停高亮：亮起该格及其相邻连线
                    ve.RegisterCallback<MouseEnterEvent>(_ => SetHover(captured));
                    ve.RegisterCallback<MouseLeaveEvent>(_ => ClearHover(captured));
                }

                slotLayer.Add(ve);
                slotViews[slot] = ve;
                slotLabels[slot] = label;
            }
        }

        /// <summary>绘制所有相邻格子之间的连线（曼哈顿距离 1）。</summary>
        void BuildEdges()
        {
            var slots = DiamondBoard.AllSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                for (int j = i + 1; j < slots.Count; j++)
                {
                    var a = slots[i];
                    var b = slots[j];
                    if (!DiamondBoard.IsAdjacent(a, b)) continue;

                    var ve = new VisualElement();
                    ve.style.position = Position.Absolute;
                    ve.style.width = SlotGap;      // 长度 = 间距
                    ve.style.height = EdgeWidth;
                    ve.style.backgroundColor = EdgeIdle;
                    ve.SetRadius(EdgeWidth * 0.5f);
                    ve.pickingMode = PickingMode.Ignore;

                    // 盘上坐标（中心为原点）
                    Vector2 pa = new Vector2(a.col * SlotGap, a.row * SlotGap);
                    Vector2 pb = new Vector2(b.col * SlotGap, b.row * SlotGap);
                    Vector2 mid = (pa + pb) * 0.5f;

                    // 角度：从 a 指向 b
                    float angle = Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg;

                    // 定位：中点 - 半宽/半高（转成左上角坐标）
                    // UI Toolkit 的 rotate 以元素中心为轴，所以先按中心定位
                    ve.style.left = BoardSize * 0.5f + mid.x - SlotGap * 0.5f;
                    ve.style.top  = BoardSize * 0.5f + mid.y - EdgeWidth * 0.5f;
                    ve.style.rotate = new Rotate(Angle.Degrees(angle));

                    edgeLayer.Add(ve);
                    edgeViews.Add((ve, a, b));
                }
            }
        }

        // ===== 悬停 =====

        void SetHover(Coord slot)
        {
            hoveredSlot = slot;
            ApplyHoverVisual();
        }

        void ClearHover(Coord slot)
        {
            if (hoveredSlot.HasValue && hoveredSlot.Value == slot)
            {
                hoveredSlot = null;
                ApplyHoverVisual();
            }
        }

        void ApplyHoverVisual()
        {
            bool hovering = hoveredSlot.HasValue;

            foreach (var (ve, a, b) in edgeViews)
            {
                if (ve == null) continue;

                if (!hovering)
                {
                    ApplyEdgeBaseColor(ve, a, b);
                }
                else
                {
                    var h = hoveredSlot.Value;
                    ve.style.backgroundColor = (a == h || b == h) ? EdgeHover : EdgeDim;
                }
            }

            // 悬停格放大
            foreach (var kv in slotViews)
            {
                var ve = kv.Value;
                if (ve == null) continue;
                bool isHovered = hovering && kv.Key == hoveredSlot.Value;
                ve.style.scale = isHovered ? new Scale(new Vector3(1.12f, 1.12f, 1f)) : new Scale(Vector3.one);
            }
        }

        void ApplyEdgeBaseColor(VisualElement ve, Coord a, Coord b)
        {
            var run = RunState.Instance;
            var diamond = run != null ? run.diamond : null;
            if (diamond == null) { ve.style.backgroundColor = EdgeIdle; return; }

            var da = diamond.GetAt(a);
            var db = diamond.GetAt(b);
            if (da == null || db == null) { ve.style.backgroundColor = EdgeIdle; return; }

            var activeMembers = ActiveMemberSet();
            bool inSynergy = activeMembers.Contains(da) && activeMembers.Contains(db);
            ve.style.backgroundColor = inSynergy ? EdgeActive : EdgeOccupied;
        }

        HashSet<CharacterDefinition> ActiveMemberSet()
        {
            var set = new HashSet<CharacterDefinition>();
            var gm = GameManager.Instance;
            if (gm != null && gm.Synergies != null)
                foreach (var kv in gm.Synergies.Active)
                    foreach (var m in kv.Value) set.Add(m);
            return set;
        }

        void RefreshEdges()
        {
            if (hoveredSlot.HasValue) { ApplyHoverVisual(); return; }
            foreach (var (ve, a, b) in edgeViews)
                if (ve != null) ApplyEdgeBaseColor(ve, a, b);
        }

        // ===== 刷新格子与角色池 =====

        void RefreshSlots()
        {
            var run = RunState.Instance;
            var diamond = run != null ? run.diamond : null;

            foreach (var kv in slotViews)
            {
                var slot = kv.Key;
                var ve = kv.Value;
                var label = slotLabels[slot];

                if (DiamondBoard.IsCenter(slot))
                {
                    label.text = diamond != null && diamond.Lord != null ? diamond.Lord.displayName : "主君";
                    continue;
                }

                var def = diamond != null ? diamond.GetAt(slot) : null;
                if (def != null)
                {
                    label.text = $"{def.displayName}\n{UIStyles.ArchetypeName(def.archetype)}";
                    var fc = UIStyles.FactionColor(def.faction);
                    ve.style.backgroundColor = new Color(fc.r * 0.8f, fc.g * 0.8f, fc.b * 0.8f, 0.9f);
                }
                else
                {
                    label.text = "";
                    ve.style.backgroundColor = SlotEmpty;
                }
            }
        }

        void RefreshPool()
        {
            if (poolRoot == null) return;
            poolRoot.Clear();

            var run = RunState.Instance;
            if (run == null) return;

            var onBoard = new HashSet<CharacterDefinition>();
            foreach (var kv in run.diamond.Placements) onBoard.Add(kv.Value);

            var available = new List<CharacterDefinition>();
            foreach (var e in run.roster.Entries)
                if (!onBoard.Contains(e.def)) available.Add(e.def);

            if (available.Count == 0)
            {
                poolRoot.Add(UIStyles.MakeText("（所有角色都已上盘）", 16, Color.gray));
                return;
            }

            foreach (var def in available)
            {
                var captured = def;
                bool sel = selectedFromPool == def;

                var card = new VisualElement();
                card.style.width = 100;
                card.style.height = 84;
                card.style.marginTop = 5; card.style.marginBottom = 5;
                card.style.marginLeft = 5; card.style.marginRight = 5;
                card.SetRadius(8);
                card.style.justifyContent = Justify.Center;
                card.style.alignItems = Align.Center;

                var fc = UIStyles.FactionColor(def.faction);
                card.style.backgroundColor = sel
                    ? new Color(0.35f, 0.55f, 0.35f)
                    : new Color(fc.r * 0.7f, fc.g * 0.7f, fc.b * 0.7f, 0.9f);

                var lbl = UIStyles.MakeText($"{def.displayName}\n{UIStyles.ArchetypeName(def.archetype)}", 15);
                lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
                lbl.style.whiteSpace = WhiteSpace.Normal;
                card.Add(lbl);

                card.RegisterCallback<ClickEvent>(_ => OnPoolCardClicked(captured));
                card.RegisterCallback<MouseEnterEvent>(_ =>
                    card.style.backgroundColor = sel ? new Color(0.40f, 0.62f, 0.40f) : new Color(0.36f, 0.36f, 0.44f));
                card.RegisterCallback<MouseLeaveEvent>(_ =>
                    card.style.backgroundColor = sel
                        ? new Color(0.35f, 0.55f, 0.35f)
                        : new Color(fc.r * 0.7f, fc.g * 0.7f, fc.b * 0.7f, 0.9f));

                poolRoot.Add(card);
            }
        }

        // ===== 交互 =====

        void OnPoolCardClicked(CharacterDefinition def)
        {
            selectedFromPool = (selectedFromPool == def) ? null : def;
            RefreshPool();
            UpdateInfo();
        }

        void OnSlotClicked(Coord slot)
        {
            if (DiamondBoard.IsCenter(slot)) return;

            var run = RunState.Instance;
            if (run == null) return;

            var occupant = run.diamond.GetAt(slot);

            if (occupant != null)
            {
                run.diamond.Remove(slot);
                Debug.Log($"[羁绊盘] 取下 {occupant.displayName}");
            }
            else if (selectedFromPool != null)
            {
                run.diamond.Place(slot, selectedFromPool);
                Debug.Log($"[羁绊盘] 放置 {selectedFromPool.displayName} 于 ({slot.col},{slot.row})");
                selectedFromPool = null;
            }

            ReevaluateSynergies();
            RefreshSlots();
            RefreshEdges();
            RefreshPool();
            UpdateInfo();
        }

        void ReevaluateSynergies()
        {
            var gm = GameManager.Instance;
            var run = RunState.Instance;
            if (gm != null && run != null && gm.Synergies != null)
                gm.Synergies.Reevaluate(run.diamond, gm);
        }

        void UpdateInfo()
        {
            if (infoText == null) return;
            var run = RunState.Instance;
            if (run == null) { infoText.text = ""; return; }

            var active = GameManager.Instance != null ? GameManager.Instance.Synergies.Active : null;
            string synText = "";
            if (active != null && active.Count > 0)
            {
                var names = new List<string>();
                foreach (var kv in active) names.Add(kv.Key.synergyName);
                synText = "　激活羁绊：" + string.Join("、", names);
            }

            infoText.text = $"盘上角色 {run.diamond.Count} 个" + synText;
        }

        void OnConfirm()
        {
            var run = RunState.Instance;
            if (run == null || run.diamond.Count == 0)
            {
                Debug.Log("[羁绊盘] 请至少放置 1 个角色");
                if (infoText != null)
                {
                    infoText.text = "请至少放置 1 个角色再开始战斗";
                    infoText.style.color = UIStyles.AccentRed;
                }
                return;
            }

            var deployment = new List<CharacterDefinition>();
            foreach (var kv in run.diamond.Placements) deployment.Add(kv.Value);
            run.currentDeployment = deployment;

            Debug.Log($"[羁绊盘] 确认上阵 {deployment.Count} 个角色");
            GameFlowController.Instance?.EnterBattle();
        }
    }
}
