using System;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 张飞 · 咆哮：一声怒吼把身边的敌人震退一格。
    ///
    /// 每次攻击结算后（击杀与否都算），八方向相邻的敌军各自朝远离张飞的方向退 1 格；
    /// 退路上若是棋盘边缘、友军或不可通行地形（山、河），退不动的那个敌人额外受 1 点伤害——
    /// 长坂桥上一喝，曹军阵脚被吼散，退不及的被撞翻。
    ///
    /// 这是"位移"而不是"再打一次"：它不增加伤害，而是**拆阵型**——
    /// 把吕布的护卫从身边剔开、把堵门的兵推开、把贴脸的敌人赶出攻击范围。
    /// 与关羽「武圣」（击杀续刀、清线）在动词上完全分开：一个往前砍，一个往后推。
    ///
    /// 不依赖任何友军，张飞一个人也能吼。
    /// </summary>
    public class PaoxiaoSkill : ISkillLogic
    {
        /// <summary>退路被堵时承受的额外伤害。</summary>
        public const int CrushDamage = 1;

        /// <summary>本次行动是否已经咆哮过（由 GameManager 在回合开始时清零）。</summary>
        public bool HasRoaredThisTurn(ChessPiece self) => self != null && self.skillTurnStamp >= 0;

        public void OnAttackResolved(ChessPiece self, ChessPiece victim, GameManager gm)
        {
            if (self == null || !self.IsAlive || gm == null || gm.Board == null) return;
            if (HasRoaredThisTurn(self)) return;
            self.skillTurnStamp = 1;

            var board = gm.Board;
            var foes = board.GetCamp(self.camp == Camp.Player ? Camp.AI : Camp.Player);

            int pushed = 0, crushed = 0;
            foreach (var foe in foes)
            {
                if (foe == null || !foe.IsAlive) continue;

                int dc = foe.coord.col - self.coord.col;
                int dr = foe.coord.row - self.coord.row;
                if (dc == 0 && dr == 0) continue;
                if (Math.Abs(dc) > 1 || Math.Abs(dr) > 1) continue;   // 只震相邻八格

                // 沿"张飞 → 敌人"的方向后退一格
                var dest = new Coord(foe.coord.col + Math.Sign(dc), foe.coord.row + Math.Sign(dr));
                bool blocked = !board.IsValid(dest) || !board.IsEmpty(dest)
                               || (gm.Map != null && !gm.Map.IsPassable(dest, foe.archetype));

                if (blocked)
                {
                    gm.DamageBySkill(foe, CrushDamage, "咆哮");
                    crushed++;
                }
                else if (gm.RelocatePiece(foe, dest))
                {
                    pushed++;
                }
            }

            if (pushed + crushed > 0)
            {
                string msg = $"咆哮：震退 {pushed} 名敌军";
                if (crushed > 0) msg += $"，{crushed} 名退无可退受伤";
                gm.NotifySkillTriggered(self, msg);
            }
        }
    }
}
