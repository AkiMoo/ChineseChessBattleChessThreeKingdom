using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 技能注册表：把 CharacterDefinition.skillName 映射到一份代码实现。
    ///
    /// 为什么不用 ScriptableObject 资产？
    ///   资产要靠编辑器手动点 Create，SimTest 与离线工具都碰不到它，
    ///   结果是"角色技能"永远停留在描述文字上（此前 53 个角色全都没有实现）。
    ///   这里按技能名解析，改完代码即生效，编辑器和 SimTest 走同一条路径。
    ///
    /// 若某个角色配了 skillLogic 资产，则以资产优先（见 GameManager.SkillOf）。
    /// </summary>
    public static class SkillLibrary
    {
        static readonly Dictionary<string, ISkillLogic> byName = new Dictionary<string, ISkillLogic>
        {
            { "武圣", new WushengSkill() },
            { "咆哮", new PaoxiaoSkill() },
            { "方天画戟", new FangtianHuajiSkill() },
        };

        /// <summary>按技能名取实现；未实现（还没写）的技能返回 null。</summary>
        public static ISkillLogic Resolve(string skillName)
        {
            if (string.IsNullOrEmpty(skillName)) return null;
            return byName.TryGetValue(skillName, out var logic) ? logic : null;
        }

        /// <summary>目前已有代码实现的技能名（供测试与调试面板使用）。</summary>
        public static IEnumerable<string> ImplementedNames => byName.Keys;
    }
}
