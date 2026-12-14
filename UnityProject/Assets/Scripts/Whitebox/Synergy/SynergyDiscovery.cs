using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊图鉴：记录哪些羁绊被玩家"第一次参悟"过。
    ///
    /// 规则（用户定的）：
    ///   - 开局所有羁绊都是未知的，列表里显示成「？？？」；
    ///   - 玩家第一次在羁绊盘上把它凑出来（真正激活过一次）之后才永久显示详情；
    ///   - 这个"已参悟"是跨局记忆，不随单局结束清空，所以存 PlayerPrefs 而不是 RunState。
    ///
    /// 用资产名做 ID：改资产文件名会重置该羁绊的解锁状态，这可以接受
    /// （也顺便提供了一个"忘了怎么解锁"的复位手段）。
    /// </summary>
    public static class SynergyDiscovery
    {
        const string Key = "WuxiaChess_SynergyDiscovered";

        static HashSet<string> discovered;

        static HashSet<string> Set
        {
            get
            {
                if (discovered != null) return discovered;

                discovered = new HashSet<string>();
                string raw = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(raw))
                {
                    foreach (var id in raw.Split('|'))
                        if (!string.IsNullOrEmpty(id)) discovered.Add(id);
                }
                return discovered;
            }
        }

        /// <summary>持久化 ID：用 ScriptableObject 的资产名（全目录唯一）。</summary>
        public static string IdOf(SynergyDefinition syn) => syn != null ? syn.name : null;

        public static bool IsDiscovered(SynergyDefinition syn)
        {
            var id = IdOf(syn);
            return id != null && Set.Contains(id);
        }

        /// <summary>
        /// 登记一次"首次参悟"。已经记录过则直接返回 false，不写盘——
        /// 所以可以在每次摆盘/每回合评估里无脑调用。
        /// </summary>
        public static bool MarkDiscovered(SynergyDefinition syn)
        {
            var id = IdOf(syn);
            if (id == null || !Set.Add(id)) return false;

            PlayerPrefs.SetString(Key, string.Join("|", Set));
            PlayerPrefs.Save();
            Debug.Log($"[羁绊图鉴] 首次参悟：{syn.synergyName}");
            return true;
        }

        /// <summary>该势力下已参悟 / 总数。</summary>
        public static void FactionProgress(Faction faction, out int discoveredCount, out int total)
        {
            discoveredCount = 0;
            total = 0;
            foreach (var syn in SynergyCatalog.All)
            {
                if (syn == null || syn.faction != faction) continue;
                total++;
                if (IsDiscovered(syn)) discoveredCount++;
            }
        }

        /// <summary>清空图鉴（调试/新档用）。</summary>
        public static void ResetAll()
        {
            discovered = new HashSet<string>();
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            Debug.Log("[羁绊图鉴] 已清空");
        }
    }
}
