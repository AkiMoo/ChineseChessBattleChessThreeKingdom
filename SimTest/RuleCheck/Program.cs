// ============================================================
// 规则回归（RuleCheck）
//
// 只测「这一版定下的四条规则」，跑的是**真实 GameManager**（不是替身），
// 所以写在 GameManager 里的硬规则（余击不能移动 / 不能吃子）也是真被测到的：
//
//   1. 张飞（马）自带正交十字射界 → 贴身的敌人也打得到，「咆哮」才有触发机会
//   2. 关羽「武圣」→ 一回合只给一次 2 格余击，且不续刀
//   3. 简雍「说客」→ 贴身相邻的敌军攻击力 -1
//   4. 升星 → 卡面数值有出处（Roster.HealthAt / AttackAt），且要消耗军功（star × 2）
//
// 运行：dotnet run --project SimTest/RuleCheck
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using WuxiaChess.Whitebox;

namespace WuxiaChess.RuleCheck
{
    public static class Program
    {
        static int passed;
        static int failed;
        static readonly List<string> failures = new List<string>();

        public static int Main(string[] args)
        {
            Debug.EnableLog = false;   // 只看断言输出

            Console.WriteLine("==============================================");
            Console.WriteLine("  规则回归 — 武圣 / 咆哮 / 说客 / 升星");
            Console.WriteLine("==============================================");

            Section("1. 张飞 · 马 + 贴身正交十字（crossAttackRange）");
            TestZhangfeiCrossRange();

            Section("2. 张飞 · 咆哮（贴着打也能震退）");
            TestPaoxiaoAfterAdjacentAttack();

            Section("3. 关羽 · 武圣余击（一次 / 原地 / 不续刀）");
            TestWushengStrikeOnce();
            TestWushengNoTargetNoStrike();
            TestWushengCannotMoveOrDevour();
            TestWushengNoChain();

            Section("4. 简雍 · 说客（相邻敌军攻击力 -1）");
            TestShuokePenalty();

            Section("5. 升星 · 数值差量与消耗");
            TestUpgradeNumbersAndCost();
            Section("6. 兵 · 单体、拱卒、升变");
            TestSoldierAuras();

            Console.WriteLine("\n==============================================");
            Console.WriteLine($"  结果：通过 {passed} / 失败 {failed}");
            Console.WriteLine("==============================================");
            if (failed > 0)
            {
                Console.WriteLine("\n失败项：");
                foreach (var f in failures) Console.WriteLine("  ✗ " + f);
                return 1;
            }
            Console.WriteLine("\n全部通过 ✓");
            return 0;
        }

        // ============ 1. 张飞射界 ============

        static void TestZhangfeiCrossRange()
        {
            var zhangfei = MakeChar("张飞", PieceArchetype.Ma, 3, 5, "咆哮", cross: 1);
            var plainMa = MakeChar("普通马", PieceArchetype.Ma, 2, 3);

            var gm = NewBattle();
            var zf = NewPiece(1, zhangfei, Camp.Player, new Coord(4, 4));
            var ma = NewPiece(2, plainMa, Camp.Player, new Coord(4, 8));
            gm.Board.Place(zf);
            gm.Board.Place(ma);

            // 同一个落脚点比较，排除边角造成的射界差异
            var zfRange = AttackCalculator.GetAttackRange(zf, zf.coord, gm.Map, gm.Board);
            var maRange = AttackCalculator.GetAttackRange(ma, zf.coord, gm.Map, gm.Board);

            // 张飞：日字 8 点 + 贴身 4 格
            Check("张飞打得到正上方贴身格", zfRange.Contains(new Coord(4, 3)));
            Check("张飞打得到正下方贴身格", zfRange.Contains(new Coord(4, 5)));
            Check("张飞打得到左/右贴身格",
                zfRange.Contains(new Coord(3, 4)) && zfRange.Contains(new Coord(5, 4)));
            Check("张飞仍保留日字落点", zfRange.Contains(new Coord(5, 6)) || zfRange.Contains(new Coord(3, 6)));

            // 普通马：只有日字，贴身四格打不到
            Check("普通马打不到贴身格（不改棋职规则）", !maRange.Contains(new Coord(4, 7)));
            Check("张飞比普通马多 4 格（正好一圈贴身正交）", zfRange.Count - maRange.Count == 4,
                $"（张飞={zfRange.Count} 马={maRange.Count}）");
        }

        // ============ 2. 咆哮 ============

