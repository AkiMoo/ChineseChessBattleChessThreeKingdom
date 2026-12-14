namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 士的专属机制「说客」（简雍）。
    ///
    /// 设定：简雍不打人，靠嘴皮子拆对面的战意——**与它贴身相邻（正交 1 格）的敌军，攻击力 -1**。
    /// 一个敌人同时被多个说客围着就叠几层（不设上限，但场上说客本来就没几个）。
    ///
    /// 为什么不用「移动力 -1」：士的可达格由锚定规则完全决定，和移动力无关，
    /// 减移动力对面一点感觉都没有（跟士·近卫那个已废弃的 +1 移动力是同一类无效加成）。
    /// 攻击力是实打实进伤害公式的量，扣 1 点就能让 1 血兵的斩杀线变模糊。
    ///
    /// 纯逻辑、无 Unity 依赖，可离线测试。
    /// </summary>
    public static class ShuokeAura
    {
        /// <summary>技能名（与 CharacterDefinition.skillName 对应）。</summary>
        public const string SkillName = "说客";

        /// <summary>每个贴身说客扣的攻击力。</summary>
        public const int AttackPenalty = 1;

        /// <summary>
        /// 该棋子因「说客」要扣掉多少攻击力（0 = 不受影响）。
        /// 只认**存活**的说客，且必须正交相邻 1 格；斜角不算（"贴身"指上下左右）。
        /// </summary>
        public static int PenaltyOn(ChessPiece piece, ChessBoard board)
        {
            return AdjacentCasters(piece, board) * AttackPenalty;
        }

        /// <summary>贴身相邻的敌方说客数量。</summary>
        public static int AdjacentCasters(ChessPiece piece, ChessBoard board)
        {
            if (piece == null || !piece.IsAlive || board == null) return 0;

            var foes = board.GetCamp(piece.camp == Camp.Player ? Camp.AI : Camp.Player);
            int count = 0;
            foreach (var foe in foes)
            {
                if (foe == null || !foe.IsAlive) continue;
                if (foe.characterDef == null || foe.characterDef.skillName != SkillName) continue;
                int d = System.Math.Abs(foe.coord.col - piece.coord.col)
                      + System.Math.Abs(foe.coord.row - piece.coord.row);
                if (d == 1) count++;
            }
            return count;
        }
    }
}
