using UnityEngine;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 棋盘相机适配器：默认按"一格约 targetCellPixels 像素"取景，滚轮缩放 + 鼠标全方位拖动。
    ///
    /// 规则：
    ///   ① 默认取景按"一格 targetCellPixels 像素"算，**不再受侧栏宽度限制** ——
    ///      棋盘可以比屏幕大（后期关卡做大棋盘），靠滚轮/拖动看其它部分；
    ///   ② 滚轮缩放：上滚拉近（最多一格 maxCellPixels 像素，看清攻击/血量），
    ///      下拨拉远（最多到整盘），缩放以光标为锚点；
    ///   ③ 鼠标按住拖动可任意方向平移，但有边界：棋盘不会被拖出屏幕 ——
    ///      棋盘小于屏幕时整块留在屏幕里，棋盘大于屏幕时屏幕始终被棋盘填满（不露底）；
    ///   ④ Tab 一键在"默认取景 / 整盘视角"之间切换，并把镜头拉回原位。
    ///
    /// 纵向还会自动跟随焦点（查看中的敌人 → 选中单位 → 待行动单位）；横向只由玩家拖动决定。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BoardCameraFitter : MonoBehaviour
    {
        [Header("UI 侧栏占屏比例（与 GameUI 保持一致）")]
        [Tooltip("左侧栏宽度占屏幕比例（GameUI 左栏 17%，含外边距）")]
        public float leftMarginRatio = 0.185f;
        [Tooltip("右侧栏宽度占屏幕比例（GameUI 右栏 20%，含外边距）")]
        public float rightMarginRatio = 0.21f;
        [Tooltip("底部提示条高度占屏幕比例")]
        public float bottomMarginRatio = 0.08f;

        [Header("留白")]
        [Tooltip("棋盘上下额外留白（世界单位）")]
        public float padding = 0.8f;
        [Tooltip("棋盘左右额外留白（世界单位，太大棋盘就显小）")]
        public float horizontalPadding = 0.15f;

        [Header("缩放（滚轮）")]
        [Tooltip("默认取景：一格在屏幕上大约占多少像素；越大默认越放大")]
        public float targetCellPixels = 120f;
        [Tooltip("滚轮拉近后，一格最多占多少像素（越大能放得越近）")]
        public float maxCellPixels = 240f;
        [Tooltip("滚轮每格的缩放倍率（0.85 ≈ 每格缩放 15%）")]
        public float wheelZoomStep = 0.85f;
        [Tooltip("允许滚轮缩放棋盘")]
        public bool allowWheelZoom = true;
        [Tooltip("相对整盘取景的最大默认放大倍数（默认取景不会比这更近）")]
        public float maxZoom = 2.5f;
        [Tooltip("镜头跟随焦点（选中/查看/待行动单位）的平滑速度，0 = 硬切")]
        public float followSpeed = 7f;
        [Tooltip("拉远/拉近的平滑速度（滚轮/Tab 都用它做缓动）")]
        public float zoomSpeed = 12f;
        [Tooltip("允许按住鼠标拖动平移棋盘（左键按住拖动）")]
        public bool allowDrag = true;
        [Tooltip("拖动多少像素后才算“拖镜头”（低于此值仍算点击选中）")]
        public float dragThresholdPixels = 8f;
        [Tooltip("平移边界余量（世界单位）：0 = 棋盘贴到屏幕边缘就停（不露底）；正数 = 再多留空隙；负数 = 允许拖出一点露底")]
        public float panMargin = 0f;
        [Tooltip("开局是否直接看整盘（Tab 可切换）")]
        public bool startOverview;

        Camera cam;
        int lastScreenW, lastScreenH;
        int lastCols, lastRows;

        // 整盘刚好装下所需的 orthographicSize
        float fullSize = 7.5f;

        // 当前取景中心（世界坐标，不含 UI 偏移）；0 = 棋盘居中
        Vector2 center;
        bool hasCenter;

        // 玩家用滚轮指定的目标 orthographicSize（<=0 = 跟随默认取景）
        float sizeTarget;
        // 平滑后的实际 orthographicSize
        float sizeCurrent;

        // 焦点缓存：焦点换人时恢复自动跟随
        ChessPiece focusCache;

        // 拖动平移
        bool userPanned;
        bool pressing;          // 鼠标按下（还没判定是点击还是拖拽）
        bool dragging;          // 已判定为拖拽
        Vector2 dragStartMouse;
        Vector2 dragStartCenter;

        /// <summary>本帧是否正在拖镜头：格子点击用它判断"这次按下是拖拽，不是选中"。</summary>
        public static bool IsPanning { get; private set; }

        /// <summary>当前场景里的相机适配器（格子点击要读拖动阈值）。</summary>
        public static BoardCameraFitter Instance { get; private set; }

        // 上一次计算出的有效取景，用于异常时自愈
        Vector3 lastGoodPos;
        float lastGoodSize;
        bool hasGood;

        void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            if (cam.orthographicSize > 0.5f && cam.orthographicSize < 60f)
            {
                lastGoodSize = cam.orthographicSize;
                lastGoodPos = cam.transform.position;
                hasGood = true;
            }
        }

        void LateUpdate()
        {
            GuardAgainstBadCamera();

            // 分辨率变化 → 重算
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
                Fit();

            // 棋盘尺寸变化（换关卡）→ 重算
            var board = GameManager.Instance != null ? GameManager.Instance.Board : null;
            if (board != null && (board.Cols != lastCols || board.Rows != lastRows))
                Fit();

            // Tab：一键在"默认取景 / 整盘视角"之间切换，同时把拖歪的镜头拉回原位
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                bool atFull = sizeTarget > 0.5f && sizeTarget >= fullSize * 0.98f;
                sizeTarget = atFull ? 0f : fullSize;   // 0 = 回到默认取景（按每格像素算）
                center = Vector2.zero;
                userPanned = false;
            }

            HandleWheelZoom();
            HandleDrag();
            ApplyFraming();
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            IsPanning = false;
            pressing = false;
            dragging = false;
        }

        /// <summary>
        /// 相机自愈：orthographicSize 变成 NaN/Infinity/0，或坐标变成 NaN 时，
        /// 画面会整屏变黑（所有精灵被压成一个点或坐标系失效）。
        /// 这里检测到异常就恢复上一次的正常取景，并打日志留下现场。
        /// </summary>
        void GuardAgainstBadCamera()
        {
            if (cam == null) return;

            float size = cam.orthographicSize;
            var pos = cam.transform.position;

            bool badSize = !IsFinite(size) || size < 0.5f || size > 60f;
            bool badPos = !IsFinite(pos.x) || !IsFinite(pos.y);

            if (!badSize && !badPos) return;

            Debug.LogWarning($"[相机] 取景异常 size={size} pos={pos}，已自动修复");

            if (hasGood)
            {
                cam.orthographicSize = lastGoodSize;
                cam.transform.position = lastGoodPos;
            }
            else
            {
                cam.orthographicSize = 7.5f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                lastGoodSize = 7.5f;
                lastGoodPos = cam.transform.position;
                hasGood = true;
            }
        }

        static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        /// <summary>按当前棋盘与 UI 占位重新计算相机视野。</summary>
        public void Fit()
        {
            var board = GameManager.Instance != null ? GameManager.Instance.Board : null;
            if (board == null || cam == null) return;

            // 屏幕尺寸为 0（失焦/最小化）时算出来的 size 会是 Infinity，
            // 直接跳过，保持在上一帧的有效取景。
            if (Screen.width <= 0 || Screen.height <= 0) return;

            lastScreenW = Screen.width;
            lastScreenH = Screen.height;
            lastCols = board.Cols;
            lastRows = board.Rows;

            // 棋盘世界尺寸（与 BoardRenderer.cellSize 对齐）
            float cell = BoardRenderer.Instance != null ? BoardRenderer.Instance.cellSize : 1.2f;
            if (!IsFinite(cell) || cell <= 0.01f) cell = 1.2f;
            float boardW = board.Cols * cell;
            float boardH = board.Rows * cell;

            // 可视区（去掉侧栏后的比例）
            float viewW = Mathf.Clamp01(1f - leftMarginRatio - rightMarginRatio);
            float viewH = Mathf.Clamp01(1f - bottomMarginRatio);

            // 屏幕宽高比
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);

            // ① 先按"高度刚好装下棋盘"求 size
            float sizeForHeight = (boardH + padding * 2f) * 0.5f / Mathf.Max(0.05f, viewH);

            // ② 再按"可视区宽度刚好装下棋盘"求 size
            //    可视区宽度（世界单位）= 2 * size * aspect * viewW
            //    → size = boardW / (2 * aspect * viewW)
            float sizeForWidth = (boardW + horizontalPadding * 2f) / (2f * screenAspect * Mathf.Max(0.05f, viewW));

            // 取较大者，保证两个方向都装得下；再夹到合理区间，
            // 避免极端宽高比算出 Infinity/0 把整个画面缩没。
            float targetSize = Mathf.Max(sizeForHeight, sizeForWidth);
            if (!IsFinite(targetSize)) return;
            fullSize = Mathf.Clamp(targetSize, 1.5f, 40f);

            // 换关/换分辨率：默认看棋盘正中；布阵阶段改为看"我方布阵区"，
            // 否则放大后可能一开局就看不到自己的待放格子。
            center = Vector2.zero;
            if (GameManager.Instance != null && GameManager.Instance.IsDeploying
                && BoardRenderer.Instance != null)
            {
                Vector2 sum = Vector2.zero;
                int n = 0;
                for (int c = 0; c < board.Cols; c++)
                    for (int r = 0; r < board.Rows; r++)
                    {
                        var coord = new Coord(c, r);
                        if (!GameManager.Instance.IsDeployCell(coord)) continue;
                        sum += (Vector2)BoardRenderer.Instance.CellToWorld(coord);
                        n++;
                    }
                if (n > 0) center = sum / n;
            }
            center.x = 0f;          // 换关 → 横向回到居中（玩家之后可以自己左右拖）
            hasCenter = true;
            dragging = false;
            userPanned = false;
            sizeCurrent = 0f;       // 换关/换分辨率 → 取景直接跳到位，不做平滑
            sizeTarget = startOverview ? fullSize : 0f;   // 滚轮缩放也回到默认

            ApplyFraming();
        }

        /// <summary>
        /// 滚轮缩放：向上推 = 拉近（看清攻击/血量），向下拨 = 拉远（最远到整盘）。
        /// 以光标为锚点：缩放后指针下的那块棋盘尽量留在原地，便于"对着目标放大"。
        /// </summary>
        void HandleWheelZoom()
        {
            if (!allowWheelZoom || cam == null) return;

            // 指针在侧栏/面板上时滚轮留给 UI（列表滚动），不要顺带缩放棋盘
            if (UIPointerGuard.IsPointerOverUI()) return;

            float d = Input.mouseScrollDelta.y;
            if (Mathf.Abs(d) < 0.01f) return;

            float oldSize = sizeTarget > 0.5f ? sizeTarget
                          : (sizeCurrent > 0.5f ? sizeCurrent : fullSize);
            if (!IsFinite(oldSize) || oldSize <= 0.01f) return;

            float step = Mathf.Clamp(wheelZoomStep, 0.5f, 0.99f);
            float newSize = oldSize * Mathf.Pow(step, d);   // d>0（上滚）→ size 变小 → 拉近
            if (!IsFinite(newSize) || newSize <= 0.01f) return;
            sizeTarget = newSize;

            // 锚点：保持光标下的世界坐标不动
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float viewW = Mathf.Clamp01(1f - leftMarginRatio - rightMarginRatio);
            float viewH = Mathf.Clamp01(1f - bottomMarginRatio);

            Vector3 mWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            var camPos = new Vector2(cam.transform.position.x, cam.transform.position.y);
            var mouse = new Vector2(mWorld.x, mWorld.y);
            if (!IsFinite(mouse.x) || !IsFinite(mouse.y)) return;

            float ratio = Mathf.Clamp(newSize / oldSize, 0.2f, 5f);
            Vector2 camNew = mouse + (camPos - mouse) * ratio;   // 相机缩放后该点仍在指针下

            // 相机位置 = 取景中心 + UI 偏移（偏移随 size 变化，所以要按新 size 重算）
            float offsetX = (0.5f - (leftMarginRatio + viewW * 0.5f)) * 2f * newSize * aspect;
            float offsetY = (0.5f - (bottomMarginRatio + viewH * 0.5f)) * 2f * newSize;
            center = camNew - new Vector2(offsetX, offsetY);

            // 缩放是你自己挪的镜头 → 先别再自动跟随（换焦点时会自动恢复）
            userPanned = true;
        }

        /// <summary>
        /// 应用取景：按"一格约 targetCellPixels 像素"放大，镜头跟随焦点并夹在棋盘内，
        /// 最后把可视区中心挪到 UI 侧栏之间的空白区域中心。
        /// </summary>
        void ApplyFraming()
        {
            var board = GameManager.Instance != null ? GameManager.Instance.Board : null;
            if (board == null || cam == null) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            float cell = BoardRenderer.Instance != null ? BoardRenderer.Instance.cellSize : 1.2f;
            if (!IsFinite(cell) || cell <= 0.01f) cell = 1.2f;
            float boardW = board.Cols * cell;
            float boardH = board.Rows * cell;

            float viewW = Mathf.Clamp01(1f - leftMarginRatio - rightMarginRatio);
            float viewH = Mathf.Clamp01(1f - bottomMarginRatio);
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);

            // ① 默认取景：一格约 targetCellPixels 像素（不再被侧栏宽度卡住，
            //    棋盘比屏幕大时靠拖动/滚轮看其它部分）；但不会比整盘取景更远
            float sizeForCellPx = cell * Screen.height / (2f * Mathf.Max(20f, targetCellPixels));
            float sizeDefault = Mathf.Min(fullSize,
                Mathf.Max(sizeForCellPx, fullSize / Mathf.Max(1f, maxZoom)));

            // ② 缩放范围：拉远最远到整盘（fullSize），拉近最近到一格 maxCellPixels 像素
            float sizeClose = cell * Screen.height / (2f * Mathf.Max(40f, maxCellPixels));
            float sizeMin = Mathf.Min(sizeClose, sizeDefault);   // orthographicSize 越小 = 越放大
            float sizeMax = Mathf.Max(fullSize, sizeDefault);

            if (!IsFinite(sizeDefault) || sizeDefault < 0.5f) return;
            if (sizeTarget <= 0.5f) sizeTarget = sizeDefault;
            sizeTarget = Mathf.Clamp(sizeTarget, sizeMin, sizeMax);
            float targetSize = sizeTarget;

            if (sizeCurrent < 0.5f) sizeCurrent = targetSize;
            float sizeK = 1f - Mathf.Exp(-Mathf.Max(0.01f, zoomSpeed)
                                         * Mathf.Max(0.0001f, Time.deltaTime));
            sizeCurrent = Mathf.Lerp(sizeCurrent, targetSize, Mathf.Clamp01(sizeK));
            float size = sizeCurrent;
            cam.orthographicSize = size;

            if (!hasCenter)
            {
                center = Vector2.zero;
                hasCenter = true;
            }

            // ④ 焦点：查看中的敌将 → 选中单位 → 待行动单位
            var focus = FocusPiece();
            if (focus != focusCache)
            {
                focusCache = focus;
                userPanned = false;      // 换焦点就重新自动跟随
            }

            float halfW = size * screenAspect;
            float halfH = size;

            // ⑤ 相机中心平移到"可视区中心"（左右侧栏不等宽，所以不是屏幕正中）
            //    相机往哪边挪，画面内容就往反方向走 → 这里取 (0.5 - 可视区中心)
            float centerXRatio = leftMarginRatio + viewW * 0.5f;
            float centerYRatio = bottomMarginRatio + viewH * 0.5f;
            float offsetX = (0.5f - centerXRatio) * 2f * halfW;
            float offsetY = (0.5f - centerYRatio) * 2f * halfH;
            if (!IsFinite(offsetX) || !IsFinite(offsetY)) return;

            // ⑥ 平移边界（横向、纵向都能拖，但不会把棋盘拖出屏幕）
            //    棋盘比屏幕小 → 棋盘必须整块留在屏幕内；
            //    棋盘比屏幕大 → 屏幕必须被棋盘填满（不露底）。
            //    两种情况是同一个式子：|棋盘中心 - 视野中心| <= |视野尺寸 - 棋盘尺寸| / 2
            float limX = Mathf.Max(0f, Mathf.Abs(halfW - boardW * 0.5f) - panMargin);
            float limY = Mathf.Max(0f, Mathf.Abs(halfH - boardH * 0.5f) - panMargin);

            center.x = Mathf.Clamp(center.x, -offsetX - limX, -offsetX + limX);

            // ⑦ 纵向仍自动跟随焦点；横向只由玩家拖动决定（避免"选个棋子镜头横着甩"）
            float desiredY = center.y;
            if (focus != null && !userPanned && !dragging && BoardRenderer.Instance != null)
                desiredY = BoardRenderer.Instance.CellToWorld(focus.coord).y;

            desiredY = Mathf.Clamp(desiredY, -offsetY - limY, -offsetY + limY);

            if (dragging || followSpeed <= 0f) center.y = desiredY;
            else
            {
                float k = 1f - Mathf.Exp(-followSpeed * Mathf.Max(0.0001f, Time.deltaTime));
                center.y = Mathf.Lerp(center.y, desiredY, Mathf.Clamp01(k));
            }

            if (!IsFinite(center.x) || !IsFinite(center.y)) return;

            var t = cam.transform;
            t.position = new Vector3(center.x + offsetX, center.y + offsetY, t.position.z);

            // 记录本次有效取景，供异常时自愈
            lastGoodSize = cam.orthographicSize;
            lastGoodPos = t.position;
            hasGood = true;
        }

        /// <summary>当前该看谁：查看中的敌人 &gt; 选中单位 &gt; 待行动单位。</summary>
        static ChessPiece FocusPiece()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Board == null) return null;

            var p = gm.GetInspected();
            if (p == null) p = gm.GetSelected();
            if (p == null) p = gm.GetPendingActor();
            if (p != null && !p.IsAlive) return null;
            return p;
        }

        /// <summary>
        /// 鼠标拖动平移镜头（左键 / 右键 / 中键都可以"点住拖拉"），横向纵向都生效。
        /// 逻辑：按下后先不判定，位移超过 dragThresholdPixels 才认定为拖镜头；
        ///       这样"轻点"仍然是选中棋子，"按住拖"才是移镜头，两者不打架。
        /// 拖动范围由 ApplyFraming 里的 limX/limY 夹住，棋盘不会整块拖出屏幕。
        /// </summary>
        void HandleDrag()
        {
            if (cam == null) return;

            // 每帧先清标记；CellClick 在输入阶段读的是上一帧留下的值，所以这一帧真在拖才重新置 true
            IsPanning = false;

            if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                pressing = false;
                dragging = false;

                // 在侧栏/面板上按下 → 交给 UI，不拖棋盘
                if (!UIPointerGuard.IsPointerOverUI())
                {
                    pressing = true;
                    dragStartMouse = Input.mousePosition;
                    dragStartCenter = center;
                }
            }

            if (!pressing) return;

            Vector2 d = (Vector2)Input.mousePosition - dragStartMouse;

            // 位移超过阈值 → 这次按下是"拖镜头"，不是点击
            if (!dragging && allowDrag && d.magnitude >= Mathf.Max(0f, dragThresholdPixels))
                dragging = true;

            if (dragging && allowDrag)
            {
                IsPanning = true;
                float unitsPerPx = 2f * cam.orthographicSize / Mathf.Max(1, Screen.height);
                center = dragStartCenter - d * unitsPerPx;   // "抓住棋盘拖"，方向与手感一致
                userPanned = true;
            }

            // 松手（含"快速甩一下就松"的情况，最后一段位移也照算）
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
            {
                pressing = false;
                dragging = false;
            }
        }
    }
}
