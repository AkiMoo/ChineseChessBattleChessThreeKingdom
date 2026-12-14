using System;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 吕布 · 方天画戟：一戟扫穿一条线，而且越打越凶。
    ///
    /// ① 贯穿：攻击结算后，戟势沿「吕布 → 目标」的方向继续向前，对同一直线上的每个敌人各造成 1 点伤害
    ///    （直接结算，不吃地形防御），直到棋盘边缘或撞上自己人。
    /// ② 气势：每过 2 个回合，攻击力 +1（封顶 +4，即第 8 回合后到顶）。
    ///
    /// 为什么这么配：
    ///   · 车本来就是长射程，吕布的威胁不在"打谁"，而在"别排在他正前方"——前后站位会被一戟串成一串，
    ///     横向错开接近就只吃他一次单体攻击；
    ///   · 起手攻击力压低（2），单次威胁不大，但拖不住的账：2 → 3 → 4 → 5 → 6，
    ///     所以第二关「斩首吕布」的本质是限时题——要么早点上，要么被他一戟一个。
    ///
    /// 名字从「无双」改成「方天画戟」：无双是群势力主君光环的名字（全体攻击力 +1），
    /// 一个角色的技能和自己的光环同名，面板上分不清谁是谁。
    /// </summary>
    public class FangtianHuajiSkill : ISkillLogic
    {
        /// <summary>贯穿伤害（打到目标身后每一个敌人的量）。</summary>
        public const int PierceDamage = 1;

        /// <summary>贯穿最多推进的格数（棋盘最大边长的余量，防止写出死循环）。</summary>
        public const int MaxDepth = 20;

        /// <summary>每多少个回合涨一次攻击力。</summary>
        public const int GrowthInterval = 2;

        /// <summary>攻击力成长上限（+4 → 起手 2 攻，到顶 6 攻）。</summary>
        public const int MaxGrowth = 4;

        /// <summary>回合开始：数回合，每满 2 回合攻击力 +1。</summary>
        public void OnTurnStart(ChessPiece self, GameManager gm)
        {
            if (self == null || !self.IsAlive) return;

            self.skillStacks++;                      // 已过的回合数
            if (self.skillGrowth >= MaxGrowth) return;
            if (self.skillStacks % GrowthInterval != 0) return;

            self.skillGrowth++;
            self.baseAttack += 1;
            gm?.NotifySkillTriggered(self,
                $"方天画戟·气势渐盛：攻击力 +1（{self.baseAttack}）");
        }

        public void OnAttackResolved(ChessPiece self, ChessPiece victim, GameManager gm)
        {
            if (self == null || !self.IsAlive || victim == null || gm == null || gm.Board == null) return;

            int dc = Math.Sign(victim.coord.col - self.coord.col);
            int dr = Math.Sign(victim.coord.row - self.coord.row);
            if (dc != 0 && dr != 0) return;          // 只有直线攻击才谈得上"贯穿"

            var board = gm.Board;
            var c = victim.coord;
            int hit = 0;

            for (int i = 0; i < MaxDepth; i++)
            {
                c = new Coord(c.col + dc, c.row + dr);
                if (!board.IsValid(c)) break;

                var p = board.GetAt(c);
                if (p == null) continue;             // 空位：戟势继续前进
                if (p.camp == self.camp) break;      // 撞到自己人：戟势被挡下
                if (!p.IsAlive) continue;

                gm.DamageBySkill(p, PierceDamage, "方天画戟");
                hit++;
            }

            if (hit > 0) gm.NotifySkillTriggered(self, $"方天画戟：贯穿 {hit} 名敌军");
        }
    }
}
