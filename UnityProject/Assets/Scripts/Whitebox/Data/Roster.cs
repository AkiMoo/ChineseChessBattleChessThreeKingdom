using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 玩家角色池。唯一式：每个角色最多拥有一个，重复获得转为升星。
    /// 一局游戏内持续存在，通关奖励往里添加角色或强化。
    /// </summary>
    [System.Serializable]
    public class Roster
    {
        /// <summary>角色池条目：角色定义 + 当前星级。</summary>
        [System.Serializable]
        public class Entry
        {
            public CharacterDefinition def;
            public int star = 1;

            public Entry(CharacterDefinition d, int s = 1) { def = d; star = s; }
            public bool CanUpgrade => star < def.maxStar;
            /// <summary>当前星级下的属性倍率。</summary>
            public float Scale => Mathf.Pow(def.starScale, star - 1);

            /// <summary>
            /// 升一星要花多少军功：★1→★2 要 2 点，★2→★3 要 4 点（star × 2）。
            ///
            /// 旧版升星是白送的奖励卡，三选一里永远是最优解（等于每关必升），
            /// 现在有了价格，玩家才真的要在"升星 vs 招新"之间做取舍。
            /// </summary>
            public int UpgradeCost => star * 2;

            /// <summary>该星级的实际气血（与 ChessPiece 生成时的算法**必须一致**）。</summary>
            public static int HealthAt(CharacterDefinition def, int star)
            {
                if (def == null) return 1;
                if (star <= 1) return Mathf.Max(1, def.baseHealth);
                float scale = Mathf.Pow(def.starScale, star - 1);
                return Mathf.Max(1, Mathf.RoundToInt(def.baseHealth * scale));
            }

            /// <summary>该星级的实际攻击（同上，与 ChessPiece 生成时一致）。</summary>
            public static int AttackAt(CharacterDefinition def, int star)
            {
                if (def == null) return 1;
                if (star <= 1) return Mathf.Max(1, def.baseAttack);
                float scale = Mathf.Pow(def.starScale, star - 1);
                return Mathf.Max(1, Mathf.RoundToInt(def.baseAttack * scale));
            }
        }

        public List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;
        public int Count => entries.Count;

        /// <summary>
        /// 添加角色（唯一式）。
        /// 若已拥有 → 转为升星，返回 false。
        /// 若是新角色 → 加入池，返回 true。
        /// </summary>
        public bool AddOrUpgrade(CharacterDefinition def)
        {
            var existing = Find(def);
            if (existing != null)
            {
                if (existing.CanUpgrade)
                {
                    existing.star++;
                    Debug.Log($"[角色池] {def.displayName} 升星至 ★{existing.star}");
                }
                else
                {
                    Debug.Log($"[角色池] {def.displayName} 已满星，转为通用强化");
                }
                return false;   // 不是新角色
            }

            entries.Add(new Entry(def));
            Debug.Log($"[角色池] 新角色加入：{def.displayName}");
            return true;
        }

        public Entry Find(CharacterDefinition def)
        {
            return entries.FirstOrDefault(e => e.def == def);
        }

        public bool Has(CharacterDefinition def) => Find(def) != null;

        /// <summary>按势力筛选角色池。</summary>
        public List<Entry> GetByFaction(Faction f)
        {
            return entries.Where(e => e.def.faction == f).ToList();
        }

        public void Clear() => entries.Clear();
    }
}
