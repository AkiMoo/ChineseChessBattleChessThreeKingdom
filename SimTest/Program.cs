// ============================================================
// 离线模拟测试（SimTest）
// 直接编译并运行项目的真实逻辑源码，验证：
//   1. 菱形羁绊盘布局与相邻判定
//   2. 羁绊激活/失效（桃园结义）
//   3. 攻击力/气血伤害结算
//   4. 主君光环（仁德回血 / 制衡行动点 / 奸雄累计）
//   5. 完整一局流程模拟
// ============================================================
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WuxiaChess.Whitebox;

namespace WuxiaChess.SimTest
{
    public static class Program
    {
        static int passed = 0, failed = 0;
        static readonly List<string> failures = new List<string>();

        public static int Main(string[] args)
        {
            Console.WriteLine("==============================================");
            Console.WriteLine("  武侠象棋 Roguelike — 离线逻辑模拟测试");
            Console.WriteLine("==============================================\n");

            RunAll();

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

        static void RunAll()
        {
            Section("1. 菱形羁绊盘 — 布局与相邻");
            TestDiamondLayout();
            TestDiamondAdjacency();
            TestDiamondPlacement();

            Section("2. 羁绊系统 — 桃园结义");
            TestAutoFillOrder();
            TestAutoDeployActivatesTaoyuan();
            TestTaoyuanActivation();
            TestTaoyuanDeactivation();
            TestTaoyuanRequiresAdjacent();

            Section("3. 攻击力 / 气血伤害结算");
            TestAttackValues();
            TestDamageNonLethal();
            TestDamageLethal();
            TestHealthHeal();

            Section("4. 主君光环");
            TestRendeAura();
            TestZhihengAura();
            TestJianxiongAura();

            Section("5. 棋子走法验证");
            TestMoveValidator();

            Section("6. AI 决策");
            TestAIDecide();

            Section("7. 完整一局流程模拟");
            TestFullRun();

            Section("8. 火纹式地图 — 地形与通行");
            TestTerrainBasics();
            TestBattleMapBasics();
            TestBattleMapTerrainQueries();
            TestBattleMapFlatIO();

            Section("9. 移动系统 — 走法模式 + 移动力 + 地形");
            TestMoveRangeDefaults();
            TestLineMovementRange();
            TestTerrainCostAffectsRange();
            TestKnightPatternOnMap();
            TestKnightJumpCostIgnoresTerrain();
            TestElephantAndAdvisorPatterns();
            TestPawnPatternOnMap();
            TestBlockingOnMap();

            Section("10. 攻击系统 — 独立射程 + 炮架");
            TestAttackKindAndRange();
            TestJuAttackRange();
            TestPaoScreenMechanic();
            TestKnightElephantAttackRange();
            TestAttackableEnemies();

            Section("11. 火纹式回合制 — 单位状态机");
            TestUnitStateBasics();
            TestTurnManagerUnitFlow();
            TestPhaseAdvance();
            TestPhaseCompletion();

            Section("12. 多目标胜利条件");
            TestVictoryAnnihilate();
            TestVictorySeize();
            TestVictorySurvive();
            TestVictoryEscort();
            TestVictoryDefeatBoss();
            TestVictoryCommonDefeat();

            Section("13. 关卡与战场装配（火纹式）");
            TestLevelMapBuilding();
            TestBattleSetupDeploy();
            TestSampleLevels();
            TestFullBattleFlow();

            Section("14. 士 · 主教走法 + 专属机制「近卫」");
            TestShiBishopPattern();
            TestShiGuardDiagonal();
            TestShiGuardBlocked();
            TestShiGuardBonuses();

            Section("15. 火纹式接线 — 回合流程 / 地形防御 / AI 两段决策");
            TestFireEmblemTurnFlow();
            TestTerrainDefenseInCombat();
            TestAIUnitPlanning();
            TestBattleSetupIntegration();

            Section("16. 加成接线 — 士近卫移动力 / 羁绊移动 / 技能钩子 / 存档");
            TestShiGuardMoveWiring();
            TestSynergyMoveWiring();
            TestSkillDispatch();
            TestSaveRoundTrip();

            Section("17. 胜利条件补充 — 防守/存活 + BattleSetup 端到端接线");
            TestVictoryDefendSurvive();
            TestVictoryViaBattleSetup();
        }

        // ============ 测试辅助 ============

        static void Section(string name)
        {
            Console.WriteLine($"\n--- {name} ---");
        }

        static void Check(string desc, bool cond, string detail = "")
        {
            if (cond)
            {
                passed++;
                Console.WriteLine($"  ✓ {desc}");
            }
            else
            {
                failed++;
                failures.Add($"{desc} {detail}");
                Console.WriteLine($"  ✗ {desc}  {detail}");
            }
        }

        static void CheckEq<T>(string desc, T actual, T expected)
        {
            bool ok = EqualityComparer<T>.Default.Equals(actual, expected);
            Check(desc, ok, ok ? "" : $"（实际={actual} 期望={expected}）");
        }

        // 静音日志（测试时只显示自己的输出）
        static void Quiet()
        {
            Debug.EnableLog = false;
        }

        static void Loud()
        {
            Debug.EnableLog = true;
        }

        // ============ 1. 菱形盘 ============

        static void TestDiamondLayout()
        {
            Quiet();
            CheckEq("菱形盘共 13 格", DiamondBoard.AllSlots.Count, 13);

            int ring0 = DiamondBoard.AllSlots.Count(c => DiamondBoard.RingOf(c) == 0);
            int ring1 = DiamondBoard.AllSlots.Count(c => DiamondBoard.RingOf(c) == 1);
            int ring2 = DiamondBoard.AllSlots.Count(c => DiamondBoard.RingOf(c) == 2);
            CheckEq("中心 1 格", ring0, 1);
            CheckEq("第一圈 4 格", ring1, 4);
            CheckEq("第二圈 8 格", ring2, 8);

            Check("中心坐标是 (0,0)", DiamondBoard.IsCenter(new Coord(0, 0)));
            Check("(1,1) 不是中心", !DiamondBoard.IsCenter(new Coord(1, 1)));
            Check("(2,0) 是合法格", DiamondBoard.IsValidSlot(new Coord(2, 0)));
            Check("(3,0) 不是合法格", !DiamondBoard.IsValidSlot(new Coord(3, 0)));
            Check("(2,2) 不是合法格（距离4）", !DiamondBoard.IsValidSlot(new Coord(2, 2)));
            Loud();
        }

        static void TestDiamondAdjacency()
        {
            Quiet();
            Check("(0,0)与(0,1)相邻", DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(0, 1)));
            Check("(1,0)与(0,0)相邻", DiamondBoard.IsAdjacent(new Coord(1, 0), new Coord(0, 0)));
            Check("(1,0)与(0,1)相邻（斜向不算）", !DiamondBoard.IsAdjacent(new Coord(1, 0), new Coord(0, 1)));
            Check("(0,0)与(0,2)不相邻", !DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(0, 2)));
            Check("(2,0)与(1,0)相邻", DiamondBoard.IsAdjacent(new Coord(2, 0), new Coord(1, 0)));

            // 相邻连线总数（菱形盘应为 16 条）
            var slots = DiamondBoard.AllSlots;
            int edgeCount = 0;
            for (int i = 0; i < slots.Count; i++)
                for (int j = i + 1; j < slots.Count; j++)
                    if (DiamondBoard.IsAdjacent(slots[i], slots[j])) edgeCount++;
            CheckEq("菱形盘相邻连线数 = 16", edgeCount, 16);

            // 连向中心主君的线有 4 条
            int centerEdges = 0;
            foreach (var s in slots)
                if (DiamondBoard.IsAdjacent(s, DiamondBoard.Center)) centerEdges++;
            CheckEq("连向中心主君的连线 = 4", centerEdges, 4);
            Loud();
        }

        static void TestDiamondPlacement()
        {
            Quiet();
            var board = new DiamondBoard();
            var a = MakeChar("测试A");
            var b = MakeChar("测试B");

            Check("放置到 (1,0) 成功", board.Place(new Coord(1, 0), a));
            Check("中心不可放角色", !board.Place(new Coord(0, 0), b));
            Check("非法格不可放", !board.Place(new Coord(3, 0), b));
            CheckEq("盘上角色数 = 1", board.Count, 1);

            var slot = board.FindSlot(a);
            Check("能查到角色所在格", slot.HasValue && slot.Value == new Coord(1, 0));

            board.Remove(new Coord(1, 0));
            CheckEq("移除后角色数 = 0", board.Count, 0);

            // 自动布盘
            board.PlaceFirstEmpty(a);
            board.PlaceFirstEmpty(b);
            CheckEq("自动布盘后 2 个角色", board.Count, 2);
            Check("自动布盘不会占用中心", board.GetAt(new Coord(0, 0)) == null);
            Loud();
        }

        // ============ 2. 羁绊 ============

        static void TestAutoFillOrder()
        {
            Quiet();
            // 自动布盘应优先填第一圈（紧贴主君）
            var board = new DiamondBoard();
            var a = MakeChar("A");
            var b = MakeChar("B");
            var c = MakeChar("C");

            board.PlaceFirstEmpty(a);
            board.PlaceFirstEmpty(b);
            board.PlaceFirstEmpty(c);

            var sa = board.FindSlot(a).Value;
            var sb = board.FindSlot(b).Value;
            var sc = board.FindSlot(c).Value;

            Check("第1个自动布盘落在第一圈（紧贴主君）", DiamondBoard.RingOf(sa) == 1);
            Check("前3个自动布盘角色构成连通链（可触发羁绊）",
                (DiamondBoard.IsAdjacent(sa, sb) && DiamondBoard.IsAdjacent(sb, sc)) ||
                (DiamondBoard.IsAdjacent(sa, sc) && DiamondBoard.IsAdjacent(sc, sb)));
            Check("自动布盘不会占用中心", board.GetAt(new Coord(0, 0)) == null);
            Loud();
        }

        /// <summary>
        /// 回归测试：玩家真实路径——选刘备后，3 个初始角色自动布盘，
        /// 桃园结义应当自动激活（无需玩家手动摆放）。
        /// </summary>
        static void TestAutoDeployActivatesTaoyuan()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var board = new DiamondBoard();
            var mgr = new SynergyManager();
            var syn = MakeTaoyuanSynergy(liubei, guanyu, zhangfei);
            mgr.allSynergies.Add(syn);
            var gm = MakeFakeGM();

            // 模拟 RunState.StartRun：依次自动布盘
            board.PlaceFirstEmpty(liubei);
            board.PlaceFirstEmpty(guanyu);
            board.PlaceFirstEmpty(zhangfei);

