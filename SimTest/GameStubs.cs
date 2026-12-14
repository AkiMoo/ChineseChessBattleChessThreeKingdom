// ============================================================
// WuxiaChess 测试桩
// 真实的 GameManager / CharacterSkill / LordAura 依赖 Unity 的
// MonoBehaviour、协程、UI 等重型设施，离线测试无法直接编译。
// 这里提供**同名、同命名空间、同公开签名**的轻量替身，
// 让 ChessBoard / MoveValidator / DiamondBoard / SynergyManager /
// ChessPiece 等纯逻辑源码能被真实地测试。
//
// 注意：本文件仅在 SimTest 项目中生效，Unity 项目使用的是真实现。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>GameManager 测试替身：只保留逻辑层需要的成员。</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public ChessBoard Board { get; private set; }

        public SynergyManager Synergies { get; private set; } = new SynergyManager();

        public LordDefinition Lord { get; set; }

        LordAura Aura => Lord != null ? Lord.auraLogic : null;

        public int bonusActionPoints = 0;
        public const int ActionPointsPerTurn = 2;

        public void AddBonusActionPoints(int delta) => bonusActionPoints += delta;

        public void SetBoard(ChessBoard b) => Board = b;

        /// <summary>与真实现一致：无战斗数据时为 null，此时技能只受棋盘约束。</summary>
        public BattleMap Map { get; private set; }

        public void SetMap(BattleMap m) => Map = m;

        /// <summary>最近一次技能是否给出了额外行动（武圣）。</summary>
        public bool ExtraActionGranted { get; private set; }

        /// <summary>技能触发日志（测试断言用）。</summary>
        public List<string> SkillLog { get; } = new List<string>();

        public void GrantExtraAction(ChessPiece unit)
        {
            if (unit == null || !unit.IsAlive) return;
            ExtraActionGranted = true;
            SkillLog.Add($"额外行动：{unit.displayName}");
        }

        /// <summary>「武圣」余击发放次数（测试断言用：一回合只该发一次）。</summary>
        public int WushengStrikeGranted { get; private set; }

        /// <summary>
        /// 与真实现同语义：授予一次正交十字 2 格的余击。
        /// 三条硬规则——只给我方、一回合一次、2 格内没有敌军就不挂。
        /// </summary>
        public void GrantWushengStrike(ChessPiece unit)
        {
            if (unit == null || !unit.IsAlive) return;
            if (unit.camp != Camp.Player) return;
            if (unit.wushengStrikeUsed) return;

            // 没配地图时按棋盘尺寸兜一张全草地，保证"2 格内有没有人"这套判断照样成立
            var map = Map ?? new BattleMap(Board.Cols, Board.Rows);
            if (AttackCalculator.GetWushengStrikeTargets(unit, unit.coord, map, Board).Count == 0) return;

            unit.wushengStrike = true;
            unit.wushengStrikeUsed = true;
            WushengStrikeGranted++;
            ExtraActionGranted = true;
            SkillLog.Add($"余击：{unit.displayName}");
        }

        /// <summary>测试辅助：清空余击发放计数。</summary>
        public void ResetWushengStrike() => WushengStrikeGranted = 0;

        /// <summary>测试辅助：把"本次是否给了额外行动"清掉，便于连续断言。</summary>
        public void ClearExtraAction() => ExtraActionGranted = false;

        public void NotifySkillTriggered(ChessPiece unit, string message)
        {
            if (unit == null) return;
            SkillLog.Add($"{unit.displayName}：{message}");
        }

        /// <summary>与真实现一致的攻击力汇总（基础 + 羁绊 + 光环 + 角色技能）。</summary>
        public int GetEffectiveAttack(ChessPiece piece)
        {
            if (piece == null) return 0;
            int atk = Mathf.Max(1, piece.baseAttack);
            atk = Synergies.ApplyAttackModifiers(piece, atk);
            if (piece.camp == Camp.Player && Aura != null)
                atk += Aura.BonusAttack(this);

            // 士 · 说客（简雍）：被它贴身相邻的敌军攻击力 -1
            atk -= ShuokeAura.PenaltyOn(piece, Board);

            var skill = piece.characterDef != null
                ? (piece.characterDef.skillLogic != null
                    ? (ISkillLogic)piece.characterDef.skillLogic
                    : SkillLibrary.Resolve(piece.characterDef.skillName))
                : null;
            if (skill != null) atk = skill.ModifyAttack(piece, this, atk);

            return Mathf.Max(1, atk);
        }

        public int HealPiece(ChessPiece piece, int amount)
        {
            if (piece == null || !piece.IsAlive) return 0;
            return piece.Heal(amount);
        }

        /// <summary>与真实现一致的技能直接伤害（不触发攻击流程）。</summary>
        public bool DamageBySkill(ChessPiece target, int damage, string reason)
        {
            if (target == null || !target.IsAlive || Board == null || damage <= 0) return false;

            bool killed = target.TakeDamage(damage);
            SkillLog.Add($"{reason}：{target.displayName} -{damage}");
            if (killed) Board.Remove(target.coord);
            return killed;
        }

        /// <summary>与真实现一致的技能位移（击退）。</summary>
        public bool RelocatePiece(ChessPiece p, Coord to)
        {
            if (p == null || Board == null) return false;
            if (!Board.IsValid(to) || !Board.IsEmpty(to)) return false;
            Board.Move(p, to);
            return true;
        }

        public static GameManager CreateForTest()
        {
            var gm = new GameManager();
            Instance = gm;
            gm.SetBoard(new ChessBoard(7, 8));
            return gm;
        }
    }

    /// <summary>CharacterSkill / LordAura 均使用真实源码。</summary>
}
