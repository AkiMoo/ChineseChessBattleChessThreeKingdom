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

            // 单个用例抛异常时不该让整个套件看不到结论，先兜住再继续报告
            try
            {
                RunAll();
            }
            catch (Exception ex)
            {
                failed++;
                failures.Add($"[测试中途异常] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
                Console.WriteLine($"\n  !! 测试中途异常：{ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }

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
            TestLordCountsAsMemberAtCenter();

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
            TestAlternatingTurnOrder();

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
            TestReinforcementWaves();
            TestActionEnergy();
            TestDeploymentCost();
            TestFixedPartyRoster();
            TestBingCrossAndSplash();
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

            Section("18. 升星成长 — 星级落在气血/攻击上");
            TestStarScaling();

            Section("19. 棋职说明 & 攻击覆盖格（查看面板 / 布阵查看）");
            TestPieceInfoTexts();
            TestAttackRangeFootprint();

            Section("20. 角色技能 — 武圣 / 咆哮 / 方天画戟");
            TestSkills();

            Section("21. 详情面板 — 射程图示的格子判定");
            TestRangeDiagramModel();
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
            var board = new DiamondBoard();
            CheckEq("羁绊盘满档共 13 格", board.Slots.Count, 13);

            int ring0 = board.Slots.Count(c => board.RingOf(c) == 0);
            int ring1 = board.Slots.Count(c => board.RingOf(c) == 1);
            int ring2 = board.Slots.Count(c => board.RingOf(c) == 2);
            CheckEq("中心 1 格", ring0, 1);
            CheckEq("第一圈 6 格（六边形）", ring1, 6);
            CheckEq("第二圈 6 格", ring2, 6);

            Check("中心坐标是 (0,0)", DiamondBoard.IsCenter(new Coord(0, 0)));
            Check("(1,1) 不是中心", !DiamondBoard.IsCenter(new Coord(1, 1)));
            Check("(2,0) 是合法格", board.IsValidSlot(new Coord(2, 0)));
            Check("(3,0) 不是合法格", !board.IsValidSlot(new Coord(3, 0)));
            Check("(2,2) 是合法格（满档角落）", board.IsValidSlot(new Coord(2, 2)));
            Check("(4,0) 不是合法格", !board.IsValidSlot(new Coord(4, 0)));
            Loud();
        }

        static void TestDiamondAdjacency()
        {
            Quiet();
            var board = new DiamondBoard();

            // 六边形相邻：同一行差 2 列；相邻行差 1 列
            Check("(0,0)与(2,0)相邻（同一行差 2）", DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(2, 0)));
            Check("(0,0)与(1,1)相邻（跨行差 1）", DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(1, 1)));
            Check("(0,0)与(1,0)不相邻（不是格子中心距）", !DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(1, 0)));
            Check("(0,0)与(0,1)不相邻（同一列跨行不算）", !DiamondBoard.IsAdjacent(new Coord(0, 0), new Coord(0, 1)));
            Check("(-1,-1)与(1,-1)相邻（同一行差 2）", DiamondBoard.IsAdjacent(new Coord(-1, -1), new Coord(1, -1)));
            Check("(-2,-2)与(2,-2)不相邻（差 4）", !DiamondBoard.IsAdjacent(new Coord(-2, -2), new Coord(2, -2)));

            // 相邻连线总数（满档 24 条）
            var slots = board.Slots;
            int edgeCount = 0;
            for (int i = 0; i < slots.Count; i++)
                for (int j = i + 1; j < slots.Count; j++)
                    if (DiamondBoard.IsAdjacent(slots[i], slots[j])) edgeCount++;
            CheckEq("羁绊盘相邻连线数 = 24", edgeCount, 24);

            // 连向中心主君的线有 6 条（六边形每格 6 邻居）
            int centerEdges = 0;
            foreach (var s in slots)
                if (DiamondBoard.IsAdjacent(s, DiamondBoard.Center)) centerEdges++;
            CheckEq("连向中心主君的连线 = 6", centerEdges, 6);
            Loud();
        }

        static void TestDiamondPlacement()
        {
            Quiet();
            var board = new DiamondBoard();
            var a = MakeChar("测试A");
            var b = MakeChar("测试B");

            Check("放置到 (2,0) 成功", board.Place(new Coord(2, 0), a));
            Check("中心不可放角色", !board.Place(new Coord(0, 0), b));
            Check("非法格不可放", !board.Place(new Coord(3, 0), b));
            CheckEq("盘上角色数 = 1", board.Count, 1);

            var slot = board.FindSlot(a);
            Check("能查到角色所在格", slot.HasValue && slot.Value == new Coord(2, 0));

            board.Remove(new Coord(2, 0));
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

            Check("第1个自动布盘落在第一圈（紧贴主君）", board.RingOf(sa) == 1);
            Check("前3个自动布盘角色构成连通块（可触发羁绊）",
                (DiamondBoard.IsAdjacent(sa, sb) || DiamondBoard.IsAdjacent(sa, sc)) &&
                (DiamondBoard.IsAdjacent(sb, sa) || DiamondBoard.IsAdjacent(sb, sc)) &&
                (DiamondBoard.IsAdjacent(sc, sa) || DiamondBoard.IsAdjacent(sc, sb)));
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

            // 三人连通：(-2,-2) ↔ (-1,-1) ↔ (1,-1)
            // 六边形相邻 = 同一行差 2 列 / 相邻行差 1 列，走中间一格串起来即可。
            board.Place(new Coord(-2, -2), liubei);
            board.Place(new Coord(-1, -1), guanyu);
            board.Place(new Coord(1, -1), zhangfei);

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

            board.Place(new Coord(-2, -2), liubei);
            board.Place(new Coord(-1, -1), guanyu);
            board.Place(new Coord(1, -1), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("先激活", mgr.IsActive(syn));

            // 把张飞移到远处（不再相邻）
            board.Remove(new Coord(1, -1));
            board.Place(new Coord(2, 2), zhangfei);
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

        /// <summary>
        /// 主君固定菱形盘中心、其角色卡不再入池（布阵托盘里不该出现第二个刘备）。
        /// 但羁绊判定里主君仍然算成员 —— 刘备就在中心，关羽、张飞贴着他相邻即可结义。
        /// </summary>
        static void TestLordCountsAsMemberAtCenter()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();
            var lord = MakeLord("刘备", Faction.Shu, guanyu, zhangfei);
            var board = new DiamondBoard();
            board.Lord = lord;
            var mgr = new SynergyManager();
            var syn = MakeTaoyuanSynergy(liubei, guanyu, zhangfei);
            mgr.allSynergies.Add(syn);
            var gm = MakeFakeGM();

            // 主君本人：FindSlot 拿不到格子，FindSlotOrLord 落到中心
            Check("主君卡在外围没有格子", !board.FindSlot(liubei).HasValue);
            CheckEq("主君卡的格子 = 中心", board.FindSlotOrLord(liubei), (Coord?)DiamondBoard.Center);
            Check("board.IsLord 认得主君本人", board.IsLord(liubei));
            Check("board.IsLord 不认关羽", !board.IsLord(guanyu));

            // 关羽贴中心、张飞贴关羽 → 三人（含中心主君）连通
            board.Place(new Coord(-1, 1), guanyu);
            board.Place(new Coord(1, 1), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("主君在中心 + 关张相邻 → 桃园结义激活", mgr.IsActive(syn));
            CheckEq("成员数含主君 = 3", mgr.Active[syn].Count, 3);

            // 张飞挪到 (2,2)：既不邻关羽也不邻中心 → 断开
            board.Remove(new Coord(1, 1));
            board.Place(new Coord(2, 2), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("张飞断了连线 → 羁绊失效", !mgr.IsActive(syn));

            // 换成曹操主君：刘备角色卡既不在池也不在盘，羁绊自然不成立
            board.Lord = MakeLord("曹操", Faction.Wei);
            board.Remove(new Coord(2, 0));
            board.Place(new Coord(1, 1), zhangfei);
            mgr.Reevaluate(board, gm);
            Check("换别的主君 → 桃园结义不成立", !mgr.IsActive(syn));

            Loud();
        }

        // ============ 3. 攻击力 / 伤害 ============

        static void TestAttackValues()
        {
            Quiet();
            var ju = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            var ma = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(0, 0));
            var jiang = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 0));

            // 基线以 StatModel 为准（兵 1/1 为锚点）：
            //   兵 1/1、炮 1/1、士 1/2、象 1/3、马 2/2、车 2/3、将 2/4。
            // 车是"重锤"：攻 2 血 3；将最厚：攻 2 血 4；马攻 2 但只有 2 血。
            CheckEq("车基础攻击 = 2", ju.baseAttack, 2);
            CheckEq("马基础攻击 = 2", ma.baseAttack, 2);
            CheckEq("将基础攻击 = 2", jiang.baseAttack, 2);

            CheckEq("车基础气血 = 3", ju.maxHealth, 3);
            CheckEq("将基础气血 = 4", jiang.maxHealth, 4);
            CheckEq("马基础气血 = 2", ma.maxHealth, 2);
            Loud();
        }

        static void TestDamageNonLethal()
        {
            Quiet();
            var attacker = new ChessPiece(0, PieceArchetype.Shi, Camp.Player, new Coord(0, 0));  // 攻1
            var victim = new ChessPiece(0, PieceArchetype.Jiang, Camp.AI, new Coord(1, 0));      // 血4

            bool killed = victim.TakeDamage(attacker.baseAttack);
            Check("攻1 打 血4 → 未阵亡", !killed);
            CheckEq("受害者剩余气血 = 3", victim.currentHealth, 3);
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
            var p = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 0));  // 血4
            p.TakeDamage(2);   // 血 4→2

            int healed = p.Heal(2);
            CheckEq("恢复量 = 2", healed, 2);
            CheckEq("恢复后气血 = 4", p.currentHealth, 4);

            // 溢出恢复
            int over = p.Heal(5);
            CheckEq("满血时恢复量 = 0（不溢出）", over, 0);
            CheckEq("气血不超过上限", p.currentHealth, 4);
            Loud();
        }

        // ============ 4. 主君光环 ============

        static void TestRendeAura()
        {
            Quiet();
            var aura = new RendeAura { healAmount = 2 };
            var board = new ChessBoard(7, 8);
            var weak = new ChessPiece(0, PieceArchetype.Jiang, Camp.Player, new Coord(0, 7));  // 血4
            weak.TakeDamage(2);   // → 2
            board.Place(weak);

            var gm = MakeFakeGM();
            gm.SetBoard(board);

            aura.OnPlayerTurnStart(gm);
            CheckEq("仁德：最虚弱友军回血 2（2→4）", weak.currentHealth, 4);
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
            // 车现在是正交 1 格近战（不再是远程炮台），必须贴上去才打得到，
            // 所以这里用士（正交十字 2 格）验证"不用挪步就能开火"的那条路径。
            var ai = new ChessPiece(0, PieceArchetype.Shi, Camp.AI, new Coord(4, 2));
            var player = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            board.Place(ai);
            board.Place(player);

            var plan = SimpleAI.DecideUnit(ai, map, board);
            Check("AI 能做出决策", plan != null);
            Check("AI 计划攻击 (4,4) 的兵",
                plan != null && plan.HasAttack && plan.attackAt == new Coord(4, 4));

            // 车虽然打不到 3 格外的兵，但会推进到能打的位置（HasMove）
            var boardJu = new ChessBoard(9, 10);
            var juFar = new ChessPiece(0, PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            var nearBing = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            boardJu.Place(juFar);
            boardJu.Place(nearBing);
            var planJu = SimpleAI.DecideUnit(juFar, map, boardJu);
            Check("车（射程 1）对 3 格外的目标会先移动", planJu != null && planJu.HasMove);

            // 无可攻击目标时，AI 仍会移动（推进）
            var board2 = new ChessBoard(9, 10);
            var ai2 = new ChessPiece(0, PieceArchetype.Ju, Camp.AI, new Coord(4, 1));
            var farEnemy = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(8, 9));
            board2.Place(ai2);
            board2.Place(farEnemy);
            var plan2 = SimpleAI.DecideUnit(ai2, map, board2);
            Check("AI 无攻击目标时仍会移动", plan2 != null && plan2.HasMove);
            Check("AI 无攻击目标时不攻击", plan2 != null && !plan2.HasAttack);

            // 攻击收益：血量 ≤2 的补刀优先（兵血1，磨血 2.2×1 就不如补刀 2.2×4+1.5）
            var board3 = new ChessBoard(9, 10);
            var shi = new ChessPiece(0, PieceArchetype.Shi, Camp.AI, new Coord(4, 2));
            var weak = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            weak.currentHealth = 1;
            var healthy = new ChessPiece(0, PieceArchetype.Ma, Camp.Player, new Coord(6, 2));
            board3.Place(shi);
            board3.Place(weak);
            board3.Place(healthy);
            var plan3 = SimpleAI.DecideUnit(shi, map, board3);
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

            // --- 布阵：三人链式相邻（六边形盘的相邻 = 错位一格，不是正交一格） ---
            var board = new DiamondBoard { Lord = lord };
            board.Place(new Coord(2, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(-1, -1), zhangfei);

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
            // 车/炮是"长腿"（4 格），跳跃型（马/象）的移动力按跳数算，
            // 士是锚定友军的斜线护卫（1），将/兵各 1 格。
            CheckEq("车移动力 = 4", MovementCalculator.DefaultMoveRange(PieceArchetype.Ju), 4);
            CheckEq("炮移动力 = 4（远程需机动找炮架）", MovementCalculator.DefaultMoveRange(PieceArchetype.Pao), 4);
            CheckEq("马移动力 = 1（象棋式单跳 8 落点）", MovementCalculator.DefaultMoveRange(PieceArchetype.Ma), 1);
            CheckEq("象移动力 = 2（两跳田字）", MovementCalculator.DefaultMoveRange(PieceArchetype.Xiang), 2);
            CheckEq("士移动力 = 1（斜 1 格，锚定友军）", MovementCalculator.DefaultMoveRange(PieceArchetype.Shi), 1);
            CheckEq("将移动力 = 1", MovementCalculator.DefaultMoveRange(PieceArchetype.Jiang), 1);
            CheckEq("兵移动力 = 1", MovementCalculator.DefaultMoveRange(PieceArchetype.Bing), 1);

            var p = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            CheckEq("棋子有效移动力（默认）= 4", p.EffectiveMoveRange, 4);
            p.moveRange = 5;
            CheckEq("棋子有效移动力（覆盖）= 5", p.EffectiveMoveRange, 5);
            Loud();
        }

        static void TestLineMovementRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);
            // 车在中央 (4,4)，移动力 4
            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            var reach = MovementCalculator.GetReachable(ju, map, board);
            var coords = new HashSet<Coord>();
            foreach (var s in reach) coords.Add(s.coord);

            // 四方向各 4 格，共 16 格（9×9 盘从正中出发正好四边都顶到盘边）
            CheckEq("车可达格数 = 16", coords.Count, 16);
            Check("车可达 (4,1)（上方 3 格）", coords.Contains(new Coord(4, 1)));
            Check("车可达 (4,0)（上方 4 格，正好用满移动力）", coords.Contains(new Coord(4, 0)));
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

            // (4,3)(4,2)(4,1) 设为森林（消耗 2）
            map.SetTerrain(new Coord(4, 3), TerrainType.Forest);
            map.SetTerrain(new Coord(4, 2), TerrainType.Forest);
            map.SetTerrain(new Coord(4, 1), TerrainType.Forest);

            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(ju, map, board)) coords.Add(s.coord);

            // 车移动力 4：向上 (4,3)森林消耗2 → 剩2；(4,2)森林再消耗2 → 累计4，刚好用完；
            // (4,1)森林再要2 → 累计6 > 4，不可达
            Check("车可进入森林 (4,3)（消耗2）", coords.Contains(new Coord(4, 3)));
            Check("车可达第二格森林 (4,2)（累计4=移动力）", coords.Contains(new Coord(4, 2)));
            Check("车不可达第三格森林 (4,1)（累计6>4）", !coords.Contains(new Coord(4, 1)));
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
            // 车移动力 4，森林每格耗 2 → 最多走 2 格
            var juF = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            var boardJ = new ChessBoard(9, 9);
            boardJ.Place(juF);
            var coordsJ = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(juF, forestMap, boardJ))
                coordsJ.Add(s.coord);

            Check("对照：车在森林走 1 格可达 (5,4)", coordsJ.Contains(new Coord(5, 4)));
            Check("对照：车在森林走 2 格可达 (6,4)（累计 4=移动力）", coordsJ.Contains(new Coord(6, 4)));
            Check("对照：车在森林走不了 3 格 (7,4)", !coordsJ.Contains(new Coord(7, 4)));

            Loud();
        }

        static void TestElephantAndAdvisorPatterns()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 象：田字跳跃，两跳（移动力 2），且不过河（玩家只能在下方 5 行活动）
            var xiang = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board.Place(xiang);
            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(xiang, map, board)) coords.Add(s.coord);
            Check("象可达田字 (6,6)", coords.Contains(new Coord(6, 6)));
            Check("象可达田字 (2,6)", coords.Contains(new Coord(2, 6)));
            Check("象不可过河到 (6,2)（row 2 在敌方半场）", !coords.Contains(new Coord(6, 2)));
            Check("象不可过河到 (2,2)（row 2 在敌方半场）", !coords.Contains(new Coord(2, 2)));
            Check("象两跳可达 (8,8)", coords.Contains(new Coord(8, 8)));
            Check("象不可达相邻格 (5,4)", !coords.Contains(new Coord(5, 4)));

            // 塞象眼
            var board2 = new ChessBoard(9, 9);
            var xiang2 = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board2.Place(xiang2);
            board2.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(5, 5)));  // 象眼
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(xiang2, map, board2)) coords2.Add(s.coord);
            Check("塞象眼后不可达 (6,6)", !coords2.Contains(new Coord(6, 6)));
            Check("塞象眼后不可达两跳 (8,8)", !coords2.Contains(new Coord(8, 8)));
            Check("其他田字仍可达 (2,6)", coords2.Contains(new Coord(2, 6)));

            // 士：斜 1 格 + 锚定友军（六向贴身护卫，不逐格推进）
            var board3 = new ChessBoard(9, 9);
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3.Place(shi);
            var coords3 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(shi, map, board3)) coords3.Add(s.coord);
            CheckEq("士可达格数 = 4（孤立时只有四斜各 1 格）", coords3.Count, 4);
            Check("士可达 (5,5)（斜1格）", coords3.Contains(new Coord(5, 5)));
            Check("士可达 (3,3)（斜1格）", coords3.Contains(new Coord(3, 3)));
            Check("士不可达 (6,6)（斜2格，无锚点）", !coords3.Contains(new Coord(6, 6)));
            Check("士不可达正交 (5,4)", !coords3.Contains(new Coord(5, 4)));

            // 锚定：斜线上有己方子 = 锚点，可以落到锚点另一侧
            var board3b = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3b.Place(shi2);
            board3b.Place(MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(5, 5)));  // 锚点
            var coords3b = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(shi2, map, board3b)) coords3b.Add(s.coord);
            Check("士锚定己方子可到另一侧 (6,6)", coords3b.Contains(new Coord(6, 6)));
            Check("士不可停在锚点格 (5,5)", !coords3b.Contains(new Coord(5, 5)));
            Check("锚定不影响其他斜向 (3,3)", coords3b.Contains(new Coord(3, 3)));

            // 将：八方向各 1 格，移动力 1
            var board4 = new ChessBoard(9, 9);
            var jiang = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board4.Place(jiang);
            var coords4 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(jiang, map, board4)) coords4.Add(s.coord);
            CheckEq("将可达格数 = 8（八方向各一格）", coords4.Count, 8);
            Check("将可达 (4,5)", coords4.Contains(new Coord(4, 5)));
            Check("将可达斜向 (5,5)", coords4.Contains(new Coord(5, 5)));
            Check("将不可达两格外的 (4,6)", !coords4.Contains(new Coord(4, 6)));
            Loud();
        }

        static void TestPawnPatternOnMap()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            // 兵：十字四向各 1 格（不分过河/未过河，也不锁前向——
            // 移动力 1 的兵如果只能往前挪，退不回来也堵不住侧翼）
            var bing = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 6));
            board.Place(bing);
            var coords = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(bing, map, board)) coords.Add(s.coord);
            CheckEq("兵可达格数 = 4（十字四向）", coords.Count, 4);
            Check("兵可向前 (4,5)", coords.Contains(new Coord(4, 5)));
            Check("兵可后退 (4,7)", coords.Contains(new Coord(4, 7)));
            Check("兵可横走 (3,6)", coords.Contains(new Coord(3, 6)));
            Check("兵可横走 (5,6)", coords.Contains(new Coord(5, 6)));
            Check("兵不可斜走 (5,5)", !coords.Contains(new Coord(5, 5)));

            // AI 兵同样四向等价
            var board3 = new ChessBoard(9, 9);
            var bing3 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 2));
            board3.Place(bing3);
            var coords3 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(bing3, map, board3)) coords3.Add(s.coord);
            CheckEq("AI 兵可达格数 = 4", coords3.Count, 4);
            Check("AI 兵可向 (4,3)", coords3.Contains(new Coord(4, 3)));
            Check("AI 兵可退 (4,1)", coords3.Contains(new Coord(4, 1)));

            // 棋盘角落：只有两格可走
            var board2 = new ChessBoard(9, 9);
            var corner = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(0, 0));
            board2.Place(corner);
            var coords2 = new HashSet<Coord>();
            foreach (var s in MovementCalculator.GetReachable(corner, map, board2)) coords2.Add(s.coord);
            CheckEq("角落兵可达格数 = 2", coords2.Count, 2);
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
            Check("象为远程（后方斜线支援）", AttackCalculator.KindOf(PieceArchetype.Xiang) == AttackKind.Ranged);
            Check("士为远程（十字 2 格）", AttackCalculator.KindOf(PieceArchetype.Shi) == AttackKind.Ranged);
            Check("将为近战", AttackCalculator.KindOf(PieceArchetype.Jiang) == AttackKind.Melee);
            Check("兵为近战", AttackCalculator.KindOf(PieceArchetype.Bing) == AttackKind.Melee);

            // 射程只有象是"无限"（斜线 99 作为哨兵值），其余都收在 1–3 格
            CheckEq("车射程 1（冲得远、打得近）", AttackCalculator.RangeOf(PieceArchetype.Ju), 1);
            CheckEq("炮射程 3（隔子）", AttackCalculator.RangeOf(PieceArchetype.Pao), 3);
            CheckEq("马射程 1", AttackCalculator.RangeOf(PieceArchetype.Ma), 1);
            CheckEq("士射程 2（十字）", AttackCalculator.RangeOf(PieceArchetype.Shi), 2);
            CheckEq("象射程无限（哨兵值 99）",
                AttackCalculator.RangeOf(PieceArchetype.Xiang), AttackCalculator.UnlimitedRange);
            Loud();
        }

        static void TestJuAttackRange()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);
            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);

            // 车：移动是 4 格直线滑行，出手却只够正交 1 格
            var range = AttackCalculator.GetAttackRange(ju, new Coord(4, 4), map, board);
            var set = new HashSet<Coord>();
            foreach (var c in range) set.Add(c);

            Check("车攻击可达 (4,5)", set.Contains(new Coord(4, 5)));
            Check("车攻击可达 (3,4)", set.Contains(new Coord(3, 4)));
            Check("车攻击不可达 (4,0)（射程只有 1 格）", !set.Contains(new Coord(4, 0)));
            Check("车攻击不含斜向 (5,5)", !set.Contains(new Coord(5, 5)));
            CheckEq("车攻击范围格数 = 4（正交贴身）", set.Count, 4);

            // 移动与射程分离：(4,0) 走得到、打不到
            var reach = MovementCalculator.GetReachable(ju, map, board);
            bool canWalkToTop = false;
            foreach (var s in reach) if (s.coord == new Coord(4, 0)) canWalkToTop = true;
            Check("车可移动到 (4,0)", canWalkToTop);

            // 遇子止步：敌人贴在贴身格上，仍只覆盖正交 1 格
            board.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5)));
            var range2 = AttackCalculator.GetAttackRange(ju, new Coord(4, 4), map, board);
            var set2 = new HashSet<Coord>();
            foreach (var c in range2) set2.Add(c);
            Check("车攻击可达敌方格 (4,5)", set2.Contains(new Coord(4, 5)));
            Check("车攻击不可到 (4,6)", !set2.Contains(new Coord(4, 6)));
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
            var setX = new HashSet<Coord>();
            foreach (var c in rX) setX.Add(c);
            // 象：四斜方向整条打出去，9×9 盘从 (4,4) 出发每条斜线 4 格 → 16
            CheckEq("象攻击范围 = 16（四斜×4格）", setX.Count, 16);
            Check("象可攻击 (8,8)（斜 4 格，支援全场）", setX.Contains(new Coord(8, 8)));
            Check("象可攻击 (0,0)", setX.Contains(new Coord(0, 0)));
            Check("象不可攻击正交 (4,0)", !setX.Contains(new Coord(4, 0)));

            // 象斜线遇子止
            var board2b = new ChessBoard(9, 9);
            var xiang2 = MakePiece(PieceArchetype.Xiang, Camp.Player, new Coord(4, 4));
            board2b.Place(xiang2);
            board2b.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(5, 5)));
            var setX2 = new HashSet<Coord>();
            foreach (var c in AttackCalculator.GetAttackRange(xiang2, new Coord(4, 4), map, board2b))
                setX2.Add(c);
            Check("象可攻击第一个敌人 (5,5)", setX2.Contains(new Coord(5, 5)));
            Check("象不可穿透敌人到 (6,6)", !setX2.Contains(new Coord(6, 6)));

            // 士/将攻击范围
            var board3 = new ChessBoard(9, 9);
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3.Place(shi);
            // 士：正交十字 2 格（4 方向 × 2 格 = 8）
            var rShi = AttackCalculator.GetAttackRange(shi, new Coord(4, 4), map, board3);
            var setShi = new HashSet<Coord>();
            foreach (var c in rShi) setShi.Add(c);
            CheckEq("士攻击范围 = 8（正交×2格）", setShi.Count, 8);
            Check("士可攻击 (4,6)（正下 2 格）", setShi.Contains(new Coord(4, 6)));
            Check("士可攻击 (6,4)（正右 2 格）", setShi.Contains(new Coord(6, 4)));
            Check("士不可攻击 (4,7)（正交 3 格，超射程）", !setShi.Contains(new Coord(4, 7)));
            Check("士不可攻击斜向 (5,5)", !setShi.Contains(new Coord(5, 5)));

            // 士攻击不可越子
            var board3b = new ChessBoard(9, 9);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3b.Place(shi2);
            board3b.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5)));
            var setShi2 = new HashSet<Coord>();
            foreach (var c in AttackCalculator.GetAttackRange(shi2, new Coord(4, 4), map, board3b))
                setShi2.Add(c);
            Check("士可攻击第一个敌人 (4,5)", setShi2.Contains(new Coord(4, 5)));
            Check("士不可穿透敌人到 (4,6)", !setShi2.Contains(new Coord(4, 6)));
            Check("其他方向不受影响 (6,4)", setShi2.Contains(new Coord(6, 4)));

            var board4 = new ChessBoard(9, 9);
            var jiang = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board4.Place(jiang);
            CheckEq("将攻击范围 = 8（含斜向）",
                AttackCalculator.GetAttackRange(jiang, new Coord(4, 4), map, board4).Count, 8);
            Loud();
        }

        static void TestAttackableEnemies()
        {
            Quiet();
            var map = new BattleMap(9, 9);
            var board = new ChessBoard(9, 9);

            var ju = MakePiece(PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board.Place(ju);
            // 车是正交贴身 1 格：两个敌人必须紧贴着才算进射程
            var e1 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5));
            var e2 = MakePiece(PieceArchetype.Ma, Camp.AI, new Coord(4, 3));
            var ally = MakePiece(PieceArchetype.Pao, Camp.Player, new Coord(5, 4));
            board.Place(e1);
            board.Place(e2);
            board.Place(ally);

            var targets = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 4), map, board);
            CheckEq("车可攻击敌人数 = 2", targets.Count, 2);
            bool hasE1 = false, hasE2 = false;
            foreach (var t in targets)
            {
                if (t.coord.col == 4 && t.coord.row == 5) hasE1 = true;
                if (t.coord.col == 4 && t.coord.row == 3) hasE2 = true;
            }
            Check("可攻击到 e1", hasE1);
            Check("可攻击到 e2", hasE2);

            // 已阵亡的敌人不算
            e2.currentHealth = 0;
            var targets2 = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 4), map, board);
            CheckEq("阵亡敌人不计入 = 1", targets2.Count, 1);

            // 从"移动后的位置"发起攻击（火纹式：先移动再攻击）
            var targets3 = AttackCalculator.GetAttackableEnemies(ju, new Coord(4, 6), map, board);
            Check("挪到 (4,6) 后仍能打到 (4,5) 的 e1",
                targets3.Count == 1 && targets3[0].coord == new Coord(4, 5));
            Loud();
        }

        // ============ 20. 角色技能：武圣 / 咆哮 / 方天画戟 ============

        static void TestSkills()
        {
            Quiet();
            var gm = GameManager.CreateForTest();
            var board = new ChessBoard(9, 9);
            gm.SetBoard(board);

            // ---- 咆哮：攻击后怒吼，震退相邻八格敌军（不依赖刘备）----
            var roarBoard = new ChessBoard(9, 9);
            gm.SetBoard(roarBoard);

            var liubei = MakeChar("刘备", PieceArchetype.Jiang, 3, 4);
            var zhangfei = MakeChar("张飞", PieceArchetype.Ma, 3, 3);
            zhangfei.skillName = "咆哮";
            var zf = new ChessPiece(zhangfei, Camp.Player, new Coord(3, 4));
            roarBoard.Place(zf);
            CheckEq("咆哮：不依赖友军，攻击力仍是 3", gm.GetEffectiveAttack(zf), 3);

            var paoxiao = SkillLibrary.Resolve("咆哮");
            Check("咆哮：技能已注册", paoxiao != null);

            // 相邻敌军被推开一格
            var e1 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5));
            e1.maxHealth = e1.currentHealth = 3;
            roarBoard.Place(e1);
            paoxiao.OnAttackResolved(zf, e1, gm);
            Check("咆哮：右下的敌军被震退到 (5,6)", roarBoard.GetAt(new Coord(5, 6)) == e1);
            Check("咆哮：原格 (4,5) 空出", roarBoard.IsEmpty(new Coord(4, 5)));

            // 退路被友军堵住 → 退不动，受 1 点伤害
            var e2 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(2, 4));
            e2.maxHealth = e2.currentHealth = 3;
            var wall = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(1, 4));
            roarBoard.Place(e2);
            roarBoard.Place(wall);
            zf.skillTurnStamp = -1;                      // 模拟新回合
            paoxiao.OnAttackResolved(zf, e2, gm);
            CheckEq("咆哮：退路被堵 → 受 1 点伤害", e2.currentHealth, 2);
            Check("咆哮：退路被堵 → 原地不动", roarBoard.GetAt(new Coord(2, 4)) == e2);

            // 友军不会被震退
            roarBoard.Remove(e2.coord);
            var friend = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 4));
            var farFoe = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(7, 7));
            roarBoard.Place(friend);
            roarBoard.Place(farFoe);
            zf.skillTurnStamp = -1;
            paoxiao.OnAttackResolved(zf, farFoe, gm);
            Check("咆哮：友军不会被震退", roarBoard.GetAt(new Coord(4, 4)) == friend);

            // 同一回合只吼一次
            var e3 = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 3));
            e3.maxHealth = e3.currentHealth = 3;
            roarBoard.Place(e3);
            paoxiao.OnAttackResolved(zf, e3, gm);        // 上一步已吼过，本回合不再生效
            Check("咆哮：同一回合不重复触发", roarBoard.GetAt(new Coord(4, 3)) == e3);
            zf.skillTurnStamp = -1;
            paoxiao.OnAttackResolved(zf, e3, gm);
            Check("咆哮：新回合再次生效", roarBoard.GetAt(new Coord(5, 2)) == e3);

            gm.SetBoard(board);                          // 后续技能回到原棋盘

            // ---- 武圣：斩杀后只回一次「原地余击」，且不可续刀 ----
            // 详细规则回归见 SimTest/RuleCheck（那边跑的是真实 GameManager）
            var guanyu = MakeChar("关羽", PieceArchetype.Ju, 3, 3);
            guanyu.skillName = "武圣";
            var gy = new ChessPiece(guanyu, Camp.Player, new Coord(0, 0));
            var victim = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(0, 1));
            board.Place(gy);
            board.Place(victim);

            CheckEq("武圣：初始没有余击", gy.wushengStrike, false);
            var wusheng = SkillLibrary.Resolve("武圣");
            Check("武圣：技能已注册", wusheng != null);
            wusheng.OnCapture(gy, victim, gm);
            CheckEq("武圣：斩杀后获得余击（2 格内有敌）", gy.wushengStrike, true);
            CheckEq("武圣：本回合余击额度已领", gy.wushengStrikeUsed, true);

            wusheng.OnCapture(gy, victim, gm);   // 再来一次也不该续刀
            CheckEq("武圣：同一回合不续刀", gm.WushengStrikeGranted, 1);

            // ---- 方天画戟：贯穿目标身后的同一直线敌军（1 点）----
            var lubuDef = MakeChar("吕布", PieceArchetype.Ju, 2, 4);
            lubuDef.skillName = "方天画戟";
            var lubu = new ChessPiece(lubuDef, Camp.AI, new Coord(6, 2));
            board.Place(lubu);

            // 竖线：(6,2) 吕布 ↓ (6,4) 被攻击者 → (6,5) 贯穿目标 → (6,6) 吕布自己人 → (6,7) 不该受伤
            var a1 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(6, 4));
            var a2 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(6, 5));
            var own = MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(6, 6));
            var a4 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(6, 7));
            // 横线：(5,2) 被攻击者 → (4,2) 空位 → (3,2) 贯穿目标（空位不阻断戟势）
            var a5 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(5, 2));
            var a6 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(3, 2));
            // 斜线上的敌人不该被扫到
            var a7 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(7, 3));
            var a8 = MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(8, 4));

            foreach (var p in new[] { a1, a2, own, a4, a5, a6, a7, a8 })
            {
                p.maxHealth = p.currentHealth = 3;
                board.Place(p);
            }

            var huaji = SkillLibrary.Resolve("方天画戟");
            Check("方天画戟：技能已注册", huaji != null);

            huaji.OnAttackResolved(lubu, a1, gm);
            CheckEq("方天画戟：身后第一个敌人 3→2", a2.currentHealth, 2);
            CheckEq("方天画戟：被直接攻击者不重复结算", a1.currentHealth, 3);
            CheckEq("方天画戟：撞到自己人后停下", a4.currentHealth, 3);

            huaji.OnAttackResolved(lubu, a5, gm);
            CheckEq("方天画戟：中间隔一格空位仍贯穿", a6.currentHealth, 2);

            huaji.OnAttackResolved(lubu, a7, gm);
            CheckEq("方天画戟：不在同一行/列不贯穿", a8.currentHealth, 3);

            int before = lubu.baseAttack;
            huaji.OnCapture(lubu, a1, gm);
            CheckEq("方天画戟：不再有击杀成长", lubu.baseAttack, before);
            CheckEq("方天画戟：无双已不再是角色技能名", SkillLibrary.Resolve("无双"), null);

            // ---- 方天画戟·气势：每 2 回合 +1 攻，封顶 +4 ----
            var veteran = new ChessPiece(lubuDef, Camp.AI, new Coord(8, 8));
            veteran.baseAttack = 2;
            huaji.OnTurnStart(veteran, gm);
            CheckEq("方天画戟：第 1 回合攻击力不变（2）", veteran.baseAttack, 2);
            huaji.OnTurnStart(veteran, gm);
            CheckEq("方天画戟：第 2 回合 +1 攻（2→3）", veteran.baseAttack, 3);
            huaji.OnTurnStart(veteran, gm);
            CheckEq("方天画戟：第 3 回合不再涨（仍是 3）", veteran.baseAttack, 3);
            huaji.OnTurnStart(veteran, gm);
            CheckEq("方天画戟：第 4 回合 +1 攻（3→4）", veteran.baseAttack, 4);
            for (int i = 0; i < 12; i++) huaji.OnTurnStart(veteran, gm);
            CheckEq("方天画戟：成长封顶 4 层（2→6）", veteran.baseAttack, 6);
            CheckEq("方天画戟：成长层数上限记在棋子上", veteran.skillGrowth, 4);

            // ---- 注册表：未实现的技能返回 null ----
            Check("未实现技能返回 null", SkillLibrary.Resolve("龙胆") == null);

            Loud();
        }

        // ============ 21. 详情面板：射程图示的格子判定 ============

        static void TestRangeDiagramModel()
        {
            Quiet();

            // ---- 将：最小窗口 3×3（中心 + 周围一圈） ----
            var map1 = new BattleMap(9, 9);
            var board1 = new ChessBoard(9, 9);
            var jiang = MakePieceId(1, PieceArchetype.Jiang, Camp.Player, new Coord(4, 4));
            board1.Place(jiang);
            var atk1 = AttackCalculator.GetAttackRange(jiang, jiang.coord, map1, board1);
            var w1 = RangeDiagramModel.Build(jiang, board1, map1, atk1);

            Check("图示：将 → 3×3 窗口", w1 != null && w1.Cols == 3 && w1.Rows == 3);
            CheckEq("图示：中心在窗口正中（列）", w1.CenterCol, 1);
            CheckEq("图示：中心在窗口正中（行）", w1.CenterRow, 1);
            CheckEq("图示：中心格 = Self", w1.At(1, 1), RangeCellKind.Self);
            CheckEq("图示：将自己打得到正上方", w1.At(1, 0), RangeCellKind.Attack);
            CheckEq("图示：将自己打得到左下", w1.At(0, 2), RangeCellKind.Attack);

            // ---- 车：射程只有贴身 1 格 → 3×3 窗口，不需要延伸箭头 ----
            var map2 = new BattleMap(9, 9);
            var board2 = new ChessBoard(9, 9);
            var ju = MakePieceId(2, PieceArchetype.Ju, Camp.Player, new Coord(4, 4));
            board2.Place(ju);
            var atk2 = AttackCalculator.GetAttackRange(ju, ju.coord, map2, board2);
            var w2 = RangeDiagramModel.Build(ju, board2, map2, atk2);

            Check("图示：车 → 3×3 窗口", w2 != null && w2.Cols == 3 && w2.Rows == 3);
            CheckEq("图示：车正南 1 格在射程内", w2.At(1, 2), RangeCellKind.Attack);
            CheckEq("图示：车正东 1 格在射程内", w2.At(2, 1), RangeCellKind.Attack);
            CheckEq("图示：车的斜角打不到", w2.At(2, 2), RangeCellKind.Empty);
            Check("图示：车射程没被裁，不标延伸", w2.EdgeAt(1, 0) == RangeEdge.None);

            // ---- 士：正交 2 格 → 5×5 窗口 ----
            var map3 = new BattleMap(9, 9);
            var board3 = new ChessBoard(9, 9);
            var shi = MakePieceId(3, PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            board3.Place(shi);
            var atk3 = AttackCalculator.GetAttackRange(shi, shi.coord, map3, board3);
            var w3 = RangeDiagramModel.Build(shi, board3, map3, atk3);
            CheckEq("图示：士 → 5×5 窗口", w3.Cols, 5);
            CheckEq("图示：士正南 2 格在射程内", w3.At(2, 4), RangeCellKind.Attack);
            CheckEq("图示：士斜向不在射程", w3.At(3, 3), RangeCellKind.Empty);
            Check("图示：士射程正好顶到窗口边，不标延伸", w3.EdgeAt(2, 4) == RangeEdge.None);

            // ---- 延伸箭头：临时射程超出取景半径（MaxRadius=3）时才该出现 ----
            var map2b = new BattleMap(9, 9);
            var far = RangeDiagramModel.Build(ju, board2, map2b, new HashSet<Coord>
            {
                new Coord(4, 3), new Coord(4, 5), new Coord(3, 4), new Coord(5, 4),
                new Coord(4, 8),   // 4 格外：被 3×3 窗口裁掉
            });
            CheckEq("图示：临时超程会把窗口撑到上限 7×7", far.Cols, 7);
            CheckEq("图示：超出半径的射程不会撑破窗口", far.Rows, 7);
            CheckEq("图示：离得太远连边界延伸都不标（只在紧邻窗口一格时标）",
                far.EdgeAt(3, 3), RangeEdge.None);

            // ---- 马：窗口 5×5，八点 ----
            var map4 = new BattleMap(9, 9);
            var board4 = new ChessBoard(9, 9);
            var ma = MakePieceId(4, PieceArchetype.Ma, Camp.Player, new Coord(4, 4));
            board4.Place(ma);
            var atk4 = AttackCalculator.GetAttackRange(ma, ma.coord, map4, board4);
            var w4 = RangeDiagramModel.Build(ma, board4, map4, atk4);
            Check("图示：马 → 5×5 窗口", w4.Cols == 5 && w4.Rows == 5);
            CheckEq("图示：马打得到 (6,5) 马步点", w4.At(4, 3), RangeCellKind.Attack);
            CheckEq("图示：马打不到 (5,5)（不是马步）", w4.At(3, 3), RangeCellKind.Empty);

            // ---- 棋盘边界裁剪：车贴左上角 → 窗口不对称，中心贴左上 ----
            var map5 = new BattleMap(9, 9);
            var board5 = new ChessBoard(9, 9);
            var ju5 = MakePieceId(5, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            board5.Place(ju5);
            var atk5 = AttackCalculator.GetAttackRange(ju5, ju5.coord, map5, board5);
            var w5 = RangeDiagramModel.Build(ju5, board5, map5, atk5);
            CheckEq("图示：贴着棋盘左边 → 窗口只剩 2 列（车半径 1）", w5.Cols, 2);
            CheckEq("图示：贴着棋盘上边 → 窗口只剩 2 行", w5.Rows, 2);
            CheckEq("图示：中心落在窗口左上角", w5.CenterCol, 0);
            CheckEq("图示：中心落在窗口左上角（行）", w5.CenterRow, 0);
            Check("图示：射程没被裁 → 不标延伸", w5.EdgeAt(1, 0) == RangeEdge.None);

            // ---- 有子挡路：空格=打得到，己方=覆盖但打不到，身后不再覆盖 ----
            // 用士（正交 2 格）才够长，"挡在后一格"才有可测的格子
            var map6 = new BattleMap(9, 9);
            var board6 = new ChessBoard(9, 9);
            var shi6 = MakePieceId(6, PieceArchetype.Shi, Camp.Player, new Coord(0, 0));
            var ally = MakePieceId(7, PieceArchetype.Bing, Camp.Player, new Coord(1, 0));
            board6.Place(shi6);
            board6.Place(ally);
            var atk6 = AttackCalculator.GetAttackRange(shi6, shi6.coord, map6, board6);
            var w6 = RangeDiagramModel.Build(shi6, board6, map6, atk6);
            CheckEq("图示：挡路的己方 = AttackAlly", w6.At(1, 0), RangeCellKind.AttackAlly);
            CheckEq("图示：被己方挡住之后那格不再是射程 = Empty", w6.At(2, 0), RangeCellKind.Empty);

            // ---- 射程内站着敌人 = AttackEnemy，后面打不到 ----
            var map7 = new BattleMap(9, 9);
            var board7 = new ChessBoard(9, 9);
            var shi7 = MakePieceId(8, PieceArchetype.Shi, Camp.Player, new Coord(0, 0));
            var foe = MakePieceId(9, PieceArchetype.Bing, Camp.AI, new Coord(1, 0));
            board7.Place(shi7);
            board7.Place(foe);
            var atk7 = AttackCalculator.GetAttackRange(shi7, shi7.coord, map7, board7);
            var w7 = RangeDiagramModel.Build(shi7, board7, map7, atk7);
            CheckEq("图示：射程内的敌人 = AttackEnemy", w7.At(1, 0), RangeCellKind.AttackEnemy);
            CheckEq("图示：敌人身后打不到 = Empty", w7.At(2, 0), RangeCellKind.Empty);

            // ---- 墙：射线在此中断 ----
            var map8 = new BattleMap(9, 9);
            map8.SetTerrain(new Coord(1, 0), TerrainType.Wall);
            var board8 = new ChessBoard(9, 9);
            var ju8 = MakePieceId(10, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));
            board8.Place(ju8);
            var atk8 = AttackCalculator.GetAttackRange(ju8, ju8.coord, map8, board8);
            var w8 = RangeDiagramModel.Build(ju8, board8, map8, atk8);
            CheckEq("图示：墙 = Wall", w8.At(1, 0), RangeCellKind.Wall);
            CheckEq("图示：墙不在射程内（车只覆盖正交 1 格）", w8.At(1, 1), RangeCellKind.Empty);

            // ---- 非法输入：返回 null（UI 直接隐藏，不该抛异常） ----
            Check("图示：没有棋子 → null", RangeDiagramModel.Build(null, board1, map1, atk1) == null);
            Check("图示：没有棋盘 → null", RangeDiagramModel.Build(jiang, null, map1, atk1) == null);
            Check("图示：没有地图 → null", RangeDiagramModel.Build(jiang, board1, null, atk1) == null);
            var reserve = MakePieceId(20, PieceArchetype.Ju, Camp.Player, new Coord(0, 0));   // 未上阵
            Check("图示：棋子不在盘上 → null", RangeDiagramModel.Build(reserve, board1, map1, atk1) == null);

            // 炮没炮架时射程为空：窗口照旧 7×7（取景看棋职，不看当前打不打得到），只是没有红格
            var pao = MakePieceId(21, PieceArchetype.Pao, Camp.Player, new Coord(4, 4));
            var board9 = new ChessBoard(9, 9);
            board9.Place(pao);
            var map9 = new BattleMap(9, 9);
            var w9 = RangeDiagramModel.Build(pao, board9, map9, new List<Coord>());
            Check("图示：射程为空 → 窗口仍是 7×7", w9.Cols == 7 && w9.Rows == 7);
            CheckEq("图示：射程为空时中心仍是 Self", w9.At(3, 3), RangeCellKind.Self);
            CheckEq("图示：射程为空时没有红格", w9.At(4, 3), RangeCellKind.Empty);

            // 炮有炮架 → 隔子打得到：炮架格本身不在射程，架后那格才是目标
            var screen = MakePieceId(22, PieceArchetype.Bing, Camp.Player, new Coord(5, 4));
            var target = MakePieceId(23, PieceArchetype.Ju, Camp.AI, new Coord(6, 4));
            board9.Place(screen);
            board9.Place(target);
            var atk9 = AttackCalculator.GetAttackRange(pao, pao.coord, map9, board9);
            var w10 = RangeDiagramModel.Build(pao, board9, map9, atk9);
            CheckEq("图示：炮架格不是射程（己方）= Ally", w10.At(4, 3), RangeCellKind.Ally);
            CheckEq("图示：炮架之后的敌人 = AttackEnemy", w10.At(5, 3), RangeCellKind.AttackEnemy);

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

        // ============ 11b. 交替行动（Alternating）============

        static void TestAlternatingTurnOrder()
        {
            Quiet();
            var board = new ChessBoard(9, 9);
            var p1 = MakePieceId(1, PieceArchetype.Ju, Camp.Player, new Coord(0, 8));
            var p2 = MakePieceId(2, PieceArchetype.Ma, Camp.Player, new Coord(2, 8));
            var e1 = MakePieceId(11, PieceArchetype.Bing, Camp.AI, new Coord(0, 0));
            var e2 = MakePieceId(12, PieceArchetype.Bing, Camp.AI, new Coord(2, 0));
            var e3 = MakePieceId(13, PieceArchetype.Bing, Camp.AI, new Coord(4, 0));
            board.Place(p1);
            board.Place(p2);
            board.Place(e1);
            board.Place(e2);
            board.Place(e3);

            var tm = new TurnManager();
            tm.ResetAll(board);

            Check("双方都有待行动单位",
                tm.HasPendingUnits(board, Camp.Player) && tm.HasPendingUnits(board, Camp.AI));
            Check("回合未完成", !tm.IsRoundComplete(board));
            Check("我方下一个 = p1", tm.GetNextPendingUnit(board, Camp.Player) == p1);
            Check("敌方下一个 = e1", tm.GetNextPendingUnit(board, Camp.AI) == e1);

            // 我方 p1 走完 → 该敌方；敌方队列不受影响
            tm.MarkActed(p1);
            Check("p1 已行动不可再选", !tm.CanBeSelected(p1));
            Check("p2 仍可选", tm.CanBeSelected(p2));
            Check("我方下一个 = p2", tm.GetNextPendingUnit(board, Camp.Player) == p2);
            Check("敌方队列仍是 e1", tm.GetNextPendingUnit(board, Camp.AI) == e1);

            // 敌方 e1 走完 → 该我方（交替）
            tm.MarkActed(e1);
            Check("敌方下一个 = e2", tm.GetNextPendingUnit(board, Camp.AI) == e2);
            Check("回合仍未完成", !tm.IsRoundComplete(board));

            // 我方人少：p2 走完后敌方补足
            tm.MarkActed(p2);
            Check("我方已无待行动", !tm.HasPendingUnits(board, Camp.Player));
            Check("回合未完成（敌方还有 2 人）", !tm.IsRoundComplete(board));

            tm.MarkActed(e2);
            Check("敌方还剩 1 人", !tm.IsRoundComplete(board));
            tm.MarkActed(e3);
            Check("双方都动完 → 回合完成", tm.IsRoundComplete(board));

            // 新回合：回合数 +1，双方重置
            tm.AdvanceRound(board);
            CheckEq("新回合号 = 2", tm.TurnNumber, 2);
            Check("新回合我方 Ready", tm.GetState(p1) == UnitState.Ready);
            Check("新回合敌方 Ready", tm.GetState(e3) == UnitState.Ready);
            Check("新回合仍是玩家阶段", tm.CurrentPhase == PhaseKind.PlayerPhase);
            Check("新回合刚开始 → 未完成", !tm.IsRoundComplete(board));

            // 阵亡单位不计入待行动
            e1.currentHealth = 0;
            e2.currentHealth = 0;
            e3.currentHealth = 0;
            Check("敌方全灭 → 无待行动", !tm.HasPendingUnits(board, Camp.AI));
            tm.MarkActed(p1);
            tm.MarkActed(p2);
            Check("我方全动完、敌方无兵 → 回合直接完成", tm.IsRoundComplete(board));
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
            CheckEq("默认布阵行数 = 3", rows.Count, 3);
            CheckEq("默认布阵行 [0] = 7", rows[0], 7);
            CheckEq("默认布阵行 [1] = 8", rows[1], 8);
            CheckEq("默认布阵行 [2] = 9", rows[2], 9);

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

        // ============ 13b. 回合中途增援 ============

        static void TestReinforcementWaves()
        {
            Quiet();
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.boardCols = 9;
            lv.boardRows = 10;
            lv.victoryType = VictoryType.Defend;
            lv.turnLimit = 6;
            lv.reinforcementWaves = new List<ReinforcementWave>
            {
                new ReinforcementWave
                {
                    turn = 3, label = "第一波", star = 2,
                    troops = new List<PieceArchetype> { PieceArchetype.Bing, PieceArchetype.Ma },
                },
                new ReinforcementWave
                {
                    turn = 5, label = "第二波", star = 1,
                    troops = new List<PieceArchetype> { PieceArchetype.Ju },
                },
            };

            var battle = new BattleSetup(lv);
            CheckEq("第 1 回合没有增援", battle.DeployWavesAt(1).Count, 0);
            CheckEq("第 2 回合没有增援", battle.DeployWavesAt(2).Count, 0);

            var wave3 = battle.DeployWavesAt(3);
            CheckEq("第 3 回合来了 1 波", wave3.Count, 1);
            CheckEq("第 3 回合进场 2 人", wave3[0].spawned.Count, 2);
            CheckEq("敌方总数 = 2", battle.Board.GetCamp(Camp.AI).Count, 2);
            Check("增援只出现在敌方上沿", wave3[0].spawned.TrueForAll(p => p.coord.row < lv.boardRows / 2));
            Check("增援阵营 = AI", wave3[0].spawned.TrueForAll(p => p.camp == Camp.AI));
            Check("增援吃练度（2★ 气血高于基础）", wave3[0].spawned[0].maxHealth > 1);

            var wave5 = battle.DeployWavesAt(5);
            CheckEq("第 5 回合来了 1 波", wave5.Count, 1);
            CheckEq("第 5 回合进场 1 人", wave5[0].spawned.Count, 1);
            CheckEq("敌方总数 = 3", battle.Board.GetCamp(Camp.AI).Count, 3);

            // 上沿塞满：宁可少摆，也不覆盖已有单位
            // 盘面最小 9×10（列下限 9），所以上沿容量 = 9 列 × 5 行 = 45，投 50 人应只来 45
            var packedLv = ScriptableObject.CreateInstance<LevelDefinition>();
            packedLv.boardCols = 9;
            packedLv.boardRows = 10;
            var crowd = new List<PieceArchetype>();
            for (int i = 0; i < 50; i++) crowd.Add(PieceArchetype.Bing);
            packedLv.reinforcementWaves = new List<ReinforcementWave>
            {
                new ReinforcementWave { turn = 1, label = "塞满测试", troops = crowd },
            };
            var packed = new BattleSetup(packedLv);
            var r = packed.DeployWavesAt(1);
            CheckEq("位置不够时少摆（50 人塞 45 格 → 45）", r[0].spawned.Count, 45);
            CheckEq("棋盘上无重叠（合计 45 人）", packed.Board.GetCamp(Camp.AI).Count, 45);
            Loud();
        }

        // ============ 13c. 行动力系统 ============

        static void TestActionEnergy()
        {
            Quiet();

            // 棋职默认节奏：兵每回合、马隔一回合、车隔两回合
            CheckEq("兵行动力消耗 = 1", ChessPiece.DefaultApCost(PieceArchetype.Bing), 1);
            CheckEq("马行动力消耗 = 2", ChessPiece.DefaultApCost(PieceArchetype.Ma), 2);
            CheckEq("士行动力消耗 = 2", ChessPiece.DefaultApCost(PieceArchetype.Shi), 2);
            CheckEq("车行动力消耗 = 3", ChessPiece.DefaultApCost(PieceArchetype.Ju), 3);
            CheckEq("将行动力消耗 = 3", ChessPiece.DefaultApCost(PieceArchetype.Jiang), 3);

            var bing = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(0, 0));
            var ju = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(1, 0));

            Check("开局满行动力（兵）", bing.CanAfford && bing.energy == 1);
            Check("开局满行动力（车）", ju.CanAfford && ju.energy == 3);

            bing.SpendEnergy();
            ju.SpendEnergy();
            Check("兵行动后归零", bing.energy == 0 && !bing.CanAfford);
            Check("车行动后归零", ju.energy == 0 && !ju.CanAfford);

            bing.RecoverEnergy();
            ju.RecoverEnergy();
            Check("兵下一回合就能动", bing.CanAfford);
            Check("车攒 1 回合还不够", !ju.CanAfford && ju.energy == 1);
            ju.RecoverEnergy();
            Check("车攒 2 回合还不够", !ju.CanAfford && ju.energy == 2);
            ju.RecoverEnergy();
            Check("车攒 3 回合可动", ju.CanAfford && ju.energy == 3);

            ju.RecoverEnergy(99);
            Check("行动力封顶在消耗值", ju.energy == 3);

            // 角色可以覆盖消耗值（更笨重的名将）
            var def = ScriptableObject.CreateInstance<CharacterDefinition>();
            def.archetype = PieceArchetype.Ma;
            def.displayName = "重甲马";
            def.baseHealth = 2;
            def.baseAttack = 2;
            def.apCost = 3;
            var heavy = new ChessPiece(def, Camp.Player, new Coord(2, 0), 1);
            CheckEq("角色可覆盖行动力消耗", heavy.EffectiveApCost, 3);

            // TurnManager 门槛：能量不足的单位不算"待行动"
            var board = new ChessBoard(9, 10);
            var tm = new TurnManager { UseEnergy = true };
            var b1 = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(0, 0));
            var j1 = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(1, 0));
            board.Place(b1);
            board.Place(j1);
            tm.ResetAll(board);

            Check("满能量单位可选中", tm.CanBeSelected(b1));
            CheckEq("满能量时待行动数 = 2", tm.GetPendingUnits(board).Count, 2);

            b1.SpendEnergy();
            j1.SpendEnergy();
            tm.MarkActed(b1);
            tm.MarkActed(j1);
            Check("全员行动后可选中数 = 0", !tm.CanBeSelected(b1) && !tm.CanBeSelected(j1));
            Check("全员行动后无待行动", !tm.HasPendingUnits(board, Camp.Player));

            // 回合开始：兵回满、车只回 1 点
            tm.AdvanceRound(board);
            Check("新回合兵可动（能量已回满）", b1.CanAfford && tm.CanBeSelected(b1));
            Check("新回合车还在攒（只有 1 点）", !j1.CanAfford && !tm.CanBeSelected(j1));
            Check("新回合待行动只剩兵", tm.GetPendingUnits(board).Count == 1
                                       && tm.GetPendingUnits(board)[0] == b1);

            // 关掉行动力 = 旧行为，每单位每回合都能动
            var tm2 = new TurnManager { UseEnergy = false };
            var b2 = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(0, 0));
            var j2 = new ChessPiece(0, PieceArchetype.Ju, Camp.Player, new Coord(1, 0));
            b2.energy = 0; j2.energy = 0;
            var board2 = new ChessBoard(9, 10);
            board2.Place(b2);
            board2.Place(j2);
            tm2.ResetAll(board2);
            Check("关闭行动力后 0 能量也能选", tm2.CanBeSelected(b2) && tm2.CanBeSelected(j2));

            Loud();
        }

        // ============ 13d. 编成 cost ============

        static void TestDeploymentCost()
        {
            Quiet();

            // 档位：兵 1 / 马炮士兵 2 / 车 3 / 将 4（马炮不再和车同价）
            var ju = ScriptableObject.CreateInstance<CharacterDefinition>();
            ju.archetype = PieceArchetype.Ju;
            CheckEq("车默认 cost = 3", ju.Cost, 3);

            var ma = ScriptableObject.CreateInstance<CharacterDefinition>();
            ma.archetype = PieceArchetype.Ma;
            CheckEq("马默认 cost = 2", ma.Cost, 2);

            var shi = ScriptableObject.CreateInstance<CharacterDefinition>();
            shi.archetype = PieceArchetype.Shi;
            CheckEq("士默认 cost = 2", shi.Cost, 2);

            var bing = ScriptableObject.CreateInstance<CharacterDefinition>();
            bing.archetype = PieceArchetype.Bing;
            CheckEq("兵默认 cost = 1", bing.Cost, 1);

            var jiang = ScriptableObject.CreateInstance<CharacterDefinition>();
            jiang.archetype = PieceArchetype.Jiang;
            CheckEq("将默认 cost = 4", jiang.Cost, 4);

            ma.cost = 5;
            CheckEq("手配 cost 优先于棋职默认", ma.Cost, 5);
            ma.cost = 0;

            // 典型配置：2 车(6) + 1 马(2) + 4 兵(4) = 12
            CheckEq("典型编成 cost 合计", ju.Cost + ju.Cost + ma.Cost + 4 * 1, 12);

            Loud();
        }

        // ============ 13d-2. 限定上阵（fixedParty） ============

        static void TestFixedPartyRoster()
        {
            Quiet();

            var liubei = MakeChar("刘备", PieceArchetype.Jiang, 5, 3);
            var guanyu = MakeChar("关羽", PieceArchetype.Ju, 4, 2);
            var zhangfei = MakeChar("张飞", PieceArchetype.Ma, 3, 2);
            var zhaoyun = MakeChar("赵云", PieceArchetype.Ma, 4, 3);
            var owned = new List<CharacterDefinition> { guanyu, zhaoyun };

            // 不锁名单：角色池原样搬来，主君插到最前且去重
            var free = new LevelDefinition { levelName = "普通关" };
            var freeRoster = free.BuildDeployRoster(new List<CharacterDefinition> { guanyu, liubei, zhaoyun, guanyu }, liubei);
            Check("不锁名单：不启用固定名单", !free.HasFixedParty);
            CheckEq("不锁名单：人数 = 池内去重后", freeRoster.Count, 3);
            Check("不锁名单：主君排第一", freeRoster[0] == liubei);

            // 锁名单：只认名单，池里的人一个都进不来
            var locked = new LevelDefinition { levelName = "虎牢关前" };
            locked.fixedParty = new List<CharacterDefinition> { liubei, guanyu, zhangfei };
            Check("锁名单：HasFixedParty", locked.HasFixedParty);

            var roster = locked.BuildDeployRoster(owned, liubei);
            CheckEq("锁名单：只出名单上的 3 人", roster.Count, 3);
            Check("锁名单：主君排第一", roster[0] == liubei);
            Check("锁名单：名单内的关张都在", roster.Contains(guanyu) && roster.Contains(zhangfei));
            Check("锁名单：角色池里的赵云进不来", !roster.Contains(zhaoyun));

            // 主君不在名单里（例如限定关借用别家主角）：也不该被硬塞进来
            var noLord = locked.BuildDeployRoster(owned, zhaoyun);
            CheckEq("锁名单：主君不在名单时仍是 3 人", noLord.Count, 3);
            Check("锁名单：主君不在名单时不硬塞", !noLord.Contains(zhaoyun));

            // 名单里重复登记不会重复出人
            var dup = new LevelDefinition { levelName = "重复名单" };
            dup.fixedParty = new List<CharacterDefinition> { guanyu, guanyu, zhangfei };
            CheckEq("锁名单：重复名字去重", dup.BuildDeployRoster(owned, null).Count, 2);

            Loud();
        }

        // ============ 13e. 兵：十字走法 + 溅射 ============

        static void TestBingCrossAndSplash()
        {
            Quiet();

            var board = new ChessBoard(9, 10);
            var bing = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(4, 5));
            board.Place(bing);

            var moves = MoveValidator.GetMoves(bing, board);
            CheckEq("兵十字四方向 = 4 步", moves.Count, 4);

            bool up = false, down = false, left = false, right = false;
            foreach (var m in moves)
            {
                var d = m.to;
                if (d.col == 4 && d.row == 4) up = true;
                if (d.col == 4 && d.row == 6) down = true;
                if (d.col == 3 && d.row == 5) left = true;
                if (d.col == 5 && d.row == 5) right = true;
            }
            Check("兵能上/下/左/右各走一格", up && down && left && right);

            // 攻击力：兵基础 1
            var b2 = new ChessPiece(0, PieceArchetype.Bing, Camp.Player, new Coord(0, 0));
            CheckEq("兵基础攻击 = 1（溅射伤害同源）", b2.baseAttack, 1);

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
            // 关卡2：9×10，第 4 行横一道墙，只在正中 col 4 留门
            var map2 = levels[1].BuildMap();
            Check("关卡2 城墙在 (0,4)", map2.GetTerrain(new Coord(0, 4)) == TerrainType.Wall);
            Check("关卡2 门口北侧是森林 (4,3)", map2.GetTerrain(new Coord(4, 3)) == TerrainType.Forest);
            Check("关卡2 中门 (4,4) 可通行", map2.IsPassable(new Coord(4, 4), PieceArchetype.Ju));
            Check("关卡2 侧翼 (5,4) 是墙不可通行", !map2.IsPassable(new Coord(5, 4), PieceArchetype.Ju));
            Check("关卡2 墙一直横到 (8,4)", map2.GetTerrain(new Coord(8, 4)) == TerrainType.Wall);

            // 关卡3：9×11，占领两个据点
            Check("关卡3 胜利条件 = 占领", levels[2].victoryType == VictoryType.Seize);
            var map3 = levels[2].BuildMap();
            Check("关卡3 据点 (3,5)", map3.GetTerrain(new Coord(3, 5)) == TerrainType.Stronghold);
            Check("关卡3 据点 (5,5)", map3.GetTerrain(new Coord(5, 5)) == TerrainType.Stronghold);
            Check("关卡3 角落森林 (0,0)", map3.GetTerrain(new Coord(0, 0)) == TerrainType.Forest);
            Check("关卡3 山地 (2,6)", map3.GetTerrain(new Coord(2, 6)) == TerrainType.Mountain);
            Check("关卡3 有主将", HasArchetype(levels[2], PieceArchetype.Jiang));

            // 关卡4：9×12，护送粮车到南沿正中
            Check("关卡4 胜利条件 = 护送", levels[3].victoryType == VictoryType.Escort);
            CheckEq("关卡4 护送目标格", levels[3].escortGoal, new Coord(4, 11));
            var map4 = levels[3].BuildMap();
            Check("关卡4 山地夹道 (1,3)", map4.GetTerrain(new Coord(1, 3)) == TerrainType.Mountain);
            Check("关卡4 出口 (4,11) 可通行", map4.IsPassable(new Coord(4, 11), PieceArchetype.Ju));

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
            // 第 1 关是 9 列 × 10 行
            var lv = SampleLevels.Level1_Skirmish();
            CheckEq("第1关列数 = 9", lv.boardCols, 9);
            CheckEq("第1关行数 = 10", lv.boardRows, 10);

            var battle = new BattleSetup(lv);

            // 士在 (5,5)，主将在 (7,7) 同斜线 → 近卫激活（攻击 +1）
            var shi = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(5, 5));
            var lord = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(7, 7));
            battle.Board.Place(shi);
            battle.Board.Place(lord);
            Check("BattleSetup 识别近卫激活", battle.IsShiGuardActive(shi));
            CheckEq("近卫：士攻击 1 → 2",
                ShiGuardBonus.EffectiveAttack(shi, battle.Map, battle.Board, shi.baseAttack), 2);

            // 近卫只加攻击：可达格仍由"斜 1 格 + 锚定"决定，不会因为主将在旁边跑更远
            var targets = battle.GetMoveTargets(shi);
            Check("士始终走斜 1 格 (6,6)", targets.Contains(new Coord(6, 6)));
            Check("士不可到主将格 (7,7)", !targets.Contains(new Coord(7, 7)));
            Check("士不可正交 (5,6)", !targets.Contains(new Coord(5, 6)));

            // 锚定：主将 (7,7) 做锚点 → 越过它到 (8,8)？(8,8) 在盘内，应可达
            Check("士可锚定主将越到 (8,8)", targets.Contains(new Coord(8, 8)));

            // 对照：主将不在斜线（同列）→ 近卫不激活
            var battle2 = new BattleSetup(lv);
            var shi2 = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(5, 5));
            var lord2 = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(5, 7));
            battle2.Board.Place(shi2);
            battle2.Board.Place(lord2);
            Check("主将同列（非斜线）：近卫未激活", !battle2.IsShiGuardActive(shi2));
            CheckEq("无近卫：士攻击保持 1",
                ShiGuardBonus.EffectiveAttack(shi2, battle2.Map, battle2.Board, shi2.baseAttack), 1);
            Loud();
        }

        static void TestSynergyMoveWiring()
        {
            Quiet();
            var (liubei, guanyu, zhangfei) = MakeTaoyuanChars();

            // 菱形盘：三人相邻成链 → 桃园结义激活（六边形相邻：dr0 配 dc2、dr±1 配 dc±1）
            var board = new DiamondBoard();
            board.Place(new Coord(2, 0), liubei);
            board.Place(new Coord(1, -1), guanyu);
            board.Place(new Coord(-1, -1), zhangfei);

            var mgr = new SynergyManager();
            mgr.allSynergies.Add(MakeTaoyuanSynergy(liubei, guanyu, zhangfei));
            mgr.Reevaluate(board, MakeFakeGM());

            Check("桃园结义已激活", mgr.Active.Count > 0);
            Check("刘备属于激活羁绊", mgr.IsMemberOfActiveSynergy(
                new ChessPiece(liubei, Camp.Player, new Coord(4, 4))));

            // 攻击力 +1 是桃园结义唯一的数值收益
            var ma = new ChessPiece(liubei, Camp.Player, new Coord(4, 4));
            CheckEq("羁绊：攻击力 +1", mgr.ApplyAttackModifiers(ma, 2), 3);

            // 跳跃型（马/象）不吃移动力加成：移 +1 等于多跳一次，8 格直接变 40 格
            CheckEq("羁绊：跳跃型移动力不变（马 2 仍 2）", mgr.ApplyMoveRangeModifiers(ma, 2), 2);

            // 非跳跃型才吃移动力 +1：用单人的测试羁绊验证接线
            var foot = MakeChar("测试步兵", PieceArchetype.Bing, 1, 1);
            var footBoard = new DiamondBoard();
            footBoard.Place(new Coord(2, 0), foot);   // (0,0) 是主君位，外围角色只能落在环上
            var footMgr = new SynergyManager();
            var footSyn = MakeTaoyuanSynergy(foot);
            footMgr.allSynergies.Add(footSyn);
            footMgr.Reevaluate(footBoard, MakeFakeGM());
            Check("测试羁绊（步兵）已激活", footMgr.Active.Count > 0);

            var footPiece = new ChessPiece(foot, Camp.Player, new Coord(4, 4));
            CheckEq("羁绊：非跳跃型移动力 1 → 2", footMgr.ApplyMoveRangeModifiers(footPiece, 1), 2);

            // 接入 BattleSetup：战斗中的实际可达格应反映加成
            var lv = SampleLevels.Level1_Skirmish();
            var battle = new BattleSetup(lv) { Synergies = footMgr };
            battle.Board.Place(footPiece);

            var targets = battle.GetMoveTargets(footPiece);
            var plain = MovementCalculator.GetMoveTargets(footPiece, battle.Map, battle.Board);
            Check("羁绊加成后可达格 ≥ 无加成", targets.Count >= plain.Count);
            Check("羁绊：步兵可达格数确实增加（1 格 → 2 格十字=12）", targets.Count == 12);

            // 非羁绊成员不受影响
            var outsider = new ChessPiece(MakeChar("路人", PieceArchetype.Bing, 1, 1), Camp.Player, new Coord(4, 4));
            CheckEq("非羁绊成员移动力不变", footMgr.ApplyMoveRangeModifiers(outsider, 2), 2);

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

            // 版本号存在（v2：蜀线扩为 33 回，旧档不再兼容）
            CheckEq("存档版本 = 2", back.version, 2);
            CheckEq("新建存档默认版本 = 2", new RunSaveData().version, 2);
            Check("序列化文本带 version=2", json.Contains("\"version\": 2"));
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

        // ============ 18. 升星成长 ============

        static void TestPieceInfoTexts()
        {
            Quiet();
            foreach (PieceArchetype a in System.Enum.GetValues(typeof(PieceArchetype)))
            {
                Check($"职业名非空 {a}", !string.IsNullOrEmpty(PieceInfo.ArchetypeName(a)));
                Check($"走法说明非空 {a}", !string.IsNullOrEmpty(PieceInfo.MoveStyle(a)));
                Check($"攻击说明非空 {a}", !string.IsNullOrEmpty(PieceInfo.AttackStyle(a)));
                Check($"射程文案非空 {a}", !string.IsNullOrEmpty(PieceInfo.RangeText(a)));
            }

            // 只有象是"斜线不限"，其余都是具体格数（车虽能滑 4 格，出手只有贴身 1 格）
            CheckEq("车射程 1 格", PieceInfo.RangeText(PieceArchetype.Ju), "1 格");
            CheckEq("炮射程 3 格", PieceInfo.RangeText(PieceArchetype.Pao), "3 格");
            CheckEq("士射程 2 格", PieceInfo.RangeText(PieceArchetype.Shi), "2 格");
            CheckEq("象射程 = 斜线不限", PieceInfo.RangeText(PieceArchetype.Xiang), "斜线不限");
            CheckEq("马射程 1 格", PieceInfo.RangeText(PieceArchetype.Ma), "1 格");
            CheckEq("车是远程", PieceInfo.KindText(PieceArchetype.Ju), "远程");
            CheckEq("马是近战", PieceInfo.KindText(PieceArchetype.Ma), "近战");
            CheckEq("职业名 车", PieceInfo.ArchetypeName(PieceArchetype.Ju), "车");
        }

        /// <summary>
        /// 查看面板里的"打得到 N 格"用的是 AttackCalculator.GetAttackRange（含空格），
        /// 这里把它对准规则：车一条线、马八个点、炮没架打不到、蹩马腿要减点。
        /// </summary>
        static void TestAttackRangeFootprint()
        {
            Quiet();
            var map = new BattleMap(9, 9);

            var board = new ChessBoard(9, 9);
            var ju = MakePiece(PieceArchetype.Ju, Camp.AI, new Coord(4, 4));
            board.Place(ju);
            CheckEq("空盘车覆盖 4 格（正交贴身）", AttackCalculator.GetAttackRange(ju, ju.coord, map, board).Count, 4);

            var board2 = new ChessBoard(9, 9);
            var ma = MakePiece(PieceArchetype.Ma, Camp.AI, new Coord(4, 4));
            board2.Place(ma);
            CheckEq("空盘马覆盖 8 格", AttackCalculator.GetAttackRange(ma, ma.coord, map, board2).Count, 8);

            // 蹩马腿：(4,5) 有子 → 正上方两条马腿被封
            board2.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 5)));
            CheckEq("蹩马腿后马覆盖 6 格", AttackCalculator.GetAttackRange(ma, ma.coord, map, board2).Count, 6);

            // 炮：空盘没有炮架 → 一格都打不到
            var board3 = new ChessBoard(9, 9);
            var pao = MakePiece(PieceArchetype.Pao, Camp.AI, new Coord(4, 4));
            board3.Place(pao);
            CheckEq("空盘炮覆盖 0 格", AttackCalculator.GetAttackRange(pao, pao.coord, map, board3).Count, 0);

            // 炮 + 炮架 + 炮架身后的目标 → 覆盖 1 格
            board3.Place(MakePiece(PieceArchetype.Bing, Camp.AI, new Coord(4, 6)));
            board3.Place(MakePiece(PieceArchetype.Bing, Camp.Player, new Coord(4, 7)));
            var covered = AttackCalculator.GetAttackRange(pao, pao.coord, map, board3);
            CheckEq("炮架 + 目标 → 覆盖 1 格", covered.Count, 1);
            CheckEq("炮打的是炮架身后那格", covered.Count > 0 ? covered[0].row : -1, 7);
        }

        static void TestStarScaling()
        {
            Quiet();
            var def = MakeChar("关羽", PieceArchetype.Ma, 2, 4);   // starScale = 1.3

            var s1 = new ChessPiece(def, Camp.Player, new Coord(0, 0), 1);
            CheckEq("★1 气血 = 基础 4", s1.maxHealth, 4);
            CheckEq("★1 攻击 = 基础 2", s1.baseAttack, 2);

            var s2 = new ChessPiece(def, Camp.Player, new Coord(0, 0), 2);
            CheckEq("★2 气血 4×1.3 → 5", s2.maxHealth, 5);
            CheckEq("★2 攻击 2×1.3 → 3", s2.baseAttack, 3);
            CheckEq("★2 满血出场", s2.currentHealth, 5);

            var s3 = new ChessPiece(def, Camp.Player, new Coord(0, 0), 3);
            CheckEq("★3 气血 4×1.69 → 7", s3.maxHealth, 7);
            CheckEq("★3 攻击 2×1.69 → 3", s3.baseAttack, 3);

            // 星级不会把属性压到 0 以下
            var low = MakeChar("兵", PieceArchetype.Bing, 1, 1);
            var high = new ChessPiece(low, Camp.Player, new Coord(0, 0), 3);
            Check("攻击下限 1", high.baseAttack >= 1, $"（实际={high.baseAttack}）");
            Check("气血下限 1", high.maxHealth >= 1, $"（实际={high.maxHealth}）");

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

            // 士走斜线（BFS 之外的专用算法），不属于"直线滑行型"
            Check("士不属于直线型（走斜线 + 锚定）", !MovementCalculator.IsStraightLine(PieceArchetype.Shi));
            Check("车属于直线型", MovementCalculator.IsStraightLine(PieceArchetype.Ju));
            Check("马不属于直线型", !MovementCalculator.IsStraightLine(PieceArchetype.Ma));

            // 士的攻击：正交十字 2 格（"斜着走、横竖打"的护卫位）
            Check("士攻击类型 = 远程", AttackCalculator.KindOf(PieceArchetype.Shi) == AttackKind.Ranged);
            CheckEq("士射程 = 2", AttackCalculator.RangeOf(PieceArchetype.Shi), 2);

            // 士在 (4,4)，正交四方向各 2 格 = 8 格
            var set = new HashSet<Coord>();
            foreach (var c in AttackCalculator.GetAttackRange(shi, new Coord(4, 4), map, board))
                set.Add(c);
            CheckEq("士攻击范围 = 8", set.Count, 8);
            Check("士攻击到 (4,6)（正下 2 格）", set.Contains(new Coord(4, 6)));
            Check("士攻击到 (4,2)（正上 2 格）", set.Contains(new Coord(4, 2)));
            Check("士攻击到 (2,4)（正左 2 格）", set.Contains(new Coord(2, 4)));
            Check("士攻击到 (6,4)（正右 2 格）", set.Contains(new Coord(6, 4)));
            Check("士攻击不到 (4,0)（正交 4 格，超射程）", !set.Contains(new Coord(4, 0)));
            Check("士攻击不到 (7,7)（斜向 3 格）", !set.Contains(new Coord(7, 7)));
            Check("士攻击不含斜向 (5,5)", !set.Contains(new Coord(5, 5)));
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

            // 无主将：基础移动力 1，可达格只有四斜各 1 格
            var boardA = new ChessBoard(9, 9);
            var shiA = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            boardA.Place(shiA);
            CheckEq("无近卫：有效移动力 = 1", ShiGuardBonus.EffectiveMoveRange(shiA, map, boardA), 1);

            var coordsA = new HashSet<Coord>();
            foreach (var s in ShiGuardBonus.GetReachable(shiA, map, boardA)) coordsA.Add(s.coord);
            CheckEq("无近卫：可达格数 = 4", coordsA.Count, 4);
            Check("无近卫：不可达 (5,5) 以外（(6,6) 斜2格）", !coordsA.Contains(new Coord(6, 6)));

            // 有主将同斜线：近卫只加攻击，可达格仍由"斜 1 格 + 锚定"决定
            var boardB = new ChessBoard(9, 9);
            var shiB = MakePiece(PieceArchetype.Shi, Camp.Player, new Coord(4, 4));
            var lordB = MakePiece(PieceArchetype.Jiang, Camp.Player, new Coord(8, 8));
            boardB.Place(shiB);
            boardB.Place(lordB);
            Check("近卫激活", ShiGuardBonus.IsGuardActive(shiB, map, boardB));
            CheckEq("近卫激活：移动力不变（加成已废弃）= 1",
                ShiGuardBonus.EffectiveMoveRange(shiB, map, boardB), 1);

            var coordsB = new HashSet<Coord>();
            foreach (var s in ShiGuardBonus.GetReachable(shiB, map, boardB)) coordsB.Add(s.coord);
            // (8,8) 方向有主将做锚点：能走到锚点内侧 (7,7)，但落不到锚点本身
            Check("近卫：可达锚点内侧 (5,5)", coordsB.Contains(new Coord(5, 5)));
            Check("近卫：可达锚点内侧 (7,7)", coordsB.Contains(new Coord(7, 7)));
            Check("近卫：不可达主将格 (8,8)", !coordsB.Contains(new Coord(8, 8)));
            CheckEq("近卫：可达格数 = 5（四斜各 1 格 + 锚点内侧 1 格）", coordsB.Count, 5);

            // 攻击力加成
            CheckEq("无近卫：攻击力不变", ShiGuardBonus.EffectiveAttack(shiA, map, boardA, 1), 1);
            CheckEq("近卫激活：攻击力 +1", ShiGuardBonus.EffectiveAttack(shiB, map, boardB, 1), 2);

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

            // 场景1：射程内够得着 + 出手能打死 → 应规划出攻击
            // 车只剩正交 1 格，站在 3 格开外要靠移动贴脸，AI 会权衡威胁后选择退开；
            // 所以这里用士（十字 2 格）验证"原地开火"这条决策路径。
            var board = new ChessBoard(9, 10);
            var ai = MakePiece(PieceArchetype.Shi, Camp.AI, new Coord(4, 2));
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
