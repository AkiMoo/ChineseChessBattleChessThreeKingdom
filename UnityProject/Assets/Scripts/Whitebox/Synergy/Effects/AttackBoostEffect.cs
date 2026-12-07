using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：属性强化——羁绊成员的攻击力提升。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_攻击强化", menuName = "武侠象棋/羁绊效果/攻击强化", order = 0)]
    public class AttackBoostEffect : SynergyEffect
    {
        [Tooltip("攻击力加成值")]
        public int attackBonus = 1;

        public override int ModifyAttack(ChessPiece member, int baseAttack)
        {
            return baseAttack + attackBonus;
        }

        public override void OnActivate(List<CharacterDefinition> members, GameManager gm)
        {
            Debug.Log($"[效果] 攻击强化 +{attackBonus} 生效于 {members.Count} 名角色");
        }
    }
}
