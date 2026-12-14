using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊定义。配置"哪些角色在菱形盘上相邻时触发什么效果"。
    /// 例：桃园结义 = 刘备、关羽、张飞在盘上两两相邻 → 攻击+1、行动点+1。
    ///
    /// 触发条件（二选一，由 requireAdjacent 决定）：
    ///   - 相邻：所需角色在菱形盘上互相相邻（曼哈顿距离1）
    ///   - 在场：所需角色都在盘上即可（不要求位置）
    /// </summary>
    [CreateAssetMenu(fileName = "Synergy_新羁绊", menuName = "武侠象棋/羁绊", order = 3)]
    public class SynergyDefinition : ScriptableObject
    {
        [Header("羁绊信息")]
        [Tooltip("羁绊名，如 桃园结义、五虎上将")]
        public string synergyName = "新羁绊";

        [TextArea(2, 4)]
        public string description = "";

        [Tooltip("羁绊图标（可留空）")]
        public Sprite icon;

        [Tooltip("所属势力：图鉴按势力分区显示。先只做蜀国线，魏吴群留空")]
        public Faction faction = Faction.Shu;

        [Header("触发条件（菱形盘）")]
        [Tooltip("需要哪些角色同时在菱形盘上")]
        public List<CharacterDefinition> requiredCharacters = new List<CharacterDefinition>();

        [Tooltip("true=要求这些角色在盘上互相连通；false=只要都在盘上")]
        public bool requireAdjacent = true;

        [Tooltip("是否要求这些角色全部与主君相邻（体现'围绕主君'）")]
        public bool requireAdjacentToLord = false;

        [Header("效果（可挂多个）")]
        [Tooltip("羁绊激活时生效的效果列表")]
        public List<SynergyEffect> effects = new List<SynergyEffect>();

        [Header("显示")]
        [Tooltip("激活时的提示颜色")]
        public Color highlightColor = new Color(0.95f, 0.78f, 0.30f);
    }
}
