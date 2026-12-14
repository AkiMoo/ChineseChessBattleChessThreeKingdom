using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊管理器（菱形盘版）。
    /// 每次菱形盘布盘变化后重新检测所有羁绊的激活状态，
    /// 处理激活/失效过渡，并把效果广播给棋盘战斗。
    /// </summary>
    public class SynergyManager
    {
        /// <summary>本局可用的所有羁绊定义。</summary>
        public List<SynergyDefinition> allSynergies = new List<SynergyDefinition>();

        /// <summary>当前激活的羁绊 → 其成员列表。</summary>
        readonly Dictionary<SynergyDefinition, List<CharacterDefinition>> active =
            new Dictionary<SynergyDefinition, List<CharacterDefinition>>();

        public IReadOnlyDictionary<SynergyDefinition, List<CharacterDefinition>> Active => active;

        public bool IsActive(SynergyDefinition s) => active.ContainsKey(s);

        /// <summary>
        /// 重新评估所有羁绊（基于菱形盘）。检测新激活与失效，触发回调。
        /// 应在每次布盘变化后调用。
        /// </summary>
        public void Reevaluate(DiamondBoard board, GameManager gm)
        {
            var stillActive = new HashSet<SynergyDefinition>();

            foreach (var syn in allSynergies)
            {
                var members = FindActiveMembers(syn, board);
                bool wasActive = active.ContainsKey(syn);

                if (members != null)
                {
                    stillActive.Add(syn);
                    if (!wasActive)
                    {
                        active[syn] = members;
                        SynergyDiscovery.MarkDiscovered(syn);   // 首次凑出 → 永久记入图鉴
                        Debug.Log($"[羁绊] ★ 激活：{syn.synergyName}（{members.Count} 人）");
                        foreach (var e in syn.effects) e.OnActivate(members, gm);
                    }
                    else
                    {
                        active[syn] = members;
                    }
                }
            }

            // 处理失效
            var toRemove = active.Keys.Where(s => !stillActive.Contains(s)).ToList();
            foreach (var s in toRemove)
            {
                var members = active[s];
                Debug.Log($"[羁绊] ✗ 失效：{s.synergyName}");
                foreach (var e in s.effects) e.OnDeactivate(members, gm);
                active.Remove(s);
            }
        }

        /// <summary>每回合开始时，对激活中的羁绊触发 OnTurnStart。</summary>
        public void TickTurnStart(GameManager gm)
        {
            foreach (var kv in active)
                foreach (var e in kv.Key.effects)
                    e.OnTurnStart(kv.Value, gm);
        }

        /// <summary>
        /// 判断某羁绊当前是否满足触发条件，返回成员列表（不满足返回 null）。
        ///
        /// 纯函数：只看定义与盘面，不依赖 GameManager。布阵盘的羁绊连线要在
        /// 战斗面板还没激活（GameManager 尚未 Awake）时就画出来，所以这里必须能单独调用。
        /// </summary>
        public static List<CharacterDefinition> FindActiveMembers(SynergyDefinition syn, DiamondBoard board)
        {
            if (syn == null || board == null) return null;

            if (syn.requiredCharacters == null || syn.requiredCharacters.Count == 0)
                return null;

            // 所需角色必须全部在盘上（主君本人算作"在中心"，不占外围格）
            var members = new List<CharacterDefinition>();
            foreach (var def in syn.requiredCharacters)
            {
                if (board.FindSlotOrLord(def) == null) return null;   // 缺人未激活
                members.Add(def);
            }

            // 要求互相连通（相邻）
            if (syn.requireAdjacent && !AreAdjacentOnBoard(members, board))
                return null;

            // 要求全部与主君相邻（主君本人不参与这条判定）
            if (syn.requireAdjacentToLord)
            {
                foreach (var m in members)
                    if (!board.IsLord(m) && !board.IsAdjacentToLord(m)) return null;
            }

            return members;
        }

        /// <summary>
        /// 布阵盘专用：扫一遍当前盘面，把已经凑成的羁绊登记进图鉴。
        ///
        /// 布阵阶段战斗面板还没激活（GameManager 为 null），走不到 Reevaluate，
        /// 但玩家在盘上已经"看见"羁绊连线了——那就该算参悟。
        /// MarkDiscovered 内部幂等，可以每次摆盘都调用。
        /// </summary>
        public static void ScanAndDiscover(DiamondBoard board)
        {
            if (board == null) return;
            foreach (var syn in SynergyCatalog.All)
                if (FindActiveMembers(syn, board) != null)
                    SynergyDiscovery.MarkDiscovered(syn);
        }

        /// <summary>判断一组角色在菱形盘上是否互相连通（相邻关系可达）。</summary>
        static bool AreAdjacentOnBoard(List<CharacterDefinition> group, DiamondBoard board)
        {
            if (group.Count <= 1) return true;

            var visited = new HashSet<CharacterDefinition>();
            var queue = new Queue<CharacterDefinition>();
            queue.Enqueue(group[0]);
            visited.Add(group[0]);

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                var curSlot = board.FindSlotOrLord(cur);
                if (!curSlot.HasValue) continue;

                foreach (var other in group)
                {
                    if (visited.Contains(other)) continue;
                    var otherSlot = board.FindSlotOrLord(other);
                    if (otherSlot.HasValue && DiamondBoard.IsAdjacent(curSlot.Value, otherSlot.Value))
                    {
                        visited.Add(other);
                        queue.Enqueue(other);
                    }
                }
            }

            return visited.Count == group.Count;
        }

        /// <summary>该棋子是否属于某个激活中的羁绊。</summary>
        public bool IsMemberOfActiveSynergy(ChessPiece member)
        {
            if (member == null || member.characterDef == null) return false;
            foreach (var kv in active)
                if (kv.Value.Contains(member.characterDef)) return true;
            return false;
        }

        /// <summary>汇总所有激活羁绊对某棋子走法的修改（旧象棋式，兼容保留）。</summary>
        public List<MoveInfo> ApplyMoveModifiers(ChessPiece member, List<MoveInfo> baseMoves, ChessBoard board)
        {
            var result = new List<MoveInfo>(baseMoves);
            foreach (var kv in active)
            {
                if (member.characterDef == null || !kv.Value.Contains(member.characterDef)) continue;
                foreach (var e in kv.Key.effects)
                    e.ModifyMoves(member, result, board);
            }
            return result;
        }

        /// <summary>汇总所有激活羁绊对某棋子攻击力的修改。</summary>
        public int ApplyAttackModifiers(ChessPiece member, int baseAttack)
        {
            int atk = baseAttack;
            foreach (var kv in active)
            {
                if (member.characterDef == null || !kv.Value.Contains(member.characterDef)) continue;
                foreach (var e in kv.Key.effects)
                    atk = e.ModifyAttack(member, atk);
            }
            return atk;
        }

        /// <summary>
        /// 火纹式：汇总所有激活羁绊对某棋子移动力的修改。
        ///
        /// 跳跃型（马/象）直接返回基础值：它们的移动力是跳数，「移 +1」等于多跳一次
        /// （马 8 格 → 40 格），一个 +1 就把羁绊变成翻倍收益，太强。
        /// 想给马/象加机动，用走法扩展（grantExtraArchetype）或技能，别用 +N。
        /// </summary>
        public int ApplyMoveRangeModifiers(ChessPiece member, int baseMoveRange)
        {
            if (member == null || member.characterDef == null) return baseMoveRange;
            if (MovementCalculator.IsJumpType(member.archetype)) return baseMoveRange;

            int range = baseMoveRange;
            foreach (var kv in active)
            {
                if (!kv.Value.Contains(member.characterDef)) continue;
                foreach (var e in kv.Key.effects)
                    range = e.ModifyMoveRange(member, range);
            }
            return range;
        }

        /// <summary>
        /// 火纹式：汇总所有激活羁绊对某棋子可达格的修改（追加/过滤）。
        /// </summary>
        public List<Coord> ApplyMoveTargetModifiers(ChessPiece member, List<Coord> targets,
            BattleMap map, ChessBoard board)
        {
            if (member == null || member.characterDef == null) return targets;

            foreach (var kv in active)
            {
                if (!kv.Value.Contains(member.characterDef)) continue;
                foreach (var e in kv.Key.effects)
                    e.ModifyMoveTargets(member, targets, map, board);
            }
            return targets;
        }

        public void Clear() => active.Clear();
    }
}
