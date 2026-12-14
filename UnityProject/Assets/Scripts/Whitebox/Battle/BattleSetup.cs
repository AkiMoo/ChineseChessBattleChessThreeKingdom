using System.Collections.Generic;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 一场战斗的完整运行时状态（火纹式）：
    ///   地图 + 棋盘 + 回合管理器 + 胜利条件配置
    ///
    /// 这是把"关卡定义"与"战斗逻辑"粘合起来的层，
    /// 也是各系统（移动/攻击/回合/胜利）的入口。
    /// </summary>
    public class BattleSetup
    {
        public BattleMap Map { get; private set; }
        public ChessBoard Board { get; private set; }
        public TurnManager Turn { get; private set; }
        public LevelDefinition Level { get; private set; }

        /// <summary>羁绊管理器（可选注入；为空则羁绊不影响移动）。</summary>
        public SynergyManager Synergies { get; set; }

        /// <summary>当前战斗结果。</summary>
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;

        public BattleSetup(LevelDefinition level)
        {
            Level = level;

            // 尺寸约束在这里再兜一次：资产可能是脚本/老数据写进来的，未必走过 OnValidate。
            // 区间是列 9–16、行 10–16，超出区间的坐标后面会被丢弃（而不是把盘面改小）。
            if (level != null) level.ClampBoardSize();

            int cols = level != null ? level.boardCols : LevelDefinition.MinCols;
            int rows = level != null ? level.boardRows : LevelDefinition.MinRows;

            Map = level != null ? level.BuildMap() : new BattleMap(cols, rows);
            Board = new ChessBoard(cols, rows);
            Turn = new TurnManager();
        }

        /// <summary>从关卡配置部署敌方棋子。</summary>
        public void DeployEnemies()
        {
            if (Level == null || Level.enemyPieces == null) return;

            foreach (var spawn in Level.enemyPieces)
            {
                var at = new Coord(spawn.col, spawn.row);
                if (!Map.IsValid(at) || !Board.IsEmpty(at)) continue;
                if (!Map.IsPassable(at, spawn.archetype)) continue;

                ChessPiece piece;
                if (spawn.character != null)
                    piece = new ChessPiece(spawn.character, Camp.AI, at);
                else
                    piece = new ChessPiece(0, spawn.archetype, Camp.AI, at, null);

                ApplyEnemyGrowth(piece, spawn);
                piece.isBoss = spawn.isBoss;
                Board.Place(piece);
            }
        }

        /// <summary>
        /// 敌方练度结算：星级每 +1 就 +1 气血 / +1 攻击，再叠加 Boss 强化。
        ///
        /// 为什么用加法而不是乘 1.3^(star-1)：
        ///   普通敌兵的基础值只有 1/1（兵、马），乘 1.3 再取整仍然是 1，
        ///   前两次升星完全看不到变化；加法保证每一档练度都能被玩家感知。
        /// </summary>
        static void ApplyEnemyGrowth(ChessPiece piece, EnemyPieceSpawn spawn)
        {
            int star = spawn.star < 1 ? 1 : spawn.star;
            int extra = star - 1 + spawn.bonusHealth;
            int atk = star - 1 + spawn.bonusAttack;

            if (extra > 0)
            {
                piece.maxHealth += extra;
                piece.currentHealth = piece.maxHealth;
            }
            if (atk > 0) piece.baseAttack += atk;
        }

        // ===== 回合中途增援 =====

        /// <summary>一波增援的投放结果（供上层做提示/高亮）。</summary>
        public class WaveResult
        {
            public ReinforcementWave wave;
            public readonly List<ChessPiece> spawned = new List<ChessPiece>();
        }

        /// <summary>
        /// 投放指定回合的增援波次，返回本回合实际进场的每一波（没到场的波不会出现在结果里）。
        /// 这里只负责"摆子"，什么时候调用由 GameManager 的回合流程决定。
        /// </summary>
        public List<WaveResult> DeployWavesAt(int turn)
        {
            var results = new List<WaveResult>();
            if (Level == null || Level.reinforcementWaves == null) return results;

            foreach (var wave in Level.reinforcementWaves)
            {
                if (wave == null || wave.turn != turn) continue;

                var r = new WaveResult { wave = wave };

                // 带队敌将先上：占最靠近中线的空位
                if (wave.leader != null)
                    SpawnWaveUnit(r.spawned, wave.leader.archetype, wave.leader, wave.star);

                if (wave.troops != null)
                    foreach (var arch in wave.troops)
                        SpawnWaveUnit(r.spawned, arch, null, wave.star);

                results.Add(r);
            }
            return results;
        }

        /// <summary>
        /// 在敌方上沿（row 0 ~ rows/2）找空位投放一个增援单位。
        /// 列从中线向两侧扩散，免得一波兵全挤在同一边；
        /// 上沿塞满就少摆一个（宁可少来，也不覆盖已有单位）。
        /// </summary>
        bool SpawnWaveUnit(List<ChessPiece> into, PieceArchetype arch, CharacterDefinition def, int star)
        {
            int cols = Board.Cols;
            int rows = Board.Rows;
            int half = rows / 2 < 1 ? 1 : rows / 2;

            for (int r = 0; r < half; r++)
            {
                for (int d = 0; d < cols; d++)
                {
                    int c = cols / 2 + ((d % 2 == 0) ? d / 2 : -(d + 1) / 2);
                    if (c < 0 || c >= cols) continue;

                    var at = new Coord(c, r);
                    if (!Map.IsPassable(at, arch) || !Board.IsEmpty(at)) continue;

                    var piece = def != null
                        ? new ChessPiece(def, Camp.AI, at)
                        : new ChessPiece(0, arch, Camp.AI, at, null);

                    // 增援同样吃练度，否则后期波次一来就是一群 1★ 送人头
                    ApplyEnemyGrowth(piece, new EnemyPieceSpawn(arch, c, r) { star = star < 1 ? 1 : star });

                    Board.Place(piece);
                    into.Add(piece);
                    return true;
                }
            }
            return false;
        }

        /// <summary>把玩家棋子部署到指定坐标（由上层传入布阵结果）。</summary>
        public bool DeployPlayer(ChessPiece piece, Coord at)
        {
            if (piece == null) return false;
            if (!Map.IsValid(at) || !Board.IsEmpty(at)) return false;
            if (!Map.IsPassable(at, piece.archetype)) return false;

            piece.coord = at;
            piece.camp = Camp.Player;
            Board.Place(piece);
            return true;
        }

        /// <summary>战斗开始：重置回合管理器。</summary>
        public void Begin()
        {
            Turn.ResetAll(Board);
            Outcome = BattleOutcome.Ongoing;
        }

        /// <summary>
        /// 每步操作后调用，刷新战斗结果。
        /// </summary>
        public BattleOutcome RefreshOutcome()
        {
            if (Level == null) return Outcome;

            Outcome = VictoryCondition.Evaluate(
                Level.victoryType,
                Board,
                Turn.TurnNumber,
                Level.turnLimit,
                Level.strongholds,
                Level.escortGoal,
                Level.escortUnitId);

            return Outcome;
        }

        /// <summary>是否已分出胜负。</summary>
        public bool IsFinished => Outcome != BattleOutcome.Ongoing;

        // ===== 便捷查询（供 UI 使用）=====

        /// <summary>
        /// 当前选中棋子的可移动格。加成来源（可叠加）：
        ///   ① 士·近卫：与己方主将同斜线时移动力 +1
        ///   ② 羁绊：移动力加成（ModifyMoveRange）与走法扩展（ModifyMoveTargets）
        /// </summary>
        public List<Coord> GetMoveTargets(ChessPiece piece)
        {
            if (piece == null) return new List<Coord>();

            List<Coord> targets;

            // 士：走近卫加成路径
            if (piece.archetype == PieceArchetype.Shi)
            {
                var steps = ShiGuardBonus.GetReachable(piece, Map, Board);
                targets = new List<Coord>();
                foreach (var s in steps) targets.Add(s.coord);
            }
            else
            {
                targets = MovementCalculator.GetMoveTargets(piece, Map, Board);
            }

            // 羁绊：移动力加成 + 走法扩展
            if (Synergies != null)
            {
                int baseRange = MovementCalculator.DefaultMoveRange(piece.archetype);
                if (piece.moveRange > 0) baseRange = piece.moveRange;
                int boosted = Synergies.ApplyMoveRangeModifiers(piece, baseRange);

                if (boosted != baseRange)
                    targets = RecomputeWithRange(piece, boosted);

                Synergies.ApplyMoveTargetModifiers(piece, targets, Map, Board);
            }

            return targets;
        }

        /// <summary>用指定移动力重算可达格（临时提升，计算后还原，不污染棋子状态）。</summary>
        List<Coord> RecomputeWithRange(ChessPiece piece, int range)
        {
            int saved = piece.moveRange;
            piece.moveRange = range;

            List<Coord> coords;
            if (piece.archetype == PieceArchetype.Shi)
            {
                var steps = ShiGuardBonus.GetReachable(piece, Map, Board);
                coords = new List<Coord>();
                foreach (var s in steps) coords.Add(s.coord);
            }
            else
            {
                coords = MovementCalculator.GetMoveTargets(piece, Map, Board);
            }

            piece.moveRange = saved;
            return coords;
        }

        /// <summary>当前棋子在 from 位置的可攻击格。</summary>
        public List<Coord> GetAttackRange(ChessPiece piece, Coord from)
            => piece == null ? new List<Coord>() : AttackCalculator.GetAttackRange(piece, from, Map, Board);

        /// <summary>该格地形定义（用于 UI 显示）。</summary>
        public TerrainDef TerrainAt(Coord c) => Map.GetTerrainDef(c);

        /// <summary>士当前是否处于「近卫」状态（供 UI 显示）。</summary>
        public bool IsShiGuardActive(ChessPiece piece)
            => piece != null && ShiGuardBonus.IsGuardActive(piece, Map, Board);
    }
}
