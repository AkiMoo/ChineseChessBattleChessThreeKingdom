using static WuxiaChess.Whitebox.CampaignKit;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 曹魏故事线：自陈留起兵，至五丈原拒蜀，共二十回。
    ///
    /// 与蜀汉线互为镜像：前半截是「以少胜多的立国战」，
    /// 后半截是「守成之战」——赤壁、定军山这两场史实败仗，
    /// 都做成「死守 N 回合」而非「必须歼灭」，输了历史不输关卡。
    /// </summary>
    public static class WeiCampaign
    {
        public static CampaignStory Build()
        {
            var story = NewStory(Faction.Wei, "曹魏 · 奉天子以令不臣", "自陈留起兵，至五丈原对峙");
            LevelDefinition lv;

            // ============ 一 陈留起兵 ============
            lv = Make("陈留起兵", "散尽家财，募得五千义兵。先破眼前这支黄巾，方能在兖州立足。",
                11, 10, 3, VictoryType.Annihilate);
            Set(lv, 3, 4, TerrainType.Forest);
            Set(lv, 7, 4, TerrainType.Forest);
            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 6, 1);
            Add(lv, PieceArchetype.Ma, 3, 2);
            Add(lv, PieceArchetype.Bing, 7, 2);
            Reward(lv, "夏侯惇", "曹仁");
            Chapter(story, "第一回", "陈留起兵", "中平六年 189", "黄巾余部",
                "董卓乱政，曹操逃出洛阳，至陈留散家财、合义兵，首倡讨董。宗族子弟夏侯惇、曹仁各率部曲来投。",
                "五千人马上道。曹操自此有了逐鹿天下的本钱。", lv);

            // ============ 二 汴水 ============
            lv = Make("汴水之战", "徐荣兵精，诸侯观望不救。这一仗只求把残部带过河去。",
                13, 11, 3, VictoryType.Survive, turnLimit: 8);
            RiverAcross(lv, 5, 3, 9);
            SetRect(lv, 1, 6, 4, 8, TerrainType.Forest);
            AddHero(lv, "徐荣", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Bing, 8, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Reward(lv, "夏侯惇");
            Chapter(story, "第二回", "汴水惨败", "初平元年 190", "徐荣",
                "诸侯联军拥兵不進，唯曹操率本部追击董卓，于荥阳汴水遇徐荣伏击。士卒死伤大半，曹操身中流矢。",
                "曹操连夜渡河，仅以身免。回营后厉声责诸侯：诸君听我计，未必如此。", lv);

            // ============ 三 兖州 ============
            lv = Make("收编青州兵", "黄巾百万入兖州，击其惰归，可尽收为用。",
                13, 11, 4, VictoryType.Annihilate);
            SetRect(lv, 3, 3, 6, 5, TerrainType.Forest);
            SetRect(lv, 7, 3, 9, 5, TerrainType.Forest);
            Add(lv, PieceArchetype.Bing, 3, 1);
            Add(lv, PieceArchetype.Bing, 5, 1);
            Add(lv, PieceArchetype.Bing, 7, 1);
            Add(lv, PieceArchetype.Bing, 9, 1);
            Add(lv, PieceArchetype.Ma, 6, 2);
            Reward(lv, "荀彧");
            Chapter(story, "第三回", "收青州兵", "初平三年 192", "青州黄巾",
                "青州黄巾百万入兖州，杀刺史刘岱。曹操设伏连破之，收降卒三十余万，号为「青州兵」。",
                "荀彧来投，曰：今天下大乱，唯兖州可守。曹操自此有了根据地。", lv);

            // ============ 四 濮阳 ============
            lv = Make("濮阳守城", "吕布骑兵冲阵，城中火起。守住八回合，援军自至。",
                13, 12, 4, VictoryType.Defend, turnLimit: 8);
            Fortress(lv);
            AddHero(lv, "吕布", 6, 1);
            AddHero(lv, "高顺", 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "许褚");
            Chapter(story, "第四回", "濮阳之战", "兴平元年 194", "吕布",
                "曹操征徐州，吕布袭兖州，仅余三城。濮阳城中田氏诈降，曹操入城遇伏，火烧城门，曹操左手掌被灼。",
                "众将拥曹操突围。此后他再不轻入险地。", lv);

            // ============ 五 宛城 ============
            lv = Make("宛城夜袭", "张绣降而复叛，营中大乱。带兵退出城外，撑过八回合。",
                13, 12, 4, VictoryType.Survive, turnLimit: 8);
            SetRect(lv, 4, 4, 8, 6, TerrainType.Forest);
            Set(lv, 6, 3, TerrainType.Road);
            AddHero(lv, "张绣", 5, 1);
            Add(lv, PieceArchetype.Ma, 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Reward(lv, "许褚");
            Chapter(story, "第五回", "宛城之变", "建安二年 197", "张绣",
                "张绣降曹，曹操纳其婶邹氏。绣怒，用贾诩计夜袭曹营。典韦死守辕门，曹操长子曹昂、侄曹安民皆殁。",
                "曹操侥幸得脱，痛哭典韦而不哭子。这一夜是他一生最痛的一课。", lv);

            // ============ 六 下邳 ============
            lv = Make("水淹下邳", "引泗水灌城，城中自乱。斩吕布，则徐州定。",
                14, 12, 4, VictoryType.DefeatBoss);
            Fortress(lv);
            Set(lv, 4, 6, TerrainType.River);
            Set(lv, 9, 6, TerrainType.River);
            AddHero(lv, "吕布", 6, 1);
            AddHero(lv, "高顺", 4, 3);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 8, 4);
            Reward(lv, "张辽");
            Chapter(story, "第六回", "白门楼", "建安三年 198", "吕布",
                "曹操围下邳三月，引沂、泗水灌城。吕布困于白门楼，部将侯成等叛降，缚陈宫出降。",
                "吕布乞命，刘备一句「公不见丁建阳、董卓之事乎」，遂缢杀之。张辽骂不绝口，曹操释而用之。", lv);

            // ============ 七 白马 ============
            lv = Make("白马斩颜良", "颜良阵前耀武，中军松散。直取其首，河北胆寒。",
                13, 12, 4, VictoryType.DefeatBoss);
            RiverAcross(lv, 5, 2, 10);
            SetRect(lv, 4, 1, 8, 2, TerrainType.Forest);
            AddHero(lv, "颜良", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "郭嘉");
            Chapter(story, "第七回", "白马解围", "建安五年 200", "颜良",
                "袁绍遣颜良攻白马。荀彧进言：此战非关、张不可。关羽匹马冲阵，于万众中刺良于马下，斩首而还。",
                "白马之围解，延津之敌亦退。曹操对郭嘉曰：奉孝之谋，可谓神算。", lv);

            // ============ 八 延津 ============
            lv = Make("延津诛文丑", "敌骑追至河岸，辎重散乱可诱之。弃物乱其阵，一鼓破之。",
                13, 11, 4, VictoryType.Annihilate);
            RiverAcross(lv, 4, 3, 9);
            SetRect(lv, 2, 5, 5, 6, TerrainType.Forest);
            AddHero(lv, "文丑", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Bing, 7, 2);
            Reward(lv, "徐晃");
            Chapter(story, "第八回", "延津", "建安五年 200", "文丑",
                "文丑为颜良报仇，渡河追击。曹操令弃辎重于道，敌兵争抢大乱，纵骑击之，文丑死于乱军。",
                "河北二将皆亡，袁绍军心尽失。徐晃此战先登，曹操解鞍与之。", lv);

            // ============ 九 乌巢 ============
            lv = Make("夜袭乌巢", "袁军粮草尽在乌巢，守备松懈。焚其粮，则十万众自溃。",
                14, 12, 4, VictoryType.DefeatBoss);
            SetRect(lv, 3, 2, 6, 4, TerrainType.Forest);
            SetRect(lv, 8, 4, 11, 6, TerrainType.Forest);
            Set(lv, 7, 3, TerrainType.Road);
            AddHero(lv, "淳于琼", 7, 1);
            Add(lv, PieceArchetype.Bing, 5, 1);
            Add(lv, PieceArchetype.Bing, 9, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Bing, 10, 3);
            Reward(lv, "许褚", "徐晃");
            Chapter(story, "第九回", "乌巢劫粮", "建安五年 200", "淳于琼",
                "许攸来降，献计焚乌巢。曹操亲率五千步骑，打着袁军旗号夜行，直入粮屯，四面纵火。",
                "火光冲天，袁军望见，军心大乱。官渡之胜，全在此一夜。", lv);

            // ============ 十 仓亭 ============
            lv = Make("仓亭破袁绍", "袁绍收残部再战，背水列阵。破其中军，河北可图。",
                14, 12, 4, VictoryType.Annihilate);
            RiverAcross(lv, 8, 4, 8);
            SetRect(lv, 3, 3, 5, 5, TerrainType.Forest);
            SetRect(lv, 9, 3, 11, 5, TerrainType.Forest);
            AddHero(lv, "袁绍", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 8, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Reward(lv, "张辽");
            Chapter(story, "第十回", "仓亭再战", "建安六年 201", "袁绍",
                "袁绍收散卒复战于仓亭。曹操用程昱「十面埋伏」计，佯退诱敌，伏兵四起，袁军大溃。",
                "袁绍呕血数升，回冀州后病笃。河北自此易主有期。", lv);

            // ============ 十一 邺城 ============
            lv = Make("平河北取邺", "邺城坚厚，壕深墙高。夺下城门据点，冀州即平。",
                14, 12, 5, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            AddHero(lv, "袁尚", 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Reward(lv, "曹仁");
            Chapter(story, "第十一回", "攻克邺城", "建安九年 204", "袁尚",
                "曹操围邺，决漳水灌城，城中饿死过半。审配死守，终因侄审荣夜开城门而降。",
                "曹操入邺，哭祭袁绍之墓。河北四州，尽入其手。", lv);

            // ============ 十二 白狼山 ============
            lv = Make("白狼山征乌桓", "千里奔袭，辎重在后。破蹋顿于山下，北方遂定。",
                14, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 2, 2, 5, 4, TerrainType.Mountain);
            SetRect(lv, 8, 2, 11, 4, TerrainType.Mountain);
            Set(lv, 6, 5, TerrainType.Forest);
            Set(lv, 7, 5, TerrainType.Forest);
            AddHero(lv, "蹋顿", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Ma, 5, 1);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "张郃");
            Chapter(story, "第十二回", "白狼山", "建安十二年 207", "蹋顿",
                "袁氏兄弟奔乌桓。曹操用郭嘉遗计，轻兵千里出卢龙塞，猝遇乌桓于白狼山。张辽率骑突击，斩蹋顿。",
                "北方大定。归途中郭嘉病卒，年三十八。曹操痛哭：奉孝死，乃天丧我也。", lv);

            // ============ 十三 长坂 ============
            lv = Make("长坂追击", "刘备轻骑南逃，辎重尽弃。追上并击溃其军，荆州可传檄而定。",
                13, 12, 5, VictoryType.Annihilate);
            SetRect(lv, 2, 4, 10, 5, TerrainType.Forest);
            RiverAcross(lv, 7, 3, 9);
            AddHero(lv, "赵云", 6, 2);
            AddHero(lv, "张飞", 8, 3);
            Add(lv, PieceArchetype.Ma, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 4);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Reward(lv, "曹仁");
            Chapter(story, "第十三回", "当阳追亡", "建安十三年 208", "赵云",
                "曹操轻骑一日夜三百里追及当阳。刘备弃妻子而走，赵云怀抱幼主，张飞断后，皆于乱军中脱身。",
                "此战虽擒获辎重无数，却失了两员大将的踪影——曹操叹：刘备得人心如此。", lv);

            // ============ 十四 赤壁 ============
            lv = Make("赤壁连环船", "铁索连舟，本为稳军。东南风起时，只求把兵马撤下船。",
                15, 13, 5, VictoryType.Survive, turnLimit: 10);
            RiverBand(lv, 5, 4);
            RiverBand(lv, 8, 10);
            AddHero(lv, "周瑜", 7, 1);
            AddHero(lv, "黄盖", 5, 2);
            Add(lv, PieceArchetype.Pao, 3, 2);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ma, 11, 4);
            Add(lv, PieceArchetype.Ju, 4, 6);
            Reward(lv, "徐晃", "张辽");
            Chapter(story, "第十四回", "赤壁", "建安十三年 208", "周瑜",
                "曹操八十万众顺江而下，铁索连舟以稳军心。黄盖诈降，火船乘风而至，连环船一时尽燃。",
                "曹操引残军自华容道步走，遇泥泞，死者甚众。三分之势自此定局。", lv);

            // ============ 十五 潼关 ============
            lv = Make("潼关破马超", "西凉铁骑冲阵无匹。渡河列阵，以逸待劳，可破其锋。",
                14, 12, 5, VictoryType.Annihilate);
            RiverAcross(lv, 6, 2, 11);
            SetRect(lv, 5, 2, 8, 3, TerrainType.Mountain);
            AddHero(lv, "马超", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Ma, 5, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Reward(lv, "张郃", "许褚");
            Chapter(story, "第十五回", "潼关", "建安十六年 211", "马超",
                "马超、韩遂合西凉兵十万反，破潼关。曹操渡河遇袭，许褚裸衣持刀护之，操笑曰：今日几为小贼所困。",
                "曹操用贾诩离间计，韩遂、马超相疑，西凉军自溃。关中自此入魏。", lv);

            // ============ 十六 濡须口 ============
            lv = Make("濡须坞对峙", "孙权据坞而守，江面舟师如云。撑住八回合，荆州有变便可回军。",
                14, 12, 5, VictoryType.Defend, turnLimit: 8);
            RiverBand(lv, 6, 7);
            SetRect(lv, 3, 3, 5, 4, TerrainType.Forest);
            SetRect(lv, 9, 3, 11, 4, TerrainType.Forest);
            AddHero(lv, "孙权", 6, 1);
            AddHero(lv, "甘宁", 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Pao, 10, 3);
            Add(lv, PieceArchetype.Bing, 5, 4);
            Reward(lv, "张辽");
            Chapter(story, "第十六回", "濡须口", "建安十八年 213", "孙权",
                "曹操南征，与孙权相持于濡须口月余。孙权乘轻舟窥曹营，操见其军伍整肃，叹曰：生子当如孙仲谋。",
                "春水方生，曹军不习水战，遂退。两雄相望，各留一句叹息。", lv);

            // ============ 十七 定军山 ============
            lv = Make("定军山失守", "夏侯渊战死，汉中震动。带兵退回阳平关，撑过八回合。",
                14, 12, 5, VictoryType.Survive, turnLimit: 8);
            SetRect(lv, 3, 2, 10, 4, TerrainType.Mountain);
            SetRect(lv, 4, 6, 9, 7, TerrainType.Forest);
            AddHero(lv, "黄忠", 6, 2);
            AddHero(lv, "法正", 8, 1);
            Add(lv, PieceArchetype.Ju, 4, 1);
            Add(lv, PieceArchetype.Ma, 9, 1);
            Add(lv, PieceArchetype.Bing, 5, 5);
            Reward(lv, "张郃");
            Chapter(story, "第十七回", "定军山之败", "建安二十四年 219", "黄忠",
                "法正据险，黄忠居高鼓噪而下，夏侯渊仓促应战，被斩于阵。曹军失帅，三军夺气。",
                "曹操亲征汉中，粮道难继，终弃之。汉中归蜀，魏之门户自此洞开。", lv);

            // ============ 十八 樊城 ============
            lv = Make("樊城解围", "关羽水淹七军，樊城旦夕将破。援军已至，内外夹击。",
                14, 12, 5, VictoryType.Annihilate);
            Fortress(lv);
            Set(lv, 3, 5, TerrainType.River);
            Set(lv, 10, 5, TerrainType.River);
            Set(lv, 3, 6, TerrainType.River);
            Set(lv, 10, 6, TerrainType.River);
            AddHero(lv, "关羽", 6, 2);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Reward(lv, "曹仁", "徐晃");
            Chapter(story, "第十八回", "樊城", "建安二十四年 219", "关羽",
                "关羽北伐围樊城，水淹于禁七军。曹仁守城，城不没者数板。徐晃率援军至，长驱直入，围解。",
                "关羽退走，后方为吕蒙所袭。一代名将，终走麦城。", lv);

            // ============ 十九 街亭 ============
            lv = Make("街亭破马谡", "蜀军舍水上山，汲道可断。断其水道，一日可下。",
                14, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 2, 4, 5, 6, TerrainType.Mountain);
            SetRect(lv, 8, 4, 11, 6, TerrainType.Mountain);
            Set(lv, 6, 5, TerrainType.Road);
            Set(lv, 7, 5, TerrainType.Road);
            AddHero(lv, "马谡", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ma, 5, 3);
            Add(lv, PieceArchetype.Ju, 8, 4);
            Reward(lv, "邓艾", "张郃");
            Chapter(story, "第十九回", "街亭", "建兴六年 228", "马谡",
                "孔明一出祁山，三郡响应。马谡自请守街亭，违令弃城上山。张郃断其水道，蜀军大溃。",
                "街亭一失，北伐尽废。邓艾此时尚是小吏，得司马懿赏识，从此踏入将途。", lv);

            // ============ 二十 五丈原 ============
            lv = Make("五丈原拒守", "孔明屯兵渭南，屯田久驻。守住十回合，其粮尽自退。",
                16, 14, 6, VictoryType.Survive, turnLimit: 10);
            RiverAcross(lv, 9, 3, 7, 12);
            SetRect(lv, 4, 5, 6, 7, TerrainType.Forest);
            SetRect(lv, 9, 5, 11, 7, TerrainType.Forest);
            Set(lv, 7, 4, TerrainType.Mountain);
            Set(lv, 8, 4, TerrainType.Mountain);
            AddHero(lv, "孔明", 8, 1);
            AddHero(lv, "姜维", 5, 2);
            Add(lv, PieceArchetype.Bing, 6, 2);
            Add(lv, PieceArchetype.Bing, 9, 2);
            Add(lv, PieceArchetype.Ju, 4, 3);
            Add(lv, PieceArchetype.Ma, 11, 3);
            Add(lv, PieceArchetype.Pao, 7, 6);
            Final(lv);
            Reward(lv, "邓艾", "司马懿");
            Chapter(story, "第二十回", "五丈原", "青龙二年 234", "孔明",
                "孔明六出祁山，屯五丈原，屡挑战而司马懿不出。亮遣巾帼妇人之服以辱之，懿受而不怒。",
                "八月，亮病卒于军中，蜀军退。司马懿按行其营垒，叹曰：天下奇才也。", lv);

            return story;
        }
    }
}
