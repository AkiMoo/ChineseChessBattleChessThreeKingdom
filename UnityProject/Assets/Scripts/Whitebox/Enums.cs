using UnityEngine;

namespace WuxiaChess.Whitebox
{
    // 跨关奖励。零值兼容没有兵光环的旧存档。
    [System.Flags]
    public enum SoldierAura
    {
        None = 0,
        Advance = 1,
        Breach = 2,
        Conquest = 4
    }

    /// <summary>
    /// 棋子原型（走法模板）。
    /// </summary>
    public enum PieceArchetype
    {
        Ju,    // 车：直线 3 格，不可越子
        Ma,    // 马：L型(2,1)，有蹩马腿
        Pao,   // 炮：移动直线不可越子；吃子必须隔一子
        Bing,  // 兵：前进一格；过河后可横走
        Xiang, // 象：田字，不过河，有塞象眼
        Shi,   // 士：斜线延伸（国际象棋主教走法），不可越子
        Jiang  // 将/帅：直一格，不出九宫
    }

    /// <summary>
    /// 对战方。白盒只有玩家与 AI 两方。
    /// </summary>
    public enum Camp
    {
        Player,
        AI
    }

    /// <summary>
    /// 三国势力。决定奖励池与主君归属。
    /// </summary>
    public enum Faction
    {
        Shu,    // 蜀
        Wei,    // 魏
        Wu,     // 吴
        Qun     // 群雄
    }

    /// <summary>
    /// 角色稀有度。影响出现概率与基础强度。
    /// </summary>
    public enum Rarity
    {
        Common,   // 普通
        Rare,     // 稀有
        Epic,     // 史诗
        Legend    // 传说（主君级）
    }

    /// <summary>
    /// 奖励类型：通关三选一时出现的选项种类。
    /// </summary>
    public enum RewardType
    {
        NewCharacter,  // 获得新角色（阵营限定，唯一式）
        Upgrade,       // 强化已有角色（升星）
        Buff           // 阵营通用增益（行动点/气血等）
    }
}
