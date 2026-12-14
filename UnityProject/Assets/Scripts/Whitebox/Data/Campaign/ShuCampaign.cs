using System.Collections.Generic;
using static WuxiaChess.Whitebox.CampaignKit;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 蜀汉故事线「好结局版」：自桃园结义至还于旧都，共三十三回。
    ///
    /// 章回、地形、敌军坐标逐字取自 Docs/蜀汉故事线-好结局-关卡剧情.md，
    /// 难度不写在关卡数据里，而由每回末尾的 Tune() 按回数统一抬升（练度+兵力+主将）。
    ///
    /// 四幕：逐鹿(1-9) → 立业(10-22) → 坠落(23-25) → 逆转(26-33)。
    ///
    /// 坐标约定：row 0 是敌方一侧，row = rows-1 是我方布阵区。
    /// </summary>
    public static class ShuCampaign
    {
        public static CampaignStory Build()
        {
            var story = NewStory(Faction.Shu, "蜀汉 · 兴复汉室", "三十三回：自桃园结义，至还于旧都");
            LevelDefinition lv;
            troopFloor = 0;   // Tune 的兵力下限按回序累积，重开局要归零

            // ######## 第一幕 · 逐鹿（1-9）########

            // ============ 第一回 讨伐黄巾（中平元年 184）============
            // 教学关：三个人各教一件事，敌军摆位专门为"第一次正确操作"让路。
            //
            //   关羽（车：移 4 / 射 1）——4 格滑行是全场最快的接近手段：黄巾全列在对面底线，
            //     车两个回合就能压到接触线，其余人还在半路。车的价值是"抢线"，不是"射程"。
            //   张飞（马：日字跳）——中路两列林地横在中间，绕路要多走两步：
            //     教"跳跃可以越过地形"，而不是"绕一圈"。
            //   刘备（将：八向 1 格）——主将站中线，敌阵压上来时补最空的那个口子：
            //     教"主将也要上前"，不是缩在底线当吉祥物。
            lv = Make("涿郡破黄巾",
                "黄巾兵结阵而来。车直冲阵眼（移动后贴身打 1 格），马跳过林带抄侧翼，将堵住中间的漏口。",
                9, 10, 3, VictoryType.Annihilate);

            // 中路两侧林地：不挡 col 3-5 的直线冲锋，只让两翼变成"跳过去更快"的样子。
            Set(lv, 2, 6, TerrainType.Forest);
            Set(lv, 6, 6, TerrainType.Forest);
            // 敌方边角山地：给"地形有代价"留个视觉锚点，不参与主战线。
            Set(lv, 0, 3, TerrainType.Mountain);
            Set(lv, 8, 3, TerrainType.Mountain);

            // 渠帅的马站阵眼（row 1），五个兵在它**前面**（row 2-3）排成半圆护阵：
            //
            //      row1   ·  ·  ·  ·  马 ·  ·  ·  ·
            //      row2   ·  ·  兵 ·  ·  ·  兵 ·  ·
            //      row3   ·  ·  ·  兵 兵 兵 ·  ·  ·
            //
            // 弧半径 2，且刻意不落在马的蹩腿位上：(4,2)（正前两格）、(3,1)、(5,1)（左右两格）
            // 全留空 → 马既被自己人护着，又随时能跳出八个日字位，不会像"躲在兵堆后面"那样被关死。
            // 视觉上是一支结阵而立的黄巾：弧口朝马，弧背朝我军。
            Add(lv, PieceArchetype.Ma,   4, 1);   // 渠帅护卫：全场唯一的血 2 目标，站阵眼
            Add(lv, PieceArchetype.Bing, 2, 2);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 3, 3);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 5, 3);

            // 开局已经带着关张，奖励池不能再给同一对人（会全部被"已拥有"过滤掉，只剩升星）。
            // 简雍是刘备同乡、最早一批从龙的人；陈到补一个后续章回没安排的位子。
            // 周仓留给第 9 回千里走单骑，不在这里提前登场。
            Reward(lv, "简雍", "陈到");
            Tune(lv, 1, "黄巾渠帅");

            Chapter(story, "第一回", "讨伐黄巾", "中平元年 184", "黄巾渠帅",
                "中平元年，张角以「苍天已死，黄天当立」起事，八州震动。刘备见榜长叹，结识关羽、张飞，桃园结义，聚乡勇五百，投幽州太守刘焉。首战涿郡，黄巾渠帅据野为营，兵多而杂。",
                "黄巾溃散，三人初立军功。云长破阵、翼德夺旗、玄德守中——乱世的第一战，兄弟各展所长；从此，这支小小的乡勇有了自己的名字。", lv);

            // ============ 第二回 三英战吕布（初平元年 190）============
            // 斩首关：目标只有吕布，两个并州骑兵是拦路的。
            //
            // **限定三兄弟**：本关锁死上阵名单（fixedParty），角色池里的人一个都上不来，
            // 连「征兵」也一并关掉——"三英战吕布"若变成带一队兵围殴，标题就成了笑话。
            // 因此这一关的难度只靠地形与站位，不靠人海：敌军总数与第一回持平（6 人）。
            //
            // 吕布「方天画戟」会贯穿目标身后的同一直线敌军——所以别在他正前方排队：
            // 前后站位等于送一串人头，横向错开接近才只吃他一次单体攻击。
            // 起手只有 2 攻，但每 2 回合 +1（封顶 6）：这是限时关，不是消耗关。
            lv = Make("虎牢关前", "吕布一人叫阵，越战越勇。此战只许桃园三兄弟上阵；斩将即收兵——别让队伍排在他正前方，一戟能串成一串。", 13, 11, 3, VictoryType.DefeatBoss);
            Set(lv, 5, 6, TerrainType.Forest);
            Set(lv, 7, 6, TerrainType.Forest);
            Set(lv, 2, 5, TerrainType.Mountain);
            Set(lv, 10, 5, TerrainType.Mountain);
            // 吕布坐镇中军，三个兵在他前面（row 4）排成半圆护阵，两个并州骑兵退到两翼拦路：
            //
            //      row2   ·  ·  ·  ·  ·  ·  吕 ·  ·  ·  ·  ·  ·
            //      row3   ·  ·  ·  马  ·  ·  ·  ·  ·  马  ·  ·  ·
            //      row4   ·  ·  ·  ·  ·  兵 兵 兵  ·  ·  ·  ·  ·
            //
            // (6,4) 那枚兵仍落在吕布正下方——车是直线攻击，第一个挡住射线的子会被吃掉，
            // 这一格既是吕布的"盾"，也是玩家必须拆掉的门闩，所以弧顶不能掏空。
            // 只有三个人，还按八人阵摆就变成"三兄弟换人头"：护阵压到 3 枚、骑兵只留两翼各一。
            AddHero(lv, "吕布", 6, 2);
            Add(lv, PieceArchetype.Ma, 3, 3);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Add(lv, PieceArchetype.Bing, 5, 4);
            Add(lv, PieceArchetype.Bing, 6, 4);
            Add(lv, PieceArchetype.Bing, 7, 4);

            // 三兄弟本来就在队里，再奖励关张只会被「已拥有」过滤成空池。
            // 公孙瓒是虎牢关下与刘备并肩的诸侯，也是下一回磐河要救的人，接得最顺。
            ForceParty(lv, "刘备", "关羽", "张飞");
            Reward(lv, "公孙瓒");
            Tune(lv, 1, "吕布");

            Chapter(story, "第二回", "三英战吕布", "初平元年 190", "吕布",
                "董卓焚洛阳，迁都长安。十八路诸侯会于虎牢关下，吕布一骑当先，连斩数将，诸侯失色。张飞挺矛而出，关羽、刘备相继夹攻，三英战吕布。",
                "吕布退走，董卓西遁。诸侯各怀异心，联盟自此星散。刘备第一次看见：天下之大，靠一腔义气走不远。", lv);

            // ============ 第三回 磐河遇子龙（初平二年 191，沿用）============
            lv = Make("磐河救公孙", "文丑坐镇中军。渡口狭窄，先剪羽翼，再取上将首级。", 13, 11, 4, VictoryType.DefeatBoss);
            RiverAcross(lv, 5, 4, 8);
            SetRect(lv, 1, 2, 3, 3, TerrainType.Forest);
            SetRect(lv, 9, 2, 11, 3, TerrainType.Forest);
            AddHero(lv, "文丑", 6, 2);
            Add(lv, PieceArchetype.Ma, 3, 1);
            Add(lv, PieceArchetype.Bing, 5, 1);
            Add(lv, PieceArchetype.Bing, 7, 1);
            Add(lv, PieceArchetype.Ju, 9, 4);
            Reward(lv, "赵云");
            Tune(lv, 3, "文丑");

            Chapter(story, "第三回", "磐河遇子龙", "初平二年 191", "文丑",
                "公孙瓒与袁绍争冀州，战于磐河。瓒将严纲败死，文丑直冲中军，瓒落马待毙。一少年白袍挺枪而出，救瓒于马下——常山赵子龙。",
                "赵云自此归心，与刘备相惜于患难之间。多年后回望，磐河这一枪，是蜀汉五虎将的第一声马蹄。", lv);

            // ============ 第四回 三让徐州（兴平元年 194，沿用）============
            // 守城关的难点在"人少、口子窄、敌军三路并进"：
            // 原来 6 个 1★ 散兵、8 回合，玩家缩在南门里轮着挡就能过，太软。
            // 现在夏侯惇 2★ 领兵、9 名敌军从左右两翼 + 中路车炮齐压，
            // 城门只留一线，4 人（+主君）得在窄口上轮换，撑满 10 回合才算过。
            lv = Make("徐州拒曹", "死守 10 回合，等援军抵近。城墙只余城门一线，盯住绕后的敌军。", 13, 12, 4, VictoryType.Defend, 10);
            Fortress(lv);
            // 只留南门的话，守方在门口摆一枚就能把整支敌军卡成单列，兵再多也没用。
            // 左右城墙各破一个缺口：三面受敌，4 个人才真的不够分。
            Set(lv, 2, 7, TerrainType.Grass);
            Set(lv, 10, 7, TerrainType.Grass);
            AddHero(lv, "夏侯惇", 4, 1, 2);
            Add(lv, PieceArchetype.Bing, 2, 2);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 10, 2);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Pao, 5, 3);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Add(lv, PieceArchetype.Pao, 3, 4);
            Add(lv, PieceArchetype.Ju, 9, 4);
            Boost(lv, "夏侯惇", 2, 1);
            // 增援：撑回合不是数回合。开局 9 人压上来只是第一波，
            // 中盘右翼再来一队车马，末盘夏侯惇把亲兵死士全推上城墙。
            Wave(lv, 4, "曹军后队抵达（车马压右翼）", PieceArchetype.Ma, PieceArchetype.Bing);
            Wave(lv, 7, "夏侯惇死士登城（炮车齐进）", PieceArchetype.Ju, PieceArchetype.Pao, PieceArchetype.Bing);
            Reward(lv, "糜竺", "孙乾");
            Tune(lv, 4, "夏侯惇");

            Chapter(story, "第四回", "三让徐州", "兴平元年 194", "夏侯惇",
                "曹操以报父仇为名，屠戮徐州。陶谦病重，三让徐州牧印。刘备借兵往救，兵微将寡，只能据城死守，等曹操粮尽。",
                "陶谦病故，刘备领徐州。这是他第一块基业，也是第一场大祸的开端。糜竺、孙乾散尽家财相随，徐州士人第一次把「仁德」二字押在他身上。", lv);

            // ============ 第五回 徐州之变（建安元年 196，新增）============
            lv = Make("下邳夜变", "撑满 8 回合。城墙只余城门一线，宁可弃子，也要保住主将。", 13, 11, 4, VictoryType.Survive, 8);
            Fortress(lv);
            Set(lv, 3, 7, TerrainType.Forest);
            Set(lv, 9, 7, TerrainType.Forest);
            AddHero(lv, "吕布", 6, 1);
            AddHero(lv, "高顺", 4, 2);
            AddHero(lv, "张辽", 8, 2);
            Add(lv, PieceArchetype.Bing, 3, 2);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "糜竺", "孙乾");
            Tune(lv, 5, "吕布");

            Chapter(story, "第五回", "徐州之变", "建安元年 196", "吕布",
                "刘备征袁术，留张飞守下邳。张飞醉酒鞭打曹豹，曹豹暗通吕布。吕布夜袭下邳，城中火起，张飞仓皇突围。",
                "刘备回军不及，只得屯驻小沛，反成吕布客将；妻小陷于城中。刚刚到手的徐州，一夜之间换了主人。", lv);

            // ============ 第六回 白门楼（建安三年 198，新增）============
            lv = Make("下邳白门楼", "吕布坐镇中军。城墙只余城门一线，先剪羽翼，再取上将首级。", 14, 12, 4, VictoryType.DefeatBoss);
            Fortress(lv);
            Set(lv, 7, 3, TerrainType.Road);
            Set(lv, 7, 4, TerrainType.Road);
            AddHero(lv, "吕布", 6, 1);
            AddHero(lv, "高顺", 4, 2);
            AddHero(lv, "陈宫", 8, 2);
            AddHero(lv, "张辽", 9, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Reward(lv, "关羽", "张飞");
            Tune(lv, 6, "吕布");

            Chapter(story, "第六回", "白门楼", "建安三年 198", "吕布",
                "曹操水淹下邳，吕布困守孤城，部将离心。刘备随曹军至城下，想起昔日辕门射戟、小沛寄身——这个人救过自己，也夺过自己的徐州。",
                "白门楼上，吕布乞命。刘备一句「公不见丁建阳、董卓之事乎」，吕布殒命。曹操收张辽。刘备低头不语：乱世里，仁义有时也是一把刀。", lv);

            // ============ 第七回 许都风云（建安四年 199，新增）============
            lv = Make("徐州斩车胄", "斩将即可破局，车胄一倒全军自溃。城墙只余城门一线，护住突前的单位。", 12, 11, 4, VictoryType.DefeatBoss);
            Fortress(lv);
            Set(lv, 2, 8, TerrainType.Forest);
            Set(lv, 9, 8, TerrainType.Forest);
            AddHero(lv, "车胄", 6, 1);
            AddHero(lv, "王忠", 4, 2);
            AddHero(lv, "刘岱", 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Reward(lv, "关羽", "张飞");
            Tune(lv, 7, "车胄");

            Chapter(story, "第七回", "许都风云", "建安四年 199", "车胄",
                "衣带诏下，刘备署名。曹操青梅煮酒，一句「今天下英雄，惟使君与操耳」，惊雷掩过失色。刘备借截击袁术之机脱身东走，重据徐州。",
                "关羽赚开城门，斩车胄。衣带诏事发，曹操亲征徐州。刘备第一次以「奉诏讨贼」的名义，站到了曹操的对立面。", lv);

            // ============ 第八回 土山约三事（建安五年 200，新增）============
            lv = Make("土山护嫂", "死守 8 回合，等援军抵近。山地易守难攻，盯住绕后的敌军。", 13, 12, 4, VictoryType.Defend, 8);
            SetRect(lv, 2, 2, 5, 5, TerrainType.Mountain);
            SetRect(lv, 7, 7, 10, 9, TerrainType.Mountain);
            Set(lv, 3, 8, TerrainType.Forest);
            Set(lv, 9, 3, TerrainType.Forest);
            AddHero(lv, "夏侯惇", 5, 1);
            AddHero(lv, "许褚", 7, 1);
            AddHero(lv, "张辽", 9, 2);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Reward(lv, "关羽");
            Tune(lv, 8, "夏侯惇");

            Chapter(story, "第八回", "土山约三事", "建安五年 200", "夏侯惇",
                "曹操东征，刘备败投袁绍，张飞失散。关羽护二嫂困守土山，曹操遣张辽说降。关羽约三事：降汉不降曹、保二嫂、知兄去处即辞。",
                "曹操厚待关羽，赠赤兔马。关羽心中只有大哥。这一段「降曹」，成了他一生忠义最重的注脚。", lv);

            // ============ 第九回 千里走单骑（建安五年 200，改写（复用古城会配置））============
            lv = Make("古城会", "蔡阳坐镇中军。先剪羽翼，再取上将首级。", 11, 10, 4, VictoryType.DefeatBoss);
            SetRect(lv, 4, 4, 6, 5, TerrainType.Wall);
            AddHero(lv, "蔡阳", 5, 1);
            Add(lv, PieceArchetype.Bing, 3, 2);
            Add(lv, PieceArchetype.Bing, 7, 2);
            Add(lv, PieceArchetype.Ma, 8, 3);
            Reward(lv, "关羽", "周仓", "关平");
            Tune(lv, 9, "蔡阳");

            Chapter(story, "第九回", "千里走单骑", "建安五年 200", "蔡阳",
                "关羽挂印封金，护二嫂千里寻兄。过五关，斩六将。至古城，张飞疑其背义；恰蔡阳追兵至，鼓声三通，兄弟之疑只待一刀。",
                "三通鼓未绝，蔡阳头落。兄弟释疑，涕泪沾襟；周仓、关平来投。刘备一系自此复振。", lv);

            // ######## 第二幕 · 立业（10-22）########

            // ============ 第十回 汝南游击（建安五年 200，沿用）============
            lv = Make("汝南袭营", "曹军偏师部四面合围，撑过 8 回合即可脱身。别恋战，留得一人也是胜。", 13, 11, 4, VictoryType.Survive, 8);
            Set(lv, 3, 4, TerrainType.Forest);
            Set(lv, 4, 4, TerrainType.Forest);
            Set(lv, 8, 4, TerrainType.Forest);
            Set(lv, 9, 4, TerrainType.Forest);
            Set(lv, 6, 6, TerrainType.Mountain);
            Add(lv, PieceArchetype.Ju, 3, 1);
            Add(lv, PieceArchetype.Ma, 9, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Pao, 6, 3);
            Reward(lv, "赵云");
            Tune(lv, 10, "曹军偏师");

            Chapter(story, "第十回", "汝南游击", "建安五年 200", "曹军偏师",
                "官渡相持，刘备奉袁绍之命扰曹后方，兵不满千而辗转汝南。不求有功，只求不退。",
                "粮尽而退，南下荆州依刘表。刘备四十岁，仍寄人篱下；但关羽、张飞、赵云都在，火种未灭。", lv);

            // ============ 第十一回 跃马檀溪（建安十二年 207，新增）============
            lv = Make("檀溪脱险", "撑满 8 回合。渡口狭窄，宁可弃子，也要保住主将。", 13, 12, 4, VictoryType.Survive, 8);
            RiverAcross(lv, 6, 5, 7);
            Set(lv, 3, 3, TerrainType.Forest);
            Set(lv, 9, 3, TerrainType.Forest);
            Set(lv, 4, 9, TerrainType.Forest);
            Set(lv, 8, 9, TerrainType.Forest);
            AddHero(lv, "蔡瑁", 5, 1);
            AddHero(lv, "张允", 9, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ma, 6, 2);
            Reward(lv, "赵云");
            Tune(lv, 11, "蔡瑁");

            Chapter(story, "第十一回", "跃马檀溪", "建安十二年 207", "蔡瑁",
                "刘备依附刘表，屯兵新野。蔡瑁设宴襄阳，欲害刘备。伊籍密告，刘备单骑出走，追兵直逼檀溪。",
                "马跃檀溪，刘备脱险。水镜先生指点：卧龙凤雏，得一可安天下。刘备四十七岁，终于听见命运的另一种可能。", lv);

            // ============ 第十二回 博望坡（建安十三年 208，沿用）============
            lv = Make("博望坡初用兵", "敌军 5 人尚未成阵。林木遮断视线，逐个击破，别让他们合围。", 14, 12, 4, VictoryType.Annihilate);
            SetRect(lv, 2, 5, 11, 7, TerrainType.Forest);
            Set(lv, 6, 4, TerrainType.Grass);
            Set(lv, 7, 4, TerrainType.Grass);
            AddHero(lv, "夏侯惇", 6, 1);
            Add(lv, PieceArchetype.Bing, 3, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Ma, 10, 3);
            Reward(lv, "孔明");
            Tune(lv, 12, "夏侯惇");

            Chapter(story, "第十二回", "博望坡", "建安十三年 208", "夏侯惇",
                "刘备三顾茅庐，孔明隆中对，出山相辅。夏侯惇引十万兵来攻。博望坡多芦苇，孔明曰可火攻；关张不服，终按其计。",
                "火光一起，曹军自相践踏。关张始拜服：军师真神人也。二十七岁的孔明，第一把火就烧进了曹操的心里。", lv);

            // ============ 第十三回 长坂坡（建安十三年 208，沿用）============
            lv = Make("长坂坡救主", "护住目标，送它到指定格。渡口狭窄，先清出通路，再动身。", 13, 12, 4, VictoryType.Escort);
            RiverAcross(lv, 6, 5, 6, 7);
            Set(lv, 2, 3, TerrainType.Mountain);
            Set(lv, 3, 3, TerrainType.Mountain);
            Set(lv, 9, 3, TerrainType.Mountain);
            Set(lv, 10, 3, TerrainType.Mountain);
            EscortGoal(lv, 11, 0);
            AddHero(lv, "夏侯惇", 5, 2);
            Add(lv, PieceArchetype.Bing, 3, 1);
            Add(lv, PieceArchetype.Bing, 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 4);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Reward(lv, "赵云", "张飞");
            Tune(lv, 13, "夏侯惇");

            Chapter(story, "第十三回", "长坂坡", "建安十三年 208", "夏侯惇",
                "曹操轻骑一日夜行三百里，追及当阳长坂。刘备弃辎重南走，甘夫人投井，糜夫人托孤；赵云独抱幼主，于百万军中七进七出。",
                "赵云血透重铠，怀抱阿斗得脱。张飞横矛当阳桥，一声断喝，曹军无人敢近。刘备摔阿斗，摔的是愧疚，也是收买人心的手段。", lv);

            // ============ 第十四回 赤壁（建安十三年 208，沿用）============
            lv = Make("赤壁鏖兵", "曹操部四面合围，撑过 10 回合即可脱身。别恋战，留得一人也是胜。", 15, 13, 5, VictoryType.Survive, 10);
            RiverBand(lv, 6, 7);
            SetRect(lv, 3, 2, 4, 3, TerrainType.Forest);
            SetRect(lv, 10, 2, 11, 3, TerrainType.Forest);
            AddHero(lv, "曹操", 11, 1);
            AddHero(lv, "夏侯惇", 4, 1);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Pao, 7, 4);
            Reward(lv, "孔明", "赵云");
            Tune(lv, 14, "曹操");

            Chapter(story, "第十四回", "赤壁", "建安十三年 208", "曹操",
                "曹操八十万大军顺江而下，舳舻千里。周瑜、孔明定计火攻，黄盖诈降；孔明草船借箭、七星坛借东风。此战蜀军只需守住南岸，待风起。",
                "火烈风猛，樯橹灰飞烟灭。三分天下之势，自此定矣。刘备第一次有了与曹操、孙权同桌的资格。", lv);

            // ============ 第十五回 华容道（建安十三年 208，沿用）============
            lv = Make("华容道", "曹操坐镇中军。林木遮断视线，先剪羽翼，再取上将首级。", 13, 11, 5, VictoryType.DefeatBoss);
            SetRect(lv, 5, 2, 7, 8, TerrainType.Forest);
            Set(lv, 3, 5, TerrainType.River);
            Set(lv, 4, 5, TerrainType.River);
            Set(lv, 9, 4, TerrainType.Mountain);
            AddHero(lv, "曹操", 6, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 7, 4);
            Reward(lv, "关羽", "赵云");
            Tune(lv, 15, "曹操");

            Chapter(story, "第十五回", "华容道", "建安十三年 208", "曹操",
                "曹操败走华容，泥泞难行，狼狈至极。孔明算定关羽必守此道，却仍遣之——义字当头，胜负已不重要。",
                "关羽长叹一声，勒马让路。三分之局，就此留了一线。孔明要的从来不是曹操的命，是关羽的义名与孙刘联盟的平衡。", lv);

            // ============ 第十六回 战长沙（建安十四年 209，沿用）============
            lv = Make("长沙收将", "斩将即可破局，韩玄一倒全军自溃。城墙只余城门一线，护住突前的单位。", 13, 12, 5, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "韩玄", 6, 1);
            AddHero(lv, "黄忠", 5, 3);
            Add(lv, PieceArchetype.Ju, 8, 2);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "黄忠", "魏延");
            Tune(lv, 16, "韩玄");

            Chapter(story, "第十六回", "战长沙", "建安十四年 209", "韩玄",
                "刘备取荆南四郡。关羽攻长沙，与老将黄忠三战，各饶一命。韩玄疑黄忠通敌，欲斩之。",
                "魏延怒而反城，黄忠、魏延同归。蜀汉五虎之数，自此渐齐。", lv);

            // ============ 第十七回 甘露寺（建安十四年 209，新增）============
            lv = Make("甘露寺脱身", "撑满 8 回合。城墙只余城门一线，宁可弃子，也要保住主将。", 13, 12, 4, VictoryType.Survive, 8);
            Fortress(lv);
            Set(lv, 6, 3, TerrainType.Road);
            Set(lv, 6, 4, TerrainType.Road);
            AddHero(lv, "吕蒙", 5, 1);
            AddHero(lv, "甘宁", 8, 1);
            AddHero(lv, "徐盛", 4, 2);
            AddHero(lv, "丁奉", 9, 2);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Reward(lv, "马良");
            Tune(lv, 17, "周瑜");

            Chapter(story, "第十七回", "甘露寺", "建安十四年 209", "周瑜",
                "周瑜以招亲为名，诱刘备至南徐，欲囚之。吴国太看中刘备，假戏真做；赵云依锦囊，护主脱身。孙权追之不及，周瑜亲自领兵堵截。",
                "刘备携孙夫人回荆州。周瑜赔了夫人又折兵，箭疮迸裂。孙刘联盟表面仍在，裂缝已生。", lv);

            // ============ 第十八回 涪城会（建安十七年 212，沿用）============
            lv = Make("涪城入蜀", "敌军 6 人尚未成阵。渡口狭窄，逐个击破，别让他们合围。", 14, 12, 5, VictoryType.Annihilate);
            RiverAcross(lv, 5, 3, 10);
            SetRect(lv, 5, 7, 8, 8, TerrainType.Mountain);
            AddHero(lv, "张任", 4, 1);
            AddHero(lv, "高沛", 9, 2);
            Add(lv, PieceArchetype.Bing, 3, 2);
            Add(lv, PieceArchetype.Bing, 7, 2);
            Add(lv, PieceArchetype.Ju, 10, 3);
            Add(lv, PieceArchetype.Ma, 6, 4);
            Reward(lv, "庞统", "法正");
            Tune(lv, 18, "张任");

            Chapter(story, "第十八回", "涪城会", "建安十七年 212", "张任",
                "刘璋迎刘备入蜀以拒张鲁。庞统献策：于涪城宴上擒璋，一夕定蜀。刘备不忍，事泄，两家反目。",
                "庞统、法正同佐刘备。西川之战，自此不可收拾。刘备的「不忍」，让他多打了三年仗，也让他保住了「仁义」的招牌。", lv);

            // ============ 第十九回 落凤坡（建安十八年 213，新增）============
            lv = Make("落凤坡·取雒城", "斩将即可破局，张任一倒全军自溃。山地易守难攻，护住突前的单位。", 14, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 2, 2, 4, 4, TerrainType.Mountain);
            SetRect(lv, 9, 2, 11, 4, TerrainType.Mountain);
            SetRect(lv, 3, 7, 5, 8, TerrainType.Forest);
            SetRect(lv, 8, 7, 10, 8, TerrainType.Forest);
            Set(lv, 6, 5, TerrainType.Road);
            Set(lv, 7, 5, TerrainType.Road);
            AddHero(lv, "张任", 6, 1);
            AddHero(lv, "吴懿", 4, 2);
            AddHero(lv, "刘璝", 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "严颜", "法正");
            Tune(lv, 19, "张任");

            Chapter(story, "第十九回", "落凤坡", "建安十八年 213", "张任",
                "庞统急于建功，骑白马行至落凤坡。张任伏兵四起，箭如雨下。凤雏陨落，年仅三十六。刘备悲愤攻雒城，孔明、张飞、赵云自荆州入川。",
                "张任被擒，宁死不降。刘备厚葬庞统，取成都。张飞义释严颜，一路归心——西川的门，终于开了。", lv);

            // ============ 第二十回 葭萌关（建安十九年 214，沿用）============
            lv = Make("葭萌关战马超", "马超身边亲兵不少，拆开阵型再下手。", 13, 12, 5, VictoryType.DefeatBoss);
            WallAcross(lv, 3, 6);
            SetRect(lv, 2, 6, 4, 8, TerrainType.Mountain);
            SetRect(lv, 9, 6, 11, 8, TerrainType.Mountain);
            AddHero(lv, "马超", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Ju, 9, 1);
            Reward(lv, "马超", "马岱");
            Tune(lv, 20, "马超");

            Chapter(story, "第二十回", "葭萌关", "建安十九年 214", "马超",
                "马超兵败投张鲁，奉命攻葭萌关。张飞裸衣夜战，火把如昼，百余合不分胜负。孔明定计说降。",
                "马超归刘，西凉铁骑尽入蜀中。成都城中，刘璋开城出降。刘备领益州牧，三分天下的本钱，终于凑齐。", lv);

            // ============ 第二十一回 定军山（建安二十四年 219，沿用）============
            lv = Make("定军山斩夏侯渊", "据点就在中军之后。山地易守难攻，清开一条路，让最快的单位先登。", 14, 12, 5, VictoryType.Seize);
            SetRect(lv, 3, 2, 10, 4, TerrainType.Mountain);
            SetRect(lv, 7, 2, 7, 4, TerrainType.Grass);
            Stronghold(lv, 7, 1);
            AddHero(lv, "夏侯渊", 7, 1);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ju, 6, 5);
            Reward(lv, "黄忠", "法正");
            Tune(lv, 21, "夏侯渊");

            Chapter(story, "第二十一回", "定军山", "建安二十四年 219", "夏侯渊",
                "刘备取汉中，与夏侯渊对峙定军山。法正献策：弃险而进，诱渊出战。黄忠居高临下，一鼓斩之。",
                "夏侯渊授首，曹军溃退。刘备进位汉中王，蜀汉基业至此成形。这是刘备一生最高的位置。", lv);

            // ============ 第二十二回 汉水空营（建安二十四年 219，沿用）============
            lv = Make("汉水空营", "死守 8 回合，等援军抵近。渡口狭窄，盯住绕后的敌军。", 14, 12, 5, VictoryType.Defend, 8);
            RiverAcross(lv, 4, 6, 7);
            SetRect(lv, 2, 7, 11, 8, TerrainType.Forest);
            AddHero(lv, "徐晃", 5, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 9, 2);
            Add(lv, PieceArchetype.Pao, 6, 3);
            Reward(lv, "赵云", "黄忠");
            Tune(lv, 22, "徐晃");

            Chapter(story, "第二十二回", "汉水空营", "建安二十四年 219", "徐晃",
                "黄忠劫粮被围，赵云单骑救出。曹军追至营前，赵云大开营门，偃旗息鼓。曹军疑有伏，不敢入。",
                "鼓声忽起，弩箭齐发。曹军惊溃，堕汉水而死者无数。子龙一身都是胆。刘备叹曰：子龙一身都是胆也。", lv);

            // ######## 第三幕 · 坠落（23-25）########

            // ============ 第二十三回 水淹七军（建安二十四年 219，新增）============
            lv = Make("樊城水淹七军", "于禁身边亲兵不少，渡口狭窄，拆开阵型再下手。", 14, 12, 5, VictoryType.DefeatBoss);
            RiverAcross(lv, 5, 4, 9);
            SetRect(lv, 2, 6, 5, 8, TerrainType.Forest);
            SetRect(lv, 8, 6, 11, 8, TerrainType.Forest);
            AddHero(lv, "于禁", 6, 1);
            AddHero(lv, "庞德", 8, 2);
            AddHero(lv, "董衡", 4, 2);
            AddHero(lv, "成何", 9, 3);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Reward(lv, "关平", "廖化");
            Tune(lv, 23, "于禁");

            Chapter(story, "第二十三回", "水淹七军", "建安二十四年 219", "于禁",
                "关羽攻樊城，于禁七军屯于低洼。霖雨十日，汉水暴涨。关羽决堤放水，七军尽没。",
                "于禁请降，庞德不屈而死。关羽威震华夏，曹操议迁都以避其锋。蜀汉的国势，在这一刻到达顶点。", lv);

            // ============ 第二十四回 败走麦城（建安二十五年 220，新增）============
            lv = Make("麦城突围", "吕蒙部四面合围，撑过 8 回合即可脱身。渡口狭窄，别恋战，留得一人也是胜。", 13, 12, 4, VictoryType.Survive, 8);
            RiverAcross(lv, 4, 5, 7);
            SetRect(lv, 3, 6, 5, 8, TerrainType.Forest);
            SetRect(lv, 8, 6, 10, 8, TerrainType.Forest);
            Set(lv, 2, 9, TerrainType.Mountain);
            Set(lv, 10, 9, TerrainType.Mountain);
            AddHero(lv, "吕蒙", 6, 1);
            AddHero(lv, "陆逊", 8, 1);
            AddHero(lv, "潘璋", 4, 2);
            AddHero(lv, "马忠", 9, 3);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 7, 2);
            Reward(lv, "廖化");
            Tune(lv, 24, "吕蒙");

            Chapter(story, "第二十四回", "败走麦城", "建安二十五年 220", "吕蒙",
                "吕蒙白衣渡江，糜芳、傅士仁不战而降。关羽后路尽断，退守麦城，兵不满百。廖化突围往成都求援，上庸刘封、孟达按兵不动。",
                "关羽夜走临沮，中伏被擒。孙权劝降，父子不屈，同遇害。荆州尽失。蜀汉的顶点，只维持了不到一年。", lv);

            // ============ 第二十五回 夷陵（章武二年 222，沿用）============
            lv = Make("夷陵突围", "撑满 10 回合。渡口狭窄，宁可弃子，也要保住主将。", 15, 13, 5, VictoryType.Survive, 10);
            SetRect(lv, 2, 2, 12, 4, TerrainType.Forest);
            SetRect(lv, 3, 8, 11, 9, TerrainType.Forest);
            RiverAcross(lv, 6, 2, 7, 12);
            AddHero(lv, "陆逊", 7, 1);
            AddHero(lv, "周泰", 3, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ju, 6, 3);
            Add(lv, PieceArchetype.Ma, 10, 3);
            Add(lv, PieceArchetype.Pao, 4, 5);
            Reward(lv, "赵云");
            Tune(lv, 25, "陆逊");

            Chapter(story, "第二十五回", "夷陵", "章武二年 222", "陆逊",
                "关羽死，荆州失。刘备倾国东征，连营七百里。陆逊坚守不出，待暑热兵疲，一把火烧尽蜀军。",
                "刘备夜奔白帝城，惭恨成疾。三分之势，蜀最弱。白帝城托孤的那一夜，诸葛亮接过的不只是一个国家，还有一个父亲的悔恨。", lv);

            // ######## 第四幕 · 逆转（26-33）########

            // ============ 第二十六回 七擒孟获（建兴三年 225，沿用）============
            lv = Make("七擒孟获", "孟获身边亲兵不少，拆开阵型再下手。", 14, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 2, 2, 5, 4, TerrainType.Forest);
            SetRect(lv, 8, 2, 11, 4, TerrainType.Forest);
            SetRect(lv, 5, 6, 8, 7, TerrainType.Mountain);
            AddHero(lv, "孟获", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ma, 3, 3);
            Add(lv, PieceArchetype.Ju, 10, 3);
            Add(lv, PieceArchetype.Bing, 7, 5);
            Reward(lv, "孟获");
            Tune(lv, 26, "孟获");

            Chapter(story, "第二十六回", "七擒孟获", "建兴三年 225", "孟获",
                "南中三郡皆反，孟获为蛮王。孔明采马谡「攻心为上」之策，七纵七擒，务使其心服。",
                "孟获第七次被放，垂泪曰：丞相天威，南人不再反矣。后方自此安定。孔明终于可以腾出手，向北看。", lv);

            // ============ 第二十七回 收姜维（建兴六年 228，沿用）============
            lv = Make("天水收姜维", "姜维坐镇中军。城墙只余城门一线，先剪羽翼，再取上将首级。", 13, 12, 6, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "姜维", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ma, 5, 3);
            Add(lv, PieceArchetype.Ju, 9, 3);
            Reward(lv, "姜维", "王平");
            Tune(lv, 27, "姜维");

            Chapter(story, "第二十七回", "收姜维", "建兴六年 228", "姜维",
                "孔明上《出师表》，一出祁山，南安、天水、安定三郡响应。天水太守马遵疑姜维有异心，维被迫降蜀。",
                "孔明喜曰：吾今得伯约，如得一凤。姜维年二十七，尽得孔明之传。蜀汉的最后一盏灯，从此点亮。", lv);

            // ============ 第二十八回 街亭（建兴六年 228，沿用）============
            lv = Make("街亭护军", "张郃部四面合围，撑过 9 回合即可脱身。别恋战，留得一人也是胜。", 14, 12, 6, VictoryType.Survive, 9);
            SetRect(lv, 2, 4, 5, 6, TerrainType.Mountain);
            SetRect(lv, 8, 4, 11, 6, TerrainType.Mountain);
            Set(lv, 6, 5, TerrainType.Road);
            Set(lv, 7, 5, TerrainType.Road);
            AddHero(lv, "张郃", 6, 1);
            AddHero(lv, "司马懿", 8, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Add(lv, PieceArchetype.Bing, 10, 3);
            Reward(lv, "王平", "姜维");
            Tune(lv, 28, "张郃");

            Chapter(story, "第二十八回", "街亭", "建兴六年 228", "张郃",
                "马谡违令上山，舍水而守。张郃断其汲道，蜀军自乱。王平鸣鼓自持，收拢残兵，护住退路。",
                "孔明挥泪斩马谡，自贬三等。一出祁山，功败垂成。第一次北伐，也是最好的一次机会。", lv);

            // ============ 第二十九回 陈仓（建兴七年 229，新增）============
            lv = Make("陈仓粮道", "8 回合之内不许崩线。渡口狭窄，远程压高处，前排只挡不打。", 15, 13, 6, VictoryType.Defend, 8);
            SetRect(lv, 2, 3, 4, 5, TerrainType.Mountain);
            SetRect(lv, 10, 3, 12, 5, TerrainType.Mountain);
            SetRect(lv, 6, 4, 7, 5, TerrainType.Road);
            RiverAcross(lv, 8, 4, 9);
            AddHero(lv, "王双", 6, 1);
            AddHero(lv, "郭淮", 8, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 10, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "王平", "马岱");
            Tune(lv, 29, "王双");

            Chapter(story, "第二十九回", "陈仓", "建兴七年 229", "王双",
                "孔明二出祁山，围攻陈仓。郝昭守城如铁，久攻不下。孔明造木牛流马，自祁山运粮；魏军轻骑劫道，粮线告急。",
                "粮道得保，蜀军全身而退。王双追击，被魏延斩于马上。孔明望着陈仓城，第一次感到：时间不够了。", lv);

            // ============ 第三十回 五丈原·七星续命（建兴十二年 234，改写（替换现有五丈原））============
            lv = Make("秋风五丈原", "死守 7 回合，等援军抵近。渡口狭窄，盯住绕后的敌军。", 16, 14, 6, VictoryType.Defend, 7);
            Set(lv, 4, 4, TerrainType.Forest);
            Set(lv, 11, 4, TerrainType.Forest);
            Set(lv, 5, 8, TerrainType.Forest);
            Set(lv, 10, 8, TerrainType.Forest);
            Set(lv, 7, 3, TerrainType.Mountain);
            Set(lv, 8, 3, TerrainType.Mountain);
            RiverAcross(lv, 9, 3, 7, 12);
            AddHero(lv, "司马懿", 8, 1);
            AddHero(lv, "郭淮", 5, 1);
            AddHero(lv, "费曜", 11, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Pao, 11, 2);
            Add(lv, PieceArchetype.Bing, 6, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Bing, 7, 4);
            Add(lv, PieceArchetype.Bing, 11, 4);
            Reward(lv, "孔明", "姜维");
            Tune(lv, 30, "司马懿");

            Chapter(story, "第三十回", "五丈原·七星续命", "建兴十二年 234", "司马懿",
                "孔明六出祁山，屯兵五丈原，与司马懿隔渭水相持百余日。粮尽灯枯，孔明于帐中设七星灯，祈禳北斗：若七日主灯不灭，可延寿一纪。魏军探得消息，夜夜劫营。",
                "第七夜，主灯长明。孔明睁眼，望见帐外星河——天命，这一次站在汉室这边。他披衣起身，对姜维说：取地图来。", lv);

            // ============ 第三十一回 渭水破司马（建兴十二年 234，新增）============
            lv = Make("渭水决战", "斩将即可破局，司马懿一倒全军自溃。渡口狭窄，护住突前的单位。", 15, 13, 6, VictoryType.DefeatBoss);
            RiverAcross(lv, 6, 5, 9);
            SetRect(lv, 2, 7, 4, 9, TerrainType.Forest);
            SetRect(lv, 10, 7, 12, 9, TerrainType.Forest);
            Set(lv, 5, 2, TerrainType.Mountain);
            Set(lv, 9, 2, TerrainType.Mountain);
            AddHero(lv, "司马懿", 7, 1);
            AddHero(lv, "郭淮", 4, 2);
            AddHero(lv, "司马昭", 10, 2);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 8, 3);
            Reward(lv, "马岱", "王平");
            Tune(lv, 31, "司马懿");

            Chapter(story, "第三十一回", "渭水破司马", "建兴十二年 234", "司马懿",
                "续命既成，孔明整军再出。司马懿以为蜀军将退，不料蜀军鼓角齐鸣，直渡渭水。两军决战于渭南。",
                "魏军大败，司马懿单骑退守长安。孔明叹曰：惜哉，天不使吾早十年续命。蜀军的旗帜，第一次越过渭水。", lv);

            // ============ 第三十二回 长安（建兴十三年 235，新增）============
            lv = Make("长安攻城", "夺下据点并站稳。城墙只余城门一线，敌军回援极快，抢在合围前立旗。", 15, 14, 6, VictoryType.Seize);
            Fortress(lv);
            Set(lv, 7, 4, TerrainType.Road);
            Set(lv, 7, 5, TerrainType.Road);
            Stronghold(lv, 7, 3);
            AddHero(lv, "司马昭", 7, 2);
            AddHero(lv, "郭淮", 5, 2);
            AddHero(lv, "孙礼", 9, 2);
            Add(lv, PieceArchetype.Ju, 4, 3);
            Add(lv, PieceArchetype.Bing, 6, 3);
            Add(lv, PieceArchetype.Bing, 8, 3);
            Reward(lv, "姜维", "廖化");
            Tune(lv, 32, "司马昭");

            Chapter(story, "第三十二回", "长安", "建兴十三年 235", "司马昭",
                "长安城中，魏廷震动。曹叡急召司马懿，司马懿病不能起。司马昭代父守城，郭淮、孙礼分守两面。",
                "长安克，潼关、武关门户洞开。蜀军兵锋直指洛阳。消息传回成都，刘禅第一次在朝堂上挺直了腰。", lv);

            // ============ 第三十三回 洛阳·还于旧都（建兴十四年 236，新增（最终关））============
            lv = Make("洛阳城下", "司马懿坐镇中军。城墙只余城门一线，先剪羽翼，再取上将首级。", 16, 15, 6, VictoryType.DefeatBoss);
            Fortress(lv);
            Set(lv, 8, 4, TerrainType.Road);
            Set(lv, 8, 5, TerrainType.Road);
            Set(lv, 2, 10, TerrainType.Forest);
            Set(lv, 13, 10, TerrainType.Forest);
            Final(lv);
            AddHero(lv, "司马懿", 8, 1);
            AddHero(lv, "司马昭", 5, 2);
            AddHero(lv, "曹叡", 10, 2);
            AddHero(lv, "郭淮", 4, 2);
            AddHero(lv, "王凌", 9, 3);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Add(lv, PieceArchetype.Pao, 11, 3);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Add(lv, PieceArchetype.Bing, 9, 4);
            Reward(lv, "孔明", "姜维", "魏延");
            Tune(lv, 33, "司马懿");

            Chapter(story, "第三十三回", "洛阳·还于旧都", "建兴十四年 236", "司马懿",
                "兵临洛阳，曹叡欲迁都许昌。司马懿抱病登城：先帝基业，不可弃。魏军背城一战，蜀军列阵于洛阳城下。孔明、姜维、魏延并肩而立——这是汉中王起兵以来，离旧都最近的一次。",
                "洛阳城破，曹叡奉玺出降。司马懿仰天长叹，自尽于城楼。刘禅以汉室正统还都洛阳，大赦天下，改元中兴。孙权遣使称臣，三分归汉。自中平元年涿郡起兵，至今日还于旧都，凡五十二年。", lv);

            return story;
        }

        // ===== 难度曲线 =====
        //
        // 只摆满了敌人并不等于有难度：roguelike 的玩家会带着升星、上阵名额、光环一路变强，
        // 敌人若原地踏步，后期只会变成推土机。这里按回数同时抬三样东西：
        //   练度  每 8 回 +1 星（敌方 气血/攻击 各 +1），33 回是 5 星
        //   兵力  4 人起，每 4 回 +1 人，上限 11 人
        //   主将  随练度额外 +气血/+攻击，末尾四回再拔高一档
        // 三样叠起来，才跟得上玩家 3→6 个上阵名额 + 1.3^n 的升星。

        /// <summary>Tune 按回序调用，这里记录已经出现过的最高兵力，兜住"难度只升不降"。</summary>
        static int troopFloor;

        static void Tune(LevelDefinition lv, int chapter, string leader)
        {
            int star = 1 + (chapter - 1) / 8;

            int target = 4 + (chapter - 1) / 4;
            if (target > 11) target = 11;

            // 守城/守备关的胜负只看"撑没撑住"，兵力不跟上就只剩缩角落刷回合。
            if (lv.victoryType == VictoryType.Defend || lv.victoryType == VictoryType.Survive)
            {
                int defendTarget = 8 + chapter / 6;
                if (defendTarget > target) target = defendTarget;
            }

            // 兵力只升不降：不能出现"上一关 11 人、这一关 7 人"的锯齿，
            // 否则玩家会明显觉得这一关反而更松。
            if (troopFloor > target) target = troopFloor;

            // 先补兵再统一练度：后补进来的兵也要吃满当前档位，否则会出现 1★ 混在 3★ 里
            int need = target - lv.enemyPieces.Count;
            if (need > 0) Reinforce(lv, ExtraTroops(chapter, need));
            if (lv.enemyPieces.Count > troopFloor) troopFloor = lv.enemyPieces.Count;

            Scale(lv, star);

            // 守备关：中盘、末盘各来一波增援，撑回合才不是"缩在角落数回合"。
            // 关卡自己排过波次（比如徐州拒曹手写的两波）就不再插手，免得叠成四波。
            if ((lv.victoryType == VictoryType.Defend || lv.victoryType == VictoryType.Survive)
                && lv.turnLimit >= 4
                && (lv.reinforcementWaves == null || lv.reinforcementWaves.Count == 0))
            {
                Wave(lv, lv.turnLimit / 2, "敌军后队抵达", ExtraTroops(chapter, 2));
                Wave(lv, lv.turnLimit - 1, "敌军孤注一掷", ExtraTroops(chapter, 1));
            }

            // 增援也跟着练度走，否则后期波次一来就是一群 1★ 送人头
            WaveStar(lv, star);

            int hp = star - 1 + (chapter >= 28 ? 1 : 0);
            int atk = (star - 1) / 2;
            Boost(lv, leader, hp, atk);
        }

        /// <summary>补兵用的兵种池：越到后期，重子与远程越多，杂兵越少。</summary>
        static PieceArchetype[] ExtraTroops(int chapter, int count)
        {
            PieceArchetype[] pool;
            if (chapter <= 8)
                pool = new[] { PieceArchetype.Bing, PieceArchetype.Ma };
            else if (chapter <= 16)
                pool = new[] { PieceArchetype.Bing, PieceArchetype.Ju, PieceArchetype.Ma };
            else if (chapter <= 24)
                pool = new[] { PieceArchetype.Ju, PieceArchetype.Pao, PieceArchetype.Bing };
            else
                pool = new[] { PieceArchetype.Ju, PieceArchetype.Pao, PieceArchetype.Shi, PieceArchetype.Ma };

            var result = new PieceArchetype[count];
            for (int i = 0; i < count; i++) result[i] = pool[(chapter + i) % pool.Length];
            return result;
        }
    }
}
