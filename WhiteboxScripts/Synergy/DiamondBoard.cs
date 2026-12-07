using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 菱形羁绊盘（1-4-8 三层，共 13 格）。
    /// 中心 (0,0) 固定放主君；曼哈顿距离 1 的 4 格为第一圈；
    /// 曼哈顿距离 2 的 8 格为第二圈。
    ///
    /// 布局（列=x，行=y，中心为主君）：
    ///                (0,-2)
    ///        (-1,-1)  (0,-1)  (1,-1)
    /// (-2, 0) (-1, 0) [主君]  (1, 0)  (2, 0)
    ///        (-1, 1)  (0, 1)  (1, 1)
    ///                (0, 2)
    ///
    /// 相邻定义：曼哈顿距离为 1 的格子（上下左右）。
    /// </summary>
    public class DiamondBoard
    {
        /// <summary>盘上所有格子坐标（含中心）。</summary>
        public static readonly Coord Center = new Coord(0, 0);

        /// <summary>13 个格子的坐标列表。</summary>
        public static readonly List<Coord> AllSlots = BuildSlots();

        /// <summary>坐标 → 放置的角色（null 表示空）。</summary>
        readonly Dictionary<Coord, CharacterDefinition> placements = new Dictionary<Coord, CharacterDefinition>();

        /// <summary>主君（固定在中心，不占用 CharacterDefinition 位）。</summary>
        public LordDefinition Lord { get; set; }

        static List<Coord> BuildSlots()
        {
            var list = new List<Coord>();
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                    if (Mathf.Abs(x) + Mathf.Abs(y) <= 2)
                        list.Add(new Coord(x, y));
            return list;
        }

        /// <summary>判断坐标是否是盘上的合法格子。</summary>
        public static bool IsValidSlot(Coord c) => Mathf.Abs(c.col) + Mathf.Abs(c.row) <= 2;

        /// <summary>是否为中心（主君位）。</summary>
        public static bool IsCenter(Coord c) => c.col == 0 && c.row == 0;

        /// <summary>格子的层数（0=中心，1=第一圈，2=第二圈）。</summary>
        public static int RingOf(Coord c) => Mathf.Abs(c.col) + Mathf.Abs(c.row);

        /// <summary>两个格子是否相邻（曼哈顿距离 1）。</summary>
        public static bool IsAdjacent(Coord a, Coord b)
            => Mathf.Abs(a.col - b.col) + Mathf.Abs(a.row - b.row) == 1;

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

        /// <summary>
        /// 自动布盘顺序（12 格，螺旋展开）。
        ///
        /// 关键约束：菱形盘的第一圈 4 格彼此**不相邻**（都只连中心主君），
        /// 因此若按"先填满第一圈"的顺序自动布盘，布下的角色会互不连通，
        /// 导致羁绊永远无法触发。
        ///
        /// 本顺序采用"贪心链式"展开：每一步都选一个与**已布角色相邻**的格子，
        /// 从而保证无论布下几个角色，它们始终构成一个连通块，羁绊可正常触发。
        /// 同时优先选择靠内（紧贴主君）的格子，符合直觉。
        ///
        /// 顺序：(0,1)→(-1,1)→(-1,0)→(-2,0)→(-1,-1)→(0,-1)→(0,-2)→(0,2)
        ///       →(1,-1)→(1,0)→(1,1)→(2,0)
        /// </summary>
        public static readonly List<Coord> AutoFillOrder = new List<Coord>
        {
            new Coord( 0,  1), new Coord(-1,  1), new Coord(-1,  0), new Coord(-2,  0),
            new Coord(-1, -1), new Coord( 0, -1), new Coord( 0, -2), new Coord( 0,  2),
            new Coord( 1, -1), new Coord( 1,  0), new Coord( 1,  1), new Coord( 2,  0),
        };

        /// <summary>
        /// 把角色放置到第一个空位（用于自动布盘）。
        /// 采用链式顺序，保证自动布下的角色始终相邻连通。
        /// 返回是否成功。
        /// </summary>
        public bool PlaceFirstEmpty(CharacterDefinition def)
        {
            foreach (var slot in AutoFillOrder)
            {
                if (!placements.ContainsKey(slot))
                    return Place(slot, def);
            }
            return false;
        }
    }
}
