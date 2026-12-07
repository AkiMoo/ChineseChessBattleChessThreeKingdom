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
        /// </summary>
        List<CharacterDefinition> FindActiveMembers(SynergyDefinition syn, DiamondBoard board)
        {
            if (syn.requiredCharacters == null || syn.requiredCharacters.Count == 0)
                return null;

            // 所需角色必须全部在盘上
            var members = new List<CharacterDefinition>();
            foreach (var def in syn.requiredCharacters)
            {
                if (board.FindSlot(def) == null) return null;   // 缺人未激活
                members.Add(def);
            }

            // 要求互相连通（相邻）
            if (syn.requireAdjacent && !AreAdjacentOnBoard(members, board))
                return null;

            // 要求全部与主君相邻
            if (syn.requireAdjacentToLord)
            {
                foreach (var m in members)
                    if (!board.IsAdjacentToLord(m)) return null;
            }

            return members;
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
                var curSlot = board.FindSlot(cur);
                if (!curSlot.HasValue) continue;

                foreach (var other in group)
                {
                    if (visited.Contains(other)) continue;
                    var otherSlot = board.FindSlot(other);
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
        /// </summary>
        public int ApplyMoveRangeModifiers(ChessPiece member, int baseMoveRange)
        {
            if (member == null || member.characterDef == null) return baseMoveRange;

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
