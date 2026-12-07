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

        // 棋子方块颜色
        public Color playerPieceColor = new Color(0.95f, 0.78f, 0.30f); // 金
        public Color aiPieceColor     = new Color(0.80f, 0.30f, 0.35f); // 朱红
        public Color actedPieceTint   = new Color(0.55f, 0.55f, 0.55f); // 已行动变灰

        // 格子对象（含点击）与对应渲染器
        private GameObject[,] cellObjects;
        private SpriteRenderer[,] cellSprites;

        // 棋子表现对象
        private Dictionary<ChessPiece, GameObject> pieceViews = new Dictionary<ChessPiece, GameObject>();
        private Dictionary<ChessPiece, SpriteRenderer> pieceSprites = new Dictionary<ChessPiece, SpriteRenderer>();
        private Dictionary<ChessPiece, TextMesh> pieceLabels = new Dictionary<ChessPiece, TextMesh>();
        private Sprite whiteSprite;

        // 当前高亮数据
        private List<Coord> currentMoveTargets = new List<Coord>();
        private List<Coord> currentAttackTargets = new List<Coord>();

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
                if (kv.Value != null) Destroy(kv.Value);
            pieceViews.Clear();
            pieceSprites.Clear();
            pieceLabels.Clear();
            currentMoveTargets.Clear();
            currentAttackTargets.Clear();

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

            // 2) 优先判定攻击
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

            currentMoveTargets.Clear();
            currentAttackTargets.Clear();

            // 高亮以"待行动单位"为准：移动后即使玩家点了空地取消选中，
            // 只要还没攻击/待机，攻击范围依然显示 —— 否则玩家会忘记
            // 这个棋子还能打谁。
            var actor = gm.GetPendingActor() != null ? gm.GetPendingActor() : gm.GetSelected();
            var inspected = gm.GetInspected();
            bool inspecting = inspected != null && gm.phase == TurnPhase.Player && gm.result == GameResult.None;

            if (inspecting)
            {
                // 查看敌方：同样给绿格（它能走到哪）+ 橙格（它能打到我方谁）。
                currentMoveTargets = gm.GetMoveTargets(inspected);
                currentAttackTargets = gm.GetAttackTargets(inspected);
            }
            else if (actor != null && gm.phase == TurnPhase.Player && gm.result == GameResult.None)
            {
                // 火纹式：移动与攻击是两次独立机会。
                // 已移动（Moved）的单位不能再移动 → 只显示攻击范围（红），
                // 否则玩家看到绿格会误以为还能走。
                bool canStillMove = gm.Turn == null || gm.Turn.CanMove(actor);
                bool canStillAttack = gm.Turn == null || gm.Turn.CanAttack(actor);

                if (canStillMove) currentMoveTargets = gm.GetMoveTargets(actor);
                if (canStillAttack) currentAttackTargets = gm.GetAttackTargets(actor);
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
            bool show = actor != null && gm.phase == TurnPhase.Player && gm.result == GameResult.None;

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

            // 攻击范围（我方红 / 查看敌方时橙）
            foreach (var a in currentAttackTargets)
                cellSprites[a.col, a.row].color = Color.Lerp(
                    TerrainColor(a.col, a.row), curAttackColor, 0.75f);

            // 移动范围（绿）
            foreach (var m in currentMoveTargets)
                cellSprites[m.col, m.row].color = Color.Lerp(
                    TerrainColor(m.col, m.row), highlightMove, 0.75f);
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
                Destroy(pieceViews[p]);
                pieceViews.Remove(p);
                pieceSprites.Remove(p);
                pieceLabels.Remove(p);
            }

            foreach (var p in gm.Board.AllPieces)
            {
                if (!pieceViews.ContainsKey(p))
                    pieceViews[p] = CreatePieceView(p);
                pieceViews[p].transform.position = CellToWorld(p.coord);
                UpdatePieceVisual(p);
            }
        }

        /// <summary>更新棋子方块颜色（含"已行动变灰"）与文字。</summary>
        void UpdatePieceVisual(ChessPiece p)
        {
            if (pieceSprites.TryGetValue(p, out var sr) && sr != null)
            {
                Color baseCol = p.camp == Camp.Player ? playerPieceColor : aiPieceColor;

                // 已行动（本回合结束）→ 变灰
                if (GameManager.Instance != null && GameManager.Instance.Turn != null
                    && GameManager.Instance.Turn.GetState(p) == UnitState.Acted)
                {
                    baseCol = Color.Lerp(baseCol, actedPieceTint, 0.65f);
                }
                sr.color = baseCol;
            }
            UpdatePieceLabel(p);
        }

        void UpdatePieceLabel(ChessPiece p)
        {
            if (!pieceLabels.TryGetValue(p, out var tm) || tm == null) return;

            int atk = GameManager.Instance != null ? GameManager.Instance.GetEffectiveAttack(p) : p.baseAttack;
            tm.text = $"{p.displayName}\n攻{atk} 血{p.currentHealth}/{p.maxHealth}";
            tm.fontSize = 40;

            if (p.currentHealth >= p.maxHealth) tm.color = Color.black;
            else if (p.currentHealth > 1) tm.color = new Color(0.55f, 0.35f, 0f);
            else tm.color = new Color(0.75f, 0.05f, 0.05f);
        }

        GameObject CreatePieceView(ChessPiece p)
        {
            var go = new GameObject($"Piece_{p.displayName}_{p.id}");
            go.transform.SetParent(transform);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = whiteSprite;
            sr.color = p.camp == Camp.Player ? playerPieceColor : aiPieceColor;
            sr.sortingOrder = 2;
            go.transform.localScale = new Vector3(cellSize * 0.8f, cellSize * 0.8f, 1f);

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform);
            txtGo.transform.localPosition = Vector3.zero;
            var tm = txtGo.AddComponent<TextMesh>();
            tm.text = p.displayName;
            tm.fontSize = 40;
            tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = Color.black;
            tm.alignment = TextAlignment.Center;
            txtGo.GetComponent<MeshRenderer>().sortingOrder = 3;

            pieceSprites[p] = sr;
            pieceLabels[p] = tm;
            UpdatePieceVisual(p);

            return go;
        }
    }
}
