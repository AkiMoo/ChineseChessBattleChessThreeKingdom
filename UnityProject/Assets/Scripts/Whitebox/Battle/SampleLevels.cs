using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 示例关卡工厂：用代码生成 4 个火纹式关卡。
    /// 便于在没有 Unity 编辑器的情况下快速验证系统。
    /// </summary>
    public static class SampleLevels
    {
        /// <summary>第 1 关：遭遇战（歼灭）。</summary>
        public static LevelDefinition Level1_Skirmish()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第一关 · 遭遇战";
            lv.description = "平原遭遇，歼灭全部敌军。";
            lv.boardCols = 10;
            lv.boardRows = 8;
            lv.terrainLayout = TerrainLayoutMode.AllGrass;
            lv.victoryType = VictoryType.Annihilate;
            lv.playerSlotLimit = 3;
            lv.rewardChoices = 3;

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Bing, 2, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 4, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 6, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 8, 1),
            };
            return lv;
        }

        /// <summary>第 2 关：隘口防守（防守 N 回合）。</summary>
        public static LevelDefinition Level2_Chokepoint()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第二关 · 隘口防守";
            lv.description = "守住隘口，撑过 8 回合。";
            lv.boardCols = 10;
            lv.boardRows = 8;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Defend;
            lv.turnLimit = 8;
            lv.playerSlotLimit = 4;

            // 中央一道城墙（隘口），只有 col 4/5 是通道（道路），形成咽喉
            lv.wallCells = new List<Coord>();
            for (int c = 0; c < 10; c++)
            {
                if (c == 4 || c == 5) continue;   // 留出通道
                lv.wallCells.Add(new Coord(c, 3));
            }
            // 通道前后的森林（提供掩体，不与城墙冲突）
            lv.riverRows = new List<int>();
            lv.forestCells = new List<Coord>
            {
                new Coord(4, 2), new Coord(5, 2),   // 通道北侧
                new Coord(4, 4), new Coord(5, 4),   // 通道南侧
            };

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Ju, 1, 1),
                new EnemyPieceSpawn(PieceArchetype.Ma, 8, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 4, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 5, 1),
            };
            return lv;
        }

        /// <summary>第 3 关：夺取据点（占领）。</summary>
        public static LevelDefinition Level3_Stronghold()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第三关 · 夺取据点";
            lv.description = "占领中央据点，并抵挡敌军反扑。";
            lv.boardCols = 12;
            lv.boardRows = 10;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Seize;
            lv.playerSlotLimit = 4;

            lv.strongholds = new List<Coord> { new Coord(5, 4), new Coord(6, 4) };

            // 四角森林
            lv.forestCells = new List<Coord>
            {
                new Coord(0, 0), new Coord(1, 0), new Coord(0, 1),
                new Coord(11, 0), new Coord(10, 0), new Coord(11, 1),
                new Coord(0, 9), new Coord(1, 9), new Coord(0, 8),
                new Coord(11, 9), new Coord(10, 9), new Coord(11, 8),
            };
            // 两片山地
            lv.mountainCells = new List<Coord>
            {
                new Coord(3, 5), new Coord(3, 4),
                new Coord(8, 5), new Coord(8, 4),
            };

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Jiang, 5, 0),
                new EnemyPieceSpawn(PieceArchetype.Ju,   2, 1),
                new EnemyPieceSpawn(PieceArchetype.Ju,   9, 1),
                new EnemyPieceSpawn(PieceArchetype.Ma,   4, 1),
                new EnemyPieceSpawn(PieceArchetype.Ma,   7, 1),
                new EnemyPieceSpawn(PieceArchetype.Pao,  5, 2),
            };
            return lv;
        }

        /// <summary>第 4 关：护送（护送目标抵达南侧出口）。</summary>
        public static LevelDefinition Level4_Escort()
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = "第四关 · 粮道护送";
            lv.description = "护送粮草车抵达南侧出口。";
            lv.boardCols = 12;
            lv.boardRows = 10;
            lv.terrainLayout = TerrainLayoutMode.Quick;
            lv.victoryType = VictoryType.Escort;
            lv.escortGoal = new Coord(5, 9);
            lv.escortUnitId = -1;   // 任一单位抵达即可（简化）
            lv.playerSlotLimit = 4;

            // 两侧山地伏兵地形
            lv.mountainCells = new List<Coord>();
            for (int r = 2; r <= 6; r++)
            {
                lv.mountainCells.Add(new Coord(2, r));
                lv.mountainCells.Add(new Coord(9, r));
            }

            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Ma,   1, 3),
                new EnemyPieceSpawn(PieceArchetype.Ma,  10, 3),
                new EnemyPieceSpawn(PieceArchetype.Pao,  5, 1),
                new EnemyPieceSpawn(PieceArchetype.Ju,   5, 0),
                new EnemyPieceSpawn(PieceArchetype.Bing, 3, 2),
                new EnemyPieceSpawn(PieceArchetype.Bing, 8, 2),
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
