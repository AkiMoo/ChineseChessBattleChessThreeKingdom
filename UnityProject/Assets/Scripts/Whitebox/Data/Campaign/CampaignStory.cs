using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 一个章回：把《三国演义》里的一场大事件映射成一关。
    ///
    /// 剧情文本放这里而不是 LevelDefinition.description：
    ///   - chapter.scene  = 战前剧情（布阵界面展示，"为什么打这一仗"）
    ///   - level.description = 战术简报（"这一仗怎么打"）
    /// 两者语义不同，混在一起会导致 UI 上说不清重点。
    /// </summary>
    public class CampaignChapter
    {
        /// <summary>章回号，如"第一回"。</summary>
        public string chapterNo = "";

        /// <summary>章回名，如"桃园结义"。</summary>
        public string title = "";

        /// <summary>纪年，如"中平元年 184"；留空则不显示。</summary>
        public string year = "";

        /// <summary>战前剧情：这一仗的由来。</summary>
        public string scene = "";

        /// <summary>战后收束：一句话交代结果，接下一回。</summary>
        public string epilogue = "";

        /// <summary>敌方主将（仅用于界面显示）。</summary>
        public string enemyLeader = "";

        /// <summary>本章对应的关卡配置。</summary>
        public LevelDefinition level;

        public string FullTitle =>
            string.IsNullOrEmpty(year) ? $"{chapterNo}·{title}" : $"{chapterNo}·{title}　{year}";
    }

    /// <summary>
    /// 一条势力故事线：章回有序排列，关卡序列由它派生。
    ///
    /// 为什么不用 ScriptableObject：故事线本质是"内容脚本"，
    /// 关卡坐标/地形/阵容用代码表达比在 Inspector 里手拖几百个坐标更好维护，
    /// 也方便一次改完立刻编译验证。等编辑器工具成熟再迁到资产。
    /// </summary>
    public class CampaignStory
    {
        public Faction faction = Faction.Shu;
        public string title = "";
        public string subtitle = "";
        public List<CampaignChapter> chapters = new List<CampaignChapter>();

        /// <summary>按章回顺序取关卡序列（给 RunState.StartRun 用）。</summary>
        public List<LevelDefinition> Levels()
        {
            var list = new List<LevelDefinition>(chapters.Count);
            foreach (var ch in chapters)
                if (ch != null && ch.level != null) list.Add(ch.level);
            return list;
        }

        public CampaignChapter ChapterAt(int index)
        {
            if (index < 0 || index >= chapters.Count) return null;
            return chapters[index];
        }

        // ===== 势力 → 故事线 =====

        static Dictionary<Faction, CampaignStory> s_cache;

        /// <summary>
        /// 取某势力的故事线。四势力各二十回，均由代码拼装；
        /// 万一某条线拼装失败返回 null，调用方会退回场景里配置的关卡序列。
        /// </summary>
        public static CampaignStory ForFaction(Faction f)
        {
            s_cache ??= new Dictionary<Faction, CampaignStory>();

            if (s_cache.TryGetValue(f, out var cached)) return cached;

            CampaignStory story;
            switch (f)
            {
                case Faction.Wei: story = WeiCampaign.Build(); break;
                case Faction.Wu: story = WuCampaign.Build(); break;
                case Faction.Qun: story = QunCampaign.Build(); break;
                default: story = ShuCampaign.Build(); break;
            }

            s_cache[f] = story;
            return story;
        }

        /// <summary>清空缓存（编辑器里热重载或改数据后调用）。</summary>
        public static void ClearCache() => s_cache?.Clear();
    }
}
