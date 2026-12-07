using System.Collections.Generic;
using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 棋盘核心数据。负责棋子容器、坐标校验、放置与移除。
    /// 不负责渲染，渲染由 BoardRenderer 负责。
    /// </summary>
    public class ChessBoard
    {
        /// 列数（可在构造时指定，支持不同关卡不同尺寸）
        public int Cols { get; }
        /// 行数
        public int Rows { get; }
        /// 河界行：row >= RiverRow 为玩家半场（南），< 则 AI 半场（北）
        public int RiverRow { get; }

        // 用二维数组快速查找；同时保留列表便于遍历
        private ChessPiece[,] grid;
        private List<ChessPiece> allPieces = new List<ChessPiece>();
        private int nextId = 1;

        /// 默认标准象棋尺寸 9×10
        public ChessBoard() : this(9, 10) { }

        /// 自定义棋盘尺寸。RiverRow 默认取行数一半。
        public ChessBoard(int cols, int rows) : this(cols, rows, rows / 2) { }

        /// 完全自定义尺寸与河界位置。
        public ChessBoard(int cols, int rows, int riverRow)
        {
            Cols = cols;
            Rows = rows;
            RiverRow = riverRow;
            grid = new ChessPiece[cols, rows];
        }

        public IReadOnlyList<ChessPiece> AllPieces => allPieces;

        public bool IsValid(Coord c) => c.col >= 0 && c.col < Cols && c.row >= 0 && c.row < Rows;

        public ChessPiece GetAt(Coord c)
        {
            if (!IsValid(c)) return null;
            return grid[c.col, c.row];
        }

        public bool IsEmpty(Coord c) => GetAt(c) == null;

        public void Place(ChessPiece p)
        {
            Debug.Assert(IsValid(p.coord), $"无效坐标 {p.coord}");
            Debug.Assert(IsEmpty(p.coord), $"坐标 {p.coord} 已被占用");
            p.id = nextId++;
            grid[p.coord.col, p.coord.row] = p;
            allPieces.Add(p);
        }

        /// <summary>
        /// 将棋子移动到新坐标。调用方需自行确保合法（走法验证 + 目标处理）。
        /// </summary>
        public void Move(ChessPiece p, Coord to)
        {
            grid[p.coord.col, p.coord.row] = null;
            p.coord = to;
            grid[to.col, to.row] = p;
        }

        /// <summary>
        /// 移除棋子（被吃）。返回该棋子。
        /// </summary>
        public ChessPiece Remove(Coord c)
        {
            var p = GetAt(c);
            if (p == null) return null;
            grid[c.col, c.row] = null;
            allPieces.Remove(p);
            return p;
        }

        public List<ChessPiece> GetCamp(Camp camp)
        {
            var list = new List<ChessPiece>();
            foreach (var p in allPieces)
                if (p.camp == camp) list.Add(p);
            return list;
        }
    }
}
