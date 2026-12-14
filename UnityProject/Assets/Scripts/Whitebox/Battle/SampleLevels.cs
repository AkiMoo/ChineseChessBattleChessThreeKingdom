using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 示例关卡工厂：用代码生成 4 个火纹式关卡。
    /// 便于在没有 Unity 编辑器的情况下快速验证系统。
    ///
    /// 棋盘规格统一：短边固定 9（标准象棋盘宽度），长边 10–12 行。
    /// 下面每个关卡的坐标都按这个规格摆，别写超。
    /// </summary>
    public static class SampleLevels
    {
        /// <summary>第 1 关：遭遇战（歼灭）。9×10，标准象棋盘大小。</summary>
        public static LevelDefinition Level1_Skirmish()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第一关 · 遭遇战";
            lv.description = "平原遭遇，歼灭全部敌军。";
            lv.boardCols = LevelDefinition.MinCols;
            lv.boardRows = 10;
            lv.terrainLayout = TerrainLayoutMode.AllGrass;
            lv.victoryType = VictoryType.Annihilate;
            lv.playerSlotLimit = 3;
            lv.costLimit = 12;
            lv.rewardChoices = 3;

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Bing, 1, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 3, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 5, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 7, 2),
            };
            return lv;
        }

        /// <summary>第 2 关：隘口防守（防守 N 回合）。9×10，一道墙只留中门。</summary>
        public static LevelDefinition Level2_Chokepoint()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第二关 · 隘口防守";
            lv.description = "守住隘口，撑过 8 回合。";
            lv.boardCols = LevelDefinition.MinCols;
            lv.boardRows = 10;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Defend;
            lv.turnLimit = 8;
            lv.playerSlotLimit = 4;
            lv.costLimit = 15;

            // 第 4 行横一道墙，只在正中 col 4 留一个门——9 列盘的中轴就是 col 4
            lv.wallCells = new List<Coord>();
            for (int c = 0; c < LevelDefinition.MinCols; c++)
            {
                if (c == 4) continue;   // 留出通道
                lv.wallCells.Add(new Coord(c, 4));
            }
            // 门两侧的森林（掩体），不与墙重叠
            lv.riverRows = new List<int>();
            lv.forestCells = new List<Coord>
            {
                new Coord(4, 3),                    // 门口北侧
                new Coord(3, 5), new Coord(5, 5),   // 门内两侧
                new Coord(4, 5),                    // 门口南侧
            };

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Ju,  1, 2),
                new EnemyPieceSpawn(PieceArchetype.Ma,  7, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 4, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 4, 1),
            };
            return lv;
        }

        /// <summary>第 3 关：夺取据点（占领）。9×11，纵深加一行。</summary>
        public static LevelDefinition Level3_Stronghold()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第三关 · 夺取据点";
            lv.description = "占领中央据点，并抵挡敌军反扑。";
            lv.boardCols = LevelDefinition.MinCols;
            lv.boardRows = 11;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Seize;
            lv.playerSlotLimit = 4;
            lv.costLimit = 15;

            // 据点夹在中轴两侧，谁先站上去谁吃亏
            lv.strongholds = new List<Coord> { new Coord(3, 5), new Coord(5, 5) };

            // 四角森林
            lv.forestCells = new List<Coord>
            {
                new Coord(0, 0), new Coord(1, 0), new Coord(0, 1),
                new Coord(7, 0), new Coord(8, 0), new Coord(8, 1),
                new Coord(0, 10), new Coord(1, 10), new Coord(0, 9),
                new Coord(7, 10), new Coord(8, 10), new Coord(8, 9),
            };
            // 两片山地，护住据点两翼
            lv.mountainCells = new List<Coord>
            {
                new Coord(2, 6), new Coord(2, 5),
                new Coord(6, 6), new Coord(6, 5),
            };

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Jiang, 4, 0),
                new EnemyPieceSpawn(PieceArchetype.Ju,    1, 1),
                new EnemyPieceSpawn(PieceArchetype.Ju,    7, 1),
                new EnemyPieceSpawn(PieceArchetype.Ma,    3, 2),
                new EnemyPieceSpawn(PieceArchetype.Ma,    5, 2),
                new EnemyPieceSpawn(PieceArchetype.Pao,   4, 3),
            };
            return lv;
        }

        /// <summary>第 4 关：护送（护送目标抵达南侧出口）。9×12，最长的一档。</summary>
        public static LevelDefinition Level4_Escort()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第四关 · 粮道护送";
            lv.description = "护送粮草车抵达南侧出口。";
            lv.boardCols = LevelDefinition.MinCols;
            lv.boardRows = 12;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Escort;
            lv.escortGoal = new Coord(4, 11);   // 南沿正中，9 列的中轴
            lv.escortUnitId = -1;   // 任一单位抵达即可（简化）
            lv.playerSlotLimit = 4;
            lv.costLimit = 15;

            // 两侧山地夹出一条粮道，只有中三列好走
            lv.mountainCells = new List<Coord>();
            for (int r = 3; r <= 7; r++)
            {
                lv.mountainCells.Add(new Coord(1, r));
                lv.mountainCells.Add(new Coord(7, r));
            }

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Ju,   4, 0),
                new EnemyPieceSpawn(PieceArchetype.Pao,  4, 2),
                new EnemyPieceSpawn(PieceArchetype.Ma,   2, 4),
                new EnemyPieceSpawn(PieceArchetype.Ma,   6, 4),
                new EnemyPieceSpawn(PieceArchetype.Bing, 3, 3),
                new EnemyPieceSpawn(PieceArchetype.Bing, 5, 3),
            };
            return lv;
        }

        /// <summary>全部示例关卡。</summary>
        public static List<LevelDefinition> All()
        {
            return new List<LevelDefinition>
            {
                Level1_Skirmish(),
                Level2_Chokepoint(),
                Level3_Stronghold(),
                Level4_Escort(),
            };
        }
    }
}
