using UnityEngine;

namespace WuxiaChess.Whitebox
{
    /// <summary>
    /// 整数坐标。col 列（0~6），row 行（0~7）。
    /// 玩家在棋盘下方（row 6~7），AI 在上方（row 0~1）。
    /// 河界在 row 3 与 row 4 之间（玩家视角：过河指 row < 4）。
    /// </summary>
    [System.Serializable]
    public struct Coord
    {
        public int col;
        public int row;

        public Coord(int c, int r) { col = c; row = r; }

        public static Coord operator +(Coord a, Coord b) => new Coord(a.col + b.col, a.row + b.row);
        public static Coord operator -(Coord a, Coord b) => new Coord(a.col - b.col, a.row - b.row);
        public static bool operator ==(Coord a, Coord b) => a.col == b.col && a.row == b.row;
        public static bool operator !=(Coord a, Coord b) => !(a == b);
        public override bool Equals(object obj) => obj is Coord c && this == c;
        public override int GetHashCode() => col * 100 + row;
        public override string ToString() => $"({col},{row})";
    }
}
