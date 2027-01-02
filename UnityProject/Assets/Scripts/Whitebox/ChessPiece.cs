using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 棋子数据。白盒阶段不含技能、气血代价等，只保留走法和阵营。
    /// 后续阶段会扩展：技能槽、阵亡代价、稀有度等。
    /// </summary>
    [System.Serializable]
    public class ChessPiece
    {
        public int id;                      // 唯一ID，用于区分同原型实例
        public string displayName;          // 显示名（如 "车" "踏雪"）
        public PieceArchetype archetype;    // 走法原型
        public Camp camp;                   // 阵营
        public Coord coord;                 // 当前坐标

        // 角色引用（命名角色才有；普通棋子为 null）
        public CharacterDefinition characterDef;

        /// <summary>是否为敌方主将（斩首关的判定目标）。</summary>
        public bool isBoss;
        public bool promotedThisBattle;
        public bool reachedEnemyRank;

        // 只改战场实例。按棋职基线差值换算，保留已有成长和已损失气血。
        public void PromoteSoldier(PieceArchetype next)
        {
            if (archetype != PieceArchetype.Bing || promotedThisBattle || !IsAlive ||
                next == PieceArchetype.Bing || next == PieceArchetype.Jiang) return;
            int gain = DefaultHealth(next) - DefaultHealth(archetype);
            baseAttack += DefaultAttack(next) - DefaultAttack(archetype);
            maxHealth += gain;
            currentHealth += gain;
            archetype = next;
            moveRange = 0;
            promotedThisBattle = true;
            if (characterDef == null) displayName = PieceInfo.ArchetypeName(next);
        }

        /// <summary>
        /// 是否为我方主君本人（"亲自上阵"的那一枚）。
        ///
        /// 为什么不靠 archetype 判断：主君的棋职通常是"将"，但编成里完全可能有第二个"将"。
        /// 一旦用 archetype == Jiang 找主君，士的近卫加成、光环归属都会串到别人身上。
        /// 所以身份用这个显式标记，由布阵阶段按 LordPiece 打上。
        /// </summary>
        public bool isLord;

        /// <summary>技能叠加层数（一场战斗内有效；如吕布「方天画戟」用它数已经过了几个回合）。</summary>
        public int skillStacks;

        /// <summary>技能成长层数（如方天画戟每 2 回合 +1 攻，封顶 +4；与 skillStacks 分开记，避免混算）。</summary>
        public int skillGrowth;

        /// <summary>
        /// "本回合是否已用过技能"的标记（如张飞「咆哮」每回合只追加一刀）。
        /// -1 = 未用；回合开始时由 GameManager 统一清零，避免技能自己管理回合状态。
        /// </summary>
        public int skillTurnStamp = -1;

        /// <summary>
        /// 关羽「武圣」的余击标记。
        ///
        /// 为 true 时，这个单位下一次出手的**射程被临时换成"正交十字 2 格"**，
        /// 而不是它自己的 1 格正常射程——「武圣」的价值就在这里：
        /// 杀完贴脸的，还能顺手够到身后那一圈。
        ///
        /// 用完即清（攻击/待机/回合开始都会清），不叠加。
        /// </summary>
        public bool wushengStrike;

        /// <summary>
        /// 关羽「武圣」本回合的余击**只能领一次**。
        ///
        /// 旧实现是"余击里再杀人 → OnCapture 再挂一次余击"，于是关羽可以一路无伤砍穿全场
        /// （每次都在吃子格上补刀，既不挨打也不消耗行动）。现在改成：
        /// 击杀 → 领一次余击（把此标记置 true）→ 打完这一下无论死没死都收工；
        /// 本回合再杀人也不会再给第二次。回合开始时清零，下一回合照常一次。
        /// </summary>
        public bool wushengStrikeUsed;

        // ===== 运行时气血与攻击（主君光环/羁绊可加成）=====
        public int maxHealth = 1;           // 最大气血
        public int currentHealth = 1;       // 当前气血（归零即阵亡）
        public int baseAttack = 1;          // 基础攻击力（吃子时造成的伤害）

        // ===== 火纹式战棋：移动力与单位状态 =====
        /// <summary>移动力（0 表示用棋职默认值）。</summary>
        public int moveRange;

        /// <summary>
        /// 本回合是否已移动过。
        /// 注意：这是 TurnManager 状态的**只读镜像**，仅供渲染层读取，
        /// 逻辑判断请用 TurnManager.CanMove / CanAct。
        /// </summary>
        public bool hasMoved;

        /// <summary>
        /// 本回合是否已行动（攻击/待机）过。
        /// 注意：这是 TurnManager 状态的**只读镜像**，仅供渲染层读取。
        /// </summary>
        public bool hasActed;

        // ===== 行动力（AP）：弱子高频、强子低频 =====
        //
        // 为什么不是"每个棋子每回合都能动一次"：
        //   那样玩家的最优解永远是"只用最强的那个"（无双单位）——弱子动了也没收益，
        //   不动的代价是零。给行动上价，强子就得攒，中间的空档自然由弱子填。
        //
        // 节奏（默认值）：
        //   兵 1 点 → 每回合都能动
        //   马/炮/士/象 2 点 → 隔一回合
        //   车/将 3 点 → 隔两回合
        // 代价是强子必须"动一次就值三次"，所以车的攻击力抬到 3（一击必杀 2 血单位）。

        /// <summary>行动力消耗覆盖值（0 = 用棋职默认值）。角色可以配得更贵/更便宜。</summary>
        public int apCost;

        /// <summary>当前行动力：每回合开始 +1，攒够 EffectiveApCost 才能行动。</summary>
        public int energy;

        /// <summary>实际行动力消耗（覆盖值优先，否则取棋职默认）。</summary>
        public int EffectiveApCost => apCost > 0 ? apCost : DefaultApCost(archetype);

        /// <summary>本回合是否攒够了行动所需的行动力。</summary>
        public bool CanAfford => energy >= EffectiveApCost;

        /// <summary>行动力进度（0~1），供渲染层画能量条。</summary>
        public float EnergyRatio =>
            EffectiveApCost > 0 ? Mathf.Clamp01((float)energy / EffectiveApCost) : 1f;

        /// <summary>消耗一次行动的行动力（行动结算时调用，通常扣到 0）。</summary>
        public void SpendEnergy() => energy = Mathf.Max(0, energy - EffectiveApCost);

        /// <summary>回复行动力（回合开始调用，默认 +1，封顶在消耗值）。</summary>
        public void RecoverEnergy(int amount = 1)
        {
            energy = Mathf.Min(EffectiveApCost, energy + amount);
        }

        /// <summary>是否存活。</summary>
        public bool IsAlive => currentHealth > 0;

        /// <summary>有效移动力（0 时取棋职默认值）。</summary>
        public int EffectiveMoveRange =>
            moveRange > 0 ? moveRange : MovementCalculator.DefaultMoveRange(archetype);

        /// <summary>气血比例（0~1），用于渲染血条。</summary>
        public float HealthRatio => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

        /// <summary>恢复气血，返回实际恢复量。</summary>
        public int Heal(int amount)
        {
            if (amount <= 0 || !IsAlive) return 0;
            int before = currentHealth;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            return currentHealth - before;
        }

        /// <summary>
        /// 受到伤害，返回是否因此阵亡。
        /// </summary>
        public bool TakeDamage(int amount)
        {
            if (amount <= 0) return false;
            currentHealth = Mathf.Max(0, currentHealth - amount);
            return currentHealth <= 0;
        }

        public ChessPiece(int id, PieceArchetype arch, Camp camp, Coord coord, string name = null)
        {
            this.id = id;
            this.archetype = arch;
            this.camp = camp;
            this.coord = coord;
            this.displayName = name ?? DefaultName(arch);
            this.maxHealth = DefaultHealth(arch);
            this.currentHealth = this.maxHealth;
            this.baseAttack = DefaultAttack(arch);
            this.energy = EffectiveApCost;   // 开局满行动力：第一回合全员可用
        }

        /// <summary>从角色定义创建棋子（命名角色）。</summary>
        public ChessPiece(CharacterDefinition def, Camp camp, Coord coord)
        {
            this.id = 0;
            this.characterDef = def;
            this.archetype = def.archetype;
            this.camp = camp;
            this.coord = coord;
            this.displayName = def.displayName;
            this.maxHealth = Mathf.Max(1, def.baseHealth);
            this.currentHealth = this.maxHealth;
            this.baseAttack = Mathf.Max(1, def.baseAttack);
            this.apCost = def.apCost;        // 角色也可以配"更笨重"，0 = 用棋职默认
            this.energy = EffectiveApCost;
        }

        /// <summary>
        /// 从角色定义创建棋子（带升星成长）。
        /// 奖励面板的"升星"必须落到气血/攻击上，否则星级只是个数字——
        /// 属性倍率取 CharacterDefinition.starScale 的 (star-1) 次方。
        /// </summary>
        public ChessPiece(CharacterDefinition def, Camp camp, Coord coord, int star)
            : this(def, camp, coord)
        {
            if (star > 1)
            {
                float scale = Mathf.Pow(def.starScale, star - 1);
                this.maxHealth = Mathf.Max(1, Mathf.RoundToInt(def.baseHealth * scale));
                this.currentHealth = this.maxHealth;
                this.baseAttack = Mathf.Max(1, Mathf.RoundToInt(def.baseAttack * scale));
            }
        }

        /// <summary>
        /// 普通棋子的默认气血。
        /// 数值以 1 为基底，只给"站着才有价值"的棋职加血（象要守点、车要顶线）。
        /// </summary>
        // 气血与攻击一律问 StatModel（数值模组），这里不再写死任何数字。
        static int DefaultHealth(PieceArchetype a) => StatModel.ArchetypeHealth(a);

        /// <summary>
        /// 普通棋子的默认攻击力。
        /// 强子动得少，单次就得打得穿——车 3 攻正好一击清掉 2 血单位，
        /// 否则"3 回合动一次只打 2 点"会被三个兵完爆。
        /// </summary>
        static int DefaultAttack(PieceArchetype a) => StatModel.ArchetypeAttack(a);

        /// <summary>
        /// 棋职的默认行动力消耗：越强的棋子攒得越久。
        /// 这是"无双单位"的解药——强子不再每回合都能上，空档必须由弱子填。
        /// </summary>
        public static int DefaultApCost(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Bing:  return 1;   // 兵：每回合都能动
                case PieceArchetype.Ju:
                case PieceArchetype.Jiang: return 3;   // 车/将：隔两回合
                default:                    return 2;   // 马/炮/士/象：隔一回合
            }
        }

        public static string DefaultName(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju: return "车";
                case PieceArchetype.Ma: return "马";
                case PieceArchetype.Pao: return "炮";
                case PieceArchetype.Bing: return "兵";
                default: return "?";
            }
        }
    }
}
