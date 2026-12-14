using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 主君定义。主君固定占据菱形盘中心、提供阵营光环；配了 pieceDef 时
    /// 还会作为一枚棋子亲自上战场（自动进布阵区，玩家可自己挪位置）。
    /// 开局玩家从 4 个主君中选 1，确定本局的势力与初始角色池。
    /// </summary>
    [CreateAssetMenu(fileName = "Lord_新主君", menuName = "武侠象棋/主君", order = 0)]
    public class LordDefinition : ScriptableObject
    {
        [Header("身份")]
        public string displayName = "新主君";
        public Faction faction = Faction.Shu;

        [TextArea(2, 4)]
        public string description = "";

        [Header("主君光环（每回合开始自动触发）")]
        [Tooltip("光环名，如 仁德、制衡")]
        public string auraName = "";

        [TextArea(2, 4)]
        public string auraDescription = "";

        [Tooltip("光环实现脚本（继承 LordAura）。为空则无光环")]
        public LordAura auraLogic;

        [Header("初始角色池")]
        [Tooltip("开局时玩家拥有的初始角色（通常 2 个）")]
        public List<CharacterDefinition> startingCharacters = new List<CharacterDefinition>();

        [Header("主君亲自上阵")]
        [Tooltip("主君作为一枚棋子出战用的角色卡（如 Character_刘备）。\n" +
                 "填了它，战斗开始时主君会自动出现在布阵区，玩家也可自己挪；\n" +
                 "留空则按 displayName 去角色库里找同名卡，再找不到就只当场外光环。")]
        public CharacterDefinition pieceDef;
    }
}
