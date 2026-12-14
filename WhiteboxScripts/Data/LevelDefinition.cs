using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>地形布局方式。</summary>
    public enum TerrainLayoutMode
    {
        AllGrass,   // 全草地（默认，兼容旧关卡）
        Custom,     // 使用 terrainMap 一维数组
        Quick,      // 用 riverRows / forestCells / mountainCells / wallCells 快速拼装
    }

    /// <summary>
    /// 关卡定义。决定本关的棋盘尺寸、玩家布子空间上限、敌方阵容。
    /// 关卡串联成一局（类似杀戮尖塔的地图节点）。
    /// </summary>
    [CreateAssetMenu(fileName = "Level_新关卡", menuName = "武侠象棋/关卡", order = 2)]
    public class LevelDefinition : ScriptableObject
    {
        [Header("关卡信息")]
        public string levelName = "第一关";

        [TextArea(2, 4)]
        public string description = "";

        [Header("棋盘尺寸")]
        [Tooltip("本关棋盘列数")]
        public int boardCols = 9;

        [Tooltip("本关棋盘行数")]
        public int boardRows = 10;

        [Header("布子空间")]
        [Tooltip("本关玩家最多可上阵的角色数（受布子空间限制）")]
        public int playerSlotLimit = 3;

        [Header("地形（火纹式）")]
        [Tooltip("地形布局方式")]
        public TerrainLayoutMode terrainLayout = TerrainLayoutMode.AllGrass;

        [Tooltip("一维地形数组（row 外层、col 内层），长度 = boardCols*boardRows。" +
                 "仅当 terrainLayout = Custom 时使用。")]
        public TerrainType[] terrainMap;

        [Tooltip("地形为 River 的行号列表（用于 AllGrass + 河流的快速配置）")]
        public List<int> riverRows = new List<int>();

        [Tooltip("地形为 Forest 的格子（用于快速配置）")]
        public List<Coord> forestCells = new List<Coord>();

        [Tooltip("地形为 Mountain 的格子（用于快速配置）")]
        public List<Coord> mountainCells = new List<Coord>();

        [Tooltip("地形为 Wall 的格子（用于快速配置）")]
        public List<Coord> wallCells = new List<Coord>();

        [Header("胜利条件（火纹式）")]
        [Tooltip("本关的胜利条件类型")]
        public VictoryType victoryType = VictoryType.Annihilate;

        [Tooltip("回合限制（Defend / Survive 使用）")]
        public int turnLimit = 0;

        [Tooltip("据点位置（Seize 使用）")]
        public List<Coord> strongholds = new List<Coord>();

        [Tooltip("护送目标格（Escort 使用）")]
        public Coord escortGoal = new Coord(0, 0);

        [Tooltip("被护送单位的 id（Escort 使用；-1 表示任一单位抵达即可）")]
        public int escortUnitId = -1;

        [Header("玩家布阵区")]
        [Tooltip("玩家可部署的行号范围（含两端）；为空则用默认底部两行")]
        public List<int> playerDeployRows = new List<int>();

        [Header("敌方阵容")]
        [Tooltip("敌方棋子配置：每项指定棋职与坐标")]
        public List<EnemyPieceSpawn> enemyPieces = new List<EnemyPieceSpawn>();

        [Header("奖励")]
        [Tooltip("通关后可选奖励数量（通常 3）")]
        public int rewardChoices = 3;

        [Tooltip("本关专属角色奖励池（按史实配置，如「长沙」给黄忠、魏延）。" +
                 "留空则退回同势力随机角色。")]
        public List<CharacterDefinition> rewardCharacters = new List<CharacterDefinition>();

        [Tooltip("是否为本局最终关卡")]
        public bool isFinalLevel = false;

        // ===== 火纹式：构建战场地图 =====

        /// <summary>
        /// 按本关配置生成 BattleMap。
        /// 没有地形配置的旧关卡 → 全草地（向后兼容）。
        /// </summary>
        public BattleMap BuildMap()
        {
            var map = new BattleMap(boardCols, boardRows);

            switch (terrainLayout)
            {
                case TerrainLayoutMode.Custom:
                    map.LoadFrom(terrainMap);
                    break;

                case TerrainLayoutMode.Quick:
                    ApplyQuickTerrain(map);
                    break;

                case TerrainLayoutMode.AllGrass:
                default:
                    break;   // 保持全草地
            }

            return map;
        }

        /// <summary>
        /// 按快速配置铺地形。
        /// 顺序很重要：先铺"行级"地形（河流），再铺"格级"地形（森林/山地/城墙/据点），
        /// 使格级配置能覆盖行级配置。
        /// </summary>
        void ApplyQuickTerrain(BattleMap map)
        {
            // 1) 行级：整行河流
            if (riverRows != null)
                foreach (var r in riverRows)
                    for (int c = 0; c < boardCols; c++)
                        map.SetTerrain(new Coord(c, r), TerrainType.River);

            // 2) 格级：森林 / 山地
            if (forestCells != null)
                foreach (var c in forestCells)
                    map.SetTerrain(c, TerrainType.Forest);

            if (mountainCells != null)
                foreach (var c in mountainCells)
                    map.SetTerrain(c, TerrainType.Mountain);

            // 3) 格级：城墙（最高优先级的地形覆盖）
            if (wallCells != null)
                foreach (var c in wallCells)
                    map.SetTerrain(c, TerrainType.Wall);

            // 4) 据点（最终覆盖，确保据点格总是可站）
            if (strongholds != null)
                foreach (var c in strongholds)
                    map.SetTerrain(c, TerrainType.Stronghold);
        }

        /// <summary>
        /// 玩家可部署的行号集合。未配置则默认底部两行。
        /// </summary>
        public List<int> GetDeployRows()
        {
            if (playerDeployRows != null && playerDeployRows.Count > 0)
                return playerDeployRows;

            return new List<int> { boardRows - 2, boardRows - 1 };
        }

        /// <summary>胜利条件的可读描述。</summary>
        public string VictoryDescription()
            => VictoryCondition.Describe(victoryType, turnLimit);
    }

    /// <summary>
    /// 敌方棋子出生配置。
    /// </summary>
    [System.Serializable]
    public class EnemyPieceSpawn
    {
        public PieceArchetype archetype = PieceArchetype.Bing;
        public int col = 0;
        public int row = 0;

        [Tooltip("可选：指定为某个命名角色（如敌方赵云），为空则用棋职默认名")]
        public CharacterDefinition character;

        [Tooltip("斩首关的敌方主将标记：有此标记者阵亡即判负（不再依赖「将」棋职）")]
        public bool isBoss;

        public EnemyPieceSpawn() { }

        public EnemyPieceSpawn(PieceArchetype a, int c, int r)
        {
            archetype = a; col = c; row = r;
        }
    }
}
