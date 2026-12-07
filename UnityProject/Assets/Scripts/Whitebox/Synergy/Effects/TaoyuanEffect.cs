using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：桃园结义——刘备/关羽/张飞在菱形盘上相邻时触发。
    /// 组合效果：攻击力 +1，移动力 +1（体现"同心协力，进退如一"）。
    ///
    /// 注：旧版给的是"每回合额外行动点"，行动点模型已废弃，
    /// 改为火纹式等价物——移动力加成。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_桃园结义", menuName = "武侠象棋/羁绊效果/桃园结义", order = 10)]
    public class TaoyuanEffect : SynergyEffect
    {
        [Tooltip("攻击力加成")]
        public int attackBonus = 1;

        [Tooltip("移动力加成（替代旧版额外行动点）")]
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
            Debug.Log($"[桃园结义] 三兄弟同心！攻击+{attackBonus}，移动力+{moveRangeBonus}");
        }

        public override void OnDeactivate(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log("[桃园结义] 兄弟离散，加成消失");
        }

        public override void OnTurnStart(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log($"[桃园结义] 结义之力持续（{members.Count} 人相邻）");
        }
    }
}
