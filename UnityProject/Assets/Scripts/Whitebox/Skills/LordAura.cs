using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 主君光环基类。主君在场外，光环每回合自动触发，影响全场友军。
    /// 在 LordDefinition.auraLogic 里引用具体的光环资源。
    /// </summary>
    public abstract class LordAura : ScriptableObject
    {
        [Tooltip("光环效果说明（显示在界面与资产检视面板）")]
        public string description = "";

        /// <summary>
        /// 每关开始时触发一次（用于重置运行时累计状态）。
        /// </summary>
        public virtual void OnLevelStart(GameManager gm) { }

        /// <summary>
        /// 玩家回合开始时触发一次。
        /// </summary>
        public virtual void OnPlayerTurnStart(GameManager gm) { }

        /// <summary>
        /// 友军击杀敌方时触发（如曹操"奸雄"）。
        /// </summary>
        public virtual void OnAllyCapture(ChessPiece killer, ChessPiece victim, GameManager gm) { }

        /// <summary>
        /// 提供额外行动点修正。行动点模型已废弃，保留仅为兼容。
        /// 新光环请改用 BonusMoveRange。
        /// </summary>
        public virtual int BonusActionPoints(GameManager gm) { return 0; }

        /// <summary>
        /// 提供全局攻击力修正。
        /// </summary>
        public virtual int BonusAttack(GameManager gm) { return 0; }

        /// <summary>
        /// 提供全局移动力修正（如孙权"制衡"：全军 +1 移动力）。
        /// </summary>
        public virtual int BonusMoveRange(GameManager gm) { return 0; }
    }
}
