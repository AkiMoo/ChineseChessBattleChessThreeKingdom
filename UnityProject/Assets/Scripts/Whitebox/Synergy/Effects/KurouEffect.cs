using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：苦肉计——周瑜与黄盖在菱形盘上相邻时触发。
    /// 「周瑜打黄盖，一个愿打一个愿挨。」
    /// 组合效果：二人攻击力 +2，移动力 +1（体现诈降火攻之决绝）。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_苦肉计", menuName = "武侠象棋/羁绊效果/苦肉计", order = 11)]
    public class KurouEffect : SynergyEffect
    {
        [Tooltip("攻击力加成")]
        public int attackBonus = 2;

        [Tooltip("移动力加成")]
        public int moveRangeBonus = 1;

        public override int ModifyAttack(ChessPiece member, int baseAttack)
        {
            return baseAttack + attackBonus;
        }

        public override int ModifyMoveRange(ChessPiece member, int baseMoveRange)
        {
            return baseMoveRange + moveRangeBonus;
        }

        public override void OnActivate(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log($"[苦肉计] 一个愿打一个愿挨！攻击+{attackBonus}，移动力+{moveRangeBonus}");
        }

        public override void OnDeactivate(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log("[苦肉计] 诈降之势已散，加成消失");
        }

        public override void OnTurnStart(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log($"[苦肉计] 火攻之势持续（{members.Count} 人相邻）");
        }
    }
}