        static void TestPaoxiaoAfterAdjacentAttack()
        {
            var zhangfei = MakeChar("张飞", PieceArchetype.Ma, 3, 5, "咆哮", cross: 1);
            var foe1 = MakeChar("敌兵", PieceArchetype.Bing, 1, 3);

            var gm = NewBattle();
            var zf = NewPiece(1, zhangfei, Camp.Player, new Coord(4, 4));
            var e1 = NewPiece(2, foe1, Camp.AI, new Coord(4, 5));   // 贴身正交：马原本打不到
            gm.Board.Place(zf);
            gm.Board.Place(e1);

            var targets = AttackCalculator.GetAttackableEnemyCoords(zf, zf.coord, gm.Map, gm.Board);
            Check("张飞能攻击贴身敌军（咆哮的前提）", targets.Contains(new Coord(4, 5)));

            var paoxiao = (PaoxiaoSkill)SkillLibrary.Resolve("咆哮");
            paoxiao.OnAttackResolved(zf, e1, gm);

            Check("咆哮：贴身敌军被震退一格", gm.Board.GetAt(new Coord(4, 6)) == e1);
            Check("咆哮：原格已空", gm.Board.GetAt(new Coord(4, 5)) == null);
        }

        // ============ 3. 武圣 ============

        /// <summary>关羽(2,4) 左边 (1,4)? 用十字 2 格内的敌军验证余击发放。</summary>
        static GameManager SetupWusheng(out ChessPiece guanyu, out ChessPiece victim)
        {
            var gyDef = MakeChar("关羽", PieceArchetype.Ju, 5, 6, "武圣");
            var foeDef = MakeChar("敌兵", PieceArchetype.Bing, 1, 1);

            var gm = NewBattle();
            guanyu = NewPiece(1, gyDef, Camp.Player, new Coord(2, 4));
            victim = NewPiece(2, foeDef, Camp.AI, new Coord(2, 5));    // 正交 1 格：车的正常射程
            gm.Board.Place(guanyu);
            gm.Board.Place(victim);
            return gm;
        }

        static void TestWushengStrikeOnce()
        {
            ChessPiece gy, victim;
            var gm = SetupWusheng(out gy, out victim);

            // 十字 2 格内的另一个敌军（余击的目标）
            var farFoe = NewPiece(3, MakeChar("敌兵B", PieceArchetype.Bing, 1, 3), Camp.AI, new Coord(3, 4));
            gm.Board.Place(farFoe);

            Check("武圣：开局没有余击", !gy.wushengStrike && !gy.wushengStrikeUsed);

            gm.SelectPiece(gy);
            bool ok = gm.PlayerAttack(victim.coord);

            Check("武圣：斩杀成功", ok && !victim.IsAlive);
            Check("武圣：获得余击", gy.wushengStrike);
            Check("武圣：本回合余击已领（不会再发）", gy.wushengStrikeUsed);
            Check("武圣：本回合还能攻击", gm.CanPieceAttack(gy));
            Check("武圣：余击射界 = 十字 2 格",
                gm.GetAttackRangeCells(gy).Contains(new Coord(3, 4))
                && gm.GetAttackRangeCells(gy).Contains(new Coord(2, 6)));
            Check("武圣：余击打不到斜角", !gm.GetAttackRangeCells(gy).Contains(new Coord(3, 5)));
        }

        static void TestWushengNoTargetNoStrike()
        {
            ChessPiece gy, victim;
            var gm = SetupWusheng(out gy, out victim);

            // 十字 2 格内没有任何敌军（把唯一的另一个敌人放到很远）
            var farFoe = NewPiece(3, MakeChar("远处的敌兵", PieceArchetype.Bing, 1, 3), Camp.AI, new Coord(8, 9));
            gm.Board.Place(farFoe);

            gm.SelectPiece(gy);
            gm.PlayerAttack(victim.coord);

            Check("武圣：2 格内没人 → 不挂余击（避免变成常驻 +1 射程）",
                !gy.wushengStrike && !gy.wushengStrikeUsed);
        }

