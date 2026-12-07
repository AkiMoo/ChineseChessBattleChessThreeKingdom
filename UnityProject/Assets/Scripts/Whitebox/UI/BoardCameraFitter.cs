using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 棋盘相机适配器：让棋盘始终完整落在"UI 面板之间的可视区"内。
    ///
    /// 问题背景：
    ///   GameUI 的左右侧栏是浮动在屏幕上的（各占屏幕宽度约 15%），
    ///   而相机视野是固定的 orthographicSize。棋盘一大就被侧栏遮住。
    ///
    /// 解法：
    ///   按当前棋盘尺寸 + 侧栏占位，反算相机需要的 orthographicSize，
    ///   并把相机中心平移到可视区中心（而非屏幕中心）。
    ///
    /// 监听分辨率变化与棋盘重建，自动重算。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class BoardCameraFitter : MonoBehaviour
    {
        [Header("UI 侧栏占屏比例（与 GameUI 保持一致）")]
        [Tooltip("左侧栏宽度占屏幕比例")]
        public float leftMarginRatio = 0.15f;
        [Tooltip("右侧栏宽度占屏幕比例")]
        public float rightMarginRatio = 0.15f;
        [Tooltip("底部提示条高度占屏幕比例")]
        public float bottomMarginRatio = 0.08f;

        [Header("留白")]
        [Tooltip("棋盘四周额外留白（世界单位）")]
        public float padding = 0.8f;

        Camera cam;
        int lastScreenW, lastScreenH;
        int lastCols, lastRows;

        // 上一次计算出的有效取景，用于异常时自愈
        Vector3 lastGoodPos;
        float lastGoodSize;
        bool hasGood;

        void Awake()
        {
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
            float sizeForHeight = (boardH + padding * 2f) * 0.5f / viewH;

            // ② 再按"可视区宽度刚好装下棋盘"求 size
            //    可视区宽度（世界单位）= 2 * size * aspect * viewW
            //    → size = boardW / (2 * aspect * viewW)
            float sizeForWidth = (boardW + padding * 2f) / (2f * screenAspect * viewW);

            // 取较大者，保证两个方向都装得下；再夹到合理区间，
            // 避免极端宽高比算出 Infinity/0 把整个画面缩没。
            float targetSize = Mathf.Max(sizeForHeight, sizeForWidth);
            if (!IsFinite(targetSize)) return;
            cam.orthographicSize = Mathf.Clamp(targetSize, 1.5f, 40f);

            // ③ 相机中心平移到"可视区中心"
            //    可视区在屏幕上偏向右侧（左边被侧栏占了）
            float centerXRatio = leftMarginRatio + viewW * 0.5f;   // 0.5 表示屏幕正中
            float centerYRatio = bottomMarginRatio + viewH * 0.5f;

            // 屏幕比例 → 世界偏移
            float worldHalfH = cam.orthographicSize;
            float worldHalfW = worldHalfH * screenAspect;

            float offsetX = (centerXRatio - 0.5f) * 2f * worldHalfW;
            float offsetY = (centerYRatio - 0.5f) * 2f * worldHalfH;

            if (!IsFinite(offsetX) || !IsFinite(offsetY)) return;

            var t = cam.transform;
            var p = t.position;
            t.position = new Vector3(offsetX, offsetY, p.z);

            // 记录本次有效取景，供异常时自愈
            lastGoodSize = cam.orthographicSize;
            lastGoodPos = t.position;
            hasGood = true;
        }
    }
}
