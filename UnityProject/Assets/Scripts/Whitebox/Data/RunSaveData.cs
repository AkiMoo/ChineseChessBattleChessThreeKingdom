using System;
using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 存档数据（可序列化）。用角色/关卡**名字**而非对象引用来保存，
    /// 读档时按名字回查 ScriptableObject 资产。
    ///
    /// 设计要点：
    ///   - 不直接存 ScriptableObject 引用（JsonUtility 不支持）
    ///   - 不存菱形盘坐标的复杂结构，只存"角色名 + 盘位索引"
    /// </summary>
    [Serializable]
    public class RunSaveData
    {
        /// <summary>
        /// 存档格式版本。
        /// v1 → v2：蜀线从 20 回扩到 33 回，currentLevelIndex 的含义变了，
        /// 旧档读进来会落到错误关卡，因此 v2 起拒绝版本不匹配的存档。
        /// </summary>
        public int version = 2;

        /// <summary>主君名（回查 LordDefinition）。</summary>
        public string lordName;

        /// <summary>角色池：每个条目的角色名与星级。</summary>
        public List<RosterEntrySave> roster = new List<RosterEntrySave>();

        /// <summary>关卡序列的名字（回查 LevelDefinition）。</summary>
        public List<string> levelNames = new List<string>();

        /// <summary>当前关卡索引。</summary>
        public int currentLevelIndex;

        /// <summary>菱形盘布阵：角色名 → 盘位索引（-1 表示未布）。</summary>
        public List<DiamondPlacementSave> diamond = new List<DiamondPlacementSave>();

        /// <summary>本关已选上阵角色名。</summary>
        public List<string> currentDeployment = new List<string>();

        /// <summary>军功余额（升星货币）。旧档没有这个字段时读作 0，不影响读档。</summary>
        public int renown;

        /// <summary>奖励卡累计的全队攻击加成（旧档读作 0）。</summary>
        public int teamAttackBonus;
        public SoldierAura soldierAuras;
    }

    /// <summary>角色池条目存档。</summary>
    [Serializable]
    public class RosterEntrySave
    {
        public string characterName;
        public int star;
    }

    /// <summary>菱形盘布位存档。</summary>
    [Serializable]
    public class DiamondPlacementSave
    {
        public string characterName;
        public int slotCol;
        public int slotRow;
    }
}
