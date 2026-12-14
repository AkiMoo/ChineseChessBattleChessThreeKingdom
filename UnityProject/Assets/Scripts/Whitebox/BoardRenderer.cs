using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 火纹式白盒渲染：程序化生成地形方块棋盘 + 方块棋子 + 文字标注，零美术依赖。
    ///   - 按 BattleMap 地形上色（草地/森林/山地/河流/城墙/据点）
    ///   - 选中单位：移动范围（绿） + 攻击范围（红）双色高亮
    ///   - 已行动单位：变灰
    /// 监听 GameManager 事件刷新表现；处理点击选中/移动/攻击。
    /// </summary>
    public class BoardRenderer : MonoBehaviour
    {
        public static BoardRenderer Instance { get; private set; }

        [Header("外观参数")]
        public float cellSize = 1.2f;
        [Tooltip("棋盘越大，格子自动缩小的基准边长（超过此尺寸开始缩小）")]
        public int autoScaleThreshold = 12;
        public Color highlightMove    = new Color(0.30f, 0.90f, 0.35f, 0.55f);
        public Color highlightAttack  = new Color(0.95f, 0.30f, 0.30f, 0.60f);
        public Color highlightSelect  = new Color(1f, 0.90f, 0.20f, 0.70f);
        [Tooltip("查看敌方单位时，它自己的描边色（与我方选中的金色区分开）")]
        public Color highlightInspect = new Color(0.25f, 0.80f, 1f, 0.95f);
        [Tooltip("查看敌方单位时，我方会被攻击到的格子/棋子的颜色")]
        public Color highlightThreat  = new Color(1f, 0.55f, 0.12f, 0.60f);
        [Tooltip("战前布阵：玩家可落子的布阵区颜色")]
        public Color highlightDeploy  = new Color(0.35f, 0.62f, 0.95f, 0.55f);
        [Tooltip("R6 吃子：一刀必杀的敌方棋子，点它直接走过去吃掉并占位")]
        public Color highlightDevour  = new Color(1f, 0.15f, 0.55f, 0.75f);

        // 棋子方块颜色
        public Color playerPieceColor = new Color(0.95f, 0.78f, 0.30f); // 金
        public Color aiPieceColor     = new Color(0.80f, 0.30f, 0.35f); // 朱红
        public Color actedPieceTint   = new Color(0.55f, 0.55f, 0.55f); // 已行动变灰

        // 格子对象（含点击）与对应渲染器
        private GameObject[,] cellObjects;
        private SpriteRenderer[,] cellSprites;

        /// <summary>
        /// 一个棋子的全部表现对象：方块本体 + 名字 + 攻/血 + 血条。
        /// 打包成一个对象，避免用三个字典各存一份、增删棋子时漏同步。
        /// </summary>
        private class PieceView
        {
            public GameObject go;
            public SpriteRenderer body;
            public TextMesh name;
            public TextMesh stat;
            public SpriteRenderer hpBg;
            public SpriteRenderer hpFill;
        }

        // 棋子表现对象
        private readonly Dictionary<ChessPiece, PieceView> pieceViews = new Dictionary<ChessPiece, PieceView>();
        private Sprite whiteSprite;

        // 标签排版参数（本地单位，方块本身是 1×1，随 cellSize 等比缩放）
        const float NameMaxHeight = 0.40f;   // 名字最大字高（尽量接近原来的大字号）
        const float NameMaxWidth  = 0.88f;   // 名字可用宽度
        const float NameAdvance   = 1.08f;   // 中文字宽/字高（不同回退字体不等宽，留余量）
        const float StatHeight    = 0.185f;  // 攻/血那行字高
        const float StatMaxWidth  = 0.92f;   // 攻/血那行可用宽度
        const float StatAdvance   = 0.64f;   // 攻/血混排的平均字宽比（中文 + 数字 + 斜杠）
        const float BarWidth      = 0.74f;   // 血条宽
        const float BarHeight     = 0.08f;   // 血条高
        const float BarY          = -0.375f; // 血条纵向位置
        const float NameY         = 0.22f;   // 名字纵向位置
        const float StatY         = -0.10f;  // 攻/血纵向位置

        // 当前高亮数据
        private List<Coord> currentMoveTargets = new List<Coord>();
        private List<Coord> currentAttackTargets = new List<Coord>();
        // R6：能一刀吃掉（并占位）的敌方格，单独一色，和"只能原地打"区分开
        private List<Coord> currentDevourTargets = new List<Coord>();
        // "查看某单位"时它整片攻击覆盖格（含空格），用来把射程形状画出来
        private List<Coord> currentThreatCells = new List<Coord>();

        // 当前攻击高亮色（查看敌方时换成橙色：表示"我方会被打"）
        private Color curAttackColor;

        // 行动者金框 + 攻击目标红框（画在棋子下方，露出一圈描边）
        private readonly List<SpriteRenderer> targetMarkers = new List<SpriteRenderer>();

        void Awake()
        {
            Instance = this;
            whiteSprite = MakeWhiteSprite();
            curAttackColor = highlightAttack;
        }

        void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnBoardChanged -= RefreshAll;
                GameManager.Instance.OnBoardChanged += RefreshAll;
                RebuildBoard();
            }
        }

        void Start()
        {
            if (GameManager.Instance != null && cellObjects == null)
            {
                GameManager.Instance.OnBoardChanged -= RefreshAll;
                GameManager.Instance.OnBoardChanged += RefreshAll;
                RebuildBoard();
            }
        }

        void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnBoardChanged -= RefreshAll;
        }

        public void RebuildBoard()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Board == null) return;

            if (cellObjects != null)
            {
                foreach (var go in cellObjects)
                    if (go != null) Destroy(go);
            }
            foreach (var kv in pieceViews)
                if (kv.Value != null && kv.Value.go != null) Destroy(kv.Value.go);
            pieceViews.Clear();
            currentMoveTargets.Clear();
            currentAttackTargets.Clear();
            currentDevourTargets.Clear();
            currentThreatCells.Clear();

            foreach (var m in targetMarkers)
                if (m != null) Destroy(m.gameObject);
            targetMarkers.Clear();

            BuildBoardCells();
            RefreshAll();
        }

        // ===== 程序化生成 =====

        Sprite MakeWhiteSprite()
        {
            var tex = new Texture2D(64, 64);
            var px = new Color32(255, 255, 255, 255);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    tex.SetPixel(x, y, px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
        }

        void BuildBoardCells()
        {
            int cols = GameManager.Instance.Board.Cols;
            int rows = GameManager.Instance.Board.Rows;

            // 大棋盘自动缩小格子，避免超出可视区
            // （战棋化后地图尺寸不再受 9×10 限制，最大边长可能到 16+）
            int maxSide = Mathf.Max(cols, rows);
            if (maxSide > autoScaleThreshold)
                cellSize = 1.2f * autoScaleThreshold / maxSide;
            else
                cellSize = 1.2f;

            cellObjects = new GameObject[cols, rows];
            cellSprites = new SpriteRenderer[cols, rows];
            Transform parent = transform;

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    var go = new GameObject($"Cell_{c}_{r}");
                    go.transform.SetParent(parent);
                    go.transform.position = CellToWorld(new Coord(c, r));
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = whiteSprite;
                    sr.color = TerrainColor(c, r);
                    sr.sortingOrder = 0;

                    var col = go.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(cellSize, cellSize);

                    var click = go.AddComponent<CellClick>();
                    click.coord = new Coord(c, r);

                    cellObjects[c, r] = go;
                    cellSprites[c, r] = sr;
                }
            }
        }

        /// <summary>按 BattleMap 地形取色（无地图时回退为草地/河界棋盘格）。</summary>
        Color TerrainColor(int c, int r)
        {
            var gm = GameManager.Instance;
            var map = gm.Map;

            if (map != null)
            {
                var def = map.GetTerrainDef(new Coord(c, r));
                switch (def.type)
                {
                    case TerrainType.Grass:      return ((c + r) % 2 == 0)
                                                     ? new Color(0.85f, 0.78f, 0.62f)
                                                     : new Color(0.72f, 0.63f, 0.45f);
                    case TerrainType.Road:       return new Color(0.80f, 0.75f, 0.65f);
                    case TerrainType.Forest:     return new Color(0.28f, 0.52f, 0.30f);
                    case TerrainType.Mountain:   return new Color(0.52f, 0.45f, 0.38f);
                    case TerrainType.River:      return new Color(0.30f, 0.55f, 0.82f);
                    case TerrainType.Wall:       return new Color(0.22f, 0.22f, 0.25f);
                    case TerrainType.Stronghold: return new Color(0.85f, 0.55f, 0.20f);
                }
            }

            // 回退：旧棋盘格 + 河界
            var board = gm.Board;
            if (board != null && (r == board.RiverRow || r == board.RiverRow - 1))
                return new Color(0.55f, 0.70f, 0.85f);
            return ((c + r) % 2 == 0) ? new Color(0.85f, 0.78f, 0.62f)
                                      : new Color(0.72f, 0.63f, 0.45f);
        }

        public Vector3 CellToWorld(Coord c)
        {
            var board = GameManager.Instance.Board;
            float x = (c.col - board.Cols / 2f + 0.5f) * cellSize;
            int flippedRow = board.Rows - 1 - c.row;
            float y = (flippedRow - board.Rows / 2f + 0.5f) * cellSize;
            return new Vector3(x, y, 0f);
        }

        // ===== 点击处理 =====

        public void OnCellClicked(Coord coord)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.result != GameResult.None) return;

            // 战前布阵：
            //   点敌方棋子 = 查看（职业/攻击距离/射程，敌方命名角色光看名字看不出棋职）；
            //   点我方已上阵棋子 = 收回托盘（托盘会顺带显示它的详情）；
            //   点布阵区空位 = 放下挑中的棋子；其余位置 = 收起查看。
            if (gm.IsDeploying)
            {
                var onBoard = gm.Board.GetAt(coord);
                var watching = gm.GetInspected();

                if (onBoard != null && onBoard == watching) { gm.ClearInspect(); return; }
                if (onBoard != null && onBoard.camp != Camp.Player) { gm.InspectAny(onBoard); return; }
                if (onBoard != null && onBoard.camp == Camp.Player) { gm.ClearInspect(); gm.RecallPiece(onBoard); return; }
                if (gm.TryDeployAt(coord)) { gm.ClearInspect(); return; }
                gm.ClearInspect();
                return;
            }

            var piece = gm.Board.GetAt(coord);
            var selected = gm.GetSelected();
            var inspected = gm.GetInspected();

            // 高亮的来源是"待行动单位"，点击判定也用同一个来源，
            // 否则取消选中后红框还在、却点不动敌人。
            var actor = gm.GetPendingActor() != null ? gm.GetPendingActor() : selected;

            // 0) 再点一次正在查看的敌人 → 收起它的范围
            if (inspected != null && piece == inspected) { gm.InspectPiece(null); return; }

            // 1) 点到自己可操作的单位 → 选中
            if (piece != null && piece.camp == Camp.Player && gm.phase == TurnPhase.Player
                && gm.CanPieceMove(piece) && selected == piece)
            {
                gm.Deselect();
                return;
            }

            if (piece != null && piece.camp == Camp.Player && gm.phase == TurnPhase.Player
                && gm.Turn != null && gm.Turn.CanBeSelected(piece))
            {
                gm.SelectPiece(piece);
                return;
            }

            if (actor == null)
            {
                // 没有选中我方单位时点敌人 → 查看它的移动/攻击范围
                if (piece != null && piece.camp != Camp.Player) { gm.InspectPiece(piece); return; }
                gm.Deselect();
                return;
            }

            // 与高亮保持同一套状态判定，避免"高亮可点但实际无效"
            bool canMove = gm.Turn == null || gm.Turn.CanMove(actor);
            bool canAttack = gm.Turn == null || gm.Turn.CanAttack(actor);

            // 2) R6 吃子优先：一刀必杀的敌方棋子 → 走过去吃掉并占据其格（一步完成）
            //    必须排在普通攻击之前，否则同一格会被"原地打"抢走。
            if (canAttack && gm.GetDevourTargets(actor).Contains(coord))
            {
                gm.PlayerDevour(coord);
                return;
            }

            // 3) 打不死 → 普通攻击（原地打，攻击者不动）
            if (canAttack && gm.GetAttackTargets(actor).Contains(coord))
            {
                gm.PlayerAttack(coord);
                return;
            }

            // 3) 判定移动（已移动过的单位不再允许移动）
            if (canMove && gm.GetMoveTargets(actor).Contains(coord))
            {
                gm.PlayerMoveTo(coord);
                return;
            }

            // 4) 打不到也走不过去的敌方单位 → 查看它（点击判定优先于攻击/移动）
            if (piece != null && piece.camp != Camp.Player) { gm.InspectPiece(piece); return; }

            gm.Deselect();
        }

        // ===== 刷新 =====

        void RefreshAll()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            // 棋盘格子还没生成（开局重建过程中会触发事件）：此时什么都不画，
            // 否则会去索引尚未创建的 cellSprites 数组。
            if (cellSprites == null || cellObjects == null) return;

            currentMoveTargets.Clear();
            currentAttackTargets.Clear();
            currentDevourTargets.Clear();
            currentThreatCells.Clear();

            // 战前布阵：默认只画布阵区；若正在查看某个棋子（多半是敌方），
            // 额外把它的移动/攻击范围画出来，方便决定自己往哪放人。
            if (gm.IsDeploying)
            {
                var watched = gm.GetInspected();
                bool watching = watched != null && gm.result == GameResult.None;
                if (watching)
                {
                    currentMoveTargets = gm.GetMoveTargets(watched);
                    currentAttackTargets = gm.GetAttackTargets(watched);
                    currentThreatCells = gm.GetAttackRangeCells(watched);
                }

                curAttackColor = highlightThreat;
                RefreshCellColors();
                RefreshPieces();
                RefreshTargetMarkers(watching ? watched : null, gm, watching);
                return;
            }

            // 高亮以"待行动单位"为准：移动后即使玩家点了空地取消选中，
            // 只要还没攻击/待机，攻击范围依然显示 —— 否则玩家会忘记
            // 这个棋子还能打谁。
            var actor = gm.GetPendingActor() != null ? gm.GetPendingActor() : gm.GetSelected();
            var inspected = gm.GetInspected();
            bool inspecting = inspected != null && gm.phase == TurnPhase.Player && gm.result == GameResult.None;

            if (inspecting)
            {
                // 查看敌方：同样给绿格（它能走到哪）+ 橙格（它能打到我方谁）
                // + 一片淡橙的攻击覆盖格（它的射程形状，空格也算）。
                currentMoveTargets = gm.GetMoveTargets(inspected);
                currentAttackTargets = gm.GetAttackTargets(inspected);
                currentThreatCells = gm.GetAttackRangeCells(inspected);
            }
            else if (actor != null && gm.phase == TurnPhase.Player && gm.result == GameResult.None)
            {
                // 火纹式：移动与攻击是两次独立机会。
                // 已移动（Moved）的单位不能再移动 → 只显示攻击范围（红），
                // 否则玩家看到绿格会误以为还能走。
                bool canStillMove = gm.Turn == null || gm.Turn.CanMove(actor);
                bool canStillAttack = gm.Turn == null || gm.Turn.CanAttack(actor);

                if (canStillMove) currentMoveTargets = gm.GetMoveTargets(actor);
                if (canStillAttack)
                {
                    currentAttackTargets = gm.GetAttackTargets(actor);
                    currentDevourTargets = gm.GetDevourTargets(actor);   // R6
                }
            }

            // 查看敌方时，"会被打到"用橙色，避免和我方攻击的红框混淆
            curAttackColor = inspecting ? highlightThreat : highlightAttack;

            RefreshCellColors();
            RefreshTargetMarkers(inspecting ? inspected : actor, gm, inspecting);
            RefreshPieces();
        }

        /// <summary>
        /// 给"当前焦点单位"套描边、给"它可攻击的目标棋子"套描边。
        ///
        /// 为什么需要它：攻击范围原本只把格子染红，但棋子方块（0.8 格）盖住了
        /// 格子中心，玩家只能看到一圈极淡的红边，根本看不出能打哪个棋子。
        /// 这里在棋子**下方**（sortingOrder 1）放一块略大于棋子的色块，
        /// 露出的那一圈就成了醒目的描边，一眼就知道该打谁。
        ///
        /// inspecting = true 时焦点是"被查看的敌方单位"：
        ///   焦点用亮青色（区别于我方选中的金框），它打得到的我方棋子用橙色。
        /// </summary>
        void RefreshTargetMarkers(ChessPiece actor, GameManager gm, bool inspecting)
        {
            int used = 0;
            bool show = actor != null && gm.result == GameResult.None
                        && (gm.phase == TurnPhase.Player || gm.IsDeploying);

            if (show)
            {
                // 焦点单位：我方金色 / 被查看的敌方亮青色
                var sr = GetMarker(used++);
                sr.gameObject.SetActive(true);
                sr.transform.position = CellToWorld(actor.coord);
                sr.transform.localScale = Vector3.one * (cellSize * 0.96f);
                sr.color = inspecting
                    ? new Color(highlightInspect.r, highlightInspect.g, highlightInspect.b, 0.95f)
                    : new Color(highlightSelect.r, highlightSelect.g, highlightSelect.b, 0.95f);

                // 可攻击目标：我方红框 / 敌方查看时橙框（我方会被打）
                foreach (var a in currentAttackTargets)
                {
                    if (a.col < 0 || a.col >= gm.Board.Cols || a.row < 0 || a.row >= gm.Board.Rows)
                        continue;

                    var t = GetMarker(used++);
                    t.gameObject.SetActive(true);
                    t.transform.position = CellToWorld(a);
                    t.transform.localScale = Vector3.one * (cellSize * 0.96f);
                    t.color = new Color(curAttackColor.r, curAttackColor.g, curAttackColor.b, 1f);
                }
            }

            for (int i = used; i < targetMarkers.Count; i++)
                if (targetMarkers[i] != null) targetMarkers[i].gameObject.SetActive(false);
        }

        /// <summary>按需创建/复用一个标记 SpriteRenderer。</summary>
        SpriteRenderer GetMarker(int index)
        {
            while (targetMarkers.Count <= index)
            {
                var go = new GameObject("TargetMarker");
                go.transform.SetParent(transform);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = whiteSprite;
                sr.sortingOrder = 1;   // 棋子(2) 之下、格子(0) 之上
                targetMarkers.Add(sr);
            }
            return targetMarkers[index];
        }

        void RefreshCellColors()
        {
            var gm = GameManager.Instance;
            var sel = gm != null ? gm.GetSelected() : null;
            var inspected = gm != null ? gm.GetInspected() : null;

            for (int c = 0; c < gm.Board.Cols; c++)
            {
                for (int r = 0; r < gm.Board.Rows; r++)
                {
                    var coord = new Coord(c, r);
                    Color col = TerrainColor(c, r);

                    if (sel != null && sel.coord == coord)
                        col = Color.Lerp(col, highlightSelect, 0.7f);

                    // 被查看的敌方单位：底格也标亮，和描边呼应
                    if (inspected != null && inspected.coord == coord)
                        col = Color.Lerp(col, highlightInspect, 0.7f);

                    cellSprites[c, r].color = col;
                }
            }

            // 战前布阵：整个布阵区染淡蓝，当前能落子的格子更亮
            if (gm != null && gm.IsDeploying)
            {
                foreach (var c in gm.DeployCells)
                {
                    if (!gm.Board.IsValid(c)) continue;
                    cellSprites[c.col, c.row].color = Color.Lerp(
                        TerrainColor(c.col, c.row), highlightDeploy, 0.35f);
                }
                foreach (var t in gm.GetDeployTargets())
                    cellSprites[t.col, t.row].color = Color.Lerp(
                        TerrainColor(t.col, t.row), highlightDeploy, 0.85f);

                // 正在查看的棋子：范围盖在布阵色之上（布阵色只是背景提示）
                PaintRanges();
                return;
            }

            PaintRanges();
        }

        /// <summary>
        /// 把"当前高亮数据"刷成格子颜色：
        ///   淡橙 = 被查看单位的整片攻击覆盖格（射程形状，空格也算）
        ///   浓橙/红 = 已经能打到人的格子
        ///   绿 = 可移动格
        /// </summary>
        void PaintRanges()
        {
            foreach (var t in currentThreatCells)
            {
                if (t.col < 0 || t.col >= cellSprites.GetLength(0)) continue;
                if (t.row < 0 || t.row >= cellSprites.GetLength(1)) continue;
                cellSprites[t.col, t.row].color = Color.Lerp(
                    TerrainColor(t.col, t.row), curAttackColor, 0.30f);
            }

            foreach (var a in currentAttackTargets)
            {
                if (a.col < 0 || a.col >= cellSprites.GetLength(0)) continue;
                if (a.row < 0 || a.row >= cellSprites.GetLength(1)) continue;
                cellSprites[a.col, a.row].color = Color.Lerp(
                    TerrainColor(a.col, a.row), curAttackColor, 0.75f);
            }

            // R6：能吃掉的格子最后画，盖在普通攻击色上——同一格里"能走进去吃"比"原地打"更值得强调
            foreach (var d in currentDevourTargets)
            {
                if (d.col < 0 || d.col >= cellSprites.GetLength(0)) continue;
                if (d.row < 0 || d.row >= cellSprites.GetLength(1)) continue;
                cellSprites[d.col, d.row].color = Color.Lerp(
                    TerrainColor(d.col, d.row), highlightDevour, 0.85f);
            }

            foreach (var m in currentMoveTargets)
            {
                if (m.col < 0 || m.col >= cellSprites.GetLength(0)) continue;
                if (m.row < 0 || m.row >= cellSprites.GetLength(1)) continue;
                cellSprites[m.col, m.row].color = Color.Lerp(
                    TerrainColor(m.col, m.row), highlightMove, 0.75f);
            }
        }

        void RefreshPieces()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            var toRemove = new List<ChessPiece>();
            foreach (var kv in pieceViews)
                if (!gm.Board.AllPieces.Contains(kv.Key))
                    toRemove.Add(kv.Key);
            foreach (var p in toRemove)
            {
                var dead = pieceViews[p];
                if (dead != null && dead.go != null) Destroy(dead.go);
                pieceViews.Remove(p);
            }

            foreach (var p in gm.Board.AllPieces)
            {
                if (!pieceViews.ContainsKey(p))
                    pieceViews[p] = CreatePieceView(p);
                pieceViews[p].go.transform.position = CellToWorld(p.coord);
                UpdatePieceVisual(p);
            }
        }

        /// <summary>更新棋子方块颜色（含"已行动变灰"）与文字。</summary>
        void UpdatePieceVisual(ChessPiece p)
        {
            if (!pieceViews.TryGetValue(p, out var view) || view == null || view.body == null) return;

            Color baseCol = p.camp == Camp.Player ? playerPieceColor : aiPieceColor;

            // 主君本人：叠一层金，玩家得能在人群里一眼找到他——
            // 他是光环源，丢了他等于整场没了加成，不该靠"记住位置"来玩。
            if (p.isLord)
                baseCol = Color.Lerp(baseCol, new Color(1f, 0.84f, 0.32f), 0.30f);

            // 已行动（本回合结束）→ 深灰；我方步数用尽 → 浅灰。
            // 只标我方：敌方由 AI 自动行动，变灰没有信息量。
            // 步数用尽这一条必须有——否则棋子和平时一样亮，玩家点上去毫无反应，会以为卡死。
            if (p.camp == Camp.Player && GameManager.Instance != null && GameManager.Instance.Turn != null)
            {
                var turn = GameManager.Instance.Turn;
                bool acted = turn.GetState(p) == UnitState.Acted;
                bool outOfActions = turn.ActionsLeft(Camp.Player) <= 0;
                if (acted)
                    baseCol = Color.Lerp(baseCol, actedPieceTint, 0.65f);
                else if (outOfActions)
                    baseCol = Color.Lerp(baseCol, actedPieceTint, 0.3f);
            }
            view.body.color = baseCol;

            UpdatePieceLabel(p, view);
        }

        /// <summary>
        /// 刷新棋子上的名字、攻/血与血条。
        ///
        /// 排版约束：棋子方块本地尺寸恒为 1×1（由 cellSize 等比缩放），
        /// 所以标签全部用本地单位排版 —— 大棋盘缩格子时文字跟着方块一起缩，不会跑出框。
        ///   - 名字：按字数自适应字高（中文近似方块字，3 字宽≈3×字高）
        ///   - 攻/血：固定小字，一行保证放得下
        ///   - 血条：仅 maxHealth &gt; 1 的单位显示（1 血单位永远是满格，没有信息量）
        /// </summary>
        void UpdatePieceLabel(ChessPiece p, PieceView view)
        {
            int atk = GameManager.Instance != null ? GameManager.Instance.GetEffectiveAttack(p) : p.baseAttack;

            if (view.name != null)
            {
                view.name.text = p.displayName;
                FitNameText(view.name, p.displayName);
                view.name.color = Color.black;
            }

            if (view.stat != null)
            {
                // 行动力没攒够时把进度写出来（"蓄1/3"），否则玩家只看名字猜不出为什么点不动。
                // 满能量不显示，避免每个棋子都挂一串没用的数字；旧回合制下也没有"蓄力"这回事。
                bool starved = GameManager.Instance != null && GameManager.Instance.Turn != null
                               && GameManager.Instance.Turn.UseEnergy && !p.CanAfford;
                view.stat.text = starved
                    ? $"蓄{p.energy}/{p.EffectiveApCost} 攻{atk}"
                    : $"攻{atk} 血{p.currentHealth}/{p.maxHealth}";
                FitStatText(view.stat, view.stat.text);
                view.stat.color = starved ? new Color(0.25f, 0.35f, 0.65f)
                    : p.currentHealth >= p.maxHealth ? Color.black
                    : p.currentHealth > 1 ? new Color(0.55f, 0.35f, 0f)
                    : new Color(0.75f, 0.05f, 0.05f);
            }

            bool showBar = p.maxHealth > 1;
            if (view.hpBg != null) view.hpBg.gameObject.SetActive(showBar);
            if (view.hpFill != null)
            {
                view.hpFill.gameObject.SetActive(showBar);
                if (showBar)
                {
                    float ratio = Mathf.Clamp01(p.HealthRatio);
                    float w = Mathf.Max(0.001f, BarWidth * ratio);
                    view.hpFill.transform.localScale = new Vector3(w, BarHeight, 1f);
                    view.hpFill.transform.localPosition =
                        new Vector3(-BarWidth * 0.5f + w * 0.5f, BarY, -0.06f);
                    view.hpFill.color = Color.Lerp(
                        new Color(0.85f, 0.22f, 0.20f), new Color(0.25f, 0.78f, 0.32f), ratio);
                }
            }
        }

        /// <summary>
        /// 名字自适应：字高上限 0.40，且 字数×字宽 不超过方块内宽。
        /// TextMesh 的实际字高 ≈ characterSize × fontSize / 10；
        /// 中文字宽略大于字高（不同回退字体不等宽），按 1.08 倍预留，避免贴边被裁。
        /// </summary>
        static void FitNameText(TextMesh tm, string text)
        {
            int len = string.IsNullOrEmpty(text) ? 1 : text.Length;
            float h = Mathf.Min(NameMaxHeight, NameMaxWidth / (len * NameAdvance));
            tm.fontSize = 64;                 // 字号只决定字形图集精度，越大放大后越清晰
            tm.characterSize = h * 10f / tm.fontSize;
        }

        /// <summary>
        /// 攻/血那行自适应：正常用 0.185 字高，属性位数变多（如"攻10 血12/12"）时等比缩小，
        /// 保证一行永远放得进方块。
        /// </summary>
        static void FitStatText(TextMesh tm, string text)
        {
            int len = string.IsNullOrEmpty(text) ? 1 : text.Length;
            float h = Mathf.Min(StatHeight, StatMaxWidth / (len * StatAdvance));
            tm.fontSize = 44;
            tm.characterSize = h * 10f / tm.fontSize;
        }

        PieceView CreatePieceView(ChessPiece p)
        {
            var view = new PieceView();

            var go = new GameObject($"Piece_{p.displayName}_{p.id}");
            go.transform.SetParent(transform);
            go.transform.localScale = new Vector3(cellSize * 0.86f, cellSize * 0.86f, 1f);
            view.go = go;

            view.body = go.AddComponent<SpriteRenderer>();
            view.body.sprite = whiteSprite;
            view.body.color = p.camp == Camp.Player ? playerPieceColor : aiPieceColor;
            view.body.sortingOrder = 2;

            view.name = MakeLabel(go.transform, "NameLabel", 64, new Vector3(0f, NameY, -0.05f), 4);
            view.stat = MakeLabel(go.transform, "StatLabel", 44, new Vector3(0f, StatY, -0.05f), 4);

            // 血条：黑底 + 彩色填充（order 3，压在字下面）
            view.hpBg = MakeBar(go.transform, "HpBg", new Color(0f, 0f, 0f, 0.45f), BarWidth);
            view.hpFill = MakeBar(go.transform, "HpFill", new Color(0.25f, 0.78f, 0.32f), BarWidth);

            pieceViews[p] = view;
            UpdatePieceVisual(p);

            return view;
        }

        static TextMesh MakeLabel(Transform parent, string name, int fontSize, Vector3 localPos, int order)
        {
            var txtGo = new GameObject(name);
            txtGo.transform.SetParent(parent);
            txtGo.transform.localPosition = localPos;
            var tm = txtGo.AddComponent<TextMesh>();
            tm.fontSize = fontSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.black;
            var mr = txtGo.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = order;
            return tm;
        }

        SpriteRenderer MakeBar(Transform parent, string name, Color color, float width)
        {
            var barGo = new GameObject(name);
            barGo.transform.SetParent(parent);
            barGo.transform.localPosition = new Vector3(0f, BarY, -0.06f);
            barGo.transform.localScale = new Vector3(width, BarHeight, 1f);
            var sr = barGo.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.color = color;
            sr.sortingOrder = 3;
            return sr;
        }
    }
}
