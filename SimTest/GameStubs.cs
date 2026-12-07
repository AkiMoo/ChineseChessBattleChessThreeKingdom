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

        /// <summary>与真实现一致的攻击力汇总（基础 + 羁绊 + 光环）。</summary>
        public int GetEffectiveAttack(ChessPiece piece)
        {
            if (piece == null) return 0;
            int atk = Mathf.Max(1, piece.baseAttack);
            atk = Synergies.ApplyAttackModifiers(piece, atk);
            if (piece.camp == Camp.Player && Aura != null)
                atk += Aura.BonusAttack(this);
            return Mathf.Max(1, atk);
        }

        public int HealPiece(ChessPiece piece, int amount)
        {
            if (piece == null || !piece.IsAlive) return 0;
            return piece.Heal(amount);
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
