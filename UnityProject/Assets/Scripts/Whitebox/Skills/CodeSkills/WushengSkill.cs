namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 关羽 · 武圣：斩杀敌方单位后，获得一次「余击」——
    /// 可以再攻击一名**正交十字 2 格内**的敌军。
    ///
    /// 为什么是 2 格而不是"沿用自己 1 格的正常射程"：
    ///   车的射程只有 1 格，若余击也按 1 格算，杀完人还得先挪一步才能补刀，
    ///   "过五关斩六将"就成了空话。给到 2 格，等于"砍倒面前这个，
    ///   顺手够到它身后那一圈"——清线的手感出来了，又不会远到变成全屏点杀。
    ///
    /// 余击的边界（三条都是硬规则，见 GameManager.GrantWushengStrike / PlayerMoveTo）：
    ///   1. **原地追击**：这一手只能攻击，不能移动、也不能吃子占位（走位会把它变成"移动 + 白打"）；
    ///   2. **一手**：余击打完（无论死没死）就收工，这一回合不会再给第二次；
    ///   3. **不续刀**：余击本身又打死人，也不会再生出新的余击——
    ///      旧版允许"余击再杀 → 再挂余击"，关羽就能一路无伤砍穿全场（每次都在吃子格上补刀，
    ///      既不挨打也不耗行动），已经封掉。
    /// </summary>
    public class WushengSkill : ISkillLogic
    {
        public void OnCapture(ChessPiece self, ChessPiece victim, GameManager gm)
        {
            if (self == null || gm == null) return;
            gm.GrantWushengStrike(self);
        }
    }
}
