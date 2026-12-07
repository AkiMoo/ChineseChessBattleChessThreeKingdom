using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 蜀汉故事线：按《三国演义》里刘备一系的大事件推演六回。
    ///
    /// 主线：桃园结义 → 虎牢关 → 长坂坡 → 赤壁 → 定军山 → 五丈原。
    /// 每回换一种打法（歼灭/强攻关隘/护送/死守/夺山/决战），
    /// 避免六关都是"清光敌人"。
    ///
    /// 坐标约定：row 0 是敌方一侧，row = rows-1 是我方部署区（底部两行）。
    /// </summary>
    public static class ShuCampaign
    {
        public static CampaignStory Build()
        {
            var story = new CampaignStory
            {
                faction = Faction.Shu,
                title = "蜀汉 · 兴复汉室",
                subtitle = "自涿郡起兵，至五丈原秋风",
            };

            story.chapters.Add(BuildChapter1());
            story.chapters.Add(BuildChapter2());
            story.chapters.Add(BuildChapter3());
            story.chapters.Add(BuildChapter4());
            story.chapters.Add(BuildChapter5());
            story.chapters.Add(BuildChapter6());
            return story;
        }

        // ================= 第一回：桃园结义 =================

        static CampaignChapter BuildChapter1()
        {
            var lv = Make("涿郡破黄巾", "黄巾势大而杂，散兵游勇不足为惧。趁其未成阵，各个击破。",
                cols: 11, rows: 10, slots: 3, victory: VictoryType.Annihilate);

            // 稀疏林地，给新手一点掩体概念
            Set(lv, 3, 3, TerrainType.Forest);
            Set(lv, 7, 3, TerrainType.Forest);
            Set(lv, 4, 6, TerrainType.Forest);
            Set(lv, 7, 6, TerrainType.Forest);

            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 6, 1);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Ma, 3, 2);

            return new CampaignChapter
            {
                chapterNo = "第一回",
                title = "桃园结义",
                year = "中平元年 184",
                enemyLeader = "黄巾渠帅",
                scene = "张角乱起，八州震动。刘备与关羽、张飞桃园结义，聚乡勇五百，投幽州太守刘焉。" +
                        "首战涿郡，破黄巾于野。",
                epilogue = "黄巾溃散，三人初立军功，从此踏上征途。",
                level = lv,
            };
        }

        // ================= 第二回：虎牢关 =================

        static CampaignChapter BuildChapter2()
        {
            var lv = Make("虎牢关之战", "雄关横断，只余中间一处隘口。吕布当关，硬碰必损——先清侧翼，再合围。",
                cols: 13, rows: 11, slots: 4, victory: VictoryType.Annihilate);

            // 城墙横贯，只在 c=5,6 留出隘口
            for (int c = 0; c < 13; c++)
                Set(lv, c, 4, TerrainType.Wall);
            Set(lv, 5, 4, TerrainType.Grass);
            Set(lv, 6, 4, TerrainType.Grass);

            Set(lv, 2, 6, TerrainType.Forest);
            Set(lv, 10, 6, TerrainType.Forest);

            Add(lv, Hero("吕布"), 6, 1);            // 车，4 血 4 攻
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Shi, 5, 3);

            return new CampaignChapter
            {
                chapterNo = "第二回",
                title = "三英战吕布",
                year = "初平元年 190",
                enemyLeader = "吕布",
                scene = "董卓焚洛阳，迁都长安。十八路诸侯会于虎牢关下，吕布一骑当先，连斩数将。" +
                        "张飞挺矛而出，关羽、刘备相继夹攻——三英战吕布。",
                epilogue = "吕布退走，董卓西遁。诸侯各怀异心，联盟自此星散。",
                level = lv,
            };
        }

        // ================= 第三回：长坂坡 =================

        static CampaignChapter BuildChapter3()
        {
            var lv = Make("长坂坡救主", "当阳桥已断，唯有上游浅滩可渡。护任意一人抵达对岸东北角即算脱险。",
                cols: 13, rows: 12, slots: 4, victory: VictoryType.Escort);

            // 横贯的当阳水，只有 c=5,6,7 三格浅滩可涉
            for (int c = 0; c < 13; c++)
                Set(lv, c, 6, TerrainType.River);
            Set(lv, 5, 6, TerrainType.Forest);
            Set(lv, 6, 6, TerrainType.Forest);
            Set(lv, 7, 6, TerrainType.Forest);

            // 曹军侧的高地
            Set(lv, 2, 3, TerrainType.Mountain);
            Set(lv, 3, 3, TerrainType.Mountain);
            Set(lv, 9, 3, TerrainType.Mountain);
            Set(lv, 10, 3, TerrainType.Mountain);

            Add(lv, Hero("夏侯惇"), 5, 2);
            Add(lv, PieceArchetype.Bing, 3, 1);
            Add(lv, PieceArchetype.Bing, 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 4);
            Add(lv, PieceArchetype.Ma, 9, 2);

            lv.escortGoal = new Coord(11, 0);
            lv.escortUnitId = -1;   // 任一单位抵达即可（护送对象由剧情指定为赵云）

            return new CampaignChapter
            {
                chapterNo = "第三回",
                title = "长坂坡",
                year = "建安十三年 208",
                enemyLeader = "夏侯惇",
                scene = "曹操轻骑一日夜行三百里，追及于当阳长坂。刘备弃辎重南走，赵云独抱幼主，" +
                        "于百万军中七进七出。此战不求破敌，只求护主脱险。",
                epilogue = "赵云血透重铠，怀抱阿斗得脱。张飞横矛当阳桥，一声断喝，曹军无人敢近。",
                level = lv,
            };
        }

        // ================= 第四回：赤壁 =================

        static CampaignChapter BuildChapter4()
        {
            var lv = Make("赤壁鏖兵", "大江横亘，仅东侧一桥可通。撑过十回合，东南风起，火船齐发。",
                cols: 15, rows: 13, slots: 5, victory: VictoryType.Survive, turnLimit: 10);

            // 长江：两行水面，只留东侧 c=7 一道桥
            for (int c = 0; c < 15; c++)
            {
                Set(lv, c, 6, TerrainType.River);
                Set(lv, c, 7, TerrainType.River);
            }
            Set(lv, 7, 6, TerrainType.Forest);
            Set(lv, 7, 7, TerrainType.Forest);

            // 北岸连环船与引火林
            SetRect(lv, 3, 2, 4, 3, TerrainType.Forest);
            SetRect(lv, 10, 2, 11, 3, TerrainType.Forest);

            Add(lv, Hero("曹操"), 11, 1);
            Add(lv, Hero("夏侯惇"), 4, 1);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Pao, 7, 4);

            return new CampaignChapter
            {
                chapterNo = "第四回",
                title = "赤壁火攻",
                year = "建安十三年 208",
                enemyLeader = "曹操",
                scene = "曹操八十万大军顺江而下，舳舻千里。周瑜、孔明定计火攻，黄盖诈降。" +
                        "此战蜀军只需守住南岸，待东南风起。",
                epilogue = "火烈风猛，曹军樯橹灰飞烟灭。三分天下之势，自此定矣。",
                level = lv,
            };
        }

        // ================= 第五回：定军山 =================

        static CampaignChapter BuildChapter5()
        {
            var lv = Make("定军山斩夏侯渊", "山道崎岖，敌军据险而守。夺取山顶据点，即可俯瞰汉中。",
                cols: 14, rows: 12, slots: 5, victory: VictoryType.Seize);

            // 定军山主脉：rd 2-4 的山体，中央留一条登山小道（c=7）
            SetRect(lv, 3, 2, 10, 4, TerrainType.Mountain);
            for (int r = 2; r <= 4; r++)
                Set(lv, 7, r, TerrainType.Grass);

            // 山顶据点
            Set(lv, 7, 1, TerrainType.Stronghold);
            lv.strongholds = new List<Coord> { new Coord(7, 1) };

            Add(lv, Named(Faction.Wei, "夏侯渊", PieceArchetype.Jiang, 3, 3), 7, 1);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ju, 6, 5);

            return new CampaignChapter
            {
                chapterNo = "第五回",
                title = "定军山",
                year = "建安二十四年 219",
                enemyLeader = "夏侯渊",
                scene = "刘备取汉中，与夏侯渊对峙于定军山。法正献策：弃险而进，诱渊出战。" +
                        "黄忠居高临下，一鼓斩之。",
                epilogue = "夏侯渊授首，曹军溃退。刘备进位汉中王，蜀汉基业至此成形。",
                level = lv,
            };
        }

        // ================= 第六回：五丈原 =================

        static CampaignChapter BuildChapter6()
        {
            var lv = Make("秋风五丈原", "魏军结阵而出，司马懿坚守不战。破其全军，方有寸进。",
                cols: 16, rows: 14, slots: 6, victory: VictoryType.Annihilate);

            Set(lv, 4, 4, TerrainType.Forest);
            Set(lv, 11, 4, TerrainType.Forest);
            Set(lv, 5, 8, TerrainType.Forest);
            Set(lv, 10, 8, TerrainType.Forest);
            Set(lv, 7, 3, TerrainType.Mountain);
            Set(lv, 8, 3, TerrainType.Mountain);

            Add(lv, Hero("司马懿"), 8, 1);
            Add(lv, Hero("夏侯惇"), 4, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Pao, 11, 2);
            Add(lv, PieceArchetype.Bing, 6, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Bing, 7, 4);
            Add(lv, PieceArchetype.Bing, 11, 4);

            lv.isFinalLevel = true;

            return new CampaignChapter
            {
                chapterNo = "第六回",
                title = "五丈原",
                year = "建安十二年 234",
                enemyLeader = "司马懿",
                scene = "孔明六出祁山，屯兵五丈原，与司马懿隔渭水相持百余日。粮尽灯枯，" +
                        "唯有一战，或可撼动中原。",
                epilogue = "星落秋风五丈原。出师未捷身先死，长使英雄泪满襟。",
                level = lv,
            };
        }

        // ================= 构造工具 =================

        static LevelDefinition Make(string name, string brief, int cols, int rows, int slots,
            VictoryType victory, int turnLimit = 0)
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = name;
            lv.description = brief;
            lv.boardCols = cols;
            lv.boardRows = rows;
            lv.playerSlotLimit = slots;
            lv.victoryType = victory;
            lv.turnLimit = turnLimit;
            lv.rewardChoices = 3;

            // 用 Custom 逐格铺地形：河流要留桥，Quick 模式的整行河流做不到
            lv.terrainLayout = TerrainLayoutMode.Custom;
            lv.terrainMap = new TerrainType[cols * rows];
            for (int i = 0; i < lv.terrainMap.Length; i++) lv.terrainMap[i] = TerrainType.Grass;
            return lv;
        }

        static void Set(LevelDefinition lv, int col, int row, TerrainType t)
        {
            if (col < 0 || col >= lv.boardCols || row < 0 || row >= lv.boardRows) return;
            lv.terrainMap[row * lv.boardCols + col] = t;   // row 外层、col 内层
        }

        static void SetRect(LevelDefinition lv, int c0, int r0, int c1, int r1, TerrainType t)
        {
            for (int c = c0; c <= c1; c++)
                for (int r = r0; r <= r1; r++)
                    Set(lv, c, r, t);
        }

        static void Add(LevelDefinition lv, PieceArchetype arch, int col, int row)
            => lv.enemyPieces.Add(new EnemyPieceSpawn(arch, col, row));

        static void Add(LevelDefinition lv, CharacterDefinition def, int col, int row)
        {
            var s = new EnemyPieceSpawn(def != null ? def.archetype : PieceArchetype.Bing, col, row);
            s.character = def;
            lv.enemyPieces.Add(s);
        }

        /// <summary>取已有角色资产；缺失时退回运行时构造的同名角色（保证流程不因资产缺失而崩）。</summary>
        static CharacterDefinition Hero(string name)
        {
            var def = GameDataLibrary.Instance.FindCharacter(name);
            if (def != null) return def;

            // 兜底属性按现有资产的大致水平给
            int hp = 3, atk = 2;
            var arch = PieceArchetype.Ju;
            if (name == "司马懿" || name == "孔明") { arch = PieceArchetype.Xiang; hp = 3; atk = 1; }
            else if (name == "曹操") { arch = PieceArchetype.Jiang; hp = 4; atk = 3; }
            else if (name == "夏侯惇") { arch = PieceArchetype.Ju; hp = 2; atk = 3; }
            else if (name == "吕布") { arch = PieceArchetype.Ju; hp = 4; atk = 4; }

            Debug.LogWarning($"[蜀汉故事线] 未找到角色资产「{name}」，使用运行时兜底角色");
            return Named(Faction.Wei, name, arch, hp, atk);
        }

        /// <summary>运行时构造一个命名角色（用于资产里没有的敌将，如夏侯渊）。</summary>
        static CharacterDefinition Named(Faction faction, string name, PieceArchetype arch, int hp, int atk)
        {
            var d = ScriptableObject.CreateInstance<CharacterDefinition>();
            d.displayName = name;
            d.faction = faction;
            d.archetype = arch;
            d.baseHealth = hp;
            d.baseAttack = atk;
            d.rarity = Rarity.Epic;
            d.description = "";
            return d;
        }
    }
}
