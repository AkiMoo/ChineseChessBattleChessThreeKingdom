using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 故事线拼装工具：四条势力故事线共用。
    ///
    /// 蜀汉线 33 回、其余三条各 20 回，如果每回都手写一遍 ScriptableObject 构造样板，
    /// 代码会膨胀到无法维护。这里把「造关卡 / 铺地形 / 摆敌人 / 配奖励 / 写章回 / 调难度」
    /// 收成一组短函数，让每个势力文件读起来接近一张关卡表。
    ///
    /// 坐标约定（全项目一致）：row 0 是敌方一侧，row = rows-1 是我方布阵区。
    /// </summary>
    public static class CampaignKit
    {
        // ===== 故事线 =====

        public static CampaignStory NewStory(Faction faction, string title, string subtitle)
            => new CampaignStory { faction = faction, title = title, subtitle = subtitle };

        /// <summary>登记一回。level 里已经写好的敌人/地形/奖励原样带走。</summary>
        public static void Chapter(CampaignStory story, string no, string title, string year,
            string enemyLeader, string scene, string epilogue, LevelDefinition level)
        {
            if (story == null || level == null) return;

            // 编成预算按"第几回"递增，而不是让每关自己去写死一个数字：
            // 四条势力线共用同一把尺子，才不会出现某条线 12 点、另一条线 15 点、手感对不上的情况。
            //
            // 再压一条下沿：个别回会临时收窄名额（比如甘露寺脱身只剩一个门），
            // 预算跟着掉会让玩家以为"越打越穷"，所以只升不降。
            var prev = story.chapters.Count > 0 ? story.chapters[story.chapters.Count - 1].level : null;
            int floorCost = prev != null ? prev.costLimit : 0;
            level.costLimit = Mathf.Max(floorCost, CostFor(story.chapters.Count, level.playerSlotLimit));

            // 锁死名单的关（如「三英战吕布」），预算不得低于名单总价：
            // 名额被人为收窄成 3 之后，CostFor 只给 10 点，万一名单里站了三个 4 点角色，
            // 玩家会卡在"人必须上、钱不够摆"的死局里，进关就无解。
            if (level.HasFixedParty)
                level.costLimit = Mathf.Max(level.costLimit, PartyCost(level));

            // 斩首关：把章回里写的敌将标成主将，否则 DefeatBoss 会退化成歼灭
            if (level.victoryType == VictoryType.DefeatBoss) MarkBoss(level, enemyLeader);

            story.chapters.Add(new CampaignChapter
            {
                chapterNo = no,
                title = title,
                year = year,
                enemyLeader = enemyLeader,
                scene = scene,
                epilogue = epilogue,
                level = level,
            });
        }

        /// <summary>
        /// 第 <paramref name="chapterIndex"/> 回（0 起）的编成预算。
        ///
        /// 基准是"名额 × 3 + 1"——一名角色平均 3 点（车/将 4、马/炮 3、士象 2），
        /// 多出来的 1 点是给兵留的一口空档，不然四个角色正好把预算吃干净。
        /// 再叠一层"每三回 +1"，让推进本身有回报：第一回 10 点，末回 29 点。
        ///
        /// 第一回 3 名额 → 10 点：关羽 4 + 张飞 3 + 3 个兵，刚好铺满一条线。
        /// </summary>
        public static int CostFor(int chapterIndex, int slots)
        {
            int idx = chapterIndex < 0 ? 0 : chapterIndex;
            int n = slots < 1 ? 3 : slots;
            return n * 3 + 1 + idx / 3;
        }

        /// <summary>
        /// 斩首关自动标主将：优先按章回敌将名匹配，匹配不到则取最靠敌方底线（row 最小）的具名敌将。
        /// 副将（如白门楼的高顺、长沙的黄忠）不会被误标，他们只是场上的强敌。
        /// </summary>
        static void MarkBoss(LevelDefinition lv, string leaderName)
        {
            if (lv == null || lv.enemyPieces == null || lv.enemyPieces.Count == 0) return;

            EnemyPieceSpawn boss = null;
            if (!string.IsNullOrEmpty(leaderName))
            {
                foreach (var s in lv.enemyPieces)
                {
                    if (s.character == null) continue;
                    if (s.character.displayName == leaderName) { boss = s; break; }
                }
            }

            if (boss == null)
            {
                foreach (var s in lv.enemyPieces)
                {
                    if (s.character == null) continue;
                    if (boss == null || s.row < boss.row) boss = s;
                }
            }

            if (boss != null) boss.isBoss = true;
        }

        // ===== 关卡 =====

        /// <summary>造一张全草地的关卡，再往上铺地形与敌人。</summary>
        public static LevelDefinition Make(string name, string brief, int cols, int rows, int slots,
            VictoryType victory, int turnLimit = 0)
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.levelName = name;
            lv.description = brief;
            lv.boardCols = cols;
            lv.boardRows = rows;
            lv.playerSlotLimit = slots;

            // 先夹回合法尺寸，再按夹完之后的大小建地形数组。
            //
            // BattleSetup 会在开战前再夹一次（列 9–16、行 10–16），两次都必须夹出同一个结果，
            // 否则地形数组的列宽和盘面的列宽对不上，LoadFrom 逐格读时每一步都错位一格，
            // 整张地图会歪成另一张图——而且是静默的，不会报错。
            // 所以尺寸只在这一处夹、且用的都是 LevelDefinition.ClampBoardSize 那一把尺子。
            lv.ClampBoardSize();

            // 兜底预算：不在故事线里的关卡（SampleLevels 之类）用第 1 回的档位。
            // 故事线关卡会在 Chapter() 里按"第几回"重算，见 CostFor。
            lv.costLimit = CostFor(0, slots);

            lv.victoryType = victory;
            lv.turnLimit = turnLimit;
            lv.rewardChoices = 3;

            // Custom 逐格铺：河流要留桥/浅滩，Quick 模式的整行河流做不到
            lv.terrainLayout = TerrainLayoutMode.Custom;
            lv.terrainMap = new TerrainType[lv.boardCols * lv.boardRows];
            for (int i = 0; i < lv.terrainMap.Length; i++) lv.terrainMap[i] = TerrainType.Grass;
            return lv;
        }

        public static void Set(LevelDefinition lv, int col, int row, TerrainType t)
        {
            if (lv == null || lv.terrainMap == null) return;
            if (col < 0 || col >= lv.boardCols || row < 0 || row >= lv.boardRows) return;
            lv.terrainMap[row * lv.boardCols + col] = t;   // row 外层、col 内层
        }

        public static void SetRect(LevelDefinition lv, int c0, int r0, int c1, int r1, TerrainType t)
        {
            for (int c = c0; c <= c1; c++)
                for (int r = r0; r <= r1; r++)
                    Set(lv, c, r, t);
        }

        /// <summary>横贯一行，再把 gateCols 这些列挖回草地（城门/桥/浅滩）。</summary>
        public static void WallAcross(LevelDefinition lv, int row, params int[] gateCols)
        {
            for (int c = 0; c < lv.boardCols; c++) Set(lv, c, row, TerrainType.Wall);
            if (gateCols != null)
                foreach (var c in gateCols) Set(lv, c, row, TerrainType.Grass);
        }

        /// <summary>横贯一条河，再把 fordCols 这些列改成浅滩（可通行的森林）。</summary>
        public static void RiverAcross(LevelDefinition lv, int row, params int[] fordCols)
        {
            for (int c = 0; c < lv.boardCols; c++) Set(lv, c, row, TerrainType.River);
            if (fordCols != null)
                foreach (var c in fordCols) Set(lv, c, row, TerrainType.Forest);
        }

        /// <summary>双行大河（长江/黄河这种），中间留一条窄桥。</summary>
        public static void RiverBand(LevelDefinition lv, int row, int bridgeCol)
        {
            RiverAcross(lv, row);
            RiverAcross(lv, row + 1);
            Set(lv, bridgeCol, row, TerrainType.Forest);
            Set(lv, bridgeCol, row + 1, TerrainType.Forest);
        }

        /// <summary>造一座规整城池：上、左、右三面城墙，南面留门（我方从南门攻入）。</summary>
        public static void Fortress(LevelDefinition lv)
        {
            if (lv == null) return;
            int cols = lv.boardCols, rows = lv.boardRows;
            int top = 2, bottom = rows - 3;
            int gate = cols / 2;

            for (int c = 2; c <= cols - 3; c++)
            {
                if (c == gate) continue;                 // 南门
                Set(lv, c, bottom, TerrainType.Wall);
            }
            for (int r = top; r <= bottom; r++)
            {
                if (r == top) continue;
                Set(lv, 2, r, TerrainType.Wall);
                Set(lv, cols - 3, r, TerrainType.Wall);
            }

            // 城内一条南北大街
            if (top + 2 < bottom) Set(lv, gate, top + 1, TerrainType.Road);
            if (top + 2 < bottom) Set(lv, gate, top + 2, TerrainType.Road);
        }

        // ===== 敌人 =====

        public static void Add(LevelDefinition lv, PieceArchetype arch, int col, int row)
        {
            if (lv == null) return;
            lv.enemyPieces.Add(new EnemyPieceSpawn(arch, col, row));
        }

        /// <summary>摆一名具名敌将（优先取角色资产，缺失时按名册兜底造一个）。</summary>
        public static void AddHero(LevelDefinition lv, string heroName, int col, int row)
        {
            AddHero(lv, heroName, col, row, 1);
        }

        /// <summary>摆一名具名敌将，并直接指定练度（Boss 独占一档时用，避免被 Scale 统一拉平）。</summary>
        public static void AddHero(LevelDefinition lv, string heroName, int col, int row, int star)
        {
            if (lv == null) return;
            var def = Hero(heroName);
            var s = new EnemyPieceSpawn(def != null ? def.archetype : PieceArchetype.Bing, col, row);
            s.character = def;
            s.star = star < 1 ? 1 : star;
            lv.enemyPieces.Add(s);
        }

        // ===== 增援波次 =====

        /// <summary>
        /// 排一波增援：第 turn 回合开始时从敌方上沿进场。
        /// 守城/存活关靠它把压力往后推——开局摆满只会在门口排成一列。
        /// </summary>
        public static void Wave(LevelDefinition lv, int turn, string label, params PieceArchetype[] troops)
        {
            if (lv == null) return;
            if (lv.reinforcementWaves == null) lv.reinforcementWaves = new List<ReinforcementWave>();

            var w = new ReinforcementWave { turn = turn < 1 ? 1 : turn, label = label };
            if (troops != null) w.troops.AddRange(troops);
            lv.reinforcementWaves.Add(w);
        }

        /// <summary>统一抬升本关所有增援波次的练度（难度曲线调用，避免后期波次全是 1★）。</summary>
        public static void WaveStar(LevelDefinition lv, int star)
        {
            if (lv == null || lv.reinforcementWaves == null) return;
            if (star < 1) star = 1;

            foreach (var w in lv.reinforcementWaves)
                if (w != null && w.star < star) w.star = star;
        }

        // ===== 难度 =====
        //
        // Roguelike 的难度来自「玩家越打越强」，如果敌人一成不变，后期就会变成推土机。
        // 三个维度一起抬：练度（星级）、兵力（数量）、主将（额外加成）。
        // 具体每回给多少由各势力文件里的难度曲线决定，这里只提供工具。

        /// <summary>把本关所有敌人的练度抬到至少 star（已单独设得更高的保留）。</summary>
        public static void Scale(LevelDefinition lv, int star)
        {
            if (lv == null || lv.enemyPieces == null) return;
            if (star < 1) star = 1;
            foreach (var s in lv.enemyPieces)
                if (s != null && s.star < star) s.star = star;
        }

        /// <summary>单独强化一名具名敌将（Boss 的气血/攻击额外加成）。</summary>
        public static void Boost(LevelDefinition lv, string heroName, int bonusHealth, int bonusAttack)
        {
            if (lv == null || lv.enemyPieces == null || string.IsNullOrEmpty(heroName)) return;
            foreach (var s in lv.enemyPieces)
            {
                if (s == null || s.character == null) continue;
                if (s.character.displayName != heroName) continue;
                s.bonusHealth += bonusHealth;
                s.bonusAttack += bonusAttack;
                return;
            }
        }

        /// <summary>
        /// 补兵：在敌方半场（row 1 ~ rows/2-1）按固定顺序找空位，把 extra 依次摆上去。
        ///
        /// 只补不改：原有关卡阵容（含剧情指定坐标）保持不变，多出来的名额才由这里填，
        /// 所以后期关卡的敌人密度会自然上升。空位不够时宁可少摆，也不覆盖原有单位。
        /// </summary>
        public static void Reinforce(LevelDefinition lv, params PieceArchetype[] extra)
        {
            if (lv == null || lv.enemyPieces == null || extra == null || extra.Length == 0) return;

            int cols = lv.boardCols;
            int half = lv.boardRows / 2;
            if (half < 2) return;

            int idx = 0;
            for (int r = 1; r < half && idx < extra.Length; r++)
            {
                for (int d = 0; d < cols && idx < extra.Length; d++)
                {
                    int c = cols / 2 + ((d % 2 == 0) ? d / 2 : -(d + 1) / 2);
                    if (!IsFreeForEnemy(lv, c, r)) continue;
                    Add(lv, extra[idx], c, r);
                    idx++;
                }
            }
        }

        static bool IsFreeForEnemy(LevelDefinition lv, int col, int row)
        {
            if (col < 0 || col >= lv.boardCols || row < 0 || row >= lv.boardRows) return false;

            var t = TerrainAt(lv, col, row);
            if (t == TerrainType.River || t == TerrainType.Wall) return false;

            foreach (var s in lv.enemyPieces)
                if (s != null && s.col == col && s.row == row) return false;

            return true;
        }

        static TerrainType TerrainAt(LevelDefinition lv, int col, int row)
        {
            if (lv.terrainMap == null) return TerrainType.Grass;
            int i = row * lv.boardCols + col;
            if (i < 0 || i >= lv.terrainMap.Length) return TerrainType.Grass;
            return lv.terrainMap[i];
        }

        // ===== 胜利条件 =====

        public static void Stronghold(LevelDefinition lv, int col, int row)
        {
            if (lv == null) return;
            Set(lv, col, row, TerrainType.Stronghold);
            lv.strongholds.Add(new Coord(col, row));
        }

        public static void EscortGoal(LevelDefinition lv, int col, int row)
        {
            if (lv == null) return;
            lv.escortGoal = new Coord(col, row);
        }

        public static void Final(LevelDefinition lv)
        {
            if (lv != null) lv.isFinalLevel = true;
        }

        // ===== 奖励 =====

        /// <summary>配置本关的史实角色奖励池（名字查资产；查不到的记警告并跳过）。</summary>
        public static void Reward(LevelDefinition lv, params string[] names)
        {
            if (lv == null || names == null) return;
            foreach (var n in names)
            {
                var def = FindCharacter(n);
                if (def == null)
                {
                    Debug.LogWarning($"[故事线] 关卡「{lv.levelName}」的奖励角色「{n}」没有资产，已跳过");
                    continue;
                }
                if (!lv.rewardCharacters.Contains(def)) lv.rewardCharacters.Add(def);
            }
        }

        /// <summary>
        /// 锁定本关上阵名单：名单里的人必上，角色池里其他人连候选都进不去。
        /// 名额同步收成名单长度（主君不占名额，所以这是个上限而非硬绑）。
        /// 剧情关专用——「三英战吕布」这种必须由指定三人打的关，靠它挡住"带一队兵围殴"。
        /// </summary>
        public static void ForceParty(LevelDefinition lv, params string[] names)
        {
            if (lv == null || names == null) return;
            lv.fixedParty.Clear();

            foreach (var n in names)
            {
                var def = FindCharacter(n);
                if (def == null)
                {
                    Debug.LogWarning($"[故事线] 关卡「{lv.levelName}」的限定上阵角色「{n}」没有资产，已跳过");
                    continue;
                }
                if (!lv.fixedParty.Contains(def)) lv.fixedParty.Add(def);
            }

            if (lv.fixedParty.Count == 0) return;
            lv.playerSlotLimit = Mathf.Max(1, lv.fixedParty.Count);
        }

        /// <summary>锁死名单的总编成价（主君也要付，见 GameManager 的"摆上场才付"）。</summary>
        public static int PartyCost(LevelDefinition lv)
        {
            if (lv == null || !lv.HasFixedParty) return 0;
            int sum = 0;
            foreach (var d in lv.fixedParty) if (d != null) sum += d.Cost;
            return sum;
        }

        // ===== 角色查询 =====

        /// <summary>只查资产，不造兜底（奖励池必须用真资产，否则存档按名字回查会失败）。</summary>
        public static CharacterDefinition FindCharacter(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            return GameDataLibrary.Instance.FindCharacter(name);
        }

        /// <summary>取敌方主将：优先资产，缺失时按名册兜底造一个运行时角色。</summary>
        public static CharacterDefinition Hero(string name)
        {
            var def = FindCharacter(name);
            if (def != null) return def;

            // 缺资产的敌将不值得一条一条刷警告：33 回 × 每回几个敌将，
            // Console 会被几十条同样的提示淹掉，还要带堆栈。
            // 这里只登记名字，整局拼装完由 LogMissingHeroSummary 汇总成一条。
            RegisterMissingHero(name);

            var preset = Preset(name);
            return Named(preset.faction, name, preset.arch, preset.hp, preset.atk);
        }

        /// <summary>缺资产、走了运行时兜底的敌将（按首次出现顺序，去重）。</summary>
        public static IReadOnlyList<string> MissingHeroes => missingHeroes;

        static readonly List<string> missingHeroes = new List<string>();
        static readonly HashSet<string> missingHeroSet = new HashSet<string>();
        static int missingSummaryCount = -1;

        static void RegisterMissingHero(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (missingHeroSet.Add(name)) missingHeroes.Add(name);
        }

        /// <summary>
        /// 把"哪些敌将缺角色资产"汇总成一条提示打出来。
        ///
        /// 这不是错误：兜底角色能正常打，只是没有立绘/技能配置。
        /// 想彻底消掉这条提示，就在 Resources/GameData/Characters 下补这些角色资产。
        /// 只在清单变长时重打（换主君开新线会多出几位敌将）。
        /// </summary>
        public static void LogMissingHeroSummary()
        {
            if (missingHeroes.Count == 0) return;
            if (missingHeroes.Count == missingSummaryCount) return;
            missingSummaryCount = missingHeroes.Count;

            Debug.LogWarning($"[故事线] {missingHeroes.Count} 位敌将没有角色资产，已按名册预设生成运行时兜底角色" +
                             $"（补上资产即可消除本条）：{string.Join("、", missingHeroes)}");
        }

        /// <summary>运行时构造的具名角色（仅用于敌将，不进玩家角色池）。</summary>
        public static CharacterDefinition Named(Faction faction, string name,
            PieceArchetype arch, int hp, int atk)
        {
            var d = ScriptableObject.CreateInstance<CharacterDefinition>();
            d.displayName = name;
            d.faction = faction;
            d.archetype = arch;

            // 名册里的 hp/atk 是"档位"而非绝对值：
            //   血 3 = 该棋职基线，4 = 一流猛将（+1），2 = 守将（-1）；
            //   攻 2~4 映射为 1~3（敌将可以略高于基线攻，作为关卡压力）。
            //
            // 为什么要做这层换算而不是直接写死：名册有 60 多行，
            // 每换一次数值刻度就要重写一遍全表，且一定会漏。让基线由 StatModel 提供，
            // 以后调平衡只改 StatModel，名册的相对强弱关系原样保留。
            int baseHp = StatModel.ArchetypeHealth(arch);
            d.baseHealth = Mathf.Max(1, baseHp + (hp - 3));
            d.baseAttack = Mathf.Clamp(atk - 1, 1, 3);
            d.rarity = Rarity.Epic;
            d.description = "";
            return d;
        }

        struct HeroPreset
        {
            public Faction faction;
            public PieceArchetype arch;
            public int hp, atk;
        }

        /// <summary>
        /// 敌将兜底名册：只有「资产里没有的敌方主将」才会用到。
        /// 数值按武将分量粗略给：一流 4/4，二流 3/3，守将 3/2。
        /// </summary>
        static HeroPreset Preset(string name)
        {
            switch (name)
            {
                // 一流猛将
                case "颜良": return P(Faction.Qun, PieceArchetype.Ju, 4, 4);
                case "文丑": return P(Faction.Qun, PieceArchetype.Ma, 4, 3);
                case "华雄": return P(Faction.Qun, PieceArchetype.Ju, 4, 3);
                case "纪灵": return P(Faction.Qun, PieceArchetype.Ju, 3, 3);
                case "张任": return P(Faction.Shu, PieceArchetype.Ju, 3, 3);
                case "高沛": return P(Faction.Shu, PieceArchetype.Bing, 3, 2);
                case "淳于琼": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "蹋顿": return P(Faction.Qun, PieceArchetype.Ma, 4, 3);
                case "韩玄": return P(Faction.Shu, PieceArchetype.Jiang, 3, 2);
                case "黄祖": return P(Faction.Shu, PieceArchetype.Ju, 3, 3);
                case "刘繇": return P(Faction.Shu, PieceArchetype.Jiang, 3, 2);
                case "王朗": return P(Faction.Wei, PieceArchetype.Xiang, 3, 1);
                case "朱光": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "袁尚": return P(Faction.Qun, PieceArchetype.Ju, 3, 2);
                case "袁术": return P(Faction.Qun, PieceArchetype.Jiang, 3, 2);
                case "李傕": return P(Faction.Qun, PieceArchetype.Ma, 4, 3);
                case "郭汜": return P(Faction.Qun, PieceArchetype.Ju, 3, 3);
                case "马谡": return P(Faction.Shu, PieceArchetype.Xiang, 3, 1);
                case "丁原": return P(Faction.Qun, PieceArchetype.Jiang, 3, 2);
                case "韩综": return P(Faction.Wei, PieceArchetype.Ju, 3, 2);
                case "诸葛诞": return P(Faction.Wei, PieceArchetype.Jiang, 4, 3);
                case "满宠": return P(Faction.Wei, PieceArchetype.Shi, 3, 2);
                case "曹休": return P(Faction.Wei, PieceArchetype.Ma, 3, 3);
                case "徐荣": return P(Faction.Qun, PieceArchetype.Ma, 4, 3);
                case "张绣": return P(Faction.Qun, PieceArchetype.Ma, 4, 3);
                case "蔡阳": return P(Faction.Wei, PieceArchetype.Ju, 3, 3);
                case "王凌": return P(Faction.Wei, PieceArchetype.Jiang, 3, 3);
                case "陈登": return P(Faction.Wei, PieceArchetype.Xiang, 3, 1);
                case "士燮": return P(Faction.Qun, PieceArchetype.Jiang, 3, 2);
                case "夏侯渊": return P(Faction.Wei, PieceArchetype.Jiang, 4, 3);
                case "夏侯惇": return P(Faction.Wei, PieceArchetype.Ju, 3, 3);
                case "司马懿": return P(Faction.Wei, PieceArchetype.Xiang, 4, 2);
                case "曹操": return P(Faction.Wei, PieceArchetype.Jiang, 4, 3);
                case "吕布": return P(Faction.Qun, PieceArchetype.Ju, 5, 4);
                case "关羽": return P(Faction.Shu, PieceArchetype.Ju, 4, 4);
                case "张飞": return P(Faction.Shu, PieceArchetype.Ma, 4, 4);
                case "赵云": return P(Faction.Shu, PieceArchetype.Ma, 3, 3);
                case "刘备": return P(Faction.Shu, PieceArchetype.Jiang, 3, 2);
                case "孔明": return P(Faction.Shu, PieceArchetype.Xiang, 3, 1);
                case "周瑜": return P(Faction.Wu, PieceArchetype.Pao, 4, 3);
                case "孙权": return P(Faction.Wu, PieceArchetype.Jiang, 3, 2);
                case "甘宁": return P(Faction.Wu, PieceArchetype.Ma, 4, 3);
                case "黄盖": return P(Faction.Wu, PieceArchetype.Ju, 4, 3);
                case "陆逊": return P(Faction.Wu, PieceArchetype.Xiang, 4, 2);

                // —— 蜀汉 33 回新增（Docs/蜀汉故事线-好结局-关卡剧情.md 第六节）——
                case "车胄": return P(Faction.Wei, PieceArchetype.Jiang, 3, 2);
                case "王忠": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "刘岱": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "蔡瑁": return P(Faction.Qun, PieceArchetype.Jiang, 3, 2);
                case "张允": return P(Faction.Qun, PieceArchetype.Bing, 3, 2);
                case "于禁": return P(Faction.Wei, PieceArchetype.Ju, 4, 3);
                case "庞德": return P(Faction.Wei, PieceArchetype.Ma, 4, 4);
                case "董衡": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "成何": return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
                case "潘璋": return P(Faction.Wu, PieceArchetype.Ju, 3, 3);
                case "马忠": return P(Faction.Wu, PieceArchetype.Ma, 3, 2);
                case "徐盛": return P(Faction.Wu, PieceArchetype.Ju, 3, 3);
                case "丁奉": return P(Faction.Wu, PieceArchetype.Ma, 3, 3);
                case "吴懿": return P(Faction.Shu, PieceArchetype.Jiang, 3, 2);
                case "刘璝": return P(Faction.Shu, PieceArchetype.Bing, 3, 2);
                case "王双": return P(Faction.Wei, PieceArchetype.Ju, 4, 3);
                case "郭淮": return P(Faction.Wei, PieceArchetype.Jiang, 4, 3);
                case "费曜": return P(Faction.Wei, PieceArchetype.Ma, 3, 3);
                case "司马昭": return P(Faction.Wei, PieceArchetype.Jiang, 4, 3);
                case "曹叡": return P(Faction.Wei, PieceArchetype.Jiang, 3, 2);
                case "孙礼": return P(Faction.Wei, PieceArchetype.Ju, 3, 3);
                case "吕蒙": return P(Faction.Wu, PieceArchetype.Shi, 4, 3);

                default: return P(Faction.Wei, PieceArchetype.Bing, 3, 2);
            }
        }

        static HeroPreset P(Faction f, PieceArchetype a, int hp, int atk)
            => new HeroPreset { faction = f, arch = a, hp = hp, atk = atk };
    }
}
