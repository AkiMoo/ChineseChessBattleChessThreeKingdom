using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 角色技能基类。所有角色专属技能继承此类。
    /// 在 CharacterDefinition.skillLogic 里引用具体的技能资源。
    ///
    /// 生命周期钩子：
    ///   OnTurnStart  - 每回合开始（仅当该角色在场）
    ///   OnMove       - 该角色移动后
    ///   OnCapture    - 该角色吃子后
    ///   OnActivate   - 主动技能触发（消耗行动点）
    /// </summary>
    public abstract class CharacterSkill : ScriptableObject, ISkillLogic
    {
        /// <summary>每回合开始，该角色在场时触发。</summary>
        public virtual void OnTurnStart(ChessPiece self, GameManager gm) { }

        /// <summary>该角色移动后触发。</summary>
        public virtual void OnMove(ChessPiece self, MoveInfo move, GameManager gm) { }

        /// <summary>该角色吃子后触发。</summary>
        public virtual void OnCapture(ChessPiece self, ChessPiece victim, GameManager gm) { }

        /// <summary>
        /// 主动技能：玩家点击触发。返回 true 表示成功消耗并生效。
        /// </summary>
        public virtual bool OnActivate(ChessPiece self, GameManager gm) { return false; }

        /// <summary>是否允许主动触发（条件判断，如行动点是否足够）。</summary>
        public virtual bool CanActivate(ChessPiece self, GameManager gm) { return false; }
    }
}