        static void TestWushengCannotMoveOrDevour()
        {
            ChessPiece gy, victim;
            var gm = SetupWusheng(out gy, out victim);
            var farFoe = NewPiece(3, MakeChar("敌兵B", PieceArchetype.Bing, 1, 3), Camp.AI, new Coord(3, 4));
            var weakFoe = NewPiece(4, MakeChar("残血敌兵", PieceArchetype.Bing, 1, 1), Camp.AI, new Coord(1, 4));
            gm.Board.Place(farFoe);
            gm.Board.Place(weakFoe);

            gm.SelectPiece(gy);
            gm.PlayerAttack(victim.coord);   // 杀敌 → 进入余击

            Check("余击：可走格为空（原地追击）", gm.GetMoveTargets(gy).Count == 0);
            Check("余击：不能吃子占位", gm.GetDevourTargets(gy).Count == 0);

            gm.SelectPiece(gy);
            bool moved = gm.PlayerMoveTo(new Coord(2, 3));
            Check("余击：PlayerMoveTo 直接拒绝", !moved);
            Check("余击：棋子没被挪走", gy.coord == new Coord(2, 4));
        }

        static void TestWushengNoChain()
        {
            ChessPiece gy, victim;
            var gm = SetupWusheng(out gy, out victim);

            // 余击目标后面还有第三个敌人，验证"余击再杀也不续刀"
            var second = NewPiece(3, MakeChar("敌兵B", PieceArchetype.Bing, 1, 1), Camp.AI, new Coord(3, 4));
            var third = NewPiece(4, MakeChar("敌兵C", PieceArchetype.Bing, 1, 1), Camp.AI, new Coord(2, 8));
            gm.Board.Place(second);
            gm.Board.Place(third);

            gm.SelectPiece(gy);
            gm.PlayerAttack(victim.coord);           // 第一刀：杀 → 挂余击
            Check("余击：已挂上", gy.wushengStrike);

            gm.SelectPiece(gy);                      // UI 流程：用完余击要重新选中
            bool ok = gm.PlayerAttack(second.coord); // 余击那一刀：杀
            Check("余击：补刀成功", ok && !second.IsAlive);
            Check("余击：用完即清（不能再攻击）", !gy.wushengStrike && !gm.CanPieceAttack(gy));
            Check("余击：该单位本回合已行动完毕（不续刀）", gm.Turn.GetState(gy) == UnitState.Acted);
            Check("余击：第三刀不可能发生（第三名敌人安然无恙）", third.IsAlive);
        }

        // ============ 4. 说客 ============

        static void TestShuokePenalty()
        {
            var jianyong = MakeChar("简雍", PieceArchetype.Shi, 1, 2, "说客");
            var foeDef = MakeChar("敌兵", PieceArchetype.Bing, 3, 3);

            var gm = NewBattle();
            var jy = NewPiece(1, jianyong, Camp.AI, new Coord(4, 5));   // 敌方说客
            var foe = NewPiece(2, foeDef, Camp.Player, new Coord(4, 4));// 我方棋子，贴身相邻
            gm.Board.Place(jy);
            gm.Board.Place(foe);

            CheckEq("说客：贴身相邻 → 攻击力 3-1=2", gm.GetEffectiveAttack(foe), 2);

            // 拉开到 2 格
            gm.Board.Remove(jy.coord);
            jy.coord = new Coord(4, 6);
            gm.Board.Place(jy);
            CheckEq("说客：距离 2 格 → 无影响", gm.GetEffectiveAttack(foe), 3);

            // 斜角相邻也不算"贴身"
            gm.Board.Remove(jy.coord);
            jy.coord = new Coord(5, 5);
            gm.Board.Place(jy);
            CheckEq("说客：斜角不相邻 → 无影响", gm.GetEffectiveAttack(foe), 3);

            // 说客阵亡则不再生效
            gm.Board.Remove(jy.coord);
            jy.coord = new Coord(4, 5);
            gm.Board.Place(jy);
            jy.currentHealth = 0;
            CheckEq("说客：阵亡 → 不再减攻", gm.GetEffectiveAttack(foe), 3);
        }

        // ============ 5. 升星 ============

