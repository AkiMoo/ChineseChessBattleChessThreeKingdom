#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using WuxiaChess.Whitebox;

/// <summary>
/// 一键生成基础游戏数据资源（角色/主君/关卡）。
/// 菜单：工具/武侠象棋/生成基础数据
/// </summary>
public static class GameDataBootstrap
{
    // 必须放在 Resources 下，GameDataLibrary 用 Resources.LoadAll 按名字回查。
    // 若改到 Resources 之外，存档将无法恢复（回查全部返回 null）。
    const string DataRoot = "Assets/Resources/GameData";
    const string CharDir = DataRoot + "/Characters";
    const string LordDir = DataRoot + "/Lords";
    const string LevelDir = DataRoot + "/Levels";
    const string SynergyDir = DataRoot + "/Synergies";
    const string EffectDir = DataRoot + "/SynergyEffects";
    const string AuraDir = DataRoot + "/Auras";

    /// <summary>
    /// 首次加载时自动补齐缺失的数据（如新增角色/羁绊后无需手动点菜单）。
    /// 用 SessionState 保证每次 Unity 会话只跑一次。
    /// </summary>
    [InitializeOnLoadMethod]
    static void AutoGenerateOnLoad()
    {
        const string DoneKey = "WuxiaChess.GameDataGenerated.v2";
        if (SessionState.GetBool(DoneKey, false)) return;
        SessionState.SetBool(DoneKey, true);
        EditorApplication.delayCall += () =>
        {
            // 黄盖缺失时说明是旧数据集，需要重新生成
            if (AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                    CharDir + "/Character_黄盖.asset") == null)
            {
                Debug.Log("[武侠象棋] 检测到新增角色（黄盖），自动重新生成基础数据…");
                GenerateAll();
            }
        };
    }

    [MenuItem("工具/武侠象棋/生成基础数据")]
    public static void GenerateAll()
    {
        EnsureDir(CharDir);
        EnsureDir(LordDir);
        EnsureDir(LevelDir);
        EnsureDir(SynergyDir);
        EnsureDir(EffectDir);
        EnsureDir(AuraDir);

        // ===== 蜀 =====
        var liubei = MakeChar("刘备", Faction.Shu, Rarity.Legend, PieceArchetype.Jiang,
            "汉室宗亲，仁德布于四海。", "仁德", "回合开始最虚弱友军恢复气血。", SkillType.Passive);
        var guanyu = MakeChar("关羽", Faction.Shu, Rarity.Epic, PieceArchetype.Ju,
            "武圣关云长，义薄云天。", "武圣", "击杀敌方后，本回合攻击范围+1。", SkillType.Passive);
        var zhangfei = MakeChar("张飞", Faction.Shu, Rarity.Epic, PieceArchetype.Ju,
            "燕人张翼德，万夫不当之勇。", "咆哮", "与刘备相邻时攻击力翻倍。", SkillType.Passive);
        var zhaoyun = MakeChar("赵云", Faction.Shu, Rarity.Rare, PieceArchetype.Ma,
            "常山赵子龙，一身是胆。", "龙胆", "移动后仍可攻击，且攻击力 +1。", SkillType.Passive);
        var kongming = MakeChar("孔明", Faction.Shu, Rarity.Epic, PieceArchetype.Xiang,
            "卧龙先生，运筹帷幄。", "八阵", "每回合生成一个临时障碍格，阻挡敌方。", SkillType.Active, 1);

        // ===== 吴 =====
        var zhouyu = MakeChar("周瑜", Faction.Wu, Rarity.Epic, PieceArchetype.Pao,
            "江东美周郎，火烧赤壁。", "火攻", "炮吃子时额外焚烧目标相邻一格。", SkillType.Passive);
        var ganning = MakeChar("甘宁", Faction.Wu, Rarity.Rare, PieceArchetype.Ma,
            "锦帆贼甘兴霸，百骑劫营。", "奇袭", "移动越远，攻击力越高。", SkillType.Passive);
        var sunquan = MakeChar("孙权", Faction.Wu, Rarity.Legend, PieceArchetype.Jiang,
            "生子当如孙仲谋。", "制衡", "我方全体移动力 +1。", SkillType.Passive);
        var huanggai = MakeChar("黄盖", Faction.Wu, Rarity.Rare, PieceArchetype.Bing,
            "江东老将黄公覆，苦肉诈降建奇功。", "苦肉", "受伤后攻击力提升，越战越勇。", SkillType.Passive);

        // ===== 魏 =====
        var xiahou = MakeChar("夏侯惇", Faction.Wei, Rarity.Rare, PieceArchetype.Ju,
            "独眼夏侯，拔矢啖睛。", "刚烈", "受伤后攻击力提升。", SkillType.Passive);
        var simayi = MakeChar("司马懿", Faction.Wei, Rarity.Epic, PieceArchetype.Xiang,
            "冢虎司马懿，隐忍待发。", "鬼谋", "可预知敌方下一步行动。", SkillType.Passive);
        var caocao = MakeChar("曹操", Faction.Wei, Rarity.Legend, PieceArchetype.Jiang,
            "治世之能臣，乱世之奸雄。", "奸雄", "友军击杀敌方后永久+1攻击范围。", SkillType.Passive);

        // ===== 群雄 =====
        var lvbu = MakeChar("吕布", Faction.Qun, Rarity.Legend, PieceArchetype.Ju,
            "人中吕布，马中赤兔。", "无双", "全体攻击力+1，但每回合有概率失控。", SkillType.Passive);
        var chengong = MakeChar("陈宫", Faction.Qun, Rarity.Rare, PieceArchetype.Pao,
            "刚直烈性陈公台。", "谋断", "炮的攻击不受河界限制。", SkillType.Passive);

        // ===== 主君光环实现 =====
        var rendeAura = MakeEffect<RendeAura>("Aura_仁德", a =>
        {
            a.description = "每回合开始最虚弱友军恢复2气血";
            a.healAmount = 2;
        });
        var zhihengAura = MakeEffect<ZhihengAura>("Aura_制衡", a =>
        {
            a.description = "我方全体移动力 +1";
            a.extraMoveRange = 1;
        });
        var jianxiongAura = MakeEffect<JianxiongAura>("Aura_奸雄", a =>
        {
            a.description = "友军每击杀一个敌方，本局攻击力+1（上限+5）";
            a.attackPerKill = 1;
            a.maxBonus = 5;
        });

        // ===== 主君 =====
        MakeLord("刘备", Faction.Shu, "汉室宗亲，仁德布于四海。", "仁德", "回合开始最虚弱友军恢复2气血。",
            new[] { liubei, guanyu, zhangfei }, rendeAura);
        MakeLord("孙权", Faction.Wu, "生子当如孙仲谋。", "制衡", "我方全体移动力 +1。",
            new[] { zhouyu, ganning, huanggai }, zhihengAura);
        MakeLord("曹操", Faction.Wei, "治世之能臣，乱世之奸雄。", "奸雄", "友军击杀后本局攻击力+1（上限+5）。",
            new[] { xiahou, simayi }, jianxiongAura);
        MakeLord("吕布", Faction.Qun, "人中吕布，马中赤兔。", "无双", "全体攻击力+1（有失控风险）。",
            new[] { chengong });

        // ===== 关卡（5 关串联，覆盖多种胜利条件）=====
        // 战棋化后不再受"象棋 9×10"限制，尺寸逐关放大，制造推进感。

        // 第1关：歼灭（教学，小场地）
        MakeLevel("第一关·初阵", 10, 10, 3, false,
            VictoryType.Annihilate);

        // 第2关：防守 8 回合（隘口 + 河流横贯）
        MakeLevel("第二关·隘口", 13, 12, 4, false,
            VictoryType.Defend, turnLimit: 8,
            riverRows: new[] { 6 },
            forestCells: new[]
            {
                new Coord(3, 5), new Coord(6, 5), new Coord(9, 5),
                new Coord(3, 7), new Coord(6, 7), new Coord(9, 7),
                new Coord(2, 2), new Coord(10, 2),
            });

        // 第3关：占领据点（中央要塞，四角山地）
        MakeLevel("第三关·夺寨", 13, 13, 4, false,
            VictoryType.Seize,
            strongholds: new[] { new Coord(6, 6) },
            mountainCells: new[]
            {
                new Coord(4, 4), new Coord(8, 4),
                new Coord(4, 8), new Coord(8, 8),
                new Coord(6, 3), new Coord(6, 9),
            });

        // 第4关：存活 10 回合（兵力劣势，山地周旋）
        MakeLevel("第四关·困守", 14, 14, 3, false,
            VictoryType.Survive, turnLimit: 10,
            mountainCells: new[]
            {
                new Coord(3, 4), new Coord(10, 4),
                new Coord(3, 9), new Coord(10, 9),
                new Coord(6, 7), new Coord(7, 7),
                new Coord(5, 11), new Coord(8, 11),
            });

        // 第5关：决战（歼灭 + 城墙分割战场）
        MakeLevel("第五关·决战", 16, 14, 6, true,
            VictoryType.Annihilate,
            wallCells: new[]
            {
                // 横向城墙带，中间留缺口
                new Coord(4, 7), new Coord(5, 7), new Coord(6, 7),
                new Coord(9, 7), new Coord(10, 7), new Coord(11, 7),
                // 两侧纵向短墙
                new Coord(2, 4), new Coord(2, 5),
                new Coord(13, 4), new Coord(13, 5),
                new Coord(2, 8), new Coord(2, 9),
                new Coord(13, 8), new Coord(13, 9),
            });

        // ===== 羁绊 =====
        var taoyuanEffect = MakeEffect<TaoyuanEffect>("Effect_桃园结义", e =>
        {
            e.description = "三兄弟同心：攻击+1，移动力+1";
            e.attackBonus = 1;
            e.moveRangeBonus = 1;
        });
        MakeSynergy("桃园结义", "刘备、关羽、张飞连成一片，义结金兰。",
            new[] { liubei, guanyu, zhangfei }, taoyuanEffect);

        // 「苦肉计」：周瑜打黄盖，一个愿打一个愿挨。
        // 周瑜与黄盖在菱形盘上相邻时，二人攻击力提升、移动力提升。
        var kurouEffect = MakeEffect<KurouEffect>("Effect_苦肉计", e =>
        {
            e.description = "周瑜打黄盖：二人攻击+2，移动力+1";
            e.attackBonus = 2;
            e.moveRangeBonus = 1;
        });
        MakeSynergy("苦肉计", "周瑜打黄盖，一个愿打一个愿挨。二人相邻则士气大振。",
            new[] { zhouyu, huanggai }, kurouEffect);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[武侠象棋] 基础数据已生成到 {DataRoot}/（Resources 下，存档可回查）");
    }

    static T MakeEffect<T>(string name, System.Action<T> configure) where T : ScriptableObject
    {
        // 光环类资源放到 Auras 目录，羁绊效果放到 SynergyEffects 目录
        string dir = name.StartsWith("Aura_") ? AuraDir : EffectDir;
        string path = $"{dir}/{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<T>();
        configure?.Invoke(asset);
        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
        return asset;
    }

    static SynergyDefinition MakeSynergy(string name, string desc,
        CharacterDefinition[] required, params SynergyEffect[] effects)
    {
        string path = $"{SynergyDir}/Synergy_{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<SynergyDefinition>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<SynergyDefinition>();

        asset.synergyName = name;
        asset.description = desc;
        asset.requiredCharacters = new List<CharacterDefinition>(required);
        asset.requireAdjacent = true;
        asset.effects = new List<SynergyEffect>(effects);

        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
        return asset;
    }

    static CharacterDefinition MakeChar(string name, Faction f, Rarity r, PieceArchetype a,
        string desc, string skillName, string skillDesc, SkillType st, int cost = 0)
    {
        string path = $"{CharDir}/Character_{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<CharacterDefinition>();

        asset.displayName = name;
        asset.faction = f;
        asset.rarity = r;
        asset.archetype = a;
        asset.description = desc;
        asset.skillName = skillName;
        asset.skillDescription = skillDesc;
        asset.skillType = st;
        asset.skillCost = cost;

        // 气血：按稀有度（传说最耐打）
        asset.baseHealth = r == Rarity.Legend ? 4 : (r == Rarity.Epic ? 3 : 2);

        // 攻击力：按棋职定位（车炮高攻、将帅均衡、马兵低攻）
        int atk;
        switch (a)
        {
            case PieceArchetype.Ju:  atk = 3; break;   // 车：重攻击
            case PieceArchetype.Pao: atk = 3; break;   // 炮：重攻击
            case PieceArchetype.Ma:  atk = 2; break;   // 马：中攻击
            case PieceArchetype.Xiang: atk = 1; break; // 象：低攻高辅
            case PieceArchetype.Shi: atk = 1; break;   // 士：低攻
            case PieceArchetype.Bing: atk = 2; break;  // 兵：中攻击
            default: atk = 2; break;                   // 将：均衡
        }
        // 传说角色额外 +1 攻击
        if (r == Rarity.Legend) atk += 1;
        asset.baseAttack = atk;

        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
        return asset;
    }

    static LordDefinition MakeLord(string name, Faction f, string desc,
        string auraName, string auraDesc, CharacterDefinition[] starting,
        LordAura auraLogic = null)
    {
        string path = $"{LordDir}/Lord_{name}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<LordDefinition>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<LordDefinition>();

        asset.displayName = name;
        asset.faction = f;
        asset.description = desc;
        asset.auraName = auraName;
        asset.auraDescription = auraDesc;
        asset.startingCharacters = new List<CharacterDefinition>(starting);
        asset.auraLogic = auraLogic;

        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
        return asset;
    }

    static LevelDefinition MakeLevel(string name, int cols, int rows, int slotLimit, bool isFinal,
        VictoryType victory = VictoryType.Annihilate,
        int turnLimit = 0,
        Coord[] strongholds = null,
        int[] riverRows = null,
        Coord[] forestCells = null,
        Coord[] mountainCells = null,
        Coord[] wallCells = null)
    {
        string path = $"{LevelDir}/Level_{name.Replace("·", "_")}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
        bool isNew = asset == null;
        if (isNew) asset = ScriptableObject.CreateInstance<LevelDefinition>();

        asset.levelName = name;
        asset.boardCols = cols;
        asset.boardRows = rows;
        asset.playerSlotLimit = slotLimit;
        asset.isFinalLevel = isFinal;

        // ===== 胜利条件 =====
        asset.victoryType = victory;
        asset.turnLimit = turnLimit;
        asset.strongholds = strongholds != null
            ? new List<Coord>(strongholds) : new List<Coord>();

        // ===== 地形（有任一地形配置才切到 Quick 模式）=====
        bool hasTerrain = (riverRows != null && riverRows.Length > 0)
                       || (forestCells != null && forestCells.Length > 0)
                       || (mountainCells != null && mountainCells.Length > 0)
                       || (wallCells != null && wallCells.Length > 0)
                       || (strongholds != null && strongholds.Length > 0);

        asset.terrainLayout = hasTerrain ? TerrainLayoutMode.Quick : TerrainLayoutMode.AllGrass;
        asset.riverRows = riverRows != null ? new List<int>(riverRows) : new List<int>();
        asset.forestCells = forestCells != null ? new List<Coord>(forestCells) : new List<Coord>();
        asset.mountainCells = mountainCells != null ? new List<Coord>(mountainCells) : new List<Coord>();
        asset.wallCells = wallCells != null ? new List<Coord>(wallCells) : new List<Coord>();

        // ===== 敌方阵容：按棋职在顶部铺开 =====
        asset.enemyPieces = new List<EnemyPieceSpawn>();
        int enemyCount = slotLimit + 2;

        // 防守/存活关：多给敌人（压力来源）
        if (victory == VictoryType.Defend || victory == VictoryType.Survive)
            enemyCount += 2;

        int mid = cols / 2;
        for (int i = 0; i < enemyCount; i++)
        {
            var arch = i % 3 == 0 ? PieceArchetype.Ju : (i % 3 == 1 ? PieceArchetype.Ma : PieceArchetype.Bing);
            int col = Mathf.Clamp(mid - enemyCount / 2 + i, 0, cols - 1);
            int row = (i % 3 == 0) ? 0 : 2;

            // 避免与地形/据点重叠：落在城墙或据点上时换行
            var spawn = new Coord(col, row);
            if (IsBlockedSpawn(spawn, asset))
                spawn = new Coord(col, 1);

            asset.enemyPieces.Add(new EnemyPieceSpawn(arch, spawn.col, spawn.row));
        }

        if (isNew) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
        return asset;
    }

    /// <summary>出生点是否与城墙/据点冲突（冲突则需换位，否则棋子不可通行）。</summary>
    static bool IsBlockedSpawn(Coord c, LevelDefinition lv)
    {
        if (lv.wallCells != null && lv.wallCells.Contains(c)) return true;
        if (lv.strongholds != null && lv.strongholds.Contains(c)) return true;
        return false;
    }

    static void EnsureDir(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
            AssetDatabase.Refresh();
        }
    }
}
#endif
