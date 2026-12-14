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

        // ===== 棋盘尺寸的区间约束 =====
        //
        // 以前这里把列数写死成 9（标准象棋宽），结果故事线里按 11–16 列写的关卡
        // 全被悄悄压成 9 列，右半边的敌军与地形直接落到盘外——113 个摆位作废，
        // 而且是静默的，只有 CampaignCheck 才看得见。现在改成区间：
        //   列 9–16、行 10–16，关卡想摆多宽就写多宽，只要在这个区间里。
        //
        // 上限不是随便定的：宽过 16 列，一格在 1920 宽的屏幕上只剩 100 像素以下，
        // 血条和格子图都糊了；纵深过 16 行，双方各占一头就会变成"赛跑"。
        // 相机（BoardCameraFitter）本来就按"大棋盘靠拖动/缩放着"设计，不用跟着改。

        /// <summary>棋盘列数下限：标准象棋盘的宽度 9 路。</summary>
        public const int MinCols = 9;

        /// <summary>棋盘列数上限：再宽格子就太小了。</summary>
        public const int MaxCols = 16;

        /// <summary>棋盘行数（纵深）下限：标准象棋盘高度。</summary>
        public const int MinRows = 10;

        /// <summary>棋盘行数（纵深）上限：再多双方各占一头，一局就拖成"赛跑"。</summary>
        public const int MaxRows = 16;

        [Header("棋盘尺寸（列 9–16，行 10–16）")]
        [Tooltip("本关棋盘列数。故事线后期关卡会开到 13–16 列，超出区间会被夹回来。")]
        public int boardCols = MinCols;

        [Tooltip("本关棋盘行数（纵深）。只能在 10–16 之间，超出会被自动夹回来。")]
        public int boardRows = MinRows;

        /// <summary>把尺寸夹回合法区间。Inspector、代码建关卡、运行时读资产都会走这里。</summary>
        public void ClampBoardSize()
        {
            boardCols = Mathf.Clamp(boardCols, MinCols, MaxCols);
            boardRows = Mathf.Clamp(boardRows, MinRows, MaxRows);
        }

        void OnValidate()
        {
            ClampBoardSize();
        }

        [Header("布子空间")]
        [Tooltip("本关玩家最多可上阵的角色数（受布子空间限制）")]
        public int playerSlotLimit = 3;

        [Header("羁绊盘档位")]
        [Tooltip("本关开放的羁绊盘大小：随关卡推进逐档解锁，" +
                 "Tier1 2-1-2（5 格）→ Tier2 2-3-2（7 格）→ Tier3 1-2-3-2-1（9 格）→ Tier4 3-2-3-2-3（13 格）。" +
                 "开局给满盘会显得空荡，也会让羁绊太好凑。")]
        public SynergyBoardTier synergyTier = SynergyBoardTier.Tier1;

        [Header("编成预算（cost）")]
        [Tooltip("本关编成 cost 上限。0 = 不启用（退回纯名额制，旧关卡不受影响）。" +
                 "角色按 CharacterDefinition.cost 计价，兵固定 1 点。" +
                 "故事线关卡由 CampaignKit.Chapter 按回序统一写入（第一回 10 点，每三回 +1），手填会被覆盖。")]
        public int costLimit = 0;

        [Tooltip("本关最多带几个兵。0 = 不限——预算够、布阵区有空位就能一直加。" +
                 "兵不占角色名额，但仍占 cost，预算本身就是天然上限。")]
        public int maxSoldiers = 0;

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

        [Header("限定上阵")]
        [Tooltip("本关只能用这些角色上阵：名单内的人必上、名单外的人连候选都进不去。" +
                 "留空 = 不限制，走正常角色池。剧情关专用（例如「三英战吕布」只许桃园三兄弟）。")]
        public List<CharacterDefinition> fixedParty = new List<CharacterDefinition>();

        /// <summary>本关是否锁死上阵名单。</summary>
        public bool HasFixedParty => fixedParty != null && fixedParty.Count > 0;

        /// <summary>
        /// 组装本关的上阵候选名单。
        ///
        /// 锁名单时**只**返回 <see cref="fixedParty"/>（顺序照关卡写的来，主君排第一），
        /// 角色池里其他人一律不出现——不然"限定三兄弟"的关卡里还能点出第四个人，
        /// 玩家会以为限制没做。
        ///
        /// 不锁名单时沿用老规矩：角色池原样搬过来，主君插到最前且不占名额。
        /// 名额截断不在这里做（那是 GameManager 的事），这里只管"谁有资格上"。
        /// </summary>
        public List<CharacterDefinition> BuildDeployRoster(IEnumerable<CharacterDefinition> owned,
            CharacterDefinition lord)
        {
            if (!HasFixedParty) return BuildFromPool(owned, lord);

            var result = new List<CharacterDefinition>();
            if (lord != null && fixedParty.Contains(lord)) result.Add(lord);
            foreach (var def in fixedParty)
            {
                if (def == null || result.Contains(def)) continue;
                result.Add(def);
            }
            return result;
        }

        /// <summary>关卡为空（兜底关）时的名单：等同"不锁名单"。</summary>
        public static List<CharacterDefinition> BuildRoster(LevelDefinition lv,
            IEnumerable<CharacterDefinition> owned, CharacterDefinition lord)
        {
            return lv != null ? lv.BuildDeployRoster(owned, lord) : BuildFromPool(owned, lord);
        }

        static List<CharacterDefinition> BuildFromPool(IEnumerable<CharacterDefinition> owned,
            CharacterDefinition lord)
        {
            var result = new List<CharacterDefinition>();
            if (owned != null)
                foreach (var def in owned)
                    if (def != null && !result.Contains(def)) result.Add(def);

            if (lord != null)
            {
                result.Remove(lord);
                result.Insert(0, lord);
            }
            return result;
        }

        [Header("玩家布阵区")]
        [Tooltip("玩家可部署的行号范围（含两端）；为空则用默认底部两行")]
        public List<int> playerDeployRows = new List<int>();

        [Header("敌方阵容")]
        [Tooltip("敌方棋子配置：每项指定棋职与坐标")]
        public List<EnemyPieceSpawn> enemyPieces = new List<EnemyPieceSpawn>();

        [Header("敌方增援（回合中途进场）")]
        [Tooltip("按回合进场的敌军波次：守城/存活关靠它把压力往后推，" +
                 "而不是开局一次摆满（摆满会被一个门口卡成单列）。")]
        public List<ReinforcementWave> reinforcementWaves = new List<ReinforcementWave>();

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
        /// 玩家可部署的行号集合。未配置则默认底部三行。
        ///
        /// 为什么不是两行：布阵深度按棋职分层后（将/车只能最后一排，兵可以顶到前面），
        /// 两行根本分不出层次，规则等于没写。三行是能看出差别的最小值；
        /// 想要更强的前后分层，关卡自己把 playerDeployRows 开到 4–5 行即可。
        /// </summary>
        public List<int> GetDeployRows()
        {
            if (playerDeployRows != null && playerDeployRows.Count > 0)
                return playerDeployRows;

            return new List<int> { boardRows - 3, boardRows - 2, boardRows - 1 };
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

        [Tooltip("敌方练度：每高 1 星，气血 +1、攻击 +1。故事线按回数自动递增，1 = 新兵")]
        public int star = 1;

        [Tooltip("额外气血（主将/Boss 专属强化，通常由难度曲线写入）")]
        public int bonusHealth = 0;

        [Tooltip("额外攻击（主将/Boss 专属强化，通常由难度曲线写入）")]
        public int bonusAttack = 0;

        public EnemyPieceSpawn() { }

        public EnemyPieceSpawn(PieceArchetype a, int c, int r)
        {
            archetype = a; col = c; row = r;
        }
    }

    /// <summary>
    /// 增援波次：第 turn 回合开始时，从敌方上沿（row 0 起）往下填空位投放。
    /// 守城关"越守越紧"就靠这个，不然开局摆满的敌人只会在门口排成一列。
    /// </summary>
    [System.Serializable]
    public class ReinforcementWave
    {
        [Tooltip("第几回合进场（我方回合开始结算；1 = 出战那一回合）")]
        public int turn = 3;

        [Tooltip("进场提示，例：曹军后队抵达")]
        public string label = "敌军增援抵达";

        [Tooltip("本波兵种（按顺序投放，位置不够就少摆，不会盖掉已有单位）")]
        public List<PieceArchetype> troops = new List<PieceArchetype>();

        [Tooltip("练度：每 +1 星，气血/攻击各 +1（难度曲线会统一写入）")]
        public int star = 1;

        [Tooltip("可选：带队的具名敌将，排在兵种之前投放")]
        public CharacterDefinition leader;
    }
}