        static void TestUpgradeNumbersAndCost()
        {
            var def = MakeChar("测试角色", PieceArchetype.Ju, 3, 4);
            def.maxStar = 3;
            def.starScale = 1.3f;

            CheckEq("升星 1★：气血 = 基础值", Roster.Entry.HealthAt(def, 1), 4);
            CheckEq("升星 1★：攻击 = 基础值", Roster.Entry.AttackAt(def, 1), 3);
            CheckEq("升星 2★：气血 4→5", Roster.Entry.HealthAt(def, 2), 5);
            CheckEq("升星 2★：攻击 3→4", Roster.Entry.AttackAt(def, 2), 4);

            // 卡面必须能算出"具体涨了多少"
            CheckEq("2★ 比 1★ 多 1 气血",
                Roster.Entry.HealthAt(def, 2) - Roster.Entry.HealthAt(def, 1), 1);

            var entry = new Roster.Entry(def, 1);
            CheckEq("1★ 升 2★ 需要 2 军功", entry.UpgradeCost, 2);
            entry.star = 2;
            CheckEq("2★ 升 3★ 需要 4 军功", entry.UpgradeCost, 4);

            // 与 ChessPiece 实际生成保持一致（卡面写的数就是上场后的数）
            var piece = new ChessPiece(def, Camp.Player, new Coord(0, 0), 2);
            CheckEq("升星后的棋子血量与卡面一致", piece.maxHealth, Roster.Entry.HealthAt(def, 2));
            CheckEq("升星后的棋子攻击与卡面一致", piece.baseAttack, Roster.Entry.AttackAt(def, 2));
        }

        static void TestSoldierAuras()
        {
            var gm = NewBattle();
            var def = MakeChar("廖化", PieceArchetype.Bing, 2, 4, "断后");
            var soldier = NewPiece(1, def, Camp.Player, new Coord(3, 4));
            soldier.TakeDamage(1);
            var enemy = new ChessPiece(2, PieceArchetype.Ma, Camp.AI, new Coord(3, 1));
            var other = new ChessPiece(3, PieceArchetype.Bing, Camp.AI, new Coord(4, 2));
            gm.Board.Place(soldier);
            gm.Board.Place(enemy);
            gm.Board.Place(other);
            gm.Board.Place(new ChessPiece(4, PieceArchetype.Ju, Camp.Player, new Coord(8, 7)));
            var forward = new Coord(3, 2);
            Check("无强化不能前进两格", !gm.GetMoveTargets(soldier).Contains(forward));
            gm.SoldierAuras = SoldierAura.Advance | SoldierAura.Conquest;
            gm.Board.Place(new ChessPiece(5, PieceArchetype.Ma, Camp.Player, new Coord(3, 3)));
            Check("拱卒不可越子", !gm.GetMoveTargets(soldier).Contains(forward));
            gm.Board.Remove(new Coord(3, 3));
            gm.SelectPiece(soldier);
            Check("拱卒可前进两格", gm.PlayerMoveTo(forward));
            Check("兵移动无溅射", enemy.currentHealth == 2 && other.IsAlive);
            Check("十字中只打一个目标", gm.PlayerAttack(enemy.coord) && !enemy.IsAlive && other.IsAlive);
            Check("夺职仅提供被杀棋职", gm.PromotionCandidate == soldier && gm.PromotionOptions.Count == 1
                && !gm.ResolvePromotion(PieceArchetype.Ju));
            Check("夺职接受马", gm.ResolvePromotion(PieceArchetype.Ma));
            Check("保留身份、成长和伤势", soldier.characterDef == def && soldier.displayName == "廖化"
                && soldier.baseAttack == 3 && soldier.currentHealth == 4 && soldier.maxHealth == 5);
            Check("同一行动不续步", !gm.CanPieceMove(soldier) && !gm.CanPieceAttack(soldier)
                && gm.Turn.ActionsLeft(Camp.Player) == 2 && !gm.ResolvePromotion(null));
            Check("新战斗原始角色不变", new ChessPiece(def, Camp.Player, forward).archetype == PieceArchetype.Bing);
            gm = NewBattle();
            gm.SoldierAuras = SoldierAura.Breach | SoldierAura.Conquest;
            soldier = new ChessPiece(1, PieceArchetype.Bing, Camp.Player, new Coord(4, 1));
            enemy = new ChessPiece(2, PieceArchetype.Pao, Camp.AI, new Coord(4, 0));
            other = new ChessPiece(3, PieceArchetype.Bing, Camp.AI, new Coord(5, 0));
            gm.Board.Place(soldier);
            gm.Board.Place(enemy);
            gm.Board.Place(other);
            gm.SelectPiece(soldier);
            Check("吃子抵线不伤旁人", gm.PlayerDevour(enemy.coord) && other.IsAlive);
            Check("双触发只选一次且提供五职", gm.PromotionOptions.Count == 5
                && !gm.ResolvePromotion(PieceArchetype.Jiang) && gm.ResolvePromotion(PieceArchetype.Xiang)
                && gm.PromotionCandidate == null);
            Check("敌方底线升象可向己方回撤", gm.GetMoveTargets(soldier).Contains(new Coord(2, 2)));
            gm = NewBattle();
            gm.SoldierAuras = SoldierAura.Breach;
            soldier = new ChessPiece(1, PieceArchetype.Bing, Camp.Player, new Coord(4, 1));
            gm.Board.Place(soldier);
            gm.Board.Place(new ChessPiece(2, PieceArchetype.Pao, Camp.AI, new Coord(7, 0)));
            gm.SelectPiece(soldier);
            Check("无击杀抵线也能自选", gm.PlayerMoveTo(new Coord(4, 0)) && gm.PromotionOptions.Count == 5);
            gm.EndPlayerPhase();
            Check("选择期间暂停换方", gm.phase == TurnPhase.Player && gm.PromotionCandidate == soldier);
            Check("普通兵转为士", gm.ResolvePromotion(PieceArchetype.Shi) && soldier.displayName == "士");
            soldier.PromoteSoldier(PieceArchetype.Ma);
            Check("已升变单位不能再次升变", soldier.archetype == PieceArchetype.Shi);
            foreach (var role in new[] { PieceArchetype.Bing, PieceArchetype.Jiang, PieceArchetype.Ju })
            {
                gm = NewBattle();
                gm.SoldierAuras = SoldierAura.Conquest;
                soldier = new ChessPiece(1, PieceArchetype.Bing, Camp.Player, new Coord(4, 3));
                soldier.baseAttack = 9;
                gm.Board.Place(soldier);
                gm.Board.Place(new ChessPiece(2, role, Camp.AI, new Coord(4, 2)));
                gm.Board.Place(new ChessPiece(3, PieceArchetype.Bing, Camp.AI, new Coord(8, 0)));
                gm.SelectPiece(soldier);
                gm.PlayerAttack(new Coord(4, 2));
                if (role == PieceArchetype.Ju)
                    Check("可放弃升变", gm.ResolvePromotion(null) && !soldier.promotedThisBattle);
                else Check("击杀不夺职 " + role, gm.PromotionCandidate == null);
            }
            gm = NewBattle();
            gm.SoldierAuras = SoldierAura.Breach | SoldierAura.Conquest;
            soldier = new ChessPiece(1, PieceArchetype.Bing, Camp.Player, new Coord(4, 1));
            gm.Board.Place(soldier);
            gm.Board.Place(new ChessPiece(2, PieceArchetype.Pao, Camp.AI, new Coord(4, 0)));
            gm.SelectPiece(soldier);
            Check("胜利优先于升变", gm.PlayerDevour(new Coord(4, 0))
                && gm.result == GameResult.PlayerWin && gm.PromotionCandidate == null);
        }

