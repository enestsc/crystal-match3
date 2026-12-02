using System;
using System.Collections.Generic;

namespace Match3Workshop.Core
{
    public enum GameStatus { Playing, Won, Lost }
    public enum FrameKind { Swap, Rollback, Clear, Drop, Refill, Refresh }

    public sealed class LevelDefinition
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int MoveLimit { get; private set; }
        public TileKind Target { get; private set; }
        public int TargetCount { get; private set; }

        public LevelDefinition(int width = 8, int height = 8, int moveLimit = 20,
            TileKind target = TileKind.Emerald, int targetCount = 18)
        {
            if (width < 3 || height < 3 || moveLimit < 1 || targetCount < 1 || (int)target < 0 || (int)target >= BoardRules.TileTypeCount)
                throw new ArgumentOutOfRangeException("width", "Invalid level definition.");
            Width = width; Height = height; MoveLimit = moveLimit; Target = target; TargetCount = targetCount;
        }
    }

    public sealed class BoardFrame
    {
        public FrameKind Kind { get; private set; }
        public TileKind[,] Tiles { get; private set; }
        public int Collected { get; private set; }
        public int Cascade { get; private set; }
        public int MovesLeft { get; private set; }
        public int Score { get; private set; }
        public int ActivatedLines { get; private set; }

        internal BoardFrame(FrameKind kind, TileKind[,] tiles, int collected, int cascade, int movesLeft, int score = 0, int activatedLines = 0)
        {
            Kind = kind; Tiles = (TileKind[,])tiles.Clone(); Collected = collected;
            Cascade = cascade; MovesLeft = movesLeft;
            Score = score; ActivatedLines = activatedLines;
        }
    }

    public sealed class MoveResult
    {
        public bool Accepted { get; internal set; }
        public List<BoardFrame> Frames { get; private set; }
        public MoveResult() { Frames = new List<BoardFrame>(); }
    }

    public sealed class Match3Game
    {
        private TileKind[,] board;
        private readonly Random random;
        public LevelDefinition Level { get; private set; }
        public int MovesLeft { get; private set; }
        public int Collected { get; private set; }
        public int Score { get; private set; }
        public int MaxCascade { get; private set; }
        private int activatedLines;
        public int Stars { get { return Status != GameStatus.Won ? 0 : 1 + (MovesLeft >= 3 ? 1 : 0) + (Score >= Level.TargetCount * 200 ? 1 : 0); } }
        public GameStatus Status { get; private set; }

        public Match3Game(int seed, LevelDefinition level = null, TileKind[,] initialBoard = null)
        {
            Level = level ?? new LevelDefinition();
            random = new Random(seed);
            MovesLeft = Level.MoveLimit;
            if (initialBoard == null) board = BoardRules.CreatePlayableBoard(Level.Width, Level.Height, random);
            else
            {
                if (initialBoard.GetLength(0) != Level.Width || initialBoard.GetLength(1) != Level.Height)
                    throw new ArgumentException("Initial board dimensions do not match the level.");
                board = (TileKind[,])initialBoard.Clone();
                foreach (TileKind tile in board)
                    if ((int)tile < 0 || (int)tile >= BoardRules.TileTypeCount * 3) throw new ArgumentException("Initial board must be full.");
                if (BoardRules.FindMatches(board).Count != 0 || !BoardRules.HasLegalMove(board))
                    throw new ArgumentException("Initial board must be stable and playable.");
            }
        }

        public TileKind[,] Snapshot() { return (TileKind[,])board.Clone(); }

        public MoveResult TryMove(Cell from, Cell to)
        {
            MoveResult result = new MoveResult();
            if (Status != GameStatus.Playing || !BoardRules.Contains(board, from) || !BoardRules.Contains(board, to) || !BoardRules.AreAdjacent(from, to)) return result;
            BoardRules.Swap(board, from, to);
            List<Cell> matches = BoardRules.FindMatches(board);
            bool directSpecial = BoardRules.IsSpecial(board[from.X, from.Y]) || BoardRules.IsSpecial(board[to.X, to.Y]);
            if (directSpecial)
            {
                if (BoardRules.IsSpecial(board[from.X, from.Y]) && !matches.Contains(from)) matches.Add(from);
                if (BoardRules.IsSpecial(board[to.X, to.Y]) && !matches.Contains(to)) matches.Add(to);
            }
            if (matches.Count == 0)
            {
                AddFrame(result, FrameKind.Swap, 0);
                BoardRules.Swap(board, from, to);
                AddFrame(result, FrameKind.Rollback, 0);
                return result;
            }

            result.Accepted = true;
            MovesLeft--;
            AddFrame(result, FrameKind.Swap, 0);
            int cascade = 0;
            while (matches.Count > 0)
            {
                if (++cascade > 1000) throw new InvalidOperationException("Cascade safety limit exceeded.");
                MaxCascade = Math.Max(MaxCascade, cascade);
                matches = BoardRules.ExpandSpecials(board, matches, out activatedLines);
                // A blast consumes the full affected line. It does not also create a new special.
                Dictionary<Cell, TileKind> creations = activatedLines > 0
                    ? new Dictionary<Cell, TileKind>()
                    : BoardRules.SpecialCreations(board, cascade == 1 ? to : new Cell(-1, -1), cascade == 1 ? from : new Cell(-1, -1));
                int cleared = 0;
                foreach (Cell cell in matches)
                {
                    if (creations.ContainsKey(cell)) { board[cell.X, cell.Y] = creations[cell]; continue; }
                    if (BoardRules.ColorOf(board[cell.X, cell.Y]) == Level.Target) Collected++;
                    cleared++;
                    board[cell.X, cell.Y] = TileKind.Empty;
                }
                Score += cleared * 60 * Math.Min(cascade, 5);
                AddFrame(result, FrameKind.Clear, cascade);
                activatedLines = 0;
                BoardRules.Collapse(board);
                AddFrame(result, FrameKind.Drop, cascade);
                BoardRules.Refill(board, random);
                AddFrame(result, FrameKind.Refill, cascade);
                matches = BoardRules.FindMatches(board);
            }
            if (Collected >= Level.TargetCount) { Status = GameStatus.Won; Score += MovesLeft * 100; }
            else if (MovesLeft == 0) Status = GameStatus.Lost;
            else if (!BoardRules.HasLegalMove(board))
            {
                // Regenerate only when stuck; keep the objective and remaining moves.
                board = BoardRules.CreatePlayableBoard(Level.Width, Level.Height, random);
                AddFrame(result, FrameKind.Refresh, cascade);
            }
            return result;
        }

        private void AddFrame(MoveResult result, FrameKind kind, int cascade)
        {
            result.Frames.Add(new BoardFrame(kind, board, Collected, cascade, MovesLeft, Score, activatedLines));
        }
    }
}
