using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：桃园结义——刘备/关羽/张飞在菱形盘上相邻时触发。
    /// 组合效果：**只有攻击力 +1**。
    ///
    /// 注：旧版给的是"每回合额外行动点"，行动点模型已废弃后换成过"移动力 +1"，
    /// 但移 +1 对跳跃型（张飞是马）等于多跳一次（8 格 → 40 格），一个 +1 就把
    /// 羁绊翻倍放大，已去掉。想给三兄弟加机动，用走法扩展或技能，不要用 moveRangeBonus。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_桃园结义", menuName = "武侠象棋/羁绊效果/桃园结义", order = 10)]
    public class TaoyuanEffect : SynergyEffect
    {
        [Tooltip("攻击力加成")]
        public int attackBonus = 1;

        [Tooltip("移动力加成——保持 0：对跳跃型等于多跳一次，太强")]
        public int moveRangeBonus = 0;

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
            Debug.Log($"[桃园结义] 三兄弟同心！攻击+{attackBonus}"
                + (moveRangeBonus > 0 ? $"，移动力+{moveRangeBonus}" : ""));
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