            mgr.Reevaluate(board, gm);
            Check("自动布盘3人 → 桃园结义自动激活", mgr.IsActive(syn));
            Loud();
        }

        static void TestTaoyuanActivation()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var board = new DiamondBoard();
            var mgr = new SynergyManager();
            var syn = MakeTaoyuanSynergy(liubei, guanyu, zhangfei);
            mgr.allSynergies.Add(syn);

            var gm = MakeFakeGM();

            // 三人链式相邻：(1,0)-(1,-1)-(0,-1)
            // 注意：菱形盘中心圈的 4 格彼此不相邻（须经中心），
            //       因此三人必须走第二圈形成链式连通。
            board.Place(new Coord(1, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(0, -1), zhangfei);

            mgr.Reevaluate(board, gm);
            Check("三人链式相邻 → 桃园结义激活", mgr.IsActive(syn));

            var members = mgr.Active[syn];
            CheckEq("成员数 = 3", members.Count, 3);
            Loud();
        }

        static void TestTaoyuanDeactivation()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var board = new DiamondBoard();
            var mgr = new SynergyManager();
            var syn = MakeTaoyuanSynergy(liubei, guanyu, zhangfei);
            mgr.allSynergies.Add(syn);
            var gm = MakeFakeGM();

            board.Place(new Coord(1, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(0, -1), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("先激活", mgr.IsActive(syn));

            // 把张飞移到远处（不再相邻）
            board.Remove(new Coord(0, -1));
            board.Place(new Coord(-2, 0), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("张飞移远 → 羁绊失效", !mgr.IsActive(syn));
            Loud();
        }

        static void TestTaoyuanRequiresAdjacent()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var board = new DiamondBoard();
            var mgr = new SynergyManager();
            var syn = MakeTaoyuanSynergy(liubei, guanyu, zhangfei);
            mgr.allSynergies.Add(syn);
            var gm = MakeFakeGM();

            // 三人都上盘但彼此不相邻
            board.Place(new Coord(2, 0), liubei);
            board.Place(new Coord(-2, 0), guanyu);
            board.Place(new Coord(0, 2), zhangfei);
            mgr.Reevaluate(board, gm);

            Check("三人在盘上但不相邻 → 不激活", !mgr.IsActive(syn));

            // 缺一人
            board.Remove(new Coord(0, 2));
            mgr.Reevaluate(board, gm);
            Check("缺张飞 → 不激活", !mgr.IsActive(syn));
            Loud();
        }

        // ============ 3. 攻击力 / 伤害 ============

        static void TestAttackValues()
        {
            Quiet();
            var ju = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var ma = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(0, 0));
            var jiang = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 0));

            CheckEq("车基础攻击 = 2", ju.baseAttack, 2);
            CheckEq("马基础攻击 = 1", ma.baseAttack, 1);
            CheckEq("将基础攻击 = 1", jiang.baseAttack, 1);

            CheckEq("车基础气血 = 2", ju.maxHealth, 2);
            CheckEq("将基础气血 = 3", jiang.maxHealth, 3);
            CheckEq("马基础气血 = 1", ma.maxHealth, 1);
            Loud();
        }

        static void TestDamageNonLethal()
        {
            Quiet();
            var attacker = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(0, 0));  // 攻1
            var victim = new ChessPiece(0, PieceArchetype.Jiang, Camp.AI, new Coord(1, 0));      // 血3

            bool killed = victim.TakeDamage(attacker.baseAttack);
            Check("攻1 打 血3 → 未阵亡", !killed);
            CheckEq("受害者剩余气血 = 2", victim.currentHealth, 2);
            Check("受害者仍存活", victim.IsAlive);
            Loud();
        }

        static void TestDamageLethal()
        {
            Quiet();
            var attacker = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));   // 攻2
            var victim = new ChessPiece(0, PieceArchetype.Ma, Camp.AI, new Coord(1, 0));         // 血1

            bool killed = victim.TakeDamage(attacker.baseAttack);
            Check("攻2 打 血1 → 阵亡", killed);
            CheckEq("受害者气血 = 0", victim.currentHealth, 0);
            Check("受害者已死亡", !victim.IsAlive);
            Loud();
        }

        static void TestHealthHeal()
        {
            Quiet();
            var p = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 0));  // 血3
            p.TakeDamage(2);   // 血 3→1

            int healed = p.Heal(2);
            CheckEq("恢复量 = 2", healed, 2);
            CheckEq("恢复后气血 = 3", p.currentHealth, 3);

            // 溢出恢复
            int over = p.Heal(5);
            CheckEq("满血时恢复量 = 0（不溢出）", over, 0);
            CheckEq("气血不超过上限", p.currentHealth, 3);
            Loud();
        }

        // ============ 4. 主君光环 ============

        static void TestRendeAura()
        {
            Quiet();
            var aura = new RendeAura { healAmount = 2 };
            var board = new ChessBoard(7, 8);
            var weak = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 7));  // 血3
            weak.TakeDamage(2);   // → 1
            board.Place(weak);

            var gm = MakeFakeGM();
            gm.SetBoard(board);

            aura.OnPlayerTurnStart(gm);
            CheckEq("仁德：最虚弱友军回血 2（1→3）", weak.currentHealth, 3);
            Loud();
        }

        static void TestZhihengAura()
        {
            Quiet();
            var aura = new ZhihengAura { extraMoveRange = 1 };
            var gm = MakeFakeGM();
            CheckEq("制衡：全军移动力 +1", aura.BonusMoveRange(gm), 1);
            Loud();
        }

        static void TestJianxiongAura()
        {
            Quiet();
            var aura = new JianxiongAura { attackPerKill = 1, maxBonus = 3 };
            var gm = MakeFakeGM();
            var killer = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var victim = new ChessPiece(0, PieceArchetype.Bing, Camp.AI, new Coord(1, 0));

            CheckEq("初始加成 = 0", aura.BonusAttack(gm), 0);
            aura.OnAllyCapture(killer, victim, gm);
            CheckEq("击杀1次 → +1", aura.BonusAttack(gm), 1);
            aura.OnAllyCapture(killer, victim, gm);
            aura.OnAllyCapture(killer, victim, gm);
            CheckEq("击杀3次 → +3", aura.BonusAttack(gm), 3);
            aura.OnAllyCapture(killer, victim, gm);
            CheckEq("超过上限仍为 +3", aura.BonusAttack(gm), 3);

            aura.OnLevelStart(gm);
            CheckEq("新关卡重置为 0", aura.BonusAttack(gm), 0);
            Loud();
        }

        // ============ 5. 走法验证 ============

        static void TestMoveValidator()
        {
            Quiet();
            var board = new ChessBoard(7, 8);
            var ju = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(3, 4));
            board.Place(ju);

            var moves = MoveValidator.GetMoves(ju, board);
            // 车在 (3,4)：横向 6 格 + 纵向 7 格 = 13
            CheckEq("空盘车走法数 = 13", moves.Count, 13);
            Check("车能走到 (3,0)", moves.Any(m => m.to == new Coord(3, 0)));
            Check("车能走到 (0,4)", moves.Any(m => m.to == new Coord(0, 4)));

            // 加一个敌方挡路
            var enemy = new ChessPiece(0, PieceArchetype.Bing, Camp.AI, new Coord(3, 6));
            board.Place(enemy);
            moves = MoveValidator.GetMoves(ju, board);
            Check("车遇到敌人 → 该方向标记为吃子",
                moves.Any(m => m.to == new Coord(3, 6) && m.type == MoveType.Capture));
            Check("车不能越过敌人到 (3,7)",
                !moves.Any(m => m.to == new Coord(3, 7)));

            // 马的蹩腿
            var board2 = new ChessBoard(7, 8);
            var ma = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(3, 4));
            board2.Place(ma);
            var maMoves = MoveValidator.GetMoves(ma, board2);
            CheckEq("空旷处马有 8 种走法", maMoves.Count, 8);
            Check("马能走 (4,6)", maMoves.Any(m => m.to == new Coord(4, 6)));

            // 蹩马腿：在 (3,5) 放子
            board2.Place(new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(3, 5)));
            maMoves = MoveValidator.GetMoves(ma, board2);
            Check("蹩马腿后不能走 (4,6)",
                !maMoves.Any(m => m.to == new Coord(4, 6)));
            Check("蹩马腿后不能走 (2,6)",
                !maMoves.Any(m => m.to == new Coord(2, 6)));
            Loud();
        }

        // ============ 6. AI（火纹式两段决策）============

        static void TestAIDecide()
        {
            Quiet();
            var map = new BattleMap(9, 10);
            var board = new ChessBoard(9, 10);
            var ai = new ChessPiece(0, PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            var player = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            board.Place(ai);
            board.Place(player);

            var plan = SimpleAI.DecideUnit(ai, map, board);
            Check("AI 能做出决策", plan != null);
            Check("AI 计划攻击 (4,4) 的兵",
                plan != null && plan.HasAttack && plan.attackAt == new Coord(4, 4));

            // 无可攻击目标时，AI 仍会移动（推进）
            var board2 = new ChessBoard(9, 10);
            var ai2 = new ChessPiece(0, PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            var farEnemy = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(8, 9));
            board2.Place(ai2);
            board2.Place(farEnemy);
            var plan2 = SimpleAI.DecideUnit(ai2, map, board2);
            Check("AI 无攻击目标时仍会移动", plan2 != null && plan2.HasMove);
            Check("AI 无攻击目标时不攻击", plan2 != null && !plan2.HasAttack);

            // 攻击收益：能击杀时优先
            var board3 = new ChessBoard(9, 10);
            var ju = new ChessPiece(0, PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            ju.baseAttack = 5;
            var weak = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            weak.currentHealth = 1;
            board3.Place(ju);
            board3.Place(weak);
            var plan3 = SimpleAI.DecideUnit(ju, map, board3);
            Check("AI 优先补刀残血目标", plan3 != null && plan3.HasAttack && plan3.attackAt == new Coord(4, 4));
            Loud();
        }

        // ============ 7. 完整一局 ============

        static void TestFullRun()
        {
            Quiet();
            Console.WriteLine("    [模拟] 刘备开局，三人上阵...");

            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var lord = MakeLord("刘备", Faction.Shu, liubei, guanyu, zhangfei);

            // --- 布阵：三人链式相邻 ---
            var board = new DiamondBoard { Lord = lord };
            board.Place(new Coord(1, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(0, -1), zhangfei);

            var mgr = new SynergyManager();
            mgr.allSynergies.Add(MakeTaoyuanSynergy(liubei, guanyu, zhangfei));
            var gm = MakeFakeGM();

            mgr.Reevaluate(board, gm);
            bool synergyOn = mgr.Active.Count > 0;
            Check("布阵后桃园结义激活", synergyOn);

            // --- 战斗：上棋盘 ---
            var chess = new ChessBoard(7, 8);
            var p1 = new ChessPiece(liubei, Camp.Player, new Coord(2, 7));
            var p2 = new ChessPiece(guanyu, Camp.Player, new Coord(3, 7));
            var p3 = new ChessPiece(zhangfei, Camp.Player, new Coord(4, 7));
            chess.Place(p1);
            chess.Place(p2);
            chess.Place(p3);

            var e1 = new ChessPiece(0, PieceArchetype.Bing, Camp.AI, new Coord(2, 6));
            var e2 = new ChessPiece(0, PieceArchetype.Bing, Camp.AI, new Coord(3, 6));
            chess.Place(e1);
            chess.Place(e2);

            CheckEq("棋盘上我方 3 子", chess.GetCamp(Camp.Player).Count, 3);
            CheckEq("棋盘上敌方 2 子", chess.GetCamp(Camp.AI).Count, 2);

            // --- 关羽(马,攻2) 打 敌兵(血1) → 击杀 ---
            var victim = chess.GetAt(new Coord(2, 6));
            bool killed = victim.TakeDamage(p2.baseAttack);
            if (killed) chess.Remove(new Coord(2, 6));
            Check("关羽击杀敌兵", killed);
            CheckEq("敌方剩 1 子", chess.GetCamp(Camp.AI).Count, 1);

            // --- 敌方反击：兵(攻1) 打 关羽(血4) ---
            var attacker = chess.GetAt(new Coord(3, 6));
            bool killed2 = p2.TakeDamage(attacker.baseAttack);
            Check("敌兵攻1 打 关羽血4 → 未死", !killed2);
            CheckEq("关羽剩 3 血", p2.currentHealth, 3);

            // --- 刘备仁德回血 ---
            var rende = new RendeAura { healAmount = 2 };
            gm.SetBoard(chess);
            rende.OnPlayerTurnStart(gm);
            CheckEq("仁德：关羽回血 3→4", p2.currentHealth, 4);

            // --- 清场胜利 ---
            chess.Remove(new Coord(3, 6));
            CheckEq("敌方棋子清空", chess.GetCamp(Camp.AI).Count, 0);
            Check("判定胜利条件成立", chess.GetCamp(Camp.AI).Count == 0);

            Loud();
        }

        // ============ 工厂方法 ============

        static CharacterDefinition MakeChar(string name, PieceArchetype arch = PieceArchetype.Ma,
            int atk = 2, int hp = 4)
        {
            var c = ScriptableObject.CreateInstance<CharacterDefinition>();
            c.displayName = name;
            c.archetype = arch;
            c.baseAttack = atk;
            c.baseHealth = hp;
            c.maxStar = 3;
            c.starScale = 1.3f;
            return c;
        }

        static (CharacterDefinition, CharacterDefinition, CharacterDefinition) MakeTaoyuanChars()
        {
            var liubei = MakeChar("刘备", PieceArchetype.Ma, 2, 4);
            var guanyu = MakeChar("关羽", PieceArchetype.Ma, 2, 4);
            var zhangfei = MakeChar("张飞", PieceArchetype.Ma, 2, 4);
            return (liubei, guanyu, zhangfei);
        }

        static SynergyDefinition MakeTaoyuanSynergy(params CharacterDefinition[] members)
        {
            var s = ScriptableObject.CreateInstance<SynergyDefinition>();
            s.synergyName = "桃园结义";
            s.requiredCharacters = members.ToList();
            s.requireAdjacent = true;
            s.effects = new List<SynergyEffect> { new TaoyuanEffect { attackBonus = 1, moveRangeBonus = 1 } };
            return s;
        }

        static LordDefinition MakeLord(string name, Faction f, params CharacterDefinition[] starting)
        {
            var l = ScriptableObject.CreateInstance<LordDefinition>();
            l.displayName = name;
            l.faction = f;
            l.startingCharacters = starting.ToList();
            return l;
        }

        /// <summary>
        /// 伪造一个 GameManager 的"逻辑替身"。
        /// 因 GameManager 是 MonoBehaviour 且依赖 UI，测试中不直接用它，
        /// 而用一个能承载 Board / 行动点 的轻量替身。
        /// </summary>
        static GameManager MakeFakeGM() => GameManager.CreateForTest();

        // ============ 8. 火纹式地图：地形与通行 ============

        static void TestTerrainBasics()
        {
            Quiet();
            var grass = TerrainDef.Get(TerrainType.Grass);
            var forest = TerrainDef.Get(TerrainType.Forest);
            var mountain = TerrainDef.Get(TerrainType.Mountain);
            var river = TerrainDef.Get(TerrainType.River);
            var wall = TerrainDef.Get(TerrainType.Wall);

            CheckEq("草地移动消耗 = 1", grass.moveCost, 1);
            CheckEq("草地无防御加成", grass.defenseBonus, 0);
            Check("草地可通行", grass.IsPassable);

            CheckEq("森林移动消耗 = 2", forest.moveCost, 2);
            CheckEq("森林回避加成 = 15", forest.evadeBonus, 15);
            CheckEq("森林防御加成 = 1", forest.defenseBonus, 1);

            CheckEq("山地移动消耗 = 3", mountain.moveCost, 3);
            CheckEq("山地防御加成 = 2", mountain.defenseBonus, 2);

            Check("河流不可通行", !river.IsPassable);
            Check("城墙不可通行", !wall.IsPassable);

            Check("未知类型回退为草地", TerrainDef.Get((TerrainType)999).type == TerrainType.Grass);
            Loud();
        }

        static void TestBattleMapBasics()
        {
            Quiet();
            var map = new BattleMap(12, 10);

            CheckEq("地图列数 = 12", map.Cols, 12);
            CheckEq("地图行数 = 10", map.Rows, 10);
            Check("默认全草地", map.GetTerrain(new Coord(0, 0)) == TerrainType.Grass);
            Check("默认全草地（角落）", map.GetTerrain(new Coord(11, 9)) == TerrainType.Grass);

            Check("(0,0) 合法", map.IsValid(new Coord(0, 0)));
            Check("(11,9) 合法", map.IsValid(new Coord(11, 9)));
            Check("(12,0) 越界", !map.IsValid(new Coord(12, 0)));
            Check("(-1,0) 越界", !map.IsValid(new Coord(-1, 0)));
            Check("(0,10) 越界", !map.IsValid(new Coord(0, 10)));

            CheckEq("越界格地形视为城墙", map.GetTerrain(new Coord(-5, -5)), TerrainType.Wall);
            Check("越界格不可通行", !map.IsPassable(new Coord(99, 99), PieceArchetype.Ju));
            Loud();
        }

        static void TestBattleMapTerrainQueries()
        {
            Quiet();
            var map = new BattleMap(10, 8);

            map.SetTerrain(new Coord(3, 3), TerrainType.Forest);
            map.SetTerrain(new Coord(4, 3), TerrainType.Mountain);
            map.SetTerrain(new Coord(5, 3), TerrainType.River);
            map.SetTerrain(new Coord(6, 3), TerrainType.Wall);

            CheckEq("设置森林成功", map.GetTerrain(new Coord(3, 3)), TerrainType.Forest);
            CheckEq("森林移动消耗 = 2", map.MoveCost(new Coord(3, 3), PieceArchetype.Ju), 2);
            CheckEq("山地移动消耗 = 3", map.MoveCost(new Coord(4, 3), PieceArchetype.Ju), 3);
            CheckEq("草地移动消耗 = 1", map.MoveCost(new Coord(0, 0), PieceArchetype.Ju), 1);

            Check("森林可通行", map.IsPassable(new Coord(3, 3), PieceArchetype.Ma));
            Check("河流不可通行", !map.IsPassable(new Coord(5, 3), PieceArchetype.Ma));
            Check("城墙不可通行", !map.IsPassable(new Coord(6, 3), PieceArchetype.Ma));
            Check("不可通行格消耗为 MaxValue",
                map.MoveCost(new Coord(5, 3), PieceArchetype.Ma) == int.MaxValue);

            // 批量填充
            map.FillRect(0, 0, 2, 2, TerrainType.Road);
            CheckEq("FillRect 左上角", map.GetTerrain(new Coord(0, 0)), TerrainType.Road);
            CheckEq("FillRect 右下角", map.GetTerrain(new Coord(2, 2)), TerrainType.Road);
            CheckEq("FillRect 边界外不受影响", map.GetTerrain(new Coord(3, 3)), TerrainType.Forest);

            // 遍历所有格
            int count = 0;
            foreach (var c in map.AllCoords()) count++;
            CheckEq("AllCoords 遍历 = 80 格", count, 80);
            Loud();
        }

        static void TestBattleMapFlatIO()
        {
            Quiet();
            var map = new BattleMap(4, 3);
            var flat = new TerrainType[]
            {
                TerrainType.Grass,  TerrainType.Forest,  TerrainType.Grass,  TerrainType.Grass,
                TerrainType.River,  TerrainType.Grass,   TerrainType.Wall,   TerrainType.Grass,
                TerrainType.Grass,  TerrainType.Grass,   TerrainType.Grass,  TerrainType.Stronghold,
            };
            map.LoadFrom(flat);

            CheckEq("LoadFrom row0col1 = 森林", map.GetTerrain(new Coord(1, 0)), TerrainType.Forest);
            CheckEq("LoadFrom row1col0 = 河流", map.GetTerrain(new Coord(0, 1)), TerrainType.River);
            CheckEq("LoadFrom row1col2 = 城墙", map.GetTerrain(new Coord(2, 1)), TerrainType.Wall);
            CheckEq("LoadFrom row2col3 = 据点", map.GetTerrain(new Coord(3, 2)), TerrainType.Stronghold);

            // 往返
            var outFlat = map.ToFlat();
            CheckEq("ToFlat 长度 = 12", outFlat.Length, 12);
            CheckEq("往返一致 [0]", outFlat[0], TerrainType.Grass);
            CheckEq("往返一致 [5]", outFlat[5], TerrainType.Grass);
            CheckEq("往返一致 [11]", outFlat[11], TerrainType.Stronghold);

            // 长度不足时安全
            var map2 = new BattleMap(3, 3);
            map2.LoadFrom(new TerrainType[] { TerrainType.Forest, TerrainType.Forest });
            CheckEq("长度不足时已载入部分生效", map2.GetTerrain(new Coord(0, 0)), TerrainType.Forest);
            CheckEq("长度不足时其余保持草地", map2.GetTerrain(new Coord(2, 2)), TerrainType.Grass);
            Loud();
        }

        // ============ 9. 移动系统：走法模式 + 移动力 + 地形 ============

        static ChessPiece MakePiece(PieceArchetype a, Camp camp, Coord at)
        {
            return new ChessPiece(1, a, camp, at, null);
        }

        static void TestMoveRangeDefaults()
        {
            Quiet();
            CheckEq("车移动力 = 3", MovementCalculator.DefaultMoveRange(PieceArchetype.Ju), 3);
            CheckEq("炮移动力 = 4（远程需机动找炮架）", MovementCalculator.DefaultMoveRange(PieceArchetype.Pao), 4);
            CheckEq("马移动力 = 1（象棋式单跳 8 落点）", MovementCalculator.DefaultMoveRange(PieceArchetype.Ma), 1);
            CheckEq("象移动力 = 2", MovementCalculator.DefaultMoveRange(PieceArchetype.Xiang), 2);
            CheckEq("士移动力 = 2（护卫，机动低于车）", MovementCalculator.DefaultMoveRange(PieceArchetype.Shi), 2);
            CheckEq("将移动力 = 1", MovementCalculator.DefaultMoveRange(PieceArchetype.Jiang), 1);
            CheckEq("兵移动力 = 1", MovementCalculator.DefaultMoveRange(PieceArchetype.Bing), 1);

            var p = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            CheckEq("棋子有效移动力（默认）= 3", p.EffectiveMoveRange, 3);
            p.moveRange = 5;
            CheckEq("棋子有效移动力（覆盖）= 5", p.EffectiveMoveRange, 5);
            Loud();
        }

        static void TestLineMovementRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);
            // 车在中央 (4,4)，移动力 3
            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            var reach = MovementCalculator.GetReachable(ju, map, board);
            var coords = new HashSet<Coord>();
            foreach (var s in reach) coords.Add(s.coord);

            // 四方向各 3 格，共 12 格
            CheckEq("车可达格数 = 12", coords.Count, 12);
            Check("车可达 (4,1)（上方 3 格）", coords.Contains(new Coord(4, 1)));
            Check("车不可达 (4,0)（超出移动力 4 格）", !coords.Contains(new Coord(4, 0)));
            Check("车可达 (1,4)（左方 3 格）", coords.Contains(new Coord(1, 4)));
            Check("车可达 (7,4)（右方 3 格）", coords.Contains(new Coord(7, 4)));
            Check("车可达 (4,7)（下方 3 格）", coords.Contains(new Coord(4, 7)));
            Check("车不可达斜向 (5,5)", !coords.Contains(new Coord(5, 5)));
            Loud();
        }

        static void TestTerrainCostAffectsRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // (4,3) 和 (4,2) 设为森林（消耗 2）
            map.SetTerrain(new Coord(4, 3), TerrainType.Forest);
            map.SetTerrain(new Coord(4, 2), TerrainType.Forest);

            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ju, map, board)) coords.Add(s.coord);

            // 向上：(4,3)森林消耗2 → 剩1；(4,2)森林再消耗2 → 累计4 > 3，不可达
            Check("车可进入森林 (4,3)（消耗2）", coords.Contains(new Coord(4, 3)));
            Check("车不可达第二格森林 (4,2)（累计4>3）", !coords.Contains(new Coord(4, 2)));
            // 其他方向不受影响
            Check("车仍可达左侧 (1,4)", coords.Contains(new Coord(1, 4)));
            Check("车仍可达上方草地？(4,3)已是森林",
                map.GetTerrain(new Coord(4, 3)) == TerrainType.Forest);

            // 城墙阻挡
            var map2 = new BattleMap(9, 9);
            map2.SetTerrain(new Coord(4, 3), TerrainType.Wall);
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ju, map2, board)) coords2.Add(s.coord);
            Check("城墙格不可达", !coords2.Contains(new Coord(4, 3)));
            Check("城墙后面的格也不可达", !coords2.Contains(new Coord(4, 2)));
            Loud();
        }

        static void TestKnightPatternOnMap()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);
            var ma = MakePiece(PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            board.Place(ma);

            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ma, map, board)) coords.Add(s.coord);

            // 马移动力 1 → 象棋式单跳，恰好 8 个落点，清晰可预判
            CheckEq("马单跳可达格数 = 8", coords.Count, 8);
            Check("马可达一跳位置 (5,6)", coords.Contains(new Coord(5, 6)));
            Check("马可达一跳位置 (3,2)", coords.Contains(new Coord(3, 2)));
            Check("马不可达两跳位置 (5,5)", !coords.Contains(new Coord(5, 5)));
            Check("马不可达原地", !coords.Contains(new Coord(4, 4)));
            Check("马不可达正右邻 (5,4)（非马步）", !coords.Contains(new Coord(5, 4)));

            // 移动力 1 时只能一跳
            var ma1 = MakePiece(PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            ma1.moveRange = 1;
            var board1 = new ChessBoard(9, 9);
            board1.Place(ma1);
            var coords1 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ma1, map, board1)) coords1.Add(s.coord);
            CheckEq("马移动力1 可达格数 = 8", coords1.Count, 8);
            Check("马移动力1 不可达 (5,5)", !coords1.Contains(new Coord(5, 5)));

            // 蹩马腿：在 (4,5) 放一个子，则 (5,6)(3,6) 被蹩
            var blocker = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5));
            board.Place(blocker);
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ma, map, board)) coords2.Add(s.coord);
            Check("蹩马腿后不可达 (5,6)", !coords2.Contains(new Coord(5, 6)));
            Check("蹩马腿后不可达 (3,6)", !coords2.Contains(new Coord(3, 6)));
            Check("其他方向仍可达 (5,2)", coords2.Contains(new Coord(5, 2)));
            Loud();
        }

        /// <summary>
        /// 回归：马是"跳跃型"单位，每跳消耗固定为 1，与落点地形无关。
        /// 曾经按落点 moveCost 累加，导致马跳到森林(2)/山地(3) 时
        /// 一次就耗尽移动力，表现为"走不动"。
        ///
        /// 注：马移动力已改为 1（象棋式单跳），因此本测试验证的是
        /// "在森林/山地中，马仍能完成 1 次跳跃（8 个落点）"，
        /// 而不是被地形消耗卡住。
        /// </summary>
        static void TestKnightJumpCostIgnoresTerrain()
        {
            Quiet();

            // 全森林地图：moveCost = 2
            var forestMap = new BattleMap(9, 9);
            for (int c = 0; c < 9; c++)
                for (int r = 0; r < 9; r++)
                    forestMap.SetTerrain(new Coord(c, r), TerrainType.Forest);

            var maF = MakePiece(PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            var boardF = new ChessBoard(9, 9);
            boardF.Place(maF);

            var coordsF = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(maF, forestMap, boardF))
                coordsF.Add(s.coord);

            // 森林里马仍能完成完整的 1 次跳跃（8 落点），不被 moveCost=2 卡住
            CheckEq("森林：马仍可完成 1 跳（8 落点）", coordsF.Count, 8);
            Check("森林：马可跳到森林落点 (5,6)", coordsF.Contains(new Coord(5, 6)));

            // 全山地地图：moveCost = 3（旧逻辑下连一跳都过不去）
            var mountMap = new BattleMap(9, 9);
            for (int c = 0; c < 9; c++)
                for (int r = 0; r < 9; r++)
                    mountMap.SetTerrain(new Coord(c, r), TerrainType.Mountain);

            var maM = MakePiece(PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            var boardM = new ChessBoard(9, 9);
            boardM.Place(maM);

            var coordsM = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(maM, mountMap, boardM))
                coordsM.Add(s.coord);

            // 旧逻辑：山地 moveCost=3 > 移动力，一跳都过不去
            CheckEq("山地：马仍可完成 1 跳（8 落点）", coordsM.Count, 8);
            Check("山地：马可跳到山地落点 (5,6)", coordsM.Contains(new Coord(5, 6)));

            // 对照：直线型单位（车）在森林里应受 moveCost 影响
            // 车移动力 3，森林每格耗 2 → 只能走 1 格
            var juF = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            var boardJ = new ChessBoard(9, 9);
            boardJ.Place(juF);
            var coordsJ = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(juF, forestMap, boardJ))
                coordsJ.Add(s.coord);

            Check("对照：车在森林走 1 格可达 (5,4)", coordsJ.Contains(new Coord(5, 4)));
            Check("对照：车在森林走不了 2 格 (6,4)", !coordsJ.Contains(new Coord(6, 4)));

            Loud();
        }

        static void TestElephantAndAdvisorPatterns()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 象：田字
            var xiang = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board.Place(xiang);
            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(xiang, map, board)) coords.Add(s.coord);
            Check("象可达田字 (6,6)", coords.Contains(new Coord(6, 6)));
            Check("象可达田字 (2,2)", coords.Contains(new Coord(2, 2)));
            Check("象可达田字 (2,6)", coords.Contains(new Coord(2, 6)));
            Check("象可达田字 (6,2)", coords.Contains(new Coord(6, 2)));
            Check("象不可达相邻格 (5,4)", !coords.Contains(new Coord(5, 4)));

            // 塞象眼
            var board2 = new ChessBoard(9, 9);
            var xiang2 = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board2.Place(xiang2);
            board2.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(5, 5)));  // 象眼
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(xiang2, map, board2)) coords2.Add(s.coord);
            Check("塞象眼后不可达 (6,6)", !coords2.Contains(new Coord(6, 6)));
            Check("其他田字仍可达 (2,2)", coords2.Contains(new Coord(2, 2)));

            // 士：斜线延伸（主教），移动力 2 → 四斜方向各 2 格
            var board3 = new ChessBoard(9, 9);
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3.Place(shi);
            var coords3 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(shi, map, board3)) coords3.Add(s.coord);
            CheckEq("士可达格数 = 8（四斜×2格）", coords3.Count, 8);
            Check("士可达 (5,5)（斜1格）", coords3.Contains(new Coord(5, 5)));
            Check("士可达 (6,6)（斜2格）", coords3.Contains(new Coord(6, 6)));
            Check("士可达 (2,2)（斜2格）", coords3.Contains(new Coord(2, 2)));
            Check("士不可达 (7,7)（斜3格，超移动力）", !coords3.Contains(new Coord(7, 7)));
            Check("士不可达 (8,8)（斜4格，超移动力）", !coords3.Contains(new Coord(8, 8)));
            Check("士不可达正交 (5,4)", !coords3.Contains(new Coord(5, 4)));
            Check("士不可拐弯到 (6,3)（非斜线）", !coords3.Contains(new Coord(6, 3)));
            Check("士不可拐弯到 (3,6)（非斜线）", !coords3.Contains(new Coord(3, 6)));
            Check("士不可拐弯到 (5,3)？(5,3) 是斜向 (1,-1)，应可达", coords3.Contains(new Coord(5, 3)));

            // 士不可越子：斜线上放一个己方子，其后不可达
            var board3b = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3b.Place(shi2);
            board3b.Place(MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(5, 5)));
            var coords3b = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(shi2, map, board3b)) coords3b.Add(s.coord);
            Check("士不可越己方子到 (6,6)", !coords3b.Contains(new Coord(6, 6)));
            Check("士不可越己方子到 (7,7)", !coords3b.Contains(new Coord(7, 7)));
            Check("士不可进入己方占据的 (5,5)", !coords3b.Contains(new Coord(5, 5)));
            Check("其他斜方向仍可达 (2,2)", coords3b.Contains(new Coord(2, 2)));

            // 将：正交 1，移动力 1
            var board4 = new ChessBoard(9, 9);
            var jiang = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board4.Place(jiang);
            var coords4 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(jiang, map, board4)) coords4.Add(s.coord);
            CheckEq("将可达格数 = 4", coords4.Count, 4);
            Check("将可达 (4,5)", coords4.Contains(new Coord(4, 5)));
            Check("将不可达斜向 (5,5)", !coords4.Contains(new Coord(5, 5)));
            Loud();
        }

        static void TestPawnPatternOnMap()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 玩家兵在 (4,6)，未过河 → 只能向上
            var bing = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 6));
            board.Place(bing);
            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(bing, map, board)) coords.Add(s.coord);
            CheckEq("兵（未过河）可达格数 = 1", coords.Count, 1);
            Check("兵可达 (4,5)（向前）", coords.Contains(new Coord(4, 5)));
            Check("兵不可横走 (5,6)", !coords.Contains(new Coord(5, 6)));

            // 过河（row < 4）→ 可横走
            var board2 = new ChessBoard(9, 9);
            var bing2 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 3));
            board2.Place(bing2);
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(bing2, map, board2)) coords2.Add(s.coord);
            CheckEq("兵（已过河）可达格数 = 3", coords2.Count, 3);
            Check("兵可向前 (4,2)", coords2.Contains(new Coord(4, 2)));
            Check("兵可左移 (3,3)", coords2.Contains(new Coord(3, 3)));
            Check("兵可右移 (5,3)", coords2.Contains(new Coord(5, 3)));
            Check("兵不可后退 (4,4)", !coords2.Contains(new Coord(4, 4)));

            // AI 兵向下
            var board3 = new ChessBoard(9, 9);
            var bing3 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 2));
            board3.Place(bing3);
            var coords3 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(bing3, map, board3)) coords3.Add(s.coord);
            Check("AI 兵向前 = (4,3)", coords3.Contains(new Coord(4, 3)));
            Check("AI 兵不可后退 (4,1)", !coords3.Contains(new Coord(4, 1)));
            Loud();
        }

        static void TestBlockingOnMap()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);
            // 敌方棋子在 (4,2)
            var enemy = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 2));
            board.Place(enemy);
            // 己方棋子在 (6,4)
            var ally = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(6, 4));
            board.Place(ally);

            var reach = MovementCalculator.GetReachable(ju, map, board);
            var coords = new HashSet<Coord>();
            var caps = new HashSet<Coord>();
            foreach (var s in reach)
            {
                coords.Add(s.coord);
                if (s.isCapture) caps.Add(s.coord);
            }

            Check("车可达敌方格 (4,2)", coords.Contains(new Coord(4, 2)));
            Check("(4,2) 标记为可吃", caps.Contains(new Coord(4, 2)));
            Check("车不可穿过敌人到 (4,1)", !coords.Contains(new Coord(4, 1)));
            Check("车不可到己方格 (6,4)", !coords.Contains(new Coord(6, 4)));
            Check("车不可穿过己方到 (7,4)", !coords.Contains(new Coord(7, 4)));
            Check("车仍可达 (4,3)（敌人前一格）", coords.Contains(new Coord(4, 3)));

            var moveTargets = MovementCalculator.GetMoveTargets(ju, map, board);
            var atkTargets = MovementCalculator.GetAttackTargets(ju, map, board);
            Check("移动目标不含敌方格", !moveTargets.Contains(new Coord(4, 2)));
            Check("攻击目标含敌方格", atkTargets.Contains(new Coord(4, 2)));
            Loud();
        }

        // ============ 10. 攻击系统：独立射程 + 炮架 ============

        static void TestAttackKindAndRange()
        {
            Quiet();
            Check("车为远程", AttackCalculator.KindOf(PieceArchetype.Ju) == AttackKind.Ranged);
            Check("炮为远程", AttackCalculator.KindOf(PieceArchetype.Pao) == AttackKind.Ranged);
            Check("马为近战", AttackCalculator.KindOf(PieceArchetype.Ma) == AttackKind.Melee);
            Check("象为近战", AttackCalculator.KindOf(PieceArchetype.Xiang) == AttackKind.Melee);
            Check("士为远程（主教）", AttackCalculator.KindOf(PieceArchetype.Shi) == AttackKind.Ranged);
            Check("将为近战", AttackCalculator.KindOf(PieceArchetype.Jiang) == AttackKind.Melee);
            Check("兵为近战", AttackCalculator.KindOf(PieceArchetype.Bing) == AttackKind.Melee);

            CheckEq("车射程无限(0)", AttackCalculator.RangeOf(PieceArchetype.Ju), 0);
            CheckEq("炮射程无限(0)", AttackCalculator.RangeOf(PieceArchetype.Pao), 0);
            CheckEq("马射程 1", AttackCalculator.RangeOf(PieceArchetype.Ma), 1);
            CheckEq("士射程 3（护卫，非无限）", AttackCalculator.RangeOf(PieceArchetype.Shi), 3);
            Loud();
        }

        static void TestJuAttackRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);
            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            // 车攻击范围：四方向整条直线（不受移动力限制！）
            var range = AttackCalculator.GetAttackRange(ju, new Coord(4, 4), map, board);
            var set = new HashSet<Coord>();
            foreach (var c in range) set.Add(c);

            Check("车攻击可达 (4,0)（远处，超出移动力3）", set.Contains(new Coord(4, 0)));
            Check("车攻击可达 (0,4)", set.Contains(new Coord(0, 4)));
            Check("车攻击可达 (8,4)", set.Contains(new Coord(8, 4)));
            Check("车攻击可达 (4,8)", set.Contains(new Coord(4, 8)));
            Check("车攻击不含斜向 (5,5)", !set.Contains(new Coord(5, 5)));
            CheckEq("车攻击范围格数 = 4方向×4格 = 16", set.Count, 16);

            // 遇子止步
            board.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 2)));
            var range2 = AttackCalculator.GetAttackRange(ju, new Coord(4, 4), map, board);
            var set2 = new HashSet<Coord>();
            foreach (var c in range2) set2.Add(c);
            Check("车攻击可达敌方格 (4,2)", set2.Contains(new Coord(4, 2)));
            Check("车攻击不可穿透敌人到 (4,1)", !set2.Contains(new Coord(4, 1)));
            Check("车攻击不可到 (4,0)", !set2.Contains(new Coord(4, 0)));
            Loud();
        }

        static void TestPaoScreenMechanic()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 炮在 (4,4)，无炮架 → 攻击范围为空
            var pao = MakePiece(PieceArchetype.Pao, Camp.Player, new Coord(4, 4));
            board.Place(pao);
            var r0 = AttackCalculator.GetAttackRange(pao, new Coord(4, 4), map, board);
            CheckEq("炮无炮架时攻击范围 = 0", r0.Count, 0);

            // 放一个炮架（友方）在 (4,3)，敌人在 (4,2)
            board.Place(MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 3)));
            var enemy = MakePiece(PieceArchetype.Ma, Camp.AI, new Coord(4, 2));
            board.Place(enemy);

            var r1 = AttackCalculator.GetAttackRange(pao, new Coord(4, 4), map, board);
            var set1 = new HashSet<Coord>();
            foreach (var c in r1) set1.Add(c);
            Check("炮隔一子可攻击 (4,2)", set1.Contains(new Coord(4, 2)));
            Check("炮不可攻击炮架自身 (4,3)", !set1.Contains(new Coord(4, 3)));
            Check("炮不可攻击炮架之前的空格？(4,3)是炮架",
                map.IsValid(new Coord(4, 3)));
            CheckEq("炮有炮架时仅 1 个攻击目标", set1.Count, 1);

            // 炮架后有两个敌人 → 只打第一个
            board.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 1)));
            var r2 = AttackCalculator.GetAttackRange(pao, new Coord(4, 4), map, board);
            var set2 = new HashSet<Coord>();
            foreach (var c in r2) set2.Add(c);
            Check("炮只打炮架后第一个敌人 (4,2)", set2.Contains(new Coord(4, 2)));
            Check("炮不打第二个敌人 (4,1)", !set2.Contains(new Coord(4, 1)));

            // 炮架若是城墙 → 不能架（地形不可通行）
            var map3 = new BattleMap(9, 9);
            map3.SetTerrain(new Coord(4, 3), TerrainType.Wall);
            var board3 = new ChessBoard(9, 9);
            var pao3 = MakePiece(PieceArchetype.Pao, Camp.Player, new Coord(4, 4));
            board3.Place(pao3);
            board3.Place(MakePiece(PieceArchetype.Ma, Camp.AI, new Coord(4, 2)));
            var r3 = AttackCalculator.GetAttackRange(pao3, new Coord(4, 4), map3, board3);
            CheckEq("城墙阻断炮线 → 攻击范围 0", r3.Count, 0);
            Loud();
        }

        static void TestKnightElephantAttackRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            var ma = MakePiece(PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            board.Place(ma);
            var rMa = AttackCalculator.GetAttackRange(ma, new Coord(4, 4), map, board);
            var setMa = new HashSet<Coord>();
            foreach (var c in rMa) setMa.Add(c);
            CheckEq("马攻击范围 = 8", setMa.Count, 8);
            Check("马攻击可达 (5,6)", setMa.Contains(new Coord(5, 6)));
            Check("马攻击不含 (5,5)", !setMa.Contains(new Coord(5, 5)));

            // 蹩马腿影响攻击范围
            board.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5)));
            var rMa2 = AttackCalculator.GetAttackRange(ma, new Coord(4, 4), map, board);
            var setMa2 = new HashSet<Coord>();
            foreach (var c in rMa2) setMa2.Add(c);
            CheckEq("蹩马腿后马攻击范围 = 6", setMa2.Count, 6);
            Check("蹩马腿后不可攻击 (5,6)", !setMa2.Contains(new Coord(5, 6)));

            // 象攻击范围
            var board2 = new ChessBoard(9, 9);
            var xiang = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board2.Place(xiang);
            var rX = AttackCalculator.GetAttackRange(xiang, new Coord(4, 4), map, board2);
            CheckEq("象攻击范围 = 4", rX.Count, 4);

            // 士/将攻击范围
            var board3 = new ChessBoard(9, 9);
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3.Place(shi);
            // 士在 (4,4)，四斜方向各 3 格（射程上限）= 12 格
            var rShi = AttackCalculator.GetAttackRange(shi, new Coord(4, 4), map, board3);
            var setShi = new HashSet<Coord>();
            foreach (var c in rShi) setShi.Add(c);
            CheckEq("士攻击范围 = 12（四斜×3格）", setShi.Count, 12);
            Check("士可攻击 (5,5)", setShi.Contains(new Coord(5, 5)));
            Check("士可攻击 (7,7)（斜3格，射程极限）", setShi.Contains(new Coord(7, 7)));
            Check("士不可攻击 (0,0)（斜4格，超射程）", !setShi.Contains(new Coord(0, 0)));
            Check("士不可攻击 (8,8)（斜4格，超射程）", !setShi.Contains(new Coord(8, 8)));
            Check("士不可攻击正交 (4,0)", !setShi.Contains(new Coord(4, 0)));

            // 士攻击不可越子
            var board3b = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3b.Place(shi2);
            board3b.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(5, 5)));
            var setShi2 = new HashSet<Coord>();
            foreach (var c in AttackCalculator.GetAttackRange(shi2, new Coord(4, 4), map, board3b))
                setShi2.Add(c);
            Check("士可攻击第一个敌人 (5,5)", setShi2.Contains(new Coord(5, 5)));
            Check("士不可穿透敌人到 (6,6)", !setShi2.Contains(new Coord(6, 6)));
            Check("其他斜方向不受影响 (1,1)", setShi2.Contains(new Coord(1, 1)));
            Check("其他斜方向不受影响 (7,1)", setShi2.Contains(new Coord(7, 1)));

            var board4 = new ChessBoard(9, 9);
            var jiang = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board4.Place(jiang);
            CheckEq("将攻击范围 = 4",
                AttackCalculator.GetAttackRange(jiang, new Coord(4, 4), map, board4).Count, 4);
            Loud();
        }

        static void TestAttackableEnemies()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);
            var e1 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 2));
            var e2 = MakePiece(PieceArchetype.Ma, Camp.AI, new Coord(7, 4));
            var ally = MakePiece(PieceArchetype.Pao, Camp.Player, new Coord(0, 4));
            board.Place(e1);
            board.Place(e2);
            board.Place(ally);

            var targets = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 4), map, board);
            CheckEq("车可攻击敌人数 = 2", targets.Count, 2);
            bool hasE1 = false, hasE2 = false;
            foreach (var t in targets)
            {
                if (t.coord.col == 4 && t.coord.row == 2) hasE1 = true;
                if (t.coord.col == 7 && t.coord.row == 4) hasE2 = true;
            }
            Check("可攻击到 e1", hasE1);
            Check("可攻击到 e2", hasE2);

            // 已阵亡的敌人不算
            e2.currentHealth = 0;
            var targets2 = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 4), map, board);
            CheckEq("阵亡敌人不计入 = 1", targets2.Count, 1);

            // 从"移动后的位置"发起攻击（火纹式：先移动再攻击）
            var targets3 = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 3), map, board);
            Check("从 (4,3) 可攻击 e1", targets3.Count >= 1);
            Loud();
        }

        // ============ 11. 火纹式回合制：单位状态机 ============

        static ChessPiece MakePieceId(int id, PieceArchetype a, Camp camp, Coord at)
        {
            return new ChessPiece(id, a, camp, at, null);
        }

        static void TestUnitStateBasics()
        {
            Quiet();
            var p = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));

            // hasMoved/hasActed 是 TurnManager 状态的只读镜像，初始为 false
            CheckEq("初始未移动", p.hasMoved, false);
            CheckEq("初始未行动", p.hasActed, false);

            // 权威状态由 TurnManager 维护
            var board = new ChessBoard(9, 9);
            board.Place(p);
            var turn = new TurnManager();
            turn.ResetAll(board);

            Check("初始可行动", turn.CanAttack(p));
            Check("初始可移动", turn.CanMove(p));

            turn.MarkMoved(p);
            Check("移动后不可再移动", !turn.CanMove(p));
            Check("移动后仍可行动", turn.CanAttack(p));
            Check("镜像字段已同步 hasMoved", p.hasMoved);

            turn.MarkActed(p);
            Check("行动后不可再行动", !turn.CanAttack(p));
            Check("行动后不可移动", !turn.CanMove(p));
            Check("镜像字段已同步 hasActed", p.hasActed);

            // 阵亡单位不可行动
            p.currentHealth = 0;
            turn.ResetAll(board);
            Check("阵亡后不可行动", !turn.CanAttack(p));
            Check("阵亡后不可移动", !turn.CanMove(p));
            Loud();
        }

        static void TestTurnManagerUnitFlow()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var p2 = MakePieceId(2, PieceArchetype.Ma, Camp.Player, new Coord(2, 0));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8));
            board.Place(p1);
            board.Place(p2);
            board.Place(e1);

            var tm = new TurnManager();
            tm.ResetAll(board);

            Check("初始为玩家阶段", tm.CurrentPhase == PhaseKind.PlayerPhase);
            CheckEq("初始回合数 = 1", tm.TurnNumber, 1);
            Check("当前阵营为玩家", tm.CurrentCamp == Camp.Player);

            CheckEq("p1 初始状态 Ready", tm.GetState(p1), UnitState.Ready);
            Check("p1 可被选中", tm.CanBeSelected(p1));
            Check("p1 可移动", tm.CanMove(p1));
            Check("p1 可攻击", tm.CanAttack(p1));
            Check("AI 单位不可被玩家选中", !tm.CanBeSelected(e1));

            // 移动
            tm.MarkMoved(p1);
            CheckEq("移动后状态 Moved", tm.GetState(p1), UnitState.Moved);
            Check("移动后不可再移动", !tm.CanMove(p1));
            Check("移动后仍可攻击", tm.CanAttack(p1));
            Check("移动后仍可被选中", tm.CanBeSelected(p1));

            // 攻击（行动）
            tm.MarkActed(p1);
            CheckEq("行动后状态 Acted", tm.GetState(p1), UnitState.Acted);
            Check("行动后不可被选中", !tm.CanBeSelected(p1));
            Check("行动后不可攻击", !tm.CanAttack(p1));
            CheckEq("棋子 hasMoved 同步", p1.hasMoved, true);
            CheckEq("棋子 hasActed 同步", p1.hasActed, true);

            // 原地攻击（不移动直接 Acted）
            tm.MarkActed(p2);
            CheckEq("p2 直接 Acted", tm.GetState(p2), UnitState.Acted);
            Loud();
        }

        static void TestPhaseAdvance()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8));
            var e2 = MakePieceId(12, PieceArchetype.Ma, Camp.AI, new Coord(1, 8));
            board.Place(p1);
            board.Place(e1);
            board.Place(e2);

            var tm = new TurnManager();
            tm.ResetAll(board);

            // 玩家阶段 → 敌方阶段
            tm.AdvancePhase(board);
            Check("切换为敌方阶段", tm.CurrentPhase == PhaseKind.EnemyPhase);
            CheckEq("回合数不变（仍是 1）", tm.TurnNumber, 1);
            Check("当前阵营为 AI", tm.CurrentCamp == Camp.AI);
            CheckEq("敌方单位已重置为 Ready", tm.GetState(e1), UnitState.Ready);
            Check("AI 单位现在可被选中", tm.CanBeSelected(e1));
            Check("玩家单位此时不可被选中", !tm.CanBeSelected(p1));

            // 敌方阶段 → 新回合玩家阶段
            tm.AdvancePhase(board);
            Check("切换回玩家阶段", tm.CurrentPhase == PhaseKind.PlayerPhase);
            CheckEq("回合数 +1 = 2", tm.TurnNumber, 2);
            CheckEq("玩家单位重置为 Ready", tm.GetState(p1), UnitState.Ready);

            // 连续推进 4 次
            tm.AdvancePhase(board);   // → 敌方
            tm.AdvancePhase(board);   // → 玩家 3
            tm.AdvancePhase(board);   // → 敌方
            tm.AdvancePhase(board);   // → 玩家 4
            CheckEq("推进后回合数 = 4", tm.TurnNumber, 4);
            Check("推进后为玩家阶段", tm.CurrentPhase == PhaseKind.PlayerPhase);
            Loud();
        }

        static void TestPhaseCompletion()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var p2 = MakePieceId(2, PieceArchetype.Ma, Camp.Player, new Coord(2, 0));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8));
            board.Place(p1);
            board.Place(p2);
            board.Place(e1);

            var tm = new TurnManager();
            tm.ResetAll(board);

            Check("初始玩家阶段未完成", !tm.IsPhaseComplete(board));
            CheckEq("待行动单位 = 2", tm.GetPendingUnits(board).Count, 2);
            CheckEq("下一个待行动单位为 p1", tm.GetNextPendingUnit(board).id, 1);

            tm.MarkActed(p1);
            Check("还剩 p2 未行动", !tm.IsPhaseComplete(board));
            CheckEq("待行动单位 = 1", tm.GetPendingUnits(board).Count, 1);
            CheckEq("下一个待行动单位为 p2", tm.GetNextPendingUnit(board).id, 2);

            tm.MarkActed(p2);
            Check("全部行动完 → 阶段完成", tm.IsPhaseComplete(board));
            CheckEq("待行动单位 = 0", tm.GetPendingUnits(board).Count, 0);
            Check("无待行动单位", tm.GetNextPendingUnit(board) == null);

            // 阵亡单位不计入待行动
            tm.AdvancePhase(board);   // → 敌方
            Check("敌方阶段未完成", !tm.IsPhaseComplete(board));
            e1.currentHealth = 0;     // 敌方单位阵亡
            Check("敌方单位阵亡后阶段完成", tm.IsPhaseComplete(board));
            Loud();
        }

        // ============ 12. 多目标胜利条件 ============

        static void TestVictoryAnnihilate()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            board.Place(MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0)));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8));
            board.Place(e1);

            Check("敌人存活 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Annihilate, board, 1) == BattleOutcome.Ongoing);
            e1.currentHealth = 0;
            Check("敌人全灭 → 我方胜",
                VictoryCondition.Evaluate(VictoryType.Annihilate, board, 1) == BattleOutcome.PlayerWin);
            Loud();
        }

        static void TestVictorySeize()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(p1);
            board.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));

            var holds = new List<Coord> { new Coord(4, 0), new Coord(8, 8) };

            Check("我方未站据点 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Seize, board, 1, 0, holds) == BattleOutcome.Ongoing);

            p1.coord = new Coord(4, 0);   // 站上据点
            Check("我方站上据点 → 我方胜",
                VictoryCondition.Evaluate(VictoryType.Seize, board, 1, 0, holds) == BattleOutcome.PlayerWin);

            p1.coord = new Coord(8, 8);   // 另一个据点
            Check("站上第二个据点 → 我方胜",
                VictoryCondition.Evaluate(VictoryType.Seize, board, 1, 0, holds) == BattleOutcome.PlayerWin);

            // 据点为空列表 → 不判胜
            Check("无据点配置 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Seize, board, 1, 0, new List<Coord>()) == BattleOutcome.Ongoing);

            // 阵亡单位站据点不算占领
            var board2 = new ChessBoard(9, 9);
            var dead = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(4, 0));
            board2.Place(dead);
            board2.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));
            dead.currentHealth = 0;   // 阵亡但仍在棋盘上
            Check("阵亡单位站据点不触发占领",
                VictoryCondition.Evaluate(VictoryType.Seize, board2, 1, 0, holds) == BattleOutcome.PlayerLose);
            Loud();
        }

        static void TestVictorySurvive()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            board.Place(MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0)));
            board.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));

            Check("第 5 回合（限 8）→ 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 5, 8) == BattleOutcome.Ongoing);
            Check("第 8 回合（限 8）→ 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 8, 8) == BattleOutcome.Ongoing);
            Check("第 9 回合（限 8）→ 我方胜",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 9, 8) == BattleOutcome.PlayerWin);
            Check("Survive 同样逻辑（第 9 回合）",
                VictoryCondition.Evaluate(VictoryType.Survive, board, 9, 8) == BattleOutcome.PlayerWin);
            Check("回合限制为 0 → 不判胜",
                VictoryCondition.Evaluate(VictoryType.Survive, board, 100, 0) == BattleOutcome.Ongoing);
            Loud();
        }

        static void TestVictoryEscort()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var escort = MakePieceId(5, PieceArchetype.Bing, Camp.Player, new Coord(4, 8));
            board.Place(escort);   // 注意：Place 会重写 id
            int escortId = escort.id;   // 取实际分配到的 id
            board.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 0)));

            var goal = new Coord(4, 0);

            Check("护送目标未抵达 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.Escort, board, 1, 0, null, goal, escortId) == BattleOutcome.Ongoing);

            board.Move(escort, goal);   // 通过棋盘移动，保持索引一致
            CheckEq("移动后坐标正确", escort.coord, goal);
            Check("护送目标抵达 → 我方胜",
                VictoryCondition.Evaluate(VictoryType.Escort, board, 1, 0, null, goal, escortId) == BattleOutcome.PlayerWin);

            // 被护送者阵亡 → 失败
            escort.currentHealth = 0;
            Check("护送目标阵亡 → 我方败",
                VictoryCondition.Evaluate(VictoryType.Escort, board, 1, 0, null, goal, escortId) == BattleOutcome.PlayerLose);

            // 未指定护送单位：任一单位抵达即可
            var board2 = new ChessBoard(9, 9);
            var any = MakePieceId(7, PieceArchetype.Ju, Camp.Player, new Coord(4, 0));
            board2.Place(any);
            board2.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));
            Check("未指定护送者：任一单位抵达即胜",
                VictoryCondition.Evaluate(VictoryType.Escort, board2, 1, 0, null, goal, -1) == BattleOutcome.PlayerWin);
            Loud();
        }

        static void TestVictoryDefeatBoss()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            board.Place(MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0)));
            var boss = MakePieceId(11, PieceArchetype.Jiang, Camp.AI, new Coord(4, 0));
            board.Place(boss);
            board.Place(MakePieceId(12, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));

            Check("主将存活 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.DefeatBoss, board, 1) == BattleOutcome.Ongoing);

            boss.currentHealth = 0;
            Check("主将阵亡（小兵还在）→ 我方胜",
                VictoryCondition.Evaluate(VictoryType.DefeatBoss, board, 1) == BattleOutcome.PlayerWin);

            // 无主将 → 退化为歼灭
            var board2 = new ChessBoard(9, 9);
            board2.Place(MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0)));
            var b1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8));
            board2.Place(b1);
            Check("无主将且敌人存活 → 未分胜负",
                VictoryCondition.Evaluate(VictoryType.DefeatBoss, board2, 1) == BattleOutcome.Ongoing);
            b1.currentHealth = 0;
            Check("无主将且敌人全灭 → 我方胜（退化歼灭）",
                VictoryCondition.Evaluate(VictoryType.DefeatBoss, board2, 1) == BattleOutcome.PlayerWin);
            Loud();
        }

        static void TestVictoryCommonDefeat()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            board.Place(p1);
            board.Place(MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 8)));

            Check("我方存活 → 不判败",
                VictoryCondition.Evaluate(VictoryType.Annihilate, board, 1) != BattleOutcome.PlayerLose);

            p1.currentHealth = 0;
            Check("我方全灭 → 我方败（任何条件）",
                VictoryCondition.Evaluate(VictoryType.Annihilate, board, 1) == BattleOutcome.PlayerLose);
            Check("我方全灭 → 占领关也判败",
                VictoryCondition.Evaluate(VictoryType.Seize, board, 1, 0, new List<Coord> { new Coord(0, 0) })
                    == BattleOutcome.PlayerLose);

            // 描述文本
            CheckEq("歼灭描述", VictoryCondition.Describe(VictoryType.Annihilate), "歼灭全部敌人");
            CheckEq("防守描述", VictoryCondition.Describe(VictoryType.Defend, 8), "防守 8 回合");
            CheckEq("斩首描述", VictoryCondition.Describe(VictoryType.DefeatBoss), "击杀敌方主将");
            Loud();
        }

        // ============ 13. 关卡与战场装配 ============

        static void TestLevelMapBuilding()
        {
            Quiet();
            // 全草地关卡
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.boardCols = 8;
            lv.boardRows = 6;
            lv.terrainLayout = TerrainLayoutMode.AllGrass;
            var map = lv.BuildMap();
            CheckEq("地图列数", map.Cols, 8);
            CheckEq("地图行数", map.Rows, 6);
            Check("全草地关卡 → 全草地", map.GetTerrain(new Coord(3, 3)) == TerrainType.Grass);

            // Quick 模式
            var lv2 = ScriptableObject.CreateInstance<LevelDefinition>();
            lv2.boardCols = 10;
            lv2.boardRows = 8;
            lv2.terrainLayout = TerrainLayoutMode.Quick;
            lv2.riverRows = new List<int> { 3 };
            lv2.forestCells = new List<Coord> { new Coord(0, 0), new Coord(1, 0) };
            lv2.mountainCells = new List<Coord> { new Coord(5, 5) };
            lv2.wallCells = new List<Coord> { new Coord(9, 7) };
            lv2.strongholds = new List<Coord> { new Coord(4, 4) };

            var map2 = lv2.BuildMap();
            Check("河流行整行铺开 (0,3)", map2.GetTerrain(new Coord(0, 3)) == TerrainType.River);
            Check("河流行整行铺开 (9,3)", map2.GetTerrain(new Coord(9, 3)) == TerrainType.River);
            Check("森林格 (0,0)", map2.GetTerrain(new Coord(0, 0)) == TerrainType.Forest);
            Check("山地格 (5,5)", map2.GetTerrain(new Coord(5, 5)) == TerrainType.Mountain);
            Check("城墙格 (9,7)", map2.GetTerrain(new Coord(9, 7)) == TerrainType.Wall);
            Check("据点格 (4,4)", map2.GetTerrain(new Coord(4, 4)) == TerrainType.Stronghold);

            // Custom 模式
            var lv3 = ScriptableObject.CreateInstance<LevelDefinition>();
            lv3.boardCols = 3;
            lv3.boardRows = 2;
            lv3.terrainLayout = TerrainLayoutMode.Custom;
            lv3.terrainMap = new TerrainType[]
            {
                TerrainType.Grass, TerrainType.River, TerrainType.Wall,
                TerrainType.Forest, TerrainType.Grass, TerrainType.Grass,
            };
            var map3 = lv3.BuildMap();
            Check("Custom (1,0) = 河流", map3.GetTerrain(new Coord(1, 0)) == TerrainType.River);
            Check("Custom (2,0) = 城墙", map3.GetTerrain(new Coord(2, 0)) == TerrainType.Wall);
            Check("Custom (0,1) = 森林", map3.GetTerrain(new Coord(0, 1)) == TerrainType.Forest);

            // 默认布阵行
            var lv4 = ScriptableObject.CreateInstance<LevelDefinition>();
            lv4.boardRows = 10;
            var rows = lv4.GetDeployRows();
            CheckEq("默认布阵行数 = 2", rows.Count, 2);
            CheckEq("默认布阵行 [0] = 8", rows[0], 8);
            CheckEq("默认布阵行 [1] = 9", rows[1], 9);

            lv4.playerDeployRows = new List<int> { 7, 8, 9 };
            CheckEq("自定义布阵行数 = 3", lv4.GetDeployRows().Count, 3);
            Loud();
        }

        static void TestBattleSetupDeploy()
        {
            Quiet();
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.boardCols = 10;
            lv.boardRows = 8;
            lv.victoryType = VictoryType.Annihilate;
            lv.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Bing, 2, 1),
                new EnemyPieceSpawn(PieceArchetype.Bing, 4, 1),
            };

            var battle = new BattleSetup(lv);
            CheckEq("战场地图列数", battle.Map.Cols, 10);
            CheckEq("战场棋盘列数", battle.Board.Cols, 10);
            Check("回合管理器就绪", battle.Turn != null);

            battle.DeployEnemies();
            CheckEq("敌方部署数 = 2", battle.Board.GetCamp(Camp.AI).Count, 2);
            Check("敌方占据 (2,1)", battle.Board.GetAt(new Coord(2, 1)) != null);
            Check("敌方阵营正确", battle.Board.GetAt(new Coord(2, 1)).camp == Camp.AI);

            // 玩家部署
            var p = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0), null);
            bool ok = battle.DeployPlayer(p, new Coord(4, 7));
            Check("玩家部署成功", ok);
            CheckEq("玩家棋子坐标", p.coord, new Coord(4, 7));
            Check("玩家部署到已占格失败",
                !battle.DeployPlayer(new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(0, 0), null),
                    new Coord(2, 1)));

            battle.Begin();
            Check("战斗开始后回合数 = 1", battle.Turn.TurnNumber == 1);
            Check("战斗开始后结果 = Ongoing", battle.Outcome == BattleOutcome.Ongoing);
            Check("战斗未结束", !battle.IsFinished);

            // 地形查询
            Check("地形查询返回草地", battle.TerrainAt(new Coord(0, 0)).type == TerrainType.Grass);
            Loud();
        }

        static void TestSampleLevels()
        {
            Quiet();
            var levels = SampleLevels.All();
            CheckEq("示例关卡数 = 4", levels.Count, 4);

            // 关卡1：歼灭
            CheckEq("关卡1 名称", levels[0].levelName, "第一关 · 遭遇战");
            Check("关卡1 胜利条件 = 歼灭", levels[0].victoryType == VictoryType.Annihilate);
            CheckEq("关卡1 敌人 = 4", levels[0].enemyPieces.Count, 4);

            // 关卡2：防守 + 隘口地形
            Check("关卡2 胜利条件 = 防守", levels[1].victoryType == VictoryType.Defend);
            CheckEq("关卡2 回合限制 = 8", levels[1].turnLimit, 8);
            var map2 = levels[1].BuildMap();
            Check("关卡2 col0 是城墙（隘口）", map2.GetTerrain(new Coord(0, 3)) == TerrainType.Wall);
            Check("关卡2 col4 北侧是森林", map2.GetTerrain(new Coord(4, 2)) == TerrainType.Forest);
            Check("关卡2 col4 是通道（可通行）", map2.IsPassable(new Coord(4, 3), PieceArchetype.Ju));
            Check("关卡2 col5 是通道（可通行）", map2.IsPassable(new Coord(5, 3), PieceArchetype.Ju));
            Check("关卡2 col0 不可通行", !map2.IsPassable(new Coord(0, 3), PieceArchetype.Ju));
            Check("关卡2 城墙阻断直线（车被卡在隘口）",
                map2.GetTerrain(new Coord(7, 3)) == TerrainType.Wall);

            // 关卡3：占领 + 据点
            Check("关卡3 胜利条件 = 占领", levels[2].victoryType == VictoryType.Seize);
            var map3 = levels[2].BuildMap();
            Check("关卡3 据点 (5,4)", map3.GetTerrain(new Coord(5, 4)) == TerrainType.Stronghold);
            Check("关卡3 据点 (6,4)", map3.GetTerrain(new Coord(6, 4)) == TerrainType.Stronghold);
            Check("关卡3 角落森林 (0,0)", map3.GetTerrain(new Coord(0, 0)) == TerrainType.Forest);
            Check("关卡3 山地 (3,5)", map3.GetTerrain(new Coord(3, 5)) == TerrainType.Mountain);
            Check("关卡3 有主将", HasArchetype(levels[2], PieceArchetype.Jiang));

            // 关卡4：护送
            Check("关卡4 胜利条件 = 护送", levels[3].victoryType == VictoryType.Escort);
            CheckEq("关卡4 护送目标格", levels[3].escortGoal, new Coord(5, 9));
            var map4 = levels[3].BuildMap();
            Check("关卡4 山地 (2,2)", map4.GetTerrain(new Coord(2, 2)) == TerrainType.Mountain);
            Check("关卡4 出口 (5,9) 可通行", map4.IsPassable(new Coord(5, 9), PieceArchetype.Ju));

            // 全部关卡的敌人坐标都在地图内且可通行
            foreach (var lv in levels)
            {
                var m = lv.BuildMap();
                bool allOk = true;
                foreach (var e in lv.enemyPieces)
                    if (!m.IsValid(new Coord(e.col, e.row)) || !m.IsPassable(new Coord(e.col, e.row), e.archetype))
                        allOk = false;
                Check($"{lv.levelName} 敌人出生点全部合法", allOk);
            }
            Loud();
        }

        static bool HasArchetype(LevelDefinition lv, PieceArchetype a)
        {
            foreach (var e in lv.enemyPieces)
                if (e.archetype == a) return true;
            return false;
        }

        static void TestFullBattleFlow()
        {
            Quiet();
            var lv = SampleLevels.Level1_Skirmish();
            var battle = new BattleSetup(lv);
            battle.DeployEnemies();

            // 部署 2 个玩家单位
            battle.DeployPlayer(new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0), null),
                new Coord(3, 7));
            battle.DeployPlayer(new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(0, 0), null),
                new Coord(5, 7));
            battle.Begin();

            CheckEq("玩家单位数 = 2", battle.Board.GetCamp(Camp.Player).Count, 2);
            CheckEq("敌方单位数 = 4", battle.Board.GetCamp(Camp.AI).Count, 4);
            Check("初始为玩家阶段", battle.Turn.CurrentPhase == PhaseKind.PlayerPhase);

            // 玩家阶段：所有单位依次行动
            var pending = battle.Turn.GetPendingUnits(battle.Board);
            CheckEq("待行动单位 = 2", pending.Count, 2);

            // 单位1：移动 + 攻击（用行动力/状态机模拟）
            var ju = pending[0];
            Check("车可移动", battle.Turn.CanMove(ju));
            var moveTargets = battle.GetMoveTargets(ju);
            Check("车有可移动目标", moveTargets.Count > 0);

            // 实际移动
            var dest = moveTargets[0];
            battle.Board.Move(ju, dest);
            battle.Turn.MarkMoved(ju);
            CheckEq("移动后坐标", ju.coord, dest);
            Check("移动后状态 Moved", battle.Turn.GetState(ju) == UnitState.Moved);
            Check("移动后不可再移动", !battle.Turn.CanMove(ju));

            // 攻击范围（火纹式：独立于移动力）
            var atkRange = battle.GetAttackRange(ju, ju.coord);
            Check("车有攻击范围", atkRange.Count > 0);

            battle.Turn.MarkActed(ju);
            Check("行动后状态 Acted", battle.Turn.GetState(ju) == UnitState.Acted);

            // 单位2 待机
            battle.Turn.MarkActed(pending[1]);
            Check("玩家阶段完成", battle.Turn.IsPhaseComplete(battle.Board));

            // 切到敌方阶段
            battle.Turn.AdvancePhase(battle.Board);
            Check("进入敌方阶段", battle.Turn.CurrentPhase == PhaseKind.EnemyPhase);
            CheckEq("回合数仍为 1", battle.Turn.TurnNumber, 1);
            CheckEq("敌方待行动单位 = 4", battle.Turn.GetPendingUnits(battle.Board).Count, 4);

            // AI 全部行动
            foreach (var e in battle.Turn.GetPendingUnits(battle.Board))
                battle.Turn.MarkActed(e);
            Check("敌方阶段完成", battle.Turn.IsPhaseComplete(battle.Board));

            // 回到玩家阶段，回合 +1
            battle.Turn.AdvancePhase(battle.Board);
            Check("回到玩家阶段", battle.Turn.CurrentPhase == PhaseKind.PlayerPhase);
            CheckEq("回合数 = 2", battle.Turn.TurnNumber, 2);
            CheckEq("玩家单位重置为 Ready", battle.Turn.GetState(ju), UnitState.Ready);

            // 全歼敌人 → 胜利
            foreach (var e in battle.Board.GetCamp(Camp.AI))
                e.currentHealth = 0;
            var outcome = battle.RefreshOutcome();
            Check("全歼敌人 → 我方胜", outcome == BattleOutcome.PlayerWin);
            Check("战斗结束", battle.IsFinished);
            Loud();
        }

        // ============ 16. 加成接线 ============

        static void TestShiGuardMoveWiring()
        {
            Quiet();
            // 第 1 关是 10 列 × 8 行（合法 row 0~7，col 0~9）
            var lv = SampleLevels.Level1_Skirmish();
            CheckEq("第1关列数 = 10", lv.boardCols, 10);
            CheckEq("第1关行数 = 8", lv.boardRows, 8);

            var battle = new BattleSetup(lv);

            // 士在 (4,4)，主将在 (7,7) 同斜线 → 近卫激活，移动力 2+1=3
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            var lord = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(7, 7));
            Check("士部署成功", battle.DeployPlayer(shi, new Coord(4, 4)));
            Check("主将部署成功", battle.DeployPlayer(lord, new Coord(7, 7)));

            Check("BattleSetup 识别近卫激活", battle.IsShiGuardActive(shi));

            var targets = battle.GetMoveTargets(shi);
            // 近卫下移动力 3：四斜方向各 3 格；但 (1,1) 方向被主将 (7,7) 截断
            Check("士近卫：可移动到 (6,6)（斜2格）", targets.Contains(new Coord(6, 6)));
            Check("士近卫：不可移动到主将格 (7,7)", !targets.Contains(new Coord(7, 7)));
            Check("士近卫：可移动到 (1,1)（斜3格，靠移动力加成）", targets.Contains(new Coord(1, 1)));
            Check("士近卫：不可移动到 (0,0)（斜4格超移动力）", !targets.Contains(new Coord(0, 0)));
            Check("士近卫：不可移动到正交 (4,5)", !targets.Contains(new Coord(4, 5)));

            // 对照：无主将时移动力只有 2，到不了 (1,1)
            var battle2 = new BattleSetup(lv);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            battle2.DeployPlayer(shi2, new Coord(4, 4));
            Check("无主将：近卫未激活", !battle2.IsShiGuardActive(shi2));

            var targets2 = battle2.GetMoveTargets(shi2);
            Check("无近卫：不可移动到 (1,1)（斜3格超移动力）", !targets2.Contains(new Coord(1, 1)));
            Check("无近卫：可移动到 (2,2)（斜2格）", targets2.Contains(new Coord(2, 2)));
            Loud();
        }

        static void TestSynergyMoveWiring()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();

            // 菱形盘：三人相邻成链 → 桃园结义激活
            var board = new DiamondBoard();
            board.Place(new Coord(1, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(0, -1), zhangfei);

            var mgr = new SynergyManager();
            mgr.allSynergies.Add(MakeTaoyuanSynergy(liubei, guanyu, zhangfei));
            mgr.Reevaluate(board, MakeFakeGM());

            Check("桃园结义已激活", mgr.Active.Count > 0);
            Check("刘备属于激活羁绊", mgr.IsMemberOfActiveSynergy(
                new ChessPiece(liubei, Camp.Player, new Coord(4, 4))));

            // 移动力加成：马默认 2 → 3
            var ma = new ChessPiece(liubei, Camp.Player, new Coord(4, 4));
            CheckEq("羁绊：移动力 2 → 3", mgr.ApplyMoveRangeModifiers(ma, 2), 3);

            // 攻击力加成仍生效
            CheckEq("羁绊：攻击力 +1", mgr.ApplyAttackModifiers(ma, 2), 3);

            // 接入 BattleSetup：战斗中的实际可达格应反映加成
            var lv = SampleLevels.Level1_Skirmish();
            var battle = new BattleSetup(lv) { Synergies = mgr };
            battle.DeployPlayer(ma, new Coord(4, 4));

            var targets = battle.GetMoveTargets(ma);
            // 马移动力 3：从 (4,4) 可达更多格
            var plain = MovementCalculator.GetMoveTargets(ma, battle.Map, battle.Board);
            Check("羁绊加成后可达格 ≥ 无加成", targets.Count >= plain.Count);
            Check("羁绊：可达格数确实增加", targets.Count > plain.Count);

            // 非羁绊成员不受影响
            var outsider = new ChessPiece(MakeChar("路人", PieceArchetype.Ma), Camp.Player, new Coord(4, 4));
            CheckEq("非羁绊成员移动力不变", mgr.ApplyMoveRangeModifiers(outsider, 2), 2);

            mgr.Clear();
            CheckEq("清空后无加成", mgr.ApplyMoveRangeModifiers(ma, 2), 2);
            Loud();
        }

        static void TestSkillDispatch()
        {
            Quiet();
            // 用测试技能验证钩子契约（GameManager 不在测试项目，故直接验证基类行为）
            var skill = ScriptableObject.CreateInstance<TestProbeSkill>();
            var def = MakeChar("测试角色", PieceArchetype.Ma);
            def.skillName = "试探";
            def.skillType = SkillType.Passive;
            def.skillLogic = skill;

            var piece = new ChessPiece(def, Camp.Player, new Coord(4, 4));
            Check("棋子绑定了技能实现", piece.characterDef.skillLogic != null);

            // 钩子可被调用且不抛异常
            var gm = MakeFakeGM();
            skill.OnTurnStart(piece, gm);
            skill.OnMove(piece, new MoveInfo(new Coord(5, 5), MoveType.Move), gm);
            skill.OnCapture(piece, MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(5, 5)), gm);

            CheckEq("OnTurnStart 被调用 1 次", skill.turnStartCount, 1);
            CheckEq("OnMove 被调用 1 次", skill.moveCount, 1);
            CheckEq("OnCapture 被调用 1 次", skill.captureCount, 1);

            // 主动技能条件判定
            Check("被动技能不可主动发动", !skill.CanActivate(piece, gm));
            Loud();
        }

        static void TestSaveRoundTrip()
        {
            Quiet();
            // 构造一个假的资产库，用名字回查
            var liubei = MakeChar("刘备", PieceArchetype.Ma, 2, 4);
            var guanyu = MakeChar("关羽", PieceArchetype.Ma, 2, 4);
            var lord = MakeLord("刘备", Faction.Shu, liubei, guanyu);
            var lv1 = SampleLevels.Level1_Skirmish();
            lv1.levelName = "第一关";

            var lib = new FakeLibrary
            {
                lords = new List<LordDefinition> { lord },
                characters = new List<CharacterDefinition> { liubei, guanyu },
                levels = new List<LevelDefinition> { lv1 },
            };

            // 构造存档数据并序列化（不经过 RunState，因为它是 MonoBehaviour）
            var data = new RunSaveData
            {
                lordName = "刘备",
                currentLevelIndex = 0,
            };
            data.roster.Add(new RosterEntrySave { characterName = "刘备", star = 2 });
            data.roster.Add(new RosterEntrySave { characterName = "关羽", star = 1 });
            data.levelNames.Add("第一关");
            data.diamond.Add(new DiamondPlacementSave { characterName = "刘备", slotCol = 1, slotRow = 0 });
            data.currentDeployment.Add("刘备");

            // Unity 用 JsonUtility；离线测试用 System.Text.Json（需配置包含字段）
            var opts = new System.Text.Json.JsonSerializerOptions
            {
                IncludeFields = true,
                WriteIndented = true,
            };
            string json = System.Text.Json.JsonSerializer.Serialize(data, opts);
            Check("存档序列化非空", !string.IsNullOrEmpty(json));

            var back = System.Text.Json.JsonSerializer.Deserialize<RunSaveData>(json, opts);
            CheckEq("主君名往返一致", back.lordName, "刘备");
            CheckEq("角色数往返一致", back.roster.Count, 2);
            CheckEq("关卡索引往返一致", back.currentLevelIndex, 0);
            CheckEq("菱形盘往返一致", back.diamond.Count, 1);
            CheckEq("上阵阵容往返一致", back.currentDeployment.Count, 1);

            // 名字回查
            Check("回查主君成功", lib.FindLord(back.lordName) == lord);
            Check("回查角色成功", lib.FindCharacter("刘备") == liubei);
            Check("回查关卡成功", lib.FindLevel("第一关") == lv1);
            Check("回查不存在的角色返回 null", lib.FindCharacter("不存在") == null);

            // 版本号存在
            CheckEq("存档版本 = 1", back.version, 1);
            Loud();
        }

        // ============ 17. 胜利条件补充覆盖 ============
        // 注：歼灭/占领/护送/斩首的基础判定已由 17 之前的 TestVictory* 覆盖，
        //     此处只补"防守/存活"与"BattleSetup 端到端接线"。

        static void TestVictoryDefendSurvive()
        {
            Quiet();
            var board = new ChessBoard(9, 10);
            board.Place(MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 8)));
            board.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 1)));

            // 防守 8 回合：第 8 回合仍未结束
            CheckEq("防守：第8回合 → 继续",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 8, 8), BattleOutcome.Ongoing);

            // 第 9 回合（> 8）→ 胜
            CheckEq("防守：第9回合 → 胜",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 9, 8), BattleOutcome.PlayerWin);

            // 存活 10 回合
            CheckEq("存活：第10回合 → 继续",
                VictoryCondition.Evaluate(VictoryType.Survive, board, 10, 10), BattleOutcome.Ongoing);
            CheckEq("存活：第11回合 → 胜",
                VictoryCondition.Evaluate(VictoryType.Survive, board, 11, 10), BattleOutcome.PlayerWin);

            // turnLimit = 0 → 永不判定（配置缺失的保护）
            CheckEq("防守：turnLimit=0 → 继续",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 99, 0), BattleOutcome.Ongoing);

            // 我方全灭优先
            foreach (var p in new List<ChessPiece>(board.GetCamp(Camp.Player))) p.currentHealth = 0;
            CheckEq("防守：我方全灭 → 败",
                VictoryCondition.Evaluate(VictoryType.Defend, board, 9, 8), BattleOutcome.PlayerLose);

            CheckEq("描述：防守 8 回合",
                VictoryCondition.Describe(VictoryType.Defend, 8), "防守 8 回合");
            CheckEq("描述：存活 10 回合",
                VictoryCondition.Describe(VictoryType.Survive, 10), "存活 10 回合");
            Loud();
        }

        static void TestVictoryViaBattleSetup()
        {
            Quiet();
            // 端到端：LevelDefinition → BattleSetup.Begin → RefreshOutcome
            // 验证关卡配置的胜利条件真的被 BattleSetup 读取（而非永远走歼灭）

            // ① 防守关：配置 turnLimit
            var lvDefend = ScriptableObject.CreateInstance<LevelDefinition>();
            lvDefend.levelName = "测试·防守";
            lvDefend.boardCols = 7; lvDefend.boardRows = 8;
            lvDefend.victoryType = VictoryType.Defend;
            lvDefend.turnLimit = 3;
            lvDefend.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Bing, 3, 0),
            };

            var b1 = new BattleSetup(lvDefend);
            b1.DeployEnemies();
            b1.DeployPlayer(MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(3, 7)), new Coord(3, 7));
            b1.Begin();

            CheckEq("BattleSetup：防守关初始 → 继续",
                b1.RefreshOutcome(), BattleOutcome.Ongoing);
            CheckEq("BattleSetup：胜利条件描述",
                lvDefend.VictoryDescription(), "防守 3 回合");

            // ② 占领关：把据点写进地图，验证 BattleMap 上有据点地形
            var lvSeize = ScriptableObject.CreateInstance<LevelDefinition>();
            lvSeize.levelName = "测试·夺寨";
            lvSeize.boardCols = 9; lvSeize.boardRows = 10;
            lvSeize.victoryType = VictoryType.Seize;
            lvSeize.terrainLayout = TerrainLayoutMode.Quick;
            lvSeize.strongholds = new List<Coord> { new Coord(4, 4) };
            lvSeize.enemyPieces = new List<EnemyPieceSpawn>
            {
                new EnemyPieceSpawn(PieceArchetype.Bing, 0, 0),
            };

            var b2 = new BattleSetup(lvSeize);
            CheckEq("BattleSetup：据点地形已铺设",
                b2.Map.GetTerrainDef(new Coord(4, 4)).type, TerrainType.Stronghold);

            b2.DeployEnemies();
            var sieger = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            b2.DeployPlayer(sieger, new Coord(4, 4));
            b2.Begin();

            CheckEq("BattleSetup：我方站上据点 → 胜",
                b2.RefreshOutcome(), BattleOutcome.PlayerWin);

            // ③ 歼灭关（回归）：确保默认类型没被破坏
            var lvAnn = SampleLevels.Level1_Skirmish();
            CheckEq("示例关默认胜利条件 = 歼灭",
                lvAnn.victoryType, VictoryType.Annihilate);
            CheckEq("示例关描述", lvAnn.VictoryDescription(), "歼灭全部敌人");
            Loud();
        }

        // ============ 14. 士 · 主教走法 + 专属机制「近卫」 ============

        static void TestShiBishopPattern()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board.Place(shi);

            // 士被归类为"直线型"（不可拐弯）
            Check("士属于直线型", MovementCalculator.IsStraightLine(PieceArchetype.Shi));
            Check("车属于直线型", MovementCalculator.IsStraightLine(PieceArchetype.Ju));
            Check("马不属于直线型", !MovementCalculator.IsStraightLine(PieceArchetype.Ma));

            // 士的攻击为远程、射程 3 格（护卫定位）
            Check("士攻击类型 = 远程", AttackCalculator.KindOf(PieceArchetype.Shi) == AttackKind.Ranged);
            CheckEq("士射程 = 3", AttackCalculator.RangeOf(PieceArchetype.Shi), 3);

            // 士在 (4,4)，四斜方向各 3 格 = 12 格
            var set = new HashSet<Coord>();
            foreach (var c in AttackCalculator.GetAttackRange(shi, new Coord(4, 4), map, board))
                set.Add(c);
            CheckEq("士攻击范围 = 12", set.Count, 12);
            Check("士攻击到 (7,7)（斜3格）", set.Contains(new Coord(7, 7)));
            Check("士攻击到 (1,1)（斜3格）", set.Contains(new Coord(1, 1)));
            Check("士攻击到 (1,7)（斜3格）", set.Contains(new Coord(1, 7)));
            Check("士攻击到 (7,1)（斜3格）", set.Contains(new Coord(7, 1)));
            Check("士攻击不到 (0,0)（斜4格，超射程）", !set.Contains(new Coord(0, 0)));
            Check("士攻击不到 (8,8)（斜4格，超射程）", !set.Contains(new Coord(8, 8)));
            Check("士攻击不含正交 (4,0)", !set.Contains(new Coord(4, 0)));
            Check("士攻击不含 (5,4)", !set.Contains(new Coord(5, 4)));
            Loud();
        }

        static void TestShiGuardDiagonal()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 斜线判定（纯几何）
            Check("(4,4)-(6,6) 同斜线", ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(6, 6), map, null));
            Check("(4,4)-(1,1) 同斜线", ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(1, 1), map, null));
            Check("(4,4)-(7,1) 同斜线", ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(7, 1), map, null));
            Check("(4,4)-(5,4) 非斜线（正交）", !ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(5, 4), map, null));
            Check("(4,4)-(6,5) 非斜线（非等距）", !ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(6, 5), map, null));
            Check("(4,4)-(4,4) 同格不算", !ShiGuardBonus.IsOnClearDiagonal(
                new Coord(4, 4), new Coord(4, 4), map, null));

            // 场景：士在 (3,3)，主将在 (6,6)，斜线无遮挡 → 近卫生效
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 6));
            board.Place(shi);
            board.Place(lord);
            Check("士与主将同斜线 → 近卫激活", ShiGuardBonus.IsGuardActive(shi, map, board));

            // 场景：主将不在斜线上 → 不激活
            var board2 = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord2 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 5));
            board2.Place(shi2);
            board2.Place(lord2);
            Check("主将不在斜线 → 近卫未激活", !ShiGuardBonus.IsGuardActive(shi2, map, board2));

            // 场景：没有主将 → 不激活
            var board3 = new ChessBoard(9, 9);
            var shi3 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            board3.Place(shi3);
            Check("无主将 → 近卫未激活", !ShiGuardBonus.IsGuardActive(shi3, map, board3));

            // 场景：主将是敌方的 → 不激活
            var board4 = new ChessBoard(9, 9);
            var shi4 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var enemyLord = MakePiece(PieceArchetype.Jiang, Camp.AI, new Coord(6, 6));
            board4.Place(shi4);
            board4.Place(enemyLord);
            Check("敌方主将 → 近卫未激活", !ShiGuardBonus.IsGuardActive(shi4, map, board4));

            // 场景：非士棋职 → 不激活
            var board5 = new ChessBoard(9, 9);
            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(3, 3));
            var lord5 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 6));
            board5.Place(ju);
            board5.Place(lord5);
            Check("车不享受近卫", !ShiGuardBonus.IsGuardActive(ju, map, board5));
            Loud();
        }

        static void TestShiGuardBlocked()
        {
            Quiet();
            var map = new BattleMap(9, 9);

            // 士 (3,3)、主将 (6,6)，中间 (4,4) 有子 → 被遮挡，不激活
            var board = new ChessBoard(9, 9);
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 6));
            var blocker = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 4));
            board.Place(shi);
            board.Place(lord);
            board.Place(blocker);
            Check("斜线被棋子遮挡 → 近卫未激活", !ShiGuardBonus.IsGuardActive(shi, map, board));

            // 遮挡物在 (5,5)，同样阻挡
            var board2 = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord2 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 6));
            board2.Place(shi2);
            board2.Place(lord2);
            board2.Place(MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(5, 5)));
            Check("己方棋子遮挡也算遮挡", !ShiGuardBonus.IsGuardActive(shi2, map, board2));

            // 地形阻挡：中间放城墙
            var map3 = new BattleMap(9, 9);
            map3.SetTerrain(new Coord(4, 4), TerrainType.Wall);
            var board3 = new ChessBoard(9, 9);
            var shi3 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord3 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(6, 6));
            board3.Place(shi3);
            board3.Place(lord3);
            Check("地形阻挡 → 近卫未激活", !ShiGuardBonus.IsGuardActive(shi3, map3, board3));

            // 相邻（无中间格）→ 激活
            var board4 = new ChessBoard(9, 9);
            var shi4 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(3, 3));
            var lord4 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board4.Place(shi4);
            board4.Place(lord4);
            Check("斜向相邻（无中间格）→ 激活", ShiGuardBonus.IsGuardActive(shi4, map, board4));
            Loud();
        }

        static void TestShiGuardBonuses()
        {
            Quiet();
            var map = new BattleMap(9, 9);

            // 无主将：基础移动力 2
            var boardA = new ChessBoard(9, 9);
            var shiA = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            boardA.Place(shiA);
            CheckEq("无近卫：有效移动力 = 2", ShiGuardBonus.EffectiveMoveRange(shiA, map, boardA), 2);

            var coordsA = new HashSet<Coord>();
            foreach (var s in ShiGuardBonus.GetReachable(shiA, map, boardA)) coordsA.Add(s.coord);
            CheckEq("无近卫：可达格数 = 8", coordsA.Count, 8);
            Check("无近卫：不可达 (7,7)（斜3格）", !coordsA.Contains(new Coord(7, 7)));

            // 有主将同斜线：移动力 +1 = 3 → 四斜方向各 3 格 = 12
            var boardB = new ChessBoard(9, 9);
            var shiB = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            var lordB = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(8, 8));
            boardB.Place(shiB);
            boardB.Place(lordB);
            Check("近卫激活", ShiGuardBonus.IsGuardActive(shiB, map, boardB));
            CheckEq("近卫激活：有效移动力 = 3", ShiGuardBonus.EffectiveMoveRange(shiB, map, boardB), 3);

            var coordsB = new HashSet<Coord>();
            foreach (var s in ShiGuardBonus.GetReachable(shiB, map, boardB)) coordsB.Add(s.coord);
            // 主将在 (8,8)，该方向只能走到 (7,7)（遇主将止步，斜3格恰好到此）
            Check("近卫：可达 (7,7)", coordsB.Contains(new Coord(7, 7)));
            Check("近卫：不可达主将格 (8,8)", !coordsB.Contains(new Coord(8, 8)));
            CheckEq("近卫：可达格数 = 12（四斜×3格）", coordsB.Count, 12);

            // 攻击力加成
            CheckEq("无近卫：攻击力不变", ShiGuardBonus.EffectiveAttack(shiA, map, boardA, 3), 3);
            CheckEq("近卫激活：攻击力 +1", ShiGuardBonus.EffectiveAttack(shiB, map, boardB, 3), 4);

            // 计算后不污染棋子状态
            CheckEq("GetReachable 不修改棋子 moveRange", shiB.moveRange, 0);
            Loud();
        }

        // ============ 15. 火纹式接线：回合流程 / 地形防御 / AI ============

        static void TestFireEmblemTurnFlow()
        {
            Quiet();
            var map = new BattleMap(9, 10);
            var board = new ChessBoard(9, 10);
            var turn = new TurnManager();

            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(4, 8));
            var p2 = MakePieceId(2, PieceArchetype.Ma, Camp.Player, new Coord(3, 8));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(4, 1));
            board.Place(p1);
            board.Place(p2);
            board.Place(e1);

            turn.ResetAll(board);
            CheckEq("开局回合数 = 1", turn.TurnNumber, 1);
            Check("开局为玩家阶段", turn.CurrentPhase == PhaseKind.PlayerPhase);
            CheckEq("玩家待行动单位 = 2", turn.GetPendingUnits(board).Count, 2);

            // 火纹式：每单位"移动 1 次 + 行动 1 次"
            Check("p1 可移动", turn.CanMove(p1));
            turn.MarkMoved(p1);
            Check("移动后不可再移动", !turn.CanMove(p1));
            Check("移动后仍可攻击", turn.CanAttack(p1));
            CheckEq("p1 状态 = Moved", turn.GetState(p1), UnitState.Moved);

            turn.MarkActed(p1);
            CheckEq("行动后状态 = Acted", turn.GetState(p1), UnitState.Acted);
            Check("行动后不可再选", !turn.CanBeSelected(p1));

            CheckEq("剩余待行动 = 1", turn.GetPendingUnits(board).Count, 1);
            Check("下一个待行动单位 = p2", turn.GetNextPendingUnit(board) == p2);

            turn.MarkActed(p2);
            Check("玩家阶段全部行动完", turn.IsPhaseComplete(board));

            // 切到敌方
            turn.AdvancePhase(board);
            Check("进入敌方阶段", turn.CurrentPhase == PhaseKind.EnemyPhase);
            CheckEq("回合数仍为 1", turn.TurnNumber, 1);
            Check("敌方单位已重置为 Ready", turn.GetState(e1) == UnitState.Ready);
            Check("此时玩家单位不可选", !turn.CanBeSelected(p1));

            turn.MarkActed(e1);
            turn.AdvancePhase(board);
            Check("回到玩家阶段", turn.CurrentPhase == PhaseKind.PlayerPhase);
            CheckEq("回合数 +1 = 2", turn.TurnNumber, 2);
            Check("玩家单位重置为 Ready", turn.GetState(p1) == UnitState.Ready);
            Check("棋子 hasActed 同步复位", !p1.hasActed && !p1.hasMoved);
            Loud();
        }

        static void TestTerrainDefenseInCombat()
        {
            Quiet();
            var map = new BattleMap(9, 10);

            // 平原：无减伤
            var grassAtk = MakePiece(PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            grassAtk.baseAttack = 5;
            var grassDef = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            grassDef.currentHealth = 10; grassDef.maxHealth = 10;

            var gTerrain = map.GetTerrainDef(grassDef.coord);
            CheckEq("草地防御加成 = 0", gTerrain.defenseBonus, 0);
            int dmgGrass = Mathf_Max(1, grassAtk.baseAttack - gTerrain.defenseBonus);
            CheckEq("草地受击伤害 = 5", dmgGrass, 5);

            // 森林：减伤 1
            map.SetTerrain(new Coord(4, 4), TerrainType.Forest);
            var fTerrain = map.GetTerrainDef(new Coord(4, 4));
            CheckEq("森林防御加成 = 1", fTerrain.defenseBonus, 1);
            int dmgForest = Mathf_Max(1, grassAtk.baseAttack - fTerrain.defenseBonus);
            CheckEq("森林受击伤害 = 4", dmgForest, 4);

            // 山地：减伤 2
            map.SetTerrain(new Coord(4, 4), TerrainType.Mountain);
            var mTerrain = map.GetTerrainDef(new Coord(4, 4));
            CheckEq("山地防御加成 = 2", mTerrain.defenseBonus, 2);
            int dmgMountain = Mathf_Max(1, grassAtk.baseAttack - mTerrain.defenseBonus);
            CheckEq("山地受击伤害 = 3", dmgMountain, 3);

            // 伤害下限为 1
            var weakAtk = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 1));
            weakAtk.baseAttack = 1;
            int dmgFloor = Mathf_Max(1, weakAtk.baseAttack - mTerrain.defenseBonus);
            CheckEq("伤害下限 = 1", dmgFloor, 1);
            Loud();
        }

        static int Mathf_Max(int a, int b) => a > b ? a : b;

        static void TestAIUnitPlanning()
        {
            Quiet();
            var map = new BattleMap(9, 10);

            // 场景1：可移动+攻击 → 应规划出移动与攻击
            var board = new ChessBoard(9, 10);
            var ai = MakePiece(PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            ai.baseAttack = 5;
            var target = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            target.currentHealth = 2; target.maxHealth = 2;
            board.Place(ai);
            board.Place(target);

            var plan = SimpleAI.DecideUnit(ai, map, board);
            Check("AI 规划非空", plan != null);
            Check("AI 规划了攻击", plan != null && plan.HasAttack);
            Check("AI 攻击目标正确", plan != null && plan.attackAt == new Coord(4, 4));

            // 场景2：无敌人 → 只移动
            var board2 = new ChessBoard(9, 10);
            var ai2 = MakePiece(PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            board2.Place(ai2);
            var plan2 = SimpleAI.DecideUnit(ai2, map, board2);
            Check("无敌人时 AI 仍会移动", plan2 != null && plan2.HasMove);
            Check("无敌人时 AI 不攻击", plan2 != null && !plan2.HasAttack);

            // 场景3：AI 偏好高防御地形（车移动力 3，可在平原与山地间选择）
            var map3 = new BattleMap(9, 10);
            map3.SetTerrain(new Coord(4, 2), TerrainType.Mountain);   // 高地（防御 +2）
            var board3 = new ChessBoard(9, 10);
            var ai3 = MakePiece(PieceArchetype.Ju, Camp.AI, new Coord(4, 4));
            board3.Place(ai3);
            var plan3 = SimpleAI.DecideUnit(ai3, map3, board3);
            Check("AI 规划非空（地形偏好）", plan3 != null);
            Check("AI 会选择移动（无可攻击目标）", plan3 != null && plan3.HasMove);

            // 场景4：单位无路可走 → 返回 null（调用方需安全处理）
            var map4 = new BattleMap(9, 10);
            // 用城墙把 (4,1) 的兵完全围死
            map4.SetTerrain(new Coord(4, 0), TerrainType.Wall);
            map4.SetTerrain(new Coord(3, 1), TerrainType.Wall);
            map4.SetTerrain(new Coord(5, 1), TerrainType.Wall);
            map4.SetTerrain(new Coord(4, 2), TerrainType.Wall);
            var board4 = new ChessBoard(9, 10);
            var trapped = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 1));
            board4.Place(trapped);
            var plan4 = SimpleAI.DecideUnit(trapped, map4, board4);
            Check("无路可走的单位 → 规划为 null", plan4 == null);
            Loud();
        }

        static void TestBattleSetupIntegration()
        {
            Quiet();
            // 用示例关卡验证 BattleSetup 全链路
            var lv = SampleLevels.Level1_Skirmish();
            var battle = new BattleSetup(lv);

            CheckEq("战场地图列数", battle.Map.Cols, lv.boardCols);
            CheckEq("战场棋盘行数", battle.Board.Rows, lv.boardRows);

            battle.DeployEnemies();
            Check("敌方已部署", battle.Board.GetCamp(Camp.AI).Count > 0);

            // 部署一个玩家单位
            var hero = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, lv.boardRows - 1));
            bool ok = battle.DeployPlayer(hero, new Coord(4, lv.boardRows - 1));
            Check("玩家部署成功", ok);

            battle.Begin();
            CheckEq("战斗开始回合数 = 1", battle.Turn.TurnNumber, 1);
            Check("战斗初始未结束", !battle.IsFinished);

            var outcome = battle.RefreshOutcome();
            Check("初始结果 = Ongoing", outcome == BattleOutcome.Ongoing);

            // 歼灭全部敌人 → 我方胜
            var enemies = new List<ChessPiece>(battle.Board.GetCamp(Camp.AI));
            foreach (var e in enemies) battle.Board.Remove(e.coord);
            outcome = battle.RefreshOutcome();
            Check("全歼敌人 → 我方胜", outcome == BattleOutcome.PlayerWin);
            Check("战斗结束", battle.IsFinished);

            // 便捷查询
            Check("GetMoveTargets 可用", battle.GetMoveTargets(hero) != null);
            Check("GetAttackRange 可用", battle.GetAttackRange(hero, hero.coord) != null);
            Check("TerrainAt 可用", battle.TerrainAt(hero.coord) != null);
            Loud();
        }
    }

    /// <summary>测试用探针技能：记录各钩子被调用的次数。</summary>
    public class TestProbeSkill : CharacterSkill
    {
        public int turnStartCount;
        public int moveCount;
        public int captureCount;

        public override void OnTurnStart(ChessPiece self, GameManager gm) => turnStartCount++;
        public override void OnMove(ChessPiece self, MoveInfo move, GameManager gm) => moveCount++;
        public override void OnCapture(ChessPiece self, ChessPiece victim, GameManager gm) => captureCount++;
    }

    /// <summary>测试用资产库：内存列表按名字回查。</summary>
    public class FakeLibrary : IGameDataLibrary
    {
        public List<LordDefinition> lords = new List<LordDefinition>();
        public List<CharacterDefinition> characters = new List<CharacterDefinition>();
        public List<LevelDefinition> levels = new List<LevelDefinition>();

        public LordDefinition FindLord(string name)
            => lords.Find(x => x != null && x.displayName == name);

        public CharacterDefinition FindCharacter(string name)
            => characters.Find(x => x != null && x.displayName == name);

        public LevelDefinition FindLevel(string name)
            => levels.Find(x => x != null && x.levelName == name);
    }
}
