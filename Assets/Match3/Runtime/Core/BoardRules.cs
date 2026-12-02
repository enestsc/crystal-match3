using System;
using System.Collections.Generic;

namespace Match3Workshop.Core
{
    public enum TileKind
    {
        Empty = -1, Ruby, Amber, Emerald, Azure, Violet,
        RubyRow, AmberRow, EmeraldRow, AzureRow, VioletRow,
        RubyColumn, AmberColumn, EmeraldColumn, AzureColumn, VioletColumn
    }

    public struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public bool Equals(Cell other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is Cell && Equals((Cell)obj); }
        public override int GetHashCode() { return (X * 397) ^ Y; }
    }

    // Coordinates use y = 0 at the bottom. No Unity types belong in this layer.
    public static class BoardRules
    {
        public const int TileTypeCount = 5;
        public static TileKind ColorOf(TileKind tile) { return tile == TileKind.Empty ? tile : (TileKind)((int)tile % TileTypeCount); }
        public static bool IsSpecial(TileKind tile) { return (int)tile >= TileTypeCount; }
        public static bool IsRow(TileKind tile) { return (int)tile >= 5 && (int)tile < 10; }
        private static bool SameColor(TileKind a, TileKind b) { return ColorOf(a) == ColorOf(b); }

        public static bool Contains(TileKind[,] board, Cell cell)
        {
            return cell.X >= 0 && cell.Y >= 0 && cell.X < board.GetLength(0) && cell.Y < board.GetLength(1);
        }

        public static bool AreAdjacent(Cell a, Cell b)
        {
            return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1;
        }

        public static void Swap(TileKind[,] board, Cell a, Cell b)
        {
            TileKind value = board[a.X, a.Y];
            board[a.X, a.Y] = board[b.X, b.Y];
            board[b.X, b.Y] = value;
        }

        public static List<Cell> FindMatches(TileKind[,] board)
        {
            int width = board.GetLength(0), height = board.GetLength(1);
            bool[,] marked = new bool[width, height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width;)
                {
                    int end = x + 1;
                    while (end < width && SameColor(board[end, y], board[x, y])) end++;
                    if (board[x, y] != TileKind.Empty && end - x >= 3)
                        for (int i = x; i < end; i++) marked[i, y] = true;
                    x = end;
                }
            }
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height;)
                {
                    int end = y + 1;
                    while (end < height && SameColor(board[x, end], board[x, y])) end++;
                    if (board[x, y] != TileKind.Empty && end - y >= 3)
                        for (int i = y; i < end; i++) marked[x, i] = true;
                    y = end;
                }
            }
            List<Cell> matches = new List<Cell>();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (marked[x, y]) matches.Add(new Cell(x, y));
            return matches;
        }

        public static bool HasLegalMove(TileKind[,] board)
        {
            Cell from, to;
            return TryFindLegalMove(board, out from, out to);
        }

        public static bool TryFindLegalMove(TileKind[,] board, out Cell from, out Cell to)
        {
            for (int y = 0; y < board.GetLength(1); y++)
                for (int x = 0; x < board.GetLength(0); x++)
                {
                    from = new Cell(x, y);
                    Cell right = new Cell(x + 1, y), up = new Cell(x, y + 1);
                    if (x + 1 < board.GetLength(0) && MakesMatch(board, from, right)) { to = right; return true; }
                    if (y + 1 < board.GetLength(1) && MakesMatch(board, from, up)) { to = up; return true; }
                }
            from = new Cell(); to = new Cell();
            return false;
        }

        private static bool MakesMatch(TileKind[,] board, Cell a, Cell b)
        {
            if (board[a.X, a.Y] == TileKind.Empty || board[b.X, b.Y] == TileKind.Empty) return false;
            if (IsSpecial(board[a.X, a.Y]) || IsSpecial(board[b.X, b.Y])) return true;
            if (board[a.X, a.Y] == board[b.X, b.Y]) return false;
            Swap(board, a, b);
            bool matched = FindMatches(board).Count > 0;
            Swap(board, a, b);
            return matched;
        }

        public static void Collapse(TileKind[,] board)
        {
            for (int x = 0; x < board.GetLength(0); x++)
            {
                int writeY = 0;
                for (int y = 0; y < board.GetLength(1); y++)
                    if (board[x, y] != TileKind.Empty) board[x, writeY++] = board[x, y];
                while (writeY < board.GetLength(1)) board[x, writeY++] = TileKind.Empty;
            }
        }

        public static Dictionary<Cell, TileKind> SpecialCreations(TileKind[,] board, Cell preferred, Cell alternate)
        {
            Dictionary<Cell, TileKind> result = new Dictionary<Cell, TileKind>();
            for (int axis = 0; axis < 2; axis++)
            {
                int lanes = board.GetLength(axis == 0 ? 1 : 0), length = board.GetLength(axis);
                for (int lane = 0; lane < lanes; lane++) for (int start = 0; start < length;)
                {
                    int end = start + 1;
                    TileKind kind = axis == 0 ? board[start, lane] : board[lane, start];
                    while (end < length && SameColor(kind, axis == 0 ? board[end, lane] : board[lane, end])) end++;
                    if (kind != TileKind.Empty && end - start >= 4)
                    {
                        Cell at = axis == 0 ? new Cell(start + (end - start) / 2, lane) : new Cell(lane, start + (end - start) / 2);
                        foreach (Cell candidate in new[] { alternate, preferred })
                        {
                            int position = axis == 0 ? candidate.X : candidate.Y;
                            int candidateLane = axis == 0 ? candidate.Y : candidate.X;
                            if (candidateLane == lane && position >= start && position < end) at = candidate;
                        }
                        result[at] = (TileKind)((int)ColorOf(kind) + (axis == 0 ? 5 : 10));
                    }
                    start = end;
                }
            }
            return result;
        }

        public static List<Cell> ExpandSpecials(TileKind[,] board, List<Cell> initial, out int activated)
        {
            HashSet<Cell> cells = new HashSet<Cell>(initial);
            Queue<Cell> pending = new Queue<Cell>(initial);
            activated = 0;
            while (pending.Count > 0)
            {
                Cell cell = pending.Dequeue();
                TileKind kind = board[cell.X, cell.Y];
                if (!IsSpecial(kind)) continue;
                activated++;
                int length = board.GetLength(IsRow(kind) ? 0 : 1);
                for (int i = 0; i < length; i++)
                {
                    Cell hit = IsRow(kind) ? new Cell(i, cell.Y) : new Cell(cell.X, i);
                    if (board[hit.X, hit.Y] != TileKind.Empty && cells.Add(hit)) pending.Enqueue(hit);
                }
            }
            List<Cell> sorted = new List<Cell>(cells);
            sorted.Sort((a, b) => a.Y == b.Y ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            return sorted;
        }

        public static void Refill(TileKind[,] board, Random random)
        {
            for (int y = 0; y < board.GetLength(1); y++)
                for (int x = 0; x < board.GetLength(0); x++)
                    if (board[x, y] == TileKind.Empty) board[x, y] = (TileKind)random.Next(TileTypeCount);
        }

        public static TileKind[,] CreatePlayableBoard(int width, int height, Random random)
        {
            if (width < 3 || height < 3) throw new ArgumentOutOfRangeException("width", "Board dimensions must be at least 3.");
            TileKind[,] board = new TileKind[width, height];
            for (int attempt = 0; attempt < 1000; attempt++)
            {
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        TileKind kind;
                        do { kind = (TileKind)random.Next(TileTypeCount); }
                        while ((x >= 2 && board[x - 1, y] == kind && board[x - 2, y] == kind) ||
                               (y >= 2 && board[x, y - 1] == kind && board[x, y - 2] == kind));
                        board[x, y] = kind;
                    }
                if (HasLegalMove(board)) return board;
            }
            throw new InvalidOperationException("Could not generate a playable board.");
        }
    }
}
