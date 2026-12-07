using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 效果：走法扩展（火纹式）——羁绊成员临时获得额外移动力与走法范围。
    ///
    /// 例：桃园结义三人相邻 → 关羽「马」额外获得 +1 移动力，并可沿直线冲刺。
    ///
    /// 与旧版区别：旧版走 MoveValidator（象棋一步走法），
    /// 新版走 MovementCalculator（移动力 + 地形消耗），与火纹式系统一致。
    /// </summary>
    [CreateAssetMenu(fileName = "Effect_走法扩展", menuName = "武侠象棋/羁绊效果/走法扩展", order = 1)]
    public class MoveExtendEffect : SynergyEffect
    {
        [Tooltip("额外移动力加成")]
        public int extraMoveRange = 1;

        [Tooltip("是否额外赋予一种走法原型")]
        public bool grantExtraArchetype = false;

        [Tooltip("额外赋予的走法原型（需勾选 grantExtraArchetype）")]
        public PieceArchetype grantedArchetype = PieceArchetype.Ju;

        [Tooltip("额外赋予走法时的移动力")]
        public int grantedMoveRange = 2;

        /// <summary>移动力加成。</summary>
        public override int ModifyMoveRange(ChessPiece member, int baseMoveRange)
            => baseMoveRange + extraMoveRange;

        /// <summary>
        /// 走法扩展：把 grantedArchetype 的移动范围并入当前可达格。
        /// </summary>
        public override void ModifyMoveTargets(ChessPiece member, List<Coord> targets,
            BattleMap map, ChessBoard board)
        {
            if (!grantExtraArchetype) return;
            if (member == null || map == null || board == null) return;

            // 用临时棋子按"赋予的原型 + 指定移动力"算可达格
            var temp = new ChessPiece(member.id, grantedArchetype, member.camp, member.coord)
            {
                displayName = member.displayName,
                moveRange = grantedMoveRange,
            };

            var steps = MovementCalculator.GetReachable(temp, map, board);
            foreach (var s in steps)
            {
                if (!targets.Contains(s.coord))
                    targets.Add(s.coord);
            }
        }
    }
}
