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
        const string DoneKey = "WuxiaChess.GameDataGenerated.v3";
        if (SessionState.GetBool(DoneKey, false)) return;
        SessionState.SetBool(DoneKey, true);
        EditorApplication.delayCall += () =>
        {
            // 王平缺失时说明是旧数据集（蜀汉 33 回新增了 9 名奖励角色），需要重新生成
            if (AssetDatabase.LoadAssetAtPath<CharacterDefinition>(
                    CharDir + "/Character_王平.asset") == null)
            {
                Debug.Log("[武侠象棋] 检测到新增角色（蜀汉线扩充），自动重新生成基础数据…");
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
        // 张飞 = 马：刘关张对应将/车/马三子。马基础攻击只有 2，他这里破例给 3（猛将）。
        // 「咆哮」是位移技：攻击后把身边八格敌军震退，退路被堵者受伤——拆阵型，不靠友军。
        var zhangfei = MakeChar("张飞", Faction.Shu, Rarity.Epic, PieceArchetype.Ma,
            "燕人张翼德，万夫不当之勇。", "咆哮", "攻击后震退相邻八格的敌军，退路被堵者受 1 点伤害。", SkillType.Passive,
            0, null, 3);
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
        // 吕布 = 车，但起手攻击力故意压到 2（车常规是 4）：他的强度长在「方天画戟」上——
        // 贯穿身后一整条线各 1 点，且每 2 回合 +1 攻（封顶 +4）。拖到第 8 回合就是 6 攻的车，
        // 所以「斩首吕布」是限时题：要么趁他弱的时候拆掉门闩，要么被他越拖越强地一戟一个。
        var lvbu = MakeChar("吕布", Faction.Qun, Rarity.Legend, PieceArchetype.Ju,
            "人中吕布，马中赤兔。", "方天画戟",
            "攻击后戟势贯穿身后同一直线敌军，各受 1 点伤害；每 2 回合攻击力 +1（最多 +4）。",
            SkillType.Passive, 0, null, 2);
        var chengong = MakeChar("陈宫", Faction.Qun, Rarity.Rare, PieceArchetype.Pao,
            "刚直烈性陈公台。", "谋断", "炮的攻击不受河界限制。", SkillType.Passive);

        // ===== 扩充角色：四势力故事线的史实奖励池 =====
        // 每关的奖励角色都在这里落地成资产（Resources 下，存档可回查）。
        // 技能目前只做展示（skillLogic 为空），数值由 MakeChar 按稀有度/棋职统一给。

        // —— 蜀 ——
        MakeChar("孟获", Faction.Shu, Rarity.Rare, PieceArchetype.Ju,
            "南中蛮王，象阵冲撞。", "蛮勇", "受到伤害后攻击力 +1（可叠加）。", SkillType.Passive);

        // —— 蜀汉 33 回（好结局版）新增奖励角色 ——
        // 见 Docs/蜀汉故事线-好结局-关卡剧情.md 第五节：不落地成资产，Reward() 会静默跳过。
        MakeChar("糜竺", Faction.Shu, Rarity.Rare, PieceArchetype.Shi,
            "东海糜子仲，散尽家财助先主。", "输粮", "每回合开始，相邻友军恢复 1 点气血。", SkillType.Passive);
        MakeChar("孙乾", Faction.Shu, Rarity.Rare, PieceArchetype.Xiang,
            "北海孙公祐，长于辞令。", "舌辩", "相邻敌军攻击力 -1。", SkillType.Passive);
        MakeChar("周仓", Faction.Shu, Rarity.Rare, PieceArchetype.Ju,
            "关羽帐下扛刀将，忠勇无双。", "扛刀", "与关羽相邻时攻击力 +2。", SkillType.Passive);
        MakeChar("关平", Faction.Shu, Rarity.Rare, PieceArchetype.Ma,
            "关羽义子，随父征战。", "随父", "与关羽相邻时移动力 +1。", SkillType.Passive);
        MakeChar("马良", Faction.Shu, Rarity.Rare, PieceArchetype.Xiang,
            "襄阳马季常，眉中有白毛，才学出众。", "白眉", "每回合可查看一名敌军的攻击范围。", SkillType.Active, 1);
        MakeChar("严颜", Faction.Shu, Rarity.Rare, PieceArchetype.Ju,
            "巴郡老将，宁死不降，张飞义释之。", "断后", "受到攻击时减免 1 点伤害。", SkillType.Passive);
        MakeChar("马岱", Faction.Shu, Rarity.Rare, PieceArchetype.Ma,
            "马超从弟，沉稳果决。", "斩逆", "对敌方主将伤害 +2。", SkillType.Passive);
        MakeChar("廖化", Faction.Shu, Rarity.Rare, PieceArchetype.Bing,
            "蜀中无大将，廖化作先锋。", "坚韧", "气血低于一半时攻击力 +1。", SkillType.Passive);
        MakeChar("王平", Faction.Shu, Rarity.Rare, PieceArchetype.Shi,
            "街亭谏马谡，谨慎持重。", "谨慎", "原地不动的回合防御 +2。", SkillType.Passive);

        // 长沙收黄忠、魏延，落凤坡折庞统，定军山用法正，葭萌关降马超，七擒孟获，天水收姜维——
        // 这七位是 33 回里绕不开的奖励人，缺了奖励池就会空。
        // 每个角色只在这里定义一次（MakeChar 会覆盖同名资产，重复定义会让先写的那份失效）。
        MakeChar("黄忠", Faction.Shu, Rarity.Epic, PieceArchetype.Ju,
            "南阳黄汉升，年近六旬仍开二石弓。", "老当益壮", "气血越低，攻击力越高。", SkillType.Passive);
        MakeChar("魏延", Faction.Shu, Rarity.Rare, PieceArchetype.Ju,
            "义阳魏文长，勇猛过人。", "奇谋", "主动技能：与相邻友军交换位置。", SkillType.Active, 1);
        MakeChar("庞统", Faction.Shu, Rarity.Epic, PieceArchetype.Xiang,
            "襄阳凤雏，与卧龙齐名。", "连环", "主动技能：使一名敌军本回合无法移动。", SkillType.Active, 1);
        MakeChar("法正", Faction.Shu, Rarity.Rare, PieceArchetype.Shi,
            "扶风法孝直，善奇谋。", "奇画", "相邻友军攻击力 +1。", SkillType.Passive);
        MakeChar("马超", Faction.Shu, Rarity.Epic, PieceArchetype.Ma,
            "西凉锦马超，威震羌胡。", "西凉铁骑", "移动 3 格以上时攻击力 +2。", SkillType.Passive);
        MakeChar("姜维", Faction.Shu, Rarity.Epic, PieceArchetype.Ma,
            "天水姜伯约，继丞相之志。", "继志", "友军阵亡后攻击力 +1。", SkillType.Passive);

        // —— 魏 ——
        MakeChar("张辽", Faction.Wei, Rarity.Epic, PieceArchetype.Ma,
            "雁门张文远，八百破十万，威震逍遥津。", "突袭", "移动后若与敌军相邻，立即追加一击。", SkillType.Active, 1);
        MakeChar("许褚", Faction.Wei, Rarity.Rare, PieceArchetype.Ju,
            "虎痴许仲康，裸衣斗马超。", "虎痴", "受到攻击时反弹 1 点伤害。", SkillType.Passive);
        MakeChar("徐晃", Faction.Wei, Rarity.Rare, PieceArchetype.Ju,
            "河东徐公明，长驱直入，治军如周亚夫。", "长驱", "沿同一方向连走两格。", SkillType.Active, 1);
        MakeChar("曹仁", Faction.Wei, Rarity.Rare, PieceArchetype.Shi,
            "曹子孝，守城如铁，江陵三月不下。", "据守", "原地不动的回合，防御 +1。", SkillType.Passive);
        MakeChar("郭嘉", Faction.Wei, Rarity.Epic, PieceArchetype.Xiang,
            "鬼才郭奉孝，十胜十败，算无遗策。", "遗计", "预知敌方下一步意图。", SkillType.Active, 1);
        MakeChar("荀彧", Faction.Wei, Rarity.Rare, PieceArchetype.Shi,
            "王佐之才荀文若，居中持重。", "驱虎", "使一名敌军本回合攻击另一名敌军。", SkillType.Active, 1);
        MakeChar("张郃", Faction.Wei, Rarity.Rare, PieceArchetype.Ma,
            "张儁乂，巧变无穷，料战势地形。", "巧变", "斜向移动也可吃子。", SkillType.Passive);
        MakeChar("邓艾", Faction.Wei, Rarity.Epic, PieceArchetype.Bing,
            "邓士载，阴平偷渡，裹毡推转而下。", "偷渡", "可穿过山地与森林。", SkillType.Active, 1);

        // —— 吴 ——
        MakeChar("孙策", Faction.Wu, Rarity.Epic, PieceArchetype.Ju,
            "江东小霸王孙伯符，挟死一将，喝死一将。", "霸王", "击杀敌方后立刻再行动一次。", SkillType.Passive);
        MakeChar("太史慈", Faction.Wu, Rarity.Rare, PieceArchetype.Ma,
            "东莱太史子义，猿臂善射，弦不虚发。", "神射", "隔一格攻击直线上的敌军。", SkillType.Active, 1);
        MakeChar("吕蒙", Faction.Wu, Rarity.Epic, PieceArchetype.Shi,
            "吴下阿蒙，白衣渡江，士别三日。", "白衣", "伪装：敌方不会主动攻击本回合。", SkillType.Active, 1);
        MakeChar("陆逊", Faction.Wu, Rarity.Epic, PieceArchetype.Xiang,
            "陆伯言，火烧连营七百里。", "火烧", "点燃一格森林，伤害经过的敌军。", SkillType.Active, 2);
        MakeChar("鲁肃", Faction.Wu, Rarity.Rare, PieceArchetype.Shi,
            "鲁子敬，指囷相赠，力主孙刘之盟。", "缔盟", "相邻友军攻击力 +1。", SkillType.Passive);
        MakeChar("周泰", Faction.Wu, Rarity.Rare, PieceArchetype.Ju,
            "周幼平，身被十二创，肌肤如刻画。", "护主", "相邻友军受击时，由本将承受伤害。", SkillType.Passive);
        MakeChar("诸葛恪", Faction.Wu, Rarity.Rare, PieceArchetype.Xiang,
            "诸葛元逊，少有辩才，东兴筑堤破魏。", "刚愎", "攻击力随场上敌军数量提升。", SkillType.Passive);

        // —— 群雄 ——
        MakeChar("董卓", Faction.Qun, Rarity.Epic, PieceArchetype.Jiang,
            "西凉董仲颖，废立天子，焚洛阳。", "暴虐", "击杀敌方后恢复 1 点气血。", SkillType.Passive);
        MakeChar("张角", Faction.Qun, Rarity.Epic, PieceArchetype.Xiang,
            "太平道人张角，苍天已死，黄天当立。", "太平", "治疗相邻友军 1 点气血。", SkillType.Active, 1);
        MakeChar("华雄", Faction.Qun, Rarity.Rare, PieceArchetype.Ju,
            "关西华雄，身长九尺，虎体狼腰。", "斩将", "对将/帅伤害翻倍。", SkillType.Passive);
        MakeChar("袁绍", Faction.Qun, Rarity.Rare, PieceArchetype.Jiang,
            "四世三公袁本初，门生故吏遍天下。", "名门", "开局额外获得 1 点行动力。", SkillType.Passive);
        MakeChar("高顺", Faction.Qun, Rarity.Rare, PieceArchetype.Bing,
            "陷阵营主将，铠甲斗具皆精练齐整，攻无不破。", "陷阵", "攻击后不后撤，原地固守。", SkillType.Passive);
        MakeChar("貂蝉", Faction.Qun, Rarity.Rare, PieceArchetype.Shi,
            "闭月之貌，一计连环，两雄反目。", "闭月", "使一名敌军本回合无法行动。", SkillType.Active, 1);
        MakeChar("公孙瓒", Faction.Qun, Rarity.Rare, PieceArchetype.Ma,
            "白马将军，尽骑白马，号为白马义从。", "白马", "移动力 +1，且不受蹩马腿限制。", SkillType.Passive);
        MakeChar("颜良", Faction.Qun, Rarity.Rare, PieceArchetype.Ju,
            "河北名将，与文丑并称勇冠三军。", "先锋", "本回合首个攻击伤害 +1。", SkillType.Passive);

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

    /// <summary>
    /// 生成/更新角色资产。
    /// healthOverride / attackOverride 用于个别不走通例的角色（如张飞：马基础攻 2，但他是猛将给 3）。
    /// </summary>
    static CharacterDefinition MakeChar(string name, Faction f, Rarity r, PieceArchetype a,
        string desc, string skillName, string skillDesc, SkillType st, int cost = 0,
        int? healthOverride = null, int? attackOverride = null)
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

        // 数值两条轴，互不影响：
        //   棋职基线（StatModel）决定"这个棋职是什么定位"；
        //   稀有度偏移决定"同棋职里这个角色强多少"。
        // 偏移规则与 Resources/GameData/Characters 里的存量资产保持一致：
        //   史诗 +1 血，传说 +1 血 +1 攻。
        int rarityHp = r >= Rarity.Epic ? 1 : 0;
        int rarityAtk = r == Rarity.Legend ? 1 : 0;

        asset.baseHealth = healthOverride ?? (StatModel.ArchetypeHealth(a) + rarityHp);
        asset.baseAttack = attackOverride ?? (StatModel.ArchetypeAttack(a) + rarityAtk);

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
