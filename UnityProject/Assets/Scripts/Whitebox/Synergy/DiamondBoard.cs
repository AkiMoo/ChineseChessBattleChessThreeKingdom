using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊盘开放档位。盘面随关卡推进逐档变大，开局不会空出一大片空格。
    ///
    /// 每档用"行内格数"描述，行数从中心向外对称：
    ///   Tier1  2-1-2      3 行   5 格（1 个主君位 + 4 个角色位）
    ///   Tier2  2-3-2      3 行   7 格（6 个角色位）
    ///   Tier3  1-2-3-2-1  5 行   9 格（8 个角色位）
    ///   Tier4  3-2-3-2-3  5 行  13 格（12 个角色位）
    /// </summary>
    public enum SynergyBoardTier
    {
        Tier1 = 0,   // 2-1-2
        Tier2 = 1,   // 2-3-2
        Tier3 = 2,   // 1-2-3-2-1
        Tier4 = 3,   // 3-2-3-2-3
    }

    /// <summary>
    /// 羁绊盘（六边形棋盘，主君固定在中心）。
    ///
    /// 布局是「死神·灵魂嘉年华」式的错位行列，等价于旧版菱形盘旋转 45°：
    ///
    ///             (-2,-2)  (0,-2)  (2,-2)        ← 行 -2（3 格）
    ///                (-1,-1)  (1,-1)              ← 行 -1（2 格，错开半格）
    ///        (-2, 0)  (0, 0)  (2, 0)              ← 行  0（3 格）
    ///                (-1, 1)  (1, 1)              ← 行  1（2 格）
    ///             (-2, 2)  (0, 2)  (2, 2)         ← 行  2（3 格）
    ///
    /// 坐标约定：col 用**双倍刻度**（偶数行 -2/0/2，奇数行 -1/1），
    /// 这样"行内相邻"与"跨行相邻"都能用整数表达，不必引入浮点或六边形坐标系。
    ///
    /// 相邻定义（六边形，每格最多 6 个邻居）：
    ///   - 同一行：|dc| == 2
    ///   - 相邻行：|dc| == 1
    /// </summary>
    [System.Serializable]
    public class DiamondBoard
    {
        /// <summary>主君固定所在的格子（盘面几何中心）。</summary>
        public static readonly Coord Center = new Coord(0, 0);

        /// <summary>当前档位（决定盘面有几个格）。</summary>
        public SynergyBoardTier Tier { get; private set; } = SynergyBoardTier.Tier4;

        /// <summary>当前档位包含的所有格子（含中心）。</summary>
        public List<Coord> Slots { get; private set; } = BuildSlots(SynergyBoardTier.Tier4);

        /// <summary>坐标 → 放置的角色（null 表示空）。</summary>
        readonly Dictionary<Coord, CharacterDefinition> placements = new Dictionary<Coord, CharacterDefinition>();

        /// <summary>主君（固定在中心，不占用 CharacterDefinition 位）。</summary>
        public LordDefinition Lord { get; set; }

        // ===== 档位与格子表 =====

        /// <summary>按档位生成格子集合（顺序：从上到下、行内从左到右）。</summary>
        public static List<Coord> BuildSlots(SynergyBoardTier tier)
        {
            var list = new List<Coord>();

            // 每行的列坐标：偶数行 3 格（-2/0/2），奇数行 2 格（-1/1）
            var wide = new[] { -2, 0, 2 };
            var narrow = new[] { -1, 1 };

            switch (tier)
            {
                // 2-1-2：只有中心行 1 格（主君），上下各 2 格
                case SynergyBoardTier.Tier1:
                    AddRow(list, -1, narrow);
                    AddRow(list, 0, new[] { 0 });
                    AddRow(list, 1, narrow);
                    break;

                // 2-3-2：中心行展开成 3 格
                case SynergyBoardTier.Tier2:
                    AddRow(list, -1, narrow);
                    AddRow(list, 0, wide);
                    AddRow(list, 1, narrow);
                    break;

                // 1-2-3-2-1：上下各补 1 格（顶点）
                case SynergyBoardTier.Tier3:
                    AddRow(list, -2, new[] { 0 });
                    AddRow(list, -1, narrow);
                    AddRow(list, 0, wide);
                    AddRow(list, 1, narrow);
                    AddRow(list, 2, new[] { 0 });
                    break;

                // 3-2-3-2-3：满盘 13 格
                case SynergyBoardTier.Tier4:
                default:
                    AddRow(list, -2, wide);
                    AddRow(list, -1, narrow);
                    AddRow(list, 0, wide);
                    AddRow(list, 1, narrow);
                    AddRow(list, 2, wide);
                    break;
            }

            return list;
        }

        static void AddRow(List<Coord> list, int row, int[] cols)
        {
            foreach (var c in cols) list.Add(new Coord(c, row));
        }

        /// <summary>档位的中文名（UI 显示用）。</summary>
        public static string TierName(SynergyBoardTier tier)
        {
            switch (tier)
            {
                case SynergyBoardTier.Tier1: return "2-1-2（5 格）";
                case SynergyBoardTier.Tier2: return "2-3-2（7 格）";
                case SynergyBoardTier.Tier3: return "1-2-3-2-1（9 格）";
                default:                      return "3-2-3-2-3（13 格）";
            }
        }

        /// <summary>切到指定档位。盘上超出新盘面的角色会被收回到角色池（由调用方从 Placements 里取）。</summary>
        public List<CharacterDefinition> SetTier(SynergyBoardTier tier)
        {
            if (tier == Tier) return new List<CharacterDefinition>();

            Tier = tier;
            Slots = BuildSlots(tier);

            // 清理落在新盘面之外的摆放，避免缩小档位时角色"挂在盘外"
            var evicted = new List<CharacterDefinition>();
            var keep = new HashSet<Coord>(Slots);
            var toRemove = new List<Coord>();
            foreach (var kv in placements)
                if (!keep.Contains(kv.Key)) toRemove.Add(kv.Key);

            foreach (var c in toRemove)
            {
                evicted.Add(placements[c]);
                placements.Remove(c);
            }

            if (evicted.Count > 0)
                Debug.Log($"[羁绊盘] 缩至 {TierName(tier)}，{evicted.Count} 名角色回到角色池");

            return evicted;
        }

        /// <summary>该坐标是否在当前盘面上。</summary>
        public bool IsValidSlot(Coord c) => Slots.Contains(c);

        /// <summary>是否为中心（主君位）。</summary>
        public static bool IsCenter(Coord c) => c.col == 0 && c.row == 0;

        /// <summary>两个格子是否相邻（六边形：同行差 2 列，跨行差 1 列）。</summary>
        public static bool IsAdjacent(Coord a, Coord b)
        {
            int dc = Mathf.Abs(a.col - b.col);
            int dr = Mathf.Abs(a.row - b.row);
            if (dr == 0) return dc == 2;
            if (dr == 1) return dc == 1;
            return false;
        }

        /// <summary>某格到中心的圈层（0 = 中心）。按相邻关系做 BFS 距离。</summary>
        public int RingOf(Coord c)
        {
            if (IsCenter(c)) return 0;
            var dist = new Dictionary<Coord, int> { { Center, 0 } };
            var queue = new Queue<Coord>();
            queue.Enqueue(Center);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                int d = dist[cur];
                foreach (var n in Slots)
                {
                    if (dist.ContainsKey(n)) continue;
                    if (!IsAdjacent(cur, n)) continue;
                    dist[n] = d + 1;
                    queue.Enqueue(n);
                }
            }
            return dist.TryGetValue(c, out var r) ? r : 99;
        }

        // ===== 摆放 =====

        /// <summary>放置角色到指定格。中心不可放（主君专用）。</summary>
        public bool Place(Coord slot, CharacterDefinition def)
        {
            if (!IsValidSlot(slot) || IsCenter(slot)) return false;
            placements[slot] = def;
            return true;
        }

        /// <summary>取某格的角色。</summary>
        public CharacterDefinition GetAt(Coord slot)
            => placements.TryGetValue(slot, out var d) ? d : null;

        /// <summary>移除某格角色。</summary>
        public bool Remove(Coord slot) => placements.Remove(slot);

        /// <summary>清空所有角色（保留主君）。</summary>
        public void Clear() => placements.Clear();

        /// <summary>当前盘上的所有角色（坐标 + 定义）。</summary>
        public IEnumerable<KeyValuePair<Coord, CharacterDefinition>> Placements => placements;

        /// <summary>盘上角色数量。</summary>
        public int Count => placements.Count;

        /// <summary>
        /// 找到某角色所在的格子（不存在返回 null）。
        /// </summary>
        public Coord? FindSlot(CharacterDefinition def)
        {
            foreach (var kv in placements)
                if (kv.Value == def) return kv.Key;
            return null;
        }

        /// <summary>
        /// 这张角色卡是否就是主君本人（主君卡是 LordDefinition，与 CharacterDefinition 类型不同，按显示名判定）。
        /// </summary>
        public bool IsLord(CharacterDefinition def)
        {
            if (def == null || Lord == null) return false;
            return def.displayName == Lord.displayName;
        }

        /// <summary>
        /// 角色在盘上的格子；主君本人固定中心，返回 <see cref="Center"/>。
        /// 羁绊判定用这个而不是 <see cref="FindSlot"/> —— 主君虽然不占外围格，
        /// 但他就在中心，应当算作羁绊成员（见框架设计说明的桃园结义示意）。
        /// </summary>
        public Coord? FindSlotOrLord(CharacterDefinition def)
        {
            if (IsLord(def)) return Center;
            return FindSlot(def);
        }

        /// <summary>
        /// 找出所有相邻的角色对（用于羁绊检测）。
        /// 返回若干 (角色A, 角色B) 组合。
        /// </summary>
        public List<(CharacterDefinition a, CharacterDefinition b)> AdjacentPairs()
        {
            var pairs = new List<(CharacterDefinition, CharacterDefinition)>();
            var slots = new List<Coord>(placements.Keys);
            for (int i = 0; i < slots.Count; i++)
            {
                for (int j = i + 1; j < slots.Count; j++)
                {
                    if (IsAdjacent(slots[i], slots[j]))
                        pairs.Add((placements[slots[i]], placements[slots[j]]));
                }
            }
            return pairs;
        }

        /// <summary>
        /// 某角色是否与主君相邻（主君在中心）。
        /// </summary>
        public bool IsAdjacentToLord(CharacterDefinition def)
        {
            var slot = FindSlot(def);
            return slot.HasValue && IsAdjacent(slot.Value, Center);
        }

        // ===== 自动布盘顺序 =====

        /// <summary>
        /// 自动布盘顺序：从中心向外做 BFS，得到一条"每格都与前面某格相邻"的链。
        ///
        /// 为什么必须是链：羁绊要求成员相连，若按"先填满外圈"的顺序布盘，
        /// 布下的角色会互不相邻，羁绊永远无法触发。
        /// BFS 顺序天然满足连通性，且优先贴中心，符合直觉。
        /// </summary>
        public List<Coord> AutoFillOrder()
        {
            var order = new List<Coord>();
            var seen = new HashSet<Coord> { Center };
            var ring = new List<Coord> { Center };

            while (true)
            {
                var next = new List<Coord>();
                foreach (var cur in ring)
                {
                    // 邻居按"先上后下、先左后右"稳定排序，保证每次自动布盘结果一致
                    foreach (var n in Slots)
                    {
                        if (seen.Contains(n) || IsCenter(n)) continue;
                        if (!IsAdjacent(cur, n)) continue;
                        seen.Add(n);
                        next.Add(n);
                        order.Add(n);
                    }
                }
                if (next.Count == 0) break;
                ring = next;
            }

            return order;
        }

        /// <summary>
        /// 把角色放置到第一个空位（用于自动布盘）。
        /// 采用链式顺序，保证自动布下的角色始终相邻连通。
        /// 返回是否成功。
        /// </summary>
        public bool PlaceFirstEmpty(CharacterDefinition def)
        {
            // 主君本人不进外围格
            if (IsLord(def)) return false;

            foreach (var slot in AutoFillOrder())
            {
                if (!placements.ContainsKey(slot))
                    return Place(slot, def);
            }
            return false;
        }
    }
}
