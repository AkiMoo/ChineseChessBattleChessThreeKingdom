using static WuxiaChess.Whitebox.CampaignKit;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 东吴故事线：自孙坚讨董，经孙策定江东、孙权立国，至东兴大捷，共二十回。
    ///
    /// 东吴的关卡重水战：河流密布、桥津稀少，走位比进攻更要紧。
    /// 史实上的几场硬仗（襄阳、逍遥津）都写成「带兵撤出」，不做成必败。
    /// </summary>
    public static class WuCampaign
    {
        public static CampaignStory Build()
        {
            var story = NewStory(Faction.Wu, "东吴 · 坐断东南", "自孙坚讨董，至东兴大捷");
            LevelDefinition lv;

            // ============ 一 汜水关 ============
            lv = Make("汜水关斩将", "华雄耀武关下，诸侯无人敢出。破其前锋，江东儿郎立威。",
                13, 11, 3, VictoryType.Annihilate);
            WallAcross(lv, 4, 4, 8);
            Set(lv, 3, 6, TerrainType.Forest);
            Set(lv, 9, 6, TerrainType.Forest);
            AddHero(lv, "华雄", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Reward(lv, "周泰");
            Chapter(story, "第一回", "江东猛虎", "初平元年 190", "华雄",
                "孙坚为联军先锋，于汜水关大破华雄。演义把这功给了关羽，史书上却是江东猛虎孙文台。",
                "董卓遣李傕求和亲，孙坚斥曰：卓逆天无道，吾死不瞑目。", lv);

            // ============ 二 岘山 ============
            lv = Make("岘山突围", "刘表伏兵于岘山，箭如雨下。带残兵杀出重围，撑过八回合。",
                13, 12, 3, VictoryType.Survive, turnLimit: 8);
            SetRect(lv, 3, 2, 9, 3, TerrainType.Mountain);
            SetRect(lv, 2, 6, 5, 7, TerrainType.Forest);
            AddHero(lv, "黄祖", 6, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 4);
            Add(lv, PieceArchetype.Bing, 9, 4);
            Reward(lv, "周泰");
            Chapter(story, "第二回", "岘山之殇", "初平二年 191", "黄祖",
                "孙坚追击黄祖至岘山，中刘表伏兵，乱箭穿身而亡，年三十七。",
                "孙策扶柩归江东。十七岁的少年，接下了一支残军。", lv);

            // ============ 三 曲阿 ============
            lv = Make("曲阿渡江", "刘繇据曲阿，兵多而无备。直取其主将，江东门户自开。",
                14, 12, 4, VictoryType.DefeatBoss);
            RiverAcross(lv, 6, 3, 7, 11);
            SetRect(lv, 2, 2, 4, 3, TerrainType.Forest);
            AddHero(lv, "刘繇", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Reward(lv, "太史慈");
            Chapter(story, "第三回", "渡江定曲阿", "兴平二年 195", "刘繇",
                "孙策以玉玺质于袁术，借兵三千渡江，一路势如破竹。百姓闻孙郎至，争相劳军。",
                "刘繇弃军走豫章。孙策入曲阿，江东之地自此姓孙。", lv);

            // ============ 四 神亭岭 ============
            lv = Make("神亭岭会战", "太史慈单骑叫阵。与其力战，终可收为己用。",
                13, 12, 4, VictoryType.DefeatBoss);
            SetRect(lv, 4, 3, 8, 5, TerrainType.Forest);
            Set(lv, 5, 2, TerrainType.Mountain);
            Set(lv, 7, 2, TerrainType.Mountain);
            AddHero(lv, "太史慈", 6, 2);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Reward(lv, "太史慈");
            Chapter(story, "第四回", "神亭岭", "兴平二年 195", "太史慈",
                "孙策与太史慈遇于神亭岭，从岭上打到岭下，策抢其手戟，慈夺其兜鍪，不分胜负。",
                "太史慈降，孙策解缚曰：子义，吾之左右手也。", lv);

            // ============ 五 会稽 ============
            lv = Make("会稽平王朗", "王朗固守郡城。夺下城门据点，会稽可下。",
                14, 12, 4, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            AddHero(lv, "王朗", 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Xiang, 6, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Reward(lv, "孙策");
            Chapter(story, "第五回", "会稽", "建安元年 196", "王朗",
                "孙策渡浙水攻会稽，王朗据城固守。策从孙静计，夜出奇兵绕后，郡城遂破。",
                "王朗浮海走交州。江东五郡尽平。", lv);

            // ============ 六 夏口 ============
            lv = Make("夏口破黄祖", "黄祖水军横江，岸上弓弩齐备。直取黄祖，江夏可图。",
                14, 12, 4, VictoryType.DefeatBoss);
            RiverBand(lv, 6, 4);
            SetRect(lv, 8, 2, 11, 3, TerrainType.Forest);
            AddHero(lv, "黄祖", 4, 1);
            Add(lv, PieceArchetype.Pao, 8, 2);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Ju, 9, 3);
            Add(lv, PieceArchetype.Bing, 3, 3);
            Reward(lv, "甘宁");
            Chapter(story, "第六回", "夏口", "建安八年 203", "黄祖",
                "孙权三征黄祖，凌操死于甘宁之手。甘宁归降，献计破夏口，江夏门户遂开。",
                "黄祖败走，为追兵所斩。父仇得报，孙权亲临其丧。", lv);

            // ============ 七 赤壁 ============
            lv = Make("赤壁火攻", "火船已备，只待风起。撑过十回合，东风一生，曹军自焚。",
                15, 13, 5, VictoryType.Survive, turnLimit: 10);
            RiverBand(lv, 6, 7);
            SetRect(lv, 3, 2, 5, 3, TerrainType.Forest);
            SetRect(lv, 9, 2, 11, 3, TerrainType.Forest);
            AddHero(lv, "曹操", 11, 1);
            AddHero(lv, "夏侯惇", 4, 1);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 9, 3);
            Add(lv, PieceArchetype.Pao, 7, 4);
            Reward(lv, "周瑜", "黄盖");
            Chapter(story, "第七回", "赤壁", "建安十三年 208", "曹操",
                "周瑜主战，鲁肃赞成，黄盖献火攻。十艘蒙冲斗舰载薪草膏油，诈降而发。",
                "东风与便，火烈风猛，曹军大溃。周瑜时年三十三，一战名动天下。", lv);

            // ============ 八 南郡 ============
            lv = Make("南郡夺江陵", "曹仁据江陵苦守，周瑜亲冒矢石。取敌主将，荆州三分已定。",
                14, 12, 5, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "曹仁", 6, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 8, 3);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Reward(lv, "吕蒙");
            Chapter(story, "第八回", "南郡", "建安十四年 209", "曹仁",
                "赤壁之后，周瑜攻南郡，曹仁死守。周瑜中流矢，仍巡营督战，士卒感奋，遂克江陵。",
                "荆州三分：曹操守襄阳，孙权得江夏，刘备借南郡——十年后关羽之败，伏笔在此。", lv);

            // ============ 九 濡须坞 ============
            lv = Make("濡须坞", "曹操来势汹汹。守住八回合，魏军自退。",
                14, 12, 5, VictoryType.Defend, turnLimit: 8);
            RiverBand(lv, 6, 4);
            SetRect(lv, 8, 3, 11, 4, TerrainType.Forest);
            AddHero(lv, "曹操", 6, 1);
            AddHero(lv, "张辽", 4, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 10, 3);
            Reward(lv, "周泰", "吕蒙");
            Chapter(story, "第九回", "濡须坞", "建安十八年 213", "曹操",
                "吕蒙力谏筑濡须坞，如「兵车之堤」。曹操四越巢湖，皆不得逞。",
                "相持月余，孙权乘轻舟入曹营，鸣鼓而还。曹操叹：生子当如孙仲谋。", lv);

            // ============ 十 皖城 ============
            lv = Make("皖城速克", "皖城守备未固，宜速不宜迟。夺取城门据点，一举而定。",
                14, 12, 5, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            AddHero(lv, "朱光", 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Reward(lv, "吕蒙");
            Chapter(story, "第十回", "皖城", "建安十九年 214", "朱光",
                "曹操遣朱光屯皖城，大开屯田。吕蒙率锐卒先登，一朝而下，俘获数万。",
                "淮南楔入一根钉子，魏军此后不敢轻渡。", lv);

            // ============ 十一 益阳 ============
            lv = Make("益阳会武", "关羽率三万兵争三郡，鲁肃据益阳对峙。破其锐气，荆州可守。",
                14, 12, 5, VictoryType.Annihilate);
            RiverAcross(lv, 5, 2, 11);
            SetRect(lv, 3, 3, 6, 4, TerrainType.Forest);
            AddHero(lv, "关羽", 6, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ma, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "鲁肃");
            Chapter(story, "第十一回", "单刀会", "建安二十年 215", "关羽",
                "刘备取益州，孙权索荆州。鲁肃邀关羽会于益阳，各驻兵百步，诸将单刀赴会。",
                "鲁肃数其失信，关羽无以答。恰曹操入汉中，两家遂以湘水为界分荆州。", lv);

            // ============ 十二 逍遥津 ============
            lv = Make("逍遥津断后", "张辽八百骑冲阵，主公几陷绝境。送他过津，撑过八回合。",
                14, 12, 5, VictoryType.Survive, turnLimit: 8);
            RiverAcross(lv, 3, 6, 7);
            RiverAcross(lv, 4, 6, 7);
            SetRect(lv, 2, 8, 5, 9, TerrainType.Forest);
            AddHero(lv, "张辽", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Reward(lv, "周泰", "甘宁");
            Chapter(story, "第十二回", "逍遥津", "建安二十年 215", "张辽",
                "孙权攻合肥不克，为张辽八百骑突袭于逍遥津北。陈武战死，吴军大乱，孙权跃马过桥，仅以身免。",
                "张辽之名，可止江东小儿夜啼。周泰身被十二创，血透重衣。", lv);

            // ============ 十三 白衣渡江 ============
            lv = Make("白衣渡江", "荆州守军戍台空虚。直取关羽，荆州可复。",
                14, 12, 5, VictoryType.DefeatBoss);
            RiverBand(lv, 6, 7);
            Fortress(lv);
            AddHero(lv, "关羽", 6, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 8, 3);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Reward(lv, "吕蒙", "陆逊");
            Chapter(story, "第十三回", "白衣渡江", "建安二十四年 219", "关羽",
                "吕蒙称病归建业，陆逊代为督，卑辞厚礼以骄关羽。羽尽调后方之兵赴樊城，江陵空虚。",
                "白衣摇橹，尽收沿江烽火台。关羽退走麦城，被擒杀。孙权尽取荆州。", lv);

            // ============ 十四 夷陵 ============
            lv = Make("夷陵火攻", "蜀军连营七十里，盛夏思归。诱其深入林间，一把火烧尽。",
                15, 13, 5, VictoryType.DefeatBoss);
            SetRect(lv, 2, 2, 12, 4, TerrainType.Forest);
            SetRect(lv, 3, 8, 11, 9, TerrainType.Forest);
            RiverAcross(lv, 6, 2, 7, 12);
            AddHero(lv, "刘备", 6, 2);
            AddHero(lv, "赵云", 8, 3);
            Add(lv, PieceArchetype.Ju, 4, 3);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Add(lv, PieceArchetype.Bing, 5, 4);
            Add(lv, PieceArchetype.Pao, 10, 4);
            Reward(lv, "陆逊", "周泰");
            Chapter(story, "第十四回", "夷陵", "章武二年 222", "刘备",
                "刘备倾国东征，陆逊固守七八月不战，诸将皆愤。待蜀军疲于暑热、营于林间，火攻破之。",
                "刘备夜走，仅以身免，退守白帝城。陆逊时年三十九，一战定三国鼎立之局。", lv);

            // ============ 十五 交州 ============
            lv = Make("取交州", "交趾士氏据郡自守。下其城，岭南尽入版图。",
                14, 12, 5, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            SetRect(lv, 3, 4, 5, 6, TerrainType.Forest);
            AddHero(lv, "士燮", 7, 1);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Reward(lv, "陆逊");
            Chapter(story, "第十五回", "交州", "黄武五年 226", "士燮",
                "士燮据交州四十余年，为岭南之主。孙权遣步骘南征，交趾归吴，南海之利尽入江东。",
                "交州既下，吴之南疆抵海。岭南不再孤悬。", lv);

            // ============ 十六 鄱阳 ============
            lv = Make("鄱阳平乱", "山越与叛军合流，据水寨而守。破其寨，则内患除。",
                13, 12, 5, VictoryType.Annihilate);
            RiverBand(lv, 6, 6);
            SetRect(lv, 2, 2, 4, 4, TerrainType.Mountain);
            SetRect(lv, 8, 2, 10, 4, TerrainType.Mountain);
            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 8, 1);
            Add(lv, PieceArchetype.Ma, 5, 2);
            Add(lv, PieceArchetype.Ju, 7, 2);
            Add(lv, PieceArchetype.Bing, 6, 4);
            Reward(lv, "诸葛恪");
            Chapter(story, "第十六回", "鄱阳", "黄武五年 226", "彭绮",
                "鄱阳人彭绮聚众数万，连山越为乱。吴军水陆并进，破其水寨，江南内患始平。",
                "诸葛恪自请平山越，得兵四万。孙权奇之：此子非常。", lv);

            // ============ 十七 石亭 ============
            lv = Make("石亭破曹休", "曹休轻敌冒进，宜设伏以诱。破其全军，淮南可图。",
                14, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 3, 3, 7, 5, TerrainType.Forest);
            SetRect(lv, 8, 4, 11, 6, TerrainType.Forest);
            Set(lv, 7, 2, TerrainType.Road);
            AddHero(lv, "曹休", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 10, 3);
            Reward(lv, "陆逊");
            Chapter(story, "第十七回", "石亭", "黄武七年 228", "曹休",
                "周鲂诈降，诱曹休入皖。陆逊三路并进，大破魏军于石亭，曹休仅得脱。",
                "斩获万余。曹休惭愤，痈发于背而死。淮南安稳十年。", lv);

            // ============ 十八 合肥新城 ============
            lv = Make("合肥新城", "满宠筑城于险，吴军顿于坚城之下。守住八回合，全军而退。",
                14, 12, 5, VictoryType.Defend, turnLimit: 8);
            Fortress(lv);
            AddHero(lv, "满宠", 6, 2);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Pao, 5, 3);
            Add(lv, PieceArchetype.Ju, 8, 3);
            Reward(lv, "诸葛恪");
            Chapter(story, "第十八回", "合肥新城", "嘉禾二年 233", "满宠",
                "孙权屡攻合肥不克。满宠弃旧城，于三十里外筑新城，凭险而守，吴军顿兵城下，无功而返。",
                "此城成为东吴二十年的心病。孙权一生未曾跨过淮河。", lv);

            // ============ 十九 芍陂 ============
            lv = Make("芍陂苦战", "魏军据芍陂屯田，粮足兵厚。撑过九回合，待其粮尽。",
                15, 13, 5, VictoryType.Survive, turnLimit: 9);
            RiverAcross(lv, 5, 3, 8, 12);
            SetRect(lv, 3, 2, 6, 3, TerrainType.Forest);
            SetRect(lv, 9, 2, 12, 3, TerrainType.Forest);
            AddHero(lv, "王凌", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 9, 1);
            Add(lv, PieceArchetype.Ju, 7, 2);
            Add(lv, PieceArchetype.Ma, 10, 2);
            Add(lv, PieceArchetype.Bing, 5, 4);
            Reward(lv, "诸葛恪");
            Chapter(story, "第十九回", "芍陂", "赤乌四年 241", "王凌",
                "全琮攻淮南，决芍陂之水，魏将王凌苦战。吴军虽众，粮道遥远，久攻不下。",
                "两军皆疲，各自退兵。东吴的北伐，总差最后一口气。", lv);

            // ============ 二十 东兴 ============
            lv = Make("东兴大捷", "魏军三路来攻，堤上风雪。破其主将，江东可安。",
                16, 14, 6, VictoryType.DefeatBoss);
            RiverBand(lv, 8, 7);
            SetRect(lv, 3, 3, 6, 5, TerrainType.Mountain);
            SetRect(lv, 9, 3, 12, 5, TerrainType.Mountain);
            Set(lv, 7, 6, TerrainType.Road);
            Set(lv, 8, 6, TerrainType.Road);
            AddHero(lv, "韩综", 7, 1);
            AddHero(lv, "诸葛诞", 9, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 10, 2);
            Add(lv, PieceArchetype.Ma, 6, 4);
            Add(lv, PieceArchetype.Ju, 11, 4);
            Add(lv, PieceArchetype.Bing, 7, 5);
            Final(lv);
            Reward(lv, "诸葛恪", "陆逊");
            Chapter(story, "第二十回", "东兴", "建兴元年 252", "韩综",
                "孙权崩，魏乘丧三路攻吴。诸葛恪筑堤东兴，待魏军集于堤上，纵兵击之，魏军争渡，死者数万。",
                "东兴一战，吴人气复振。诸葛恪声望至此极盛，亦由此渐骄。", lv);

            return story;
        }
    }
}
