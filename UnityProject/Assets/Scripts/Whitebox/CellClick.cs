using UnityEngine;
using WuxiaChess.Whitebox.UI;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 挂在棋盘每个格子上，转发鼠标点击。
    ///
    /// 现在"鼠标按住拖动"被用来移动镜头，所以这里改成：
    /// 按下与松开都落在同一格、且几乎没移动，才算一次点击（选中/移动/布阵）。
    /// 一旦位移超过 BoardCameraFitter.dragThresholdPixels，就判定为拖镜头，不触发点击。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CellClick : MonoBehaviour
    {
        public Coord coord;

        bool pressed;
        Vector2 pressPos;

        void OnMouseDown()
        {
            pressed = false;
            pressPos = Input.mousePosition;

            // 忽略落在 UI 上的点击。UI Toolkit 的元素不注册到 EventSystem，
            // 不能用 EventSystem.current.IsPointerOverGameObject()（永远返回 false），
            // 必须用 UIPointerGuard 基于 panel.Pick 检测。
            if (UIPointerGuard.IsPointerOverUI()) return;
            // 右键/中键保留为"直接拖动平移棋盘"
            if (Input.GetMouseButton(1) || Input.GetMouseButton(2)) return;

            pressed = true;
        }

        void OnMouseUp()
        {
            if (!pressed) return;
            pressed = false;

            // 这次按下是"拖镜头"（可能从别的格子起手，也可能在本格起手后拖走了）
            if (BoardCameraFitter.IsPanning) return;
            if (UIPointerGuard.IsPointerOverUI()) return;

            var cam = BoardCameraFitter.Instance;
            float slop = cam != null ? cam.dragThresholdPixels : 8f;
            if (((Vector2)Input.mousePosition - pressPos).magnitude > Mathf.Max(0f, slop)) return;

            BoardRenderer.Instance?.OnCellClicked(coord);
        }
    }
}
