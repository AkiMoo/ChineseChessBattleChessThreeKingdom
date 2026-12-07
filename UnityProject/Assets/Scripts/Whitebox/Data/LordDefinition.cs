using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 主君定义。主君在场外指挥，提供阵营光环，不上棋盘。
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
    }
}
