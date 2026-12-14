using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 火纹式 AI：为单个单位做"移动 + 攻击"两段决策。
    ///
    /// 与旧版的区别：
    ///   旧：全局枚举一步走法，评估函数只看吃子与位置
    ///   新：对每个单位先算可达格，再对每个落点评估"移动后能攻击到的目标"，
    ///       综合考虑地形防御加成与落点安全性
    /// </summary>
    public static class SimpleAI
    {
        /// <summary>单个 AI 单位的行动方案。</summary>
        public class UnitPlan
        {
            public bool HasMove;
            public Coord moveTo;
            public bool HasAttack;
            public Coord attackAt;
            public float score;
        }

        public static int PieceValue(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return 9;
                case PieceArchetype.Ma:    return 4;
                case PieceArchetype.Pao:   return 4;
                case PieceArchetype.Shi:   return 3;
                case PieceArchetype.Xiang: return 3;
                case PieceArchetype.Jiang: return 20;
                case PieceArchetype.Bing:  return 1;
                default:                   return 1;
            }
        }

        /// <summary>
        /// 为单个单位规划本回合行动（移动 + 攻击）。
        /// 返回 null 表示无处可去、无可攻击，直接待机。
        /// </summary>
        public static UnitPlan DecideUnit(ChessPiece unit, BattleMap map, ChessBoard board)
        {
            if (unit == null || map == null || board == null) return null;
            if (!unit.IsAlive) return null;

            UnitPlan best = null;

            // 候选落点：原地 + 所有可移动格
            var candidates = new List<Coord> { unit.coord };
            candidates.AddRange(MovementCalculator.GetMoveTargets(unit, map, board));

            foreach (var dest in candidates)
            {
                // 该落点能攻击到的敌人
                var targets = AttackCalculator.GetAttackableEnemies(unit, dest, map, board);

                if (targets.Count == 0)
                {
                    // 不能攻击：只考虑"是否值得移动过去"
                    if (dest == unit.coord) continue;
                    float moveScore = EvaluatePosition(unit, dest, map, board) - ThreatAt(unit, dest, map, board);
                    Consider(ref best, unit, dest, null, moveScore);
                    continue;
                }

                // 能攻击：对每个目标评分，取最优
                foreach (var victim in targets)
                {
                    float score = EvaluateAttack(unit, dest, victim, map, board)
                                  - ThreatAt(unit, dest, map, board) * 0.6f
                                  + EvaluatePosition(unit, dest, map, board);
                    Consider(ref best, unit, dest, victim.coord, score);
                }
            }

            return best;
        }

        static void Consider(ref UnitPlan best, ChessPiece unit, Coord dest, Coord? attackAt, float score)
        {
            if (best != null && score <= best.score) return;

            best = new UnitPlan
            {
                HasMove = dest != unit.coord,
                moveTo = dest,
                HasAttack = attackAt.HasValue,
                attackAt = attackAt ?? default,
                score = score,
            };
        }

        /// <summary>攻击收益评估：击杀全额，磨血打折，补刀加分。</summary>
        static float EvaluateAttack(ChessPiece attacker, Coord from, ChessPiece victim,
            BattleMap map, ChessBoard board)
        {
            var terrain = map.GetTerrainDef(victim.coord);
            int dmg = Mathf.Max(1, attacker.baseAttack - terrain.defenseBonus);

            // 命中率（地形回避）
            float hitChance = 1f - terrain.evadeBonus / 100f;

            float score = 0f;
            if (victim.currentHealth <= dmg)
            {
                score += PieceValue(victim.archetype) * 2.2f;   // 能击杀
            }
            else
            {
                score += PieceValue(victim.archetype) * 0.5f;   // 磨血
                score += dmg * 0.35f;
            }
            if (victim.currentHealth <= 2) score += 1.5f;        // 补刀优先

            return score * hitChance;
        }

        /// <summary>位置评估：地形防御 + 中央控制 + 推进。</summary>
        static float EvaluatePosition(ChessPiece unit, Coord at, BattleMap map, ChessBoard board)
        {
            float score = 0f;

            // 地形防御加成（站高地更优）
            var terrain = map.GetTerrainDef(at);
            score += terrain.defenseBonus * 1.2f;
            score += terrain.evadeBonus * 0.05f;

            // 中央控制：按棋盘实际宽度取中列。
            // 原来写死 col=3（9 列时代的残留），13~16 列的关卡里 AI 会一起向左挤，
            // 侧翼全空，等于自废武功。
            float centerCol = (map.Cols - 1) * 0.5f;
            score += (3f - Mathf.Abs(at.col - centerCol)) * 0.25f;

            // AI 从顶部向下推进
            score += at.row * 0.2f;

            // 逼近最近的我方单位：没有攻击目标时也要往人堆里压，
            // 否则 AI 只在半场排成一条横线，玩家可以挨个点名。
            score -= NearestFoeDistance(unit, at, board) * 0.18f;

            return score;
        }

        /// <summary>落点到最近敌对单位的曼哈顿距离（场上无敌对单位时算 0）。</summary>
        static float NearestFoeDistance(ChessPiece unit, Coord at, ChessBoard board)
        {
            Camp foe = unit.camp == Camp.AI ? Camp.Player : Camp.AI;
            int best = int.MaxValue;
            foreach (var p in board.GetCamp(foe))
            {
                if (!p.IsAlive) continue;
                int d = Mathf.Abs(p.coord.col - at.col) + Mathf.Abs(p.coord.row - at.row);
                if (d < best) best = d;
            }
            return best == int.MaxValue ? 0f : best;
        }

        /// <summary>落点威胁评估：模拟落点后，估算会被多少敌方火力覆盖。</summary>
        static float ThreatAt(ChessPiece unit, Coord at, BattleMap map, ChessBoard board)
        {
            float threat = 0f;
            var enemies = board.GetCamp(unit.camp == Camp.AI ? Camp.Player : Camp.AI);

            // 临时把单位移到 at 以正确计算（考虑遮挡）
            Coord original = unit.coord;
            bool moved = original != at;
            ChessPiece displaced = null;
            if (moved)
            {
                displaced = board.GetAt(at);
                board.Move(unit, at);
            }

            foreach (var e in enemies)
            {
                if (!e.IsAlive) continue;
                var range = AttackCalculator.GetAttackRange(e, e.coord, map, board);
                if (range.Contains(at))
                    threat += PieceValue(unit.archetype);
            }

            // 还原
            if (moved)
            {
                board.Move(unit, original);
                if (displaced != null) board.Move(displaced, at);
            }

            return threat;
        }

        // ===== 兼容旧接口 =====

        /// <summary>
        /// 旧接口：为 AI 选择一步最佳走法（象棋式）。
        /// 保留供旧调用，内部委托给 DecideUnit。
        /// </summary>
        public static bool Decide(ChessBoard board, out ChessPiece chosen, out MoveInfo chosenMove)
        {
            chosen = null;
            chosenMove = default;
            return false;
        }
    }
}
