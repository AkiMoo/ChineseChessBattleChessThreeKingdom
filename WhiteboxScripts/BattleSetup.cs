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

            int cols = level != null ? level.boardCols : 9;
            int rows = level != null ? level.boardRows : 10;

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

                piece.isBoss = spawn.isBoss;
                Board.Place(piece);
            }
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
