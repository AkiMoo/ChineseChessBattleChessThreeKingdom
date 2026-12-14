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

        [Header("编成与行动")]
        [Tooltip("编成消耗：关卡有 cost 预算，越强越贵。0 = 按棋职默认" +
                 "（兵1 / 将4 / 车3 / 马炮士象2）")]
        public int cost = 0;

        /// <summary>
        /// 实际编成消耗：手配优先，没配就按棋职给默认值。
        /// 用属性而不是在构造函数里算——旧角色卡没有 cost 字段，
        /// 读出来是 0，靠这里兜底才不会全部变成同一个价。
        /// </summary>
        public int Cost => cost > 0 ? cost : DefaultCostFor(archetype);

        /// <summary>
        /// 按棋职的默认编成价。
        ///
        /// 档位刻意拉开：兵 1 / 非兵 2 / 车 3 / 将 4。
        /// 中间三档差 1 点，玩家换一个马换一个车的取舍是"能感知"的；
        /// 以前马和炮都是 3、和车同价，等于白送——车走直线又长又直，同价没人选马。
        /// </summary>
        public static int DefaultCostFor(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Bing:  return 1;   // 兵：填缝料
                case PieceArchetype.Jiang: return 4;   // 将（主君/主帅）：核心，最贵
                case PieceArchetype.Ju:    return 3;   // 车：一线主力
                case PieceArchetype.Ma:                // 马：机动作战
                case PieceArchetype.Pao:               // 炮：远程
                case PieceArchetype.Shi:               // 士：功能位
                case PieceArchetype.Xiang: return 2;   // 象：功能位
                default:                    return 2;
            }
        }

        [Tooltip("行动力消耗（0 = 用棋职默认）。比棋职贵 = 更笨重，便宜 = 更灵活")]
        public int apCost = 0;

        [Header("升星成长")]
        [Tooltip("每升一星的属性倍率，1.3 = 提升30%")]
        public float starScale = 1.3f;

        [Tooltip("最大星级")]
        public int maxStar = 3;

        [Header("专属射界")]
        [Tooltip("额外的贴身正交（十字）攻击格数，0 = 只用棋职默认射界。\n" +
                 "给马补这一圈的原因：马只能打日字落点，跳到敌人身边反而打不着，\n" +
                 "「咆哮」这种\"贴身震退\"的技能就永远没机会触发——张飞补 1 格正交射界。")]
        public int crossAttackRange = 0;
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
