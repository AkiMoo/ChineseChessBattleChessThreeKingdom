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

        /// <summary>普通棋子（无角色定义）的默认气血。</summary>
        static int DefaultHealth(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Jiang: return 3;   // 将最耐打
                case PieceArchetype.Ju:    return 2;   // 车
                case PieceArchetype.Pao:   return 2;   // 炮
                default:                   return 1;   // 马/兵/象/士
            }
        }

        /// <summary>普通棋子的默认攻击力。</summary>
        static int DefaultAttack(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Jiang: return 1;
                case PieceArchetype.Ju:    return 2;   // 车高攻
                case PieceArchetype.Pao:   return 2;   // 炮高攻
                default:                   return 1;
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
