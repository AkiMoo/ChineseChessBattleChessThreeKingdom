using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 吴·孙权「制衡」：全军移动力 +1，体现吴国灵活机动的战术风格。
    ///
    /// 注：旧版给"每回合额外行动点"，行动点模型已废弃，
    /// 改为火纹式等价物——全军移动力加成。
    /// </summary>
    [CreateAssetMenu(fileName = "Aura_制衡", menuName = "武侠象棋/主君光环/制衡", order = 1)]
    public class ZhihengAura : LordAura
    {
        [Tooltip("全军移动力加成")]
        public int extraMoveRange = 1;

        /// <summary>兼容旧字段名（行动点模型已废弃）。</summary>
        public int extraActionPoints
        {
            get => extraMoveRange;
            set => extraMoveRange = value;
        }

        public override int BonusMoveRange(GameManager gm)
        {
            return extraMoveRange;
        }

        public override void OnPlayerTurnStart(GameManager gm)
        {
            Debug.Log($"[制衡] 主君孙权调度有方，全军移动力 +{extraMoveRange}");
        }
    }
}
