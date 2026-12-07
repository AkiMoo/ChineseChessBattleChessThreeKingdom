using UnityEngine;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 挂在棋盘每个格子上，转发鼠标点击。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CellClick : MonoBehaviour
    {
        public Coord coord;

        void OnMouseDown()
        {
            // 忽略落在 UI 上的点击。
            // 注意：UI Toolkit 的元素不注册到 EventSystem，
            // 因此不能用 EventSystem.current.IsPointerOverGameObject()（永远返回 false），
            // 必须用 UIPointerGuard 基于 panel.Pick 检测。
            if (UIPointerGuard.IsPointerOverUI()) return;

            BoardRenderer.Instance?.OnCellClicked(coord);
        }
    }
}
