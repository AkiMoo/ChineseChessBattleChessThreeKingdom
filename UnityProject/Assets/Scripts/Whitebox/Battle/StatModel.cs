using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 数值模组 —— 攻击力与气血的唯一换算基准。
    ///
    /// 要解决的问题：
    ///   旧刻度是 气血 1~3 / 攻击 1~3，绝大多数对拼都是"一刀秒"（血 3 挨攻 3）。
    ///   在那个区间里，气血不是资源，只是一个跟攻击力比大小的数字——
    ///   站位、集火、撤退、换血全部失去意义，R6 吃子更会变成"人人都能确定击杀"。
    ///
    /// 做法：
    ///   先钉一个"标准单位"，把攻击力与气血放到同一把尺子上。
    ///   之后设计时的提问就从"这个棋子该几血"变成"它应该挨几刀死"——
    ///   前者是拍数字，后者能直接换算成战斗节奏。
    ///
    /// 本类只做三件事：给锚点、给公式、给棋职基线。数值一律从这里出，
    /// 其它地方不许再写死攻击力/气血的魔法数字。
    /// </summary>
    public static class StatModel
    {
        // ===== 一、锚点（标准单位 = 兵）=====

        /// <summary>标准攻击力 = 兵的攻击力。这是 Lv1 的基准线。</summary>
        public const int StandardAttack = 1;

        /// <summary>
        /// 标准气血 = 兵的气血。
        ///
        /// Lv1 就是"一击必杀"，这是刻意留白的：
        /// 1~4 血在这个刻度上分不出刀数，战斗节奏交给成长曲线去拉开
        /// （每级血涨得比攻快，Lv10 左右才自然过渡到 2 刀、Lv20 到 3 刀）。
        /// 基础值只负责"谁比谁厚"，不负责"耐不耐打"。
        /// </summary>
        public const int StandardHealth = 1;

        /// <summary>
        /// 标准击杀刀数 = 1 / 1 = 1。
        ///
        /// Lv1 阶段这个数恒为 1（兵一刀杀兵），属于预期内。
        /// 它真正的用途是当"成长后是否失衡"的尺子，而不是 Lv1 的节奏指标。
        /// </summary>
        public static int StandardHitsToKill => Mathf.Max(1, Mathf.CeilToInt(StandardHealth / (float)StandardAttack));

        // ===== 二、公式 =====

        /// <summary>
        /// 击杀目标需要几刀（向上取整，最少 1）。
        /// 这是最该被使用的函数：平衡表里"几刀"比"多少血"直观得多。
        /// </summary>
        public static int HitsToKill(int attack, int health)
            => Mathf.Max(1, Mathf.CeilToInt(health / (float)Mathf.Max(1, attack)));

        /// <summary>
        /// 战力指数：1.0 = 一个标准单位。
        ///
        /// 用 攻 × 血 近似"输出 × 存活时间"，能一眼看出谁超标。
        /// 它是连续近似，不处理取整——真正的对拼结果要用 HitsToKill 一对一算，
        /// 因为 ceil 会让"攻 4 打 6 血"和"攻 5 打 6 血"完全等价（都是 2 刀）。
        /// </summary>
        public static float Power(int attack, int health)
            => attack * health / (float)(StandardAttack * StandardHealth);

        /// <summary>
        /// 反推气血：想让某个单位在"攻击 X"面前挨 N 刀，它的气血就该是 X × N。
        /// 定棋子数值时先想刀数，再用这个算回气血。
        /// </summary>
        public static int HealthForHits(int attack, int hits) => Mathf.Max(1, attack * hits);

        // ===== 三、棋职基线 =====

        /*
         * 基线怎么定的（锚点 = 兵 = 攻1 / 血1）：
         *
         *   兵  1 / 1   —— 锚点本身。Lv1 一击必杀，最廉价、最灵活。
         *   炮  1 / 1   —— 与兵同值。它的强度来自"远程、低交战风险"，
         *                  数值上不给任何补偿，否则远程单位会同时占住安全与输出。
         *   士  1 / 2   —— 阵型护卫。多一条命，撑得到第二次靠位；攻 1 靠十字 2 格补射界。
         *   马  2 / 2   —— 突袭位。攻 2 两刀清一个 2 血单位，自己也只挨两刀。
         *   象  1 / 3   —— 后方支援。血最厚，代价是田字 + 不过河，位置极难调整。
         *   车  2 / 3   —— 重锤。全场唯一能稳定换掉马和象的主力，攻 2 血 3 是"一线"的份量。
         *   将  2 / 4   —— 主君。4 血全场最厚，攻 2 保证不会被兵白嫖。
         *
         * 校验：战力指数排序必须是
         *   将(8) > 车(6) > 马(4) > 象(3) > 士(2) > 兵(1) = 炮(1)
         * 炮与兵同战力是刻意的——炮的价值在站位与炮架，不在原始数值。
         * 若某个棋职战力与档位对不上，先怀疑它的基线写错了。
         */

        public static int ArchetypeAttack(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Ju:    return 2;
                case PieceArchetype.Ma:    return 2;
                case PieceArchetype.Jiang: return 2;
                case PieceArchetype.Pao:   return 1;
                case PieceArchetype.Shi:   return 1;
                case PieceArchetype.Xiang: return 1;
                default:                   return StandardAttack;   // 兵
            }
        }

        public static int ArchetypeHealth(PieceArchetype a)
        {
            switch (a)
            {
                case PieceArchetype.Jiang: return 4;
                case PieceArchetype.Ju:    return 3;
                case PieceArchetype.Xiang: return 3;
                case PieceArchetype.Shi:   return 2;
                case PieceArchetype.Ma:    return 2;
                default:                   return StandardHealth;   // 兵 / 炮
            }
        }

        /// <summary>
        /// 该棋职对标准单位的击杀刀数（攻侧强度）。
        /// 3 = 需要集火一整轮，2 = 半轮，1 = 一步秒杀（不该出现）。
        /// </summary>
        public static int ArchetypeHitsToKill(PieceArchetype a)
            => HitsToKill(ArchetypeAttack(a), ArchetypeHealth(a));

        /// <summary>
        /// 棋职平衡自检：列出每个棋职的战力指数与"几刀互换"。
        /// 改了任何基线数字，先跑一遍这个看排序有没有崩。
        /// </summary>
        public static string BalanceReport()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("棋职 | 攻 | 血 | 战力 | 杀标准兵 | 被标准兵杀");
            var order = new[]
            {
                PieceArchetype.Bing, PieceArchetype.Shi, PieceArchetype.Xiang,
                PieceArchetype.Ma, PieceArchetype.Pao, PieceArchetype.Ju, PieceArchetype.Jiang,
            };
            foreach (var a in order)
            {
                int atk = ArchetypeAttack(a), hp = ArchetypeHealth(a);
                sb.AppendLine($"{a} | {atk} | {hp} | {Power(atk, hp):0.00} | " +
                              $"{HitsToKill(atk, StandardHealth)} 刀 | {HitsToKill(StandardAttack, hp)} 刀");
            }
            return sb.ToString();
        }
    }
}
