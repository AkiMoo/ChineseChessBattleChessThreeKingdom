using UnityEngine;
using UnityEngine.UIElements;

namespace WuxiaChess.Whitebox.UI
{
    /// <summary>
    /// UI Toolkit 的"鼠标是否悬停在 UI 上"检测。
    ///
    /// 背景：旧代码用 EventSystem.current.IsPointerOverGameObject() 阻止棋盘点击穿透 UI。
    /// 但 UI Toolkit 的元素不注册到 EventSystem，该方法永远返回 false，
    /// 导致点击侧栏/面板时也会触发棋盘格子点击（严重的交互 Bug）。
    ///
    /// 解决：遍历所有活动面板，用 panel.Pick(mousePos) 检测该点是否有 UI 元素。
    /// 由于各面板根节点都是全屏容器，需过滤掉"透明的背景容器"——
    /// 只要 Pick 到的元素是面板自身的填充容器就视为未命中。
    /// </summary>
    public static class UIPointerGuard
    {
        /// <summary>当前鼠标位置是否有可交互的 UI 元素。</summary>
        public static bool IsPointerOverUI()
        {
            var mouse = (Vector2)Input.mousePosition;

            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                if (doc == null || !doc.isActiveAndEnabled) continue;

                var root = doc.rootVisualElement;
                if (root == null || root.panel == null) continue;
                if (root.resolvedStyle.display == DisplayStyle.None) continue;

                // panel.Pick 返回该屏幕坐标下最上层的元素
                var picked = root.panel.Pick(mouse);
                if (picked == null) continue;

                // 命中面板根节点本身视为"未命中"（根是全屏透明容器）
                if (picked == root) continue;

                // 若命中的是某个纯背景遮罩层，也不算（它铺满屏幕但无交互）
                if (picked.ClassListContains("fullscreen-overlay")) continue;

                // 关键：只有"不透明/有背景色"的元素才算真正遮挡棋盘。
                // 战斗 HUD 的中栏是透明容器（让相机渲染棋盘），
                // 若不加此判定，点击棋盘会被中栏误拦截。
                if (!IsOpaque(picked)) continue;

                return true;
            }

            return false;
        }

        /// <summary>
        /// 判断元素是否"视觉上遮挡"（有非透明背景色）。
        /// 向上回溯父链：只要自身或任一祖先有不透明背景，就认为会遮挡棋盘。
        /// </summary>
        static bool IsOpaque(VisualElement ve)
        {
            const float Threshold = 0.02f;

            var cur = ve;
            while (cur != null)
            {
                var bg = cur.resolvedStyle.backgroundColor;
                if (bg.a > Threshold) return true;

                // 有边框/图片的也算
                if (cur.resolvedStyle.borderLeftWidth > 0 &&
                    cur.resolvedStyle.borderLeftColor.a > Threshold) return true;

                cur = cur.parent;
            }
            return false;
        }
    }
}
