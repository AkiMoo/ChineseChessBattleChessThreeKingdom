using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WuxiaChess.Whitebox.UI
{
    /// <summary>
    /// UI Toolkit 全局根节点。
    ///
    /// 为什么需要它：
    ///   UI Toolkit 的每个 UIDocument 都需要 PanelSettings 资源，且运行时创建
    ///   PanelSettings 必须在首次使用前 ScriptableObject.CreateInstance。
    ///   本项目是"纯代码搭建、无预制体"风格，因此在这里集中创建一个共享的
    ///   PanelSettings 与 Panel，供四个面板（主君选择/羁绊盘/战斗HUD/奖励）复用。
    ///
    /// 层级约定（sortingOrder）：
    ///   10 战斗 HUD
    ///   25 羁绊盘
    ///   30 奖励
    ///   40 主君选择
    /// </summary>
    public static class UIRoot
    {
        static PanelSettings s_panelSettings;

        /// <summary>获取（必要时创建）共享 PanelSettings。</summary>
        public static PanelSettings GetPanelSettings()
        {
            if (s_panelSettings != null) return s_panelSettings;

            // 优先加载项目内固化的 PanelSettings 资源（含 themeStyleSheet，
            // 由 Tools → 生成 UI Toolkit 资源 生成）。
            s_panelSettings = Resources.Load<PanelSettings>("PanelSettings");

            if (s_panelSettings != null) return s_panelSettings;

            // 兜底：运行时创建（themeStyleSheet 为空，UI 仍能显示但无主题样式）
            Debug.LogWarning("[UIRoot] 未找到 Resources/PanelSettings.asset，" +
                             "将使用运行时创建的默认设置。建议执行菜单 Tools → 生成 UI Toolkit 资源。");

            s_panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            s_panelSettings.name = "RuntimePanelSettings";

            // 按屏幕尺寸等比缩放，参考分辨率 1920×1080（与旧 uGUI CanvasScaler 一致）
            s_panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            s_panelSettings.referenceResolution = new Vector2Int(1920, 1080);
            s_panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            s_panelSettings.match = 0.5f;

            // 允许 UI 接收输入
            s_panelSettings.sortingOrder = 0;

            return s_panelSettings;
        }

        /// <summary>
        /// 为一个 GameObject 挂上 UIDocument 并返回其根 VisualElement。
        /// 会自动创建 panel、设置字体、挂载基础样式类。
        ///
        /// 注意：UIDocument 的 rootVisualElement 在 Awake 阶段可能尚未创建，
        /// 因此调用方应使用 <see cref="AttachDeferred"/> 或在 OnEnable 之后调用。
        /// </summary>
        public static VisualElement Attach(GameObject host, int sortingOrder, string rootClass = null)
        {
            var doc = host.GetComponent<UIDocument>();
            if (doc == null) doc = host.AddComponent<UIDocument>();

            var ps = GetPanelSettings();
            doc.panelSettings = ps;
            doc.sortingOrder = sortingOrder;

            var root = doc.rootVisualElement;
            if (root == null) return null;   // 调用方需稍后重试

            // 让该面板的根节点铺满屏幕
            root.style.position = Position.Absolute;
            root.style.left = 0;
            root.style.top = 0;
            root.style.right = 0;
            root.style.bottom = 0;

            // 统一中文字体
            UIFonts.Apply(root);

            if (!string.IsNullOrEmpty(rootClass))
                root.AddToClassList(rootClass);

            return root;
        }

        /// <summary>
        /// 显示/隐藏一个 UI Toolkit 面板。
        ///
        /// 用 display 切换而不是 SetActive(false)：
        /// UIDocument 在宿主 GameObject 被禁用时会销毁整个 panel 与已构建的 UI 树，
        /// 再次激活必须从头重建（先 Clear 再 BuildUI），中间有一帧空屏 ——
        /// 表现就是切界面时"闪一下"，重建若失败还会永久空白。
        /// 只切 display 则 panel 与 UI 树始终存活，切换零重建。
        ///
        /// 注意：含 3D 内容（棋盘/相机）的面板仍需真正 SetActive 开关。
        /// </summary>
        public static void SetVisible(GameObject host, bool visible)
        {
            if (host == null) return;

            var doc = host.GetComponent<UIDocument>();
            if (doc == null)
            {
                host.SetActive(visible);   // 非 UI Toolkit 面板，退回整体开关
                return;
            }

            // 面板必须保持激活，UIDocument 才有 panel 可用
            if (visible && !host.activeSelf) host.SetActive(true);

            // 记住"期望的可见性"：rootVisualElement 还没就绪时（开局头几帧），
            // 由构建逻辑在构建完成后按这个期望值应用，不能用 SetActive(false)
            // 代替 —— 那会中断 UIDocument 的构建。
            s_want[doc] = visible;

            var root = doc.rootVisualElement;
            if (root != null) ApplyVisibility(root, visible);
        }

        static void ApplyVisibility(VisualElement root, bool visible)
        {
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible) root.style.visibility = Visibility.Visible;
        }

        /// <summary>各 UIDocument 期望的可见性（构建完成后据此应用）</summary>
        static readonly Dictionary<UIDocument, bool> s_want = new Dictionary<UIDocument, bool>();

        /// <summary>
        /// 延迟到 rootVisualElement 可用后再执行构建。
        ///
        /// 背景：UIDocument 的 rootVisualElement 在 Awake 阶段常为 null
        /// （Unity 在 OnEnable/首次布局后才创建）。若在 Awake 里直接建 UI 会拿到 null。
        /// 本方法会在同一帧末尾或下一帧重试，直到成功或超过重试上限。
        /// </summary>
        public static void BuildWhenReady(MonoBehaviour host, int sortingOrder,
            System.Action<VisualElement> build, int maxRetries = 60)
        {
            var doc = host.GetComponent<UIDocument>();
            if (doc == null) doc = host.gameObject.AddComponent<UIDocument>();
            doc.panelSettings = GetPanelSettings();
            doc.sortingOrder = sortingOrder;

            int attempts = 0;
            void TryBuild()
            {
                if (host == null) return;

                var root = doc.rootVisualElement;
                if (root == null)
                {
                    if (++attempts > maxRetries)
                    {
                        Debug.LogError($"[UIRoot] {host.GetType().Name} 的 rootVisualElement 迟迟不可用，放弃构建");
                        return;
                    }
                    // 下一帧重试
                    Runner.StartCoroutine(RetryNextFrame(TryBuild));
                    return;
                }

                // 若已有内容（例如 OnEnable 触发的重复构建），先清空，避免叠加。
                if (root.childCount > 0)
                {
                    // 重建会让整块 panel 清空一帧 → 玩家看到"闪一下"，这里留下现场。
                    Debug.LogWarning($"[UIRoot] {host.GetType().Name} 重复构建（清空 {root.childCount} 个子元素）"
                        + $"\n{new System.Diagnostics.StackTrace(true)}");
                    root.Clear();
                }

                // 铺满屏幕
                root.style.position = Position.Absolute;
                root.style.left = 0; root.style.top = 0;
                root.style.right = 0; root.style.bottom = 0;

                // 根节点可能被上一次的生命周期改成隐藏（例如某些面板在自己关闭时
                // 设了 display = None），重建时必须复位，否则重建完依旧是空屏。
                root.style.display = DisplayStyle.Flex;
                root.style.visibility = Visibility.Visible;
                root.style.opacity = 1f;

                // 注意顺序：必须先 build 出所有子元素，再递归注入字体。
                // UI Toolkit 的 unityFont 不继承，且 AttachToPanelEvent 不会对
                // 已挂载的元素触发，所以只能在构建完成后整体遍历一次。
                build?.Invoke(root);
                UIFonts.Apply(root);

                // 构建前若已经要求过隐藏（开局只显示当前阶段面板），这里补上；
                // 否则上面强制 display=Flex 会把本应隐藏的面板重新显示出来。
                if (s_want.TryGetValue(doc, out bool want)) ApplyVisibility(root, want);

                Debug.Log($"[UIRoot] {host.GetType().Name} 构建完成（排序 {sortingOrder}，重试 {attempts} 次）");
            }

            // 注意：重试协程必须跑在"永不失活"的中枢对象上。
            // 若用 host.StartCoroutine，当宿主所在 GameObject 被 SetActive(false)
            // （例如 GameFlowController 切阶段时关闭了未激活的面板），协程会抛
            // "Coroutine couldn't be started because the game object is inactive"，
            // 重试链断裂，UI 永远建不出来。
            Runner.StartCoroutine(RetryNextFrame(TryBuild));
        }

        static System.Collections.IEnumerator RetryNextFrame(System.Action action)
        {
            yield return null;
            action?.Invoke();
        }

        // ===== 常驻协程执行器 =====
        // 一个隐藏的、DontDestroyOnLoad 的 GameObject，专门用来跑重试协程，
        // 保证任何面板被 SetActive(false) 时协程依然存活。
        static CoroutineRunner s_runner;

        static CoroutineRunner Runner
        {
            get
            {
                if (s_runner != null) return s_runner;

                var go = new GameObject("[UIRoot.Runner]");
                go.hideFlags = HideFlags.HideAndDontSave;
                Object.DontDestroyOnLoad(go);
                s_runner = go.AddComponent<CoroutineRunner>();
                return s_runner;
            }
        }

        class CoroutineRunner : MonoBehaviour { }
    }
}
