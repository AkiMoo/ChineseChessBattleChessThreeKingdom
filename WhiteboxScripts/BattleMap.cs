using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 战场地图：任意尺寸的格子地图，每格带地形类型。
    /// 只负责地形数据与通行判定；棋子容器仍由 ChessBoard 负责。
    /// </summary>
    public class BattleMap
    {
        public int Cols { get; }
        public int Rows { get; }

        readonly TerrainType[,] terrain;

        public BattleMap(int cols, int rows)
        {
            Cols = cols;
            Rows = rows;
            terrain = new TerrainType[cols, rows];
            // 默认全草地
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < rows; r++)
                    terrain[c, r] = TerrainType.Grass;
        }

        public bool IsValid(Coord c) => c.col >= 0 && c.col < Cols && c.row >= 0 && c.row < Rows;

        public TerrainType GetTerrain(Coord c)
        {
            if (!IsValid(c)) return TerrainType.Wall;
            return terrain[c.col, c.row];
        }

        public TerrainDef GetTerrainDef(Coord c) => TerrainDef.Get(GetTerrain(c));

        public void SetTerrain(Coord c, TerrainType t)
        {
            if (!IsValid(c)) return;
            terrain[c.col, c.row] = t;
        }

        /// <summary>批量填充矩形区域的地形。</summary>
        public void FillRect(int col0, int row0, int col1, int row1, TerrainType t)
        {
            for (int c = col0; c <= col1; c++)
                for (int r = row0; r <= row1; r++)
                    SetTerrain(new Coord(c, r), t);
        }

        /// <summary>从一维数组载入地形（关卡配置用）。长度不足的部分保持草地。</summary>
        public void LoadFrom(TerrainType[] flat)
        {
            if (flat == null) return;
            int i = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    if (i >= flat.Length) return;
                    terrain[c, r] = flat[i++];
                }
        }

        /// <summary>导出为一维数组（顺序：row 外层，col 内层）。</summary>
        public TerrainType[] ToFlat()
        {
            var flat = new TerrainType[Cols * Rows];
            int i = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    flat[i++] = terrain[c, r];
            return flat;
        }

        /// <summary>
        /// 该格是否可通行。河流对"水军"类职业开放（此处预留 mover 参数）。
        /// </summary>
        public bool IsPassable(Coord c, PieceArchetype mover)
        {
            if (!IsValid(c)) return false;
            var def = GetTerrainDef(c);
            if (def.IsPassable) return true;
            // 河流：仅允许特定职业通行（预留扩展点）
            if (GetTerrain(c) == TerrainType.River && CanCrossWater(mover)) return true;
            return false;
        }

        /// <summary>该职业能否渡河（默认都不能，可扩展）。</summary>
        static bool CanCrossWater(PieceArchetype mover) => false;

        /// <summary>取某格的移动消耗；不可通行返回 int.MaxValue。</summary>
        public int MoveCost(Coord c, PieceArchetype mover)
        {
            if (!IsPassable(c, mover)) return int.MaxValue;
            return GetTerrainDef(c).moveCost;
        }

        /// <summary>遍历所有格子（用于渲染与测试）。</summary>
        public IEnumerable<Coord> AllCoords()
        {
            for (int c = 0; c < Cols; c++)
                for (int r = 0; r < Rows; r++)
                    yield return new Coord(c, r);
        }

        /// <summary>生成一张全草地地图。</summary>
        public static BattleMap AllGrass(int cols, int rows) => new BattleMap(cols, rows);
    }
}
