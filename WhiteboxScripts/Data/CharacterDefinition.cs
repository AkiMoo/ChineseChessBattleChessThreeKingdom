using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 角色定义（唯一式）。每个三国武将是一个角色，绑定一个棋职 + 专属技能。
    /// 例：赵云 = 蜀阵营 + 马棋职 + "龙胆"技能。
    /// 在 Project 窗口右键 Create → 武侠象棋 → 角色 创建数据文件。
    /// </summary>
    [CreateAssetMenu(fileName = "Character_新角色", menuName = "武侠象棋/角色", order = 1)]
    public class CharacterDefinition : ScriptableObject
    {
        [Header("身份")]
        [Tooltip("角色名，如 赵云、孔明")]
        public string displayName = "新角色";

        [Tooltip("所属势力：魏/蜀/吴/群")]
        public Faction faction = Faction.Shu;

        [Tooltip("稀有度，影响奖励出现概率")]
        public Rarity rarity = Rarity.Common;

        [TextArea(2, 4)]
        [Tooltip("角色简介，选人界面显示")]
        public string description = "";

        [Header("棋职（决定基础走法）")]
        [Tooltip("该角色在棋盘上的走法原型")]
        public PieceArchetype archetype = PieceArchetype.Ma;

        [Header("基础属性")]
        [Tooltip("基础气血（被吃掉的判定，或用于技能消耗）")]
        public int baseHealth = 1;

        [Tooltip("攻击力修正：影响吃子范围或额外伤害，白盒阶段可先留 0")]
        public int baseAttack = 0;

        [Header("专属技能")]
        [Tooltip("技能名，如 龙胆、八阵")]
        public string skillName = "";

        [TextArea(2, 4)]
        [Tooltip("技能描述")]
        public string skillDescription = "";

        [Tooltip("技能类型：主动消耗行动点 / 被动自动触发")]
        public SkillType skillType = SkillType.Passive;

        [Tooltip("主动技能的消耗行动点；被动技能填 0")]
        public int skillCost = 0;

        [Tooltip("技能实现脚本（继承 CharacterSkill）。为空则无技能")]
        public CharacterSkill skillLogic;

        [Header("升星成长")]
        [Tooltip("每升一星的属性倍率，1.3 = 提升30%")]
        public float starScale = 1.3f;

        [Tooltip("最大星级")]
        public int maxStar = 3;
    }

    /// <summary>
    /// 技能触发方式。
    /// </summary>
    public enum SkillType
    {
        Passive,  // 被动：条件满足自动触发
        Active    // 主动：玩家消耗行动点触发
    }
}
