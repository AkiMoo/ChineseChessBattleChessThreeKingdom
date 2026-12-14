using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：通用属性强化——羁绊成员的攻击 / 移动力同时加成。
    ///
    /// 与 AttackBoostEffect 的区别：那个只加攻击；这个是"可配置任意组合"，
    /// 一个资产就能表达 攻+1、攻+1移+1、移+2 等，蜀国线几十条羁绊共用它即可，
    /// 不必为每组数值新建脚本。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_属性强化", menuName = "武侠象棋/羁绊效果/属性强化（攻/移）", order = 2)]
    public class StatBoostEffect : SynergyEffect
    {
        [Tooltip("攻击力加成，0 = 不加")]
        public int attackBonus = 1;

        [Tooltip("移动力加成，0 = 不加")]
        public int moveRangeBonus = 0;

        public override int ModifyAttack(ChessPiece member, int baseAttack)
            => baseAttack + attackBonus;

        public override int ModifyMoveRange(ChessPiece member, int baseMoveRange)
            => baseMoveRange + moveRangeBonus;

        public override void OnActivate(List<CharacterDefinition> members, GameManager gm)
        {
            var parts = new List<string>();
            if (attackBonus != 0) parts.Add($"攻击{attackBonus:+#;-#}");
            if (moveRangeBonus != 0) parts.Add($"移动{moveRangeBonus:+#;-#}");
            if (parts.Count > 0)
                Debug.Log($"[羁绊] {string.Join("、", parts)} 生效于 {members.Count} 名角色");
        }
    }
}
