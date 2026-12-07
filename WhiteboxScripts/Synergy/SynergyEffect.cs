using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 羁绊效果基类。可插拔：一个羁绊可以挂多个效果。
    /// 效果作用于"菱形盘上激活羁绊的角色"，进而在棋盘战斗中生效。
    ///
    /// 生命周期：
    ///   OnActivate  - 羁绊刚被激活时（盘上满足条件）
    ///   OnDeactivate- 羁绊失效时
    ///   OnTurnStart - 羁绊激活状态下，每回合触发
    ///   ModifyMoves - 修改某个角色的走法（走法扩展类效果）
    ///   ModifyAttack- 修改攻击力（属性强化类效果）
    /// </summary>
    public abstract class SynergyEffect : ScriptableObject
    {
        [Tooltip("效果描述，UI 显示用")]
        public string description = "";

        /// <summary>羁绊激活时调用一次。</summary>
        public virtual void OnActivate(List<CharacterDefinition> members, GameManager gm) { }

        /// <summary>羁绊失效时调用一次。</summary>
        public virtual void OnDeactivate(List<CharacterDefinition> members, GameManager gm) { }

        /// <summary>羁绊保持激活时，每回合开始调用。</summary>
        public virtual void OnTurnStart(List<CharacterDefinition> members, GameManager gm) { }

        /// <summary>
        /// 修改走法列表（旧象棋式效果，如"马变车"）。
        /// 注意：火纹式移动系统已改用 ModifyMoveRange / ModifyMoveTargets，
        /// 此钩子仅为兼容保留。
        /// </summary>
        public virtual void ModifyMoves(ChessPiece member, List<MoveInfo> moves, ChessBoard board) { }

        /// <summary>攻击力修正（属性强化类效果）。</summary>
        public virtual int ModifyAttack(ChessPiece member, int baseAttack) { return baseAttack; }

        /// <summary>
        /// 火纹式：修改移动力（移动范围加成/削减）。
        /// 例：骑术羁绊 +1 移动力。
        /// </summary>
        public virtual int ModifyMoveRange(ChessPiece member, int baseMoveRange) { return baseMoveRange; }

        /// <summary>
        /// 火纹式：在已算出的可达格集合上追加/过滤格子。
        /// 例：走法扩展——额外赋予某方向可达格。
        /// </summary>
        public virtual void ModifyMoveTargets(ChessPiece member, List<Coord> targets,
            BattleMap map, ChessBoard board) { }
    }
}