        // ============ 辅助 ============

        static GameManager NewBattle()
        {
            var gm = GameManager.CreateForTest();
            gm.StartLevel();                       // 兜底关卡：全草地，我方名单为空
            gm.Battle.Begin();                     // 回合清零，全部单位 Ready
            gm.phase = TurnPhase.Player;
            return gm;
        }

        static CharacterDefinition MakeChar(string name, PieceArchetype arch, int atk, int hp,
            string skill = null, int cross = 0)
        {
            var c = ScriptableObject.CreateInstance<CharacterDefinition>();
            c.displayName = name;
            c.archetype = arch;
            c.baseAttack = atk;
            c.baseHealth = hp;
            c.maxStar = 3;
            c.starScale = 1.3f;
            c.skillName = skill ?? "";
            c.crossAttackRange = cross;
            return c;
        }

        static ChessPiece NewPiece(int id, CharacterDefinition def, Camp camp, Coord at)
        {
            var p = new ChessPiece(def, camp, at);
            p.id = id;                             // TurnManager 按 id 记状态，必须唯一
            return p;
        }

        static void Section(string name) => Console.WriteLine("\n--- " + name + " ---");

        static void Check(string desc, bool cond, string detail = "")
        {
            if (cond)
            {
                passed++;
                Console.WriteLine("  ✓ " + desc);
            }
            else
            {
                failed++;
                failures.Add(desc + " " + detail);
                Console.WriteLine("  ✗ " + desc + "  " + detail);
            }
        }

        static void CheckEq<T>(string desc, T actual, T expected)
        {
            bool ok = EqualityComparer<T>.Default.Equals(actual, expected);
            Check(desc, ok, ok ? "" : $"（实际={actual} 期望={expected}）");
        }
    }
}
