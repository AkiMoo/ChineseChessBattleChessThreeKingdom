using static WuxiaChess.Whitebox.CampaignKit;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 群雄故事线：吕布别传，共二十回。
    ///
    /// 前十回严格按史实（并州—洛阳—虎牢—长安—濮阳—徐州—下邳）；
    /// 后十回自白门楼起为「别传」假想线，章回文字会点明「史无所载」，
    /// 让玩家在同一条线上体验「若吕布不死」的另一种可能。
    ///
    /// 关卡偏重骑兵冲阵与残局脱战：大量 Survive / DefeatBoss，少 Annihilate。
    /// </summary>
    public static class QunCampaign
    {
        public static CampaignStory Build()
        {
            var story = NewStory(Faction.Qun, "群雄 · 飞将别传", "并州飞将，白门楼上一线生机");
            LevelDefinition lv;

            // ============ 一 并州 ============
            lv = Make("并州破鲜卑", "塞外骑兵来去如风。破其一部，便可在并州立威。",
                13, 11, 3, VictoryType.Annihilate);
            SetRect(lv, 2, 3, 5, 5, TerrainType.Mountain);
            SetRect(lv, 8, 3, 11, 5, TerrainType.Mountain);
            Add(lv, PieceArchetype.Ma, 4, 1);
            Add(lv, PieceArchetype.Ma, 8, 1);
            Add(lv, PieceArchetype.Ma, 6, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Reward(lv, "高顺");
            Chapter(story, "第一回", "并州飞将", "中平四年 187", "鲜卑部众",
                "吕布生于五原，以骁勇给事丁原。并州边塞多事，飞将之名，先在马背上立起来。",
                "高顺率陷阵营来投，铠甲精整，攻无不破。", lv);

            // ============ 二 洛阳 ============
            lv = Make("洛阳诛丁原", "丁原据洛阳而不肯附董。斩其主将，则并州军可并。",
                13, 11, 4, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "丁原", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Reward(lv, "高顺");
            Chapter(story, "第二回", "弑父之一", "中平六年 189", "丁原",
                "何进召外兵入洛，董卓先至。卓诱吕布以赤兔、金珠，布遂斩丁原，并其众。",
                "董卓收吕布为义子，势力一时无两。史书一句：布斩原首诣卓。", lv);

            // ============ 三 虎牢关 ============
            lv = Make("虎牢关前", "诸侯联军压境，三英齐出。撑着不倒，便是天下第一的名号。",
                13, 12, 4, VictoryType.Survive, turnLimit: 8);
            WallAcross(lv, 5, 5, 6);
            SetRect(lv, 2, 2, 4, 3, TerrainType.Forest);
            SetRect(lv, 9, 2, 11, 3, TerrainType.Forest);
            AddHero(lv, "刘备", 6, 1);
            AddHero(lv, "关羽", 4, 2);
            AddHero(lv, "张飞", 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 2);
            Add(lv, PieceArchetype.Ma, 7, 2);
            Reward(lv, "高顺");
            Chapter(story, "第三回", "虎牢关", "初平元年 190", "刘备",
                "虎牢关下，吕布一骑当先，连斩数将。张飞挺矛而出，关羽、刘备夹攻，三英战吕布而不胜。",
                "吕布退走，联军竟无人敢追。此战之后，天下皆识飞将之名。", lv);

            // ============ 四 长安 ============
            lv = Make("长安诛董卓", "董卓无备，郿坞环甲森严。取其一击，天下称快。",
                14, 12, 4, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "董卓", 6, 1);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Ju, 8, 2);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "貂蝉");
            Chapter(story, "第四回", "弑父之二", "初平三年 192", "董卓",
                "王允设连环，貂蝉事两主。吕布于北掖门伏兵，卓呼：布何在！布曰：有诏讨贼。一戟贯通。",
                "董卓伏诛，长安称快。然李傕、郭汜旋即聚兵西凉，杀奔长安。", lv);

            // ============ 五 长安突围 ============
            lv = Make("长安突围", "西凉十万兵围城，兵少粮绝。带着残部杀出长安，撑过八回合。",
                14, 12, 4, VictoryType.Survive, turnLimit: 8);
            Fortress(lv);
            AddHero(lv, "李傕", 5, 1);
            AddHero(lv, "郭汜", 9, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 6, 3);
            Add(lv, PieceArchetype.Bing, 7, 3);
            Reward(lv, "貂蝉");
            Chapter(story, "第五回", "长安败走", "初平三年 192", "李傕",
                "李傕、郭汜为董卓报仇，聚凉州兵十余万攻长安。城破，吕布率数百骑突围，投袁术。",
                "从此天下无主，吕布开始了此后八年的流离。", lv);

            // ============ 六 濮阳 ============
            lv = Make("濮阳破曹", "曹操东征徐州，兖州空虚。守住濮阳八回合，则兖州易主。",
                13, 12, 4, VictoryType.Defend, turnLimit: 8);
            Fortress(lv);
            AddHero(lv, "曹操", 6, 1);
            AddHero(lv, "夏侯惇", 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "高顺");
            Chapter(story, "第六回", "濮阳", "兴平元年 194", "曹操",
                "曹操征徐州，吕布袭兖州，仅余三城未下。濮阳田氏诈降，曹操入城遇伏，火烧城门，掌被灼伤。",
                "吕布之勇，曹操避之。但此人无谋，终不足为惧——曹操如是说。", lv);

            // ============ 七 定陶 ============
            lv = Make("定陶败退", "曹军设伏于野，粮道已断。收拢骑兵，撤出定陶。",
                13, 12, 4, VictoryType.Survive, turnLimit: 8);
            SetRect(lv, 3, 3, 7, 5, TerrainType.Forest);
            SetRect(lv, 2, 7, 5, 8, TerrainType.Forest);
            AddHero(lv, "曹操", 6, 1);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Bing, 8, 3);
            Reward(lv, "高顺");
            Chapter(story, "第七回", "定陶", "兴平二年 195", "曹操",
                "曹操复兖州，与吕布战于定陶。布兵败，妻子被围，仅率数十骑东奔徐州，依刘备。",
                "昔日纵横并州的飞将，成了客将。", lv);

            // ============ 八 徐州 ============
            lv = Make("夺徐州", "刘备出兵拒袁术，下邳空虚。一夜之间，基业易主。",
                13, 12, 4, VictoryType.Annihilate);
            Fortress(lv);
            AddHero(lv, "张飞", 6, 2);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Reward(lv, "貂蝉");
            Chapter(story, "第八回", "夺徐州", "建安元年 196", "张飞",
                "刘备拒袁术于淮上，留张飞守下邳。飞与曹豹不和，豹开门迎吕布，徐州遂失。",
                "刘备回军，只得屯小沛。吕布反客为主，这是他一生最高光的一刻。", lv);

            // ============ 九 辕门射戟 ============
            lv = Make("辕门射戟", "纪灵三万兵围小沛，刘备求救。一戟定两家，先破其军。",
                13, 12, 4, VictoryType.DefeatBoss);
            SetRect(lv, 4, 3, 8, 4, TerrainType.Forest);
            Set(lv, 6, 2, TerrainType.Road);
            AddHero(lv, "纪灵", 6, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ma, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "高顺");
            Chapter(story, "第九回", "辕门射戟", "建安元年 196", "纪灵",
                "袁术遣纪灵攻刘备，备求于吕布。布设宴于辕门，令军候植戟于营门，曰：中者两家罢兵。",
                "一箭正中小支枝。诸将皆惊，纪灵罢兵。吕布此计，止了一场刀兵。", lv);

            // ============ 十 下邳 ============
            lv = Make("下邳被围", "曹操引泗水灌城，城中水深数尺。撑过十二回合，或有转机。",
                14, 12, 4, VictoryType.Survive, turnLimit: 12);
            Fortress(lv);
            Set(lv, 4, 6, TerrainType.River);
            Set(lv, 9, 6, TerrainType.River);
            Set(lv, 4, 7, TerrainType.River);
            Set(lv, 9, 7, TerrainType.River);
            AddHero(lv, "曹操", 6, 1);
            AddHero(lv, "刘备", 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Ju, 9, 3);
            Add(lv, PieceArchetype.Ma, 7, 4);
            Reward(lv, "高顺", "貂蝉");
            Chapter(story, "第十回", "白门楼", "建安三年 198", "曹操",
                "曹操围下邳三月，引沂、泗水灌城。侯成、宋宪缚陈宫出降，吕布于白门楼就缚。",
                "布曰：明公所患不过布，今已服矣，天下不足忧。刘备一句丁建阳、董卓，遂缢杀之。", lv);

            // ============ 十一 白门楼（别传） ============
            lv = Make("白门楼脱身", "绳索方解，刀斧已列。杀出一条血路，撑过十回合——史书之外，另有一条路。",
                14, 12, 4, VictoryType.Survive, turnLimit: 10);
            Fortress(lv);
            AddHero(lv, "曹操", 6, 1);
            AddHero(lv, "刘备", 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Reward(lv, "貂蝉");
            Chapter(story, "第十一回", "白门楼·别传", "建安三年 198", "曹操",
                "（史无所载）布被缚上楼，见刘备在座，大骂曰：大耳儿最叵信！忽一骑自城南破围而入，斩缚者二人。",
                "吕布夺马而走，高顺死战断后。飞将不死，天下又多一变数。", lv);

            // ============ 十二 河北 ============
            lv = Make("河北投袁绍", "袁绍兵多而骄，先破其前锋，方显飞将之价。",
                14, 12, 5, VictoryType.Annihilate);
            SetRect(lv, 3, 3, 6, 5, TerrainType.Forest);
            SetRect(lv, 8, 3, 11, 5, TerrainType.Forest);
            Add(lv, PieceArchetype.Bing, 4, 1);
            Add(lv, PieceArchetype.Bing, 8, 1);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Add(lv, PieceArchetype.Ma, 10, 2);
            Reward(lv, "袁绍");
            Chapter(story, "第十二回", "河北", "建安四年 199", "袁绍帐下",
                "（史无所载）吕布北投袁绍，绍忌其勇而欲图之。布觉，先破其前锋一部，以示锋芒。",
                "袁绍改容礼之。河北之地，暂成栖身之所。", lv);

            // ============ 十三 邺城 ============
            lv = Make("邺城夺冀", "袁尚据邺而奢，城防虽厚，人心已散。下其城，冀州可图。",
                14, 12, 5, VictoryType.DefeatBoss);
            Fortress(lv);
            AddHero(lv, "袁尚", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Reward(lv, "袁绍");
            Chapter(story, "第十三回", "邺城", "建安五年 200", "袁尚",
                "（史无所载）袁绍病笃，诸子阋墙。吕布乘之，夜袭邺城，袁尚出走。",
                "冀州易主。飞将第一次拥有了自己的州郡。", lv);

            // ============ 十四 仓亭 ============
            lv = Make("仓亭苦战", "曹操十万众压境，河北新附未稳。撑过八回合，待其自疲。",
                14, 12, 5, VictoryType.Survive, turnLimit: 8);
            RiverAcross(lv, 8, 4, 9);
            SetRect(lv, 3, 3, 6, 5, TerrainType.Forest);
            AddHero(lv, "曹操", 5, 1);
            AddHero(lv, "夏侯惇", 9, 2);
            Add(lv, PieceArchetype.Bing, 4, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Add(lv, PieceArchetype.Ma, 6, 3);
            Add(lv, PieceArchetype.Pao, 10, 3);
            Reward(lv, "颜良");
            Chapter(story, "第十四回", "仓亭", "建安五年 200", "曹操",
                "（史无所载）曹操既破袁绍，移兵向吕布。仓亭一战，河北新军力不能敌，唯死守而已。",
                "颜良率河北残卒来投，曰：某本袁氏将，今从飞将。", lv);

            // ============ 十五 汝南 ============
            lv = Make("汝南会兵", "刘备据汝南，曹操粮道必经此地。破之，则许都震动。",
                13, 12, 5, VictoryType.Annihilate);
            SetRect(lv, 3, 4, 7, 5, TerrainType.Forest);
            AddHero(lv, "刘备", 6, 1);
            Add(lv, PieceArchetype.Ju, 4, 2);
            Add(lv, PieceArchetype.Ma, 8, 2);
            Add(lv, PieceArchetype.Bing, 5, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Reward(lv, "颜良");
            Chapter(story, "第十五回", "汝南", "建安六年 201", "刘备",
                "（史无所载）吕布与刘备再遇于汝南。旧怨未消，新仇又起，两家于此血战。",
                "刘备败走荆州。中原之上，只剩曹、吕两家。", lv);

            // ============ 十六 淮南 ============
            lv = Make("淮南破袁术", "袁术称帝，众叛亲离。取其一军，淮南可并。",
                14, 12, 5, VictoryType.DefeatBoss);
            Fortress(lv);
            Set(lv, 4, 6, TerrainType.River);
            Set(lv, 9, 6, TerrainType.River);
            AddHero(lv, "袁术", 6, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ju, 5, 2);
            Add(lv, PieceArchetype.Bing, 8, 2);
            Reward(lv, "华雄");
            Chapter(story, "第十六回", "淮南", "建安七年 202", "袁术",
                "（史无所载）袁术僭号于寿春，士卒离散。吕布乘其弊，一鼓破之。",
                "华雄旧部来投，曰：董公既死，某愿从飞将。", lv);

            // ============ 十七 徐州再起 ============
            lv = Make("再据徐州", "徐州旧部尚念温侯。夺回下邳，根基复立。",
                14, 12, 5, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            AddHero(lv, "陈登", 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 9, 3);
            Add(lv, PieceArchetype.Ma, 5, 2);
            Add(lv, PieceArchetype.Ju, 9, 2);
            Reward(lv, "华雄");
            Chapter(story, "第十七回", "徐州", "建安八年 203", "陈登",
                "（史无所载）吕布自淮南回师，徐州旧部开门相应。下邳城头，再一次竖起吕字大旗。",
                "陈登父子降。飞将的基业，第二次立在徐州。", lv);

            // ============ 十八 小沛 ============
            lv = Make("小沛逐刘", "刘备据小沛为前哨。破之，则徐州再无内应。",
                13, 12, 5, VictoryType.DefeatBoss);
            SetRect(lv, 4, 4, 8, 5, TerrainType.Forest);
            RiverAcross(lv, 7, 3, 9);
            AddHero(lv, "刘备", 6, 1);
            AddHero(lv, "关羽", 5, 2);
            Add(lv, PieceArchetype.Ma, 4, 2);
            Add(lv, PieceArchetype.Ju, 8, 2);
            Add(lv, PieceArchetype.Bing, 6, 3);
            Reward(lv, "高顺");
            Chapter(story, "第十八回", "小沛", "建安九年 204", "刘备",
                "（史无所载）刘备复屯小沛，为曹操耳目。吕布亲征，关羽、张飞皆在阵中。",
                "刘备弃城而走，投许都。中原之争，只剩最后一战。", lv);

            // ============ 十九 许都 ============
            lv = Make("突袭许都", "天子在许，曹操在外。夺其城，挟天子者易主。",
                15, 13, 6, VictoryType.Seize);
            Fortress(lv);
            Stronghold(lv, 7, 1);
            AddHero(lv, "夏侯惇", 7, 1);
            Add(lv, PieceArchetype.Bing, 4, 3);
            Add(lv, PieceArchetype.Bing, 10, 3);
            Add(lv, PieceArchetype.Ju, 6, 2);
            Add(lv, PieceArchetype.Ma, 9, 2);
            Add(lv, PieceArchetype.Pao, 8, 3);
            Reward(lv, "颜良", "华雄");
            Chapter(story, "第十九回", "许都", "建安十年 205", "夏侯惇",
                "（史无所载）曹操北征，许都空虚。吕布率精骑千里奔袭，直抵城门。",
                "夏侯惇死守三日，援军至。飞将退兵，两军决战于官渡。", lv);

            // ============ 二十 官渡决战 ============
            lv = Make("官渡决战", "两军夹河，胜负在此一战。破曹操，则天下事可为。",
                16, 14, 6, VictoryType.DefeatBoss);
            RiverBand(lv, 7, 7);
            SetRect(lv, 3, 3, 5, 5, TerrainType.Mountain);
            SetRect(lv, 10, 3, 12, 5, TerrainType.Mountain);
            SetRect(lv, 4, 9, 11, 10, TerrainType.Forest);
            AddHero(lv, "曹操", 7, 1);
            AddHero(lv, "夏侯惇", 4, 2);
            AddHero(lv, "关羽", 11, 2);
            Add(lv, PieceArchetype.Ju, 5, 3);
            Add(lv, PieceArchetype.Ma, 9, 3);
            Add(lv, PieceArchetype.Bing, 6, 4);
            Add(lv, PieceArchetype.Bing, 10, 4);
            Add(lv, PieceArchetype.Pao, 8, 5);
            Final(lv);
            Reward(lv, "颜良", "高顺");
            Chapter(story, "第二十回", "官渡决胜", "建安十年 205", "曹操",
                "（史无所载）两军夹官渡而陈。曹操据险，吕布率并州铁骑冲其中军。此战若胜，天下再无曹氏。",
                "飞将的最后一战，也是他唯一一次站在天下之主的门前。", lv);

            return story;
        }
    }
}
