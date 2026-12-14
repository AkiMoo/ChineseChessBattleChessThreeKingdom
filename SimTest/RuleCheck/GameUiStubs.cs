// ============================================================
// 规则回归用的 UI 桩
//
// RuleCheck 链接的是**真实 GameManager**（这样才能测到写在它里面的硬规则，
// 比如"余击期间不能移动 / 不能吃子"）。但 GameManager 里有几处直接访问 UI 单例：
//   - BoardRenderer.Instance.RebuildBoard()
//   - GameFlowController.Instance.OnBattleWon() / OnBattleLost()
// 这两条在离线环境里没有意义，用最小替身满足编译即可（调用都是空操作）。
//
// 注意：真实的 BoardRenderer / GameFlowController 依赖 UIElements，不参与本工程。
// ============================================================
namespace WuxiaChess.Whitebox
{
    public class BoardRenderer : UnityEngine.MonoBehaviour
    {
        public static BoardRenderer Instance;

        public void RebuildBoard() { }
    }

    public class GameFlowController : UnityEngine.MonoBehaviour
    {
        public static GameFlowController Instance;

        public void OnBattleWon() { }
        public void OnBattleLost() { }
    }
}
