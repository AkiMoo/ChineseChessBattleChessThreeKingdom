using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 地形类型。火纹式战棋的地图由不同地形构成，影响移动消耗与战斗修正。
    /// </summary>
    public enum TerrainType
    {
        Grass,       // 草地：基础地形
        Road,        // 道路：快速通道
        Forest,      // 森林：减速、隐蔽
        Mountain,    // 山地：高防、难行
        River,       // 河流：仅特定职业可过
        Wall,        // 城墙：完全阻挡
        Stronghold,  // 据点：占领目标
    }

    /// <summary>
    /// 地形定义：移动消耗、战斗修正、渲染颜色。
    /// 纯数据，不依赖 Unity 运行时（除 Color）。
    /// </summary>
    [System.Serializable]
    public class TerrainDef
    {
        public TerrainType type;
        public string displayName;
        /// <summary>移动消耗；-1 表示不可通行。</summary>
        public int moveCost;
        /// <summary>回避加成（百分点，如 15 表示 +15%）。</summary>
        public int evadeBonus;
        /// <summary>防御加成（直接减伤）。</summary>
        public int defenseBonus;
        public Color color;

        public bool IsPassable => moveCost >= 0;

        public TerrainDef(TerrainType type, string displayName, int moveCost,
            int evadeBonus, int defenseBonus, Color color)
        {
            this.type = type;
            this.displayName = displayName;
            this.moveCost = moveCost;
            this.evadeBonus = evadeBonus;
            this.defenseBonus = defenseBonus;
            this.color = color;
        }

        // ---- 默认地形表 ----

        public static readonly TerrainDef Grass =
            new TerrainDef(TerrainType.Grass, "草地", 1, 0, 0, new Color(0.32f, 0.42f, 0.26f));

        public static readonly TerrainDef Road =
            new TerrainDef(TerrainType.Road, "道路", 1, -5, 0, new Color(0.52f, 0.46f, 0.34f));

        public static readonly TerrainDef Forest =
            new TerrainDef(TerrainType.Forest, "森林", 2, 15, 1, new Color(0.16f, 0.30f, 0.16f));

        public static readonly TerrainDef Mountain =
            new TerrainDef(TerrainType.Mountain, "山地", 3, 20, 2, new Color(0.45f, 0.38f, 0.30f));

        public static readonly TerrainDef River =
            new TerrainDef(TerrainType.River, "河流", -1, 0, 0, new Color(0.18f, 0.34f, 0.55f));

        public static readonly TerrainDef Wall =
            new TerrainDef(TerrainType.Wall, "城墙", -1, 0, 0, new Color(0.30f, 0.28f, 0.26f));

        public static readonly TerrainDef Stronghold =
            new TerrainDef(TerrainType.Stronghold, "据点", 1, 10, 1, new Color(0.70f, 0.55f, 0.20f));

        /// <summary>按类型取默认地形定义。</summary>
        public static TerrainDef Get(TerrainType t)
        {
            switch (t)
            {
                case TerrainType.Road:       return Road;
                case TerrainType.Forest:     return Forest;
                case TerrainType.Mountain:   return Mountain;
                case TerrainType.River:      return River;
                case TerrainType.Wall:       return Wall;
                case TerrainType.Stronghold: return Stronghold;
                default:                     return Grass;
            }
        }
    }
}
