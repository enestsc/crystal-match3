using System;
using System.Collections.Generic;
using Match3Workshop.Core;
using Match3Workshop.Presentation;

namespace Match3Workshop.Tests
{
    // Shared by the PowerShell check and Unity's editor menu. No test package needed.
    public static class CoreRuleTests
    {
        public static string[] RunAll()
        {
            List<string> passed = new List<string>();
            List<Exception> failures = new List<Exception>();
            Check("Horizontal runs of 3 and 4 are collected", HorizontalRuns, passed, failures);
            Check("Vertical matches are detected", VerticalRun, passed, failures);
            Check("Cross intersection is counted once", CrossMatch, passed, failures);
            Check("Diagonal and empty tiles do not match", DiagonalAndEmpty, passed, failures);
            Check("Gravity preserves surviving tile order", Gravity, passed, failures);
            Check("Refill fills holes without replacing survivors", Refill, passed, failures);
            Check("Generated boards are stable and playable (100 seeds)", Generation, passed, failures);
            Check("Legal move search leaves board unchanged", SearchDoesNotMutate, passed, failures);
            Check("Deadlocked boards are detected", DeadlockDetection, passed, failures);
            Check("Deadlock refresh preserves move and collection counters", DeadlockRefresh, passed, failures);
            Check("Invalid swaps restore tiles and preserve moves", InvalidSwap, passed, failures);
            Check("Non-adjacent and out-of-range swaps are rejected", BadCoordinates, passed, failures);
            Check("A valid move costs exactly one move", ValidMove, passed, failures);
            Check("Objective counts cleared target gems", Objective, passed, failures);
            Check("Reaching objective on final move wins", FinalMoveWin, passed, failures);
            Check("Missing objective on final move loses", FinalMoveLose, passed, failures);
            Check("Finished games reject further input", TerminalInput, passed, failures);
            Check("Snapshots and animation frames are isolated", SnapshotIsolation, passed, failures);
            Check("Seeded games reproduce moves and refills", Determinism, passed, failures);
            Check("Cascades happen without consuming extra moves", Cascades, passed, failures);
            Check("Automated games preserve stable playable state", StressGames, passed, failures);
            Check("Hints return a valid adjacent swap without modifying the board", Hints, passed, failures);
            Check("Animation destinations reproduce every model frame", AnimationFrames, passed, failures);
            Check("Rollback animation restores the exact starting board", RollbackAnimation, passed, failures);
            Check("Four in a row creates a row crystal at the moved destination", RowSpecial, passed, failures);
            Check("Four in a column creates a column crystal", ColumnSpecial, passed, failures);
            Check("Special blast chains intersect without double collection", BlastChain, passed, failures);
            Check("Special swap activates without a color match", DirectActivation, passed, failures);
            Check("Score rewards clears and remaining moves; rollback scores nothing", Scoring, passed, failures);
            Check("Special creation animation preserves the transformed gem", SpecialAnimation, passed, failures);
            Check("Three campaign levels remain stable during automated play", CampaignPlay, passed, failures);
            if (failures.Count > 0) throw new AggregateException("Core rule checks failed", failures);
            return passed.ToArray();
        }

        private static void Check(string name, Action test, List<string> passed, List<Exception> failures)
        {
            try { test(); passed.Add("PASS: " + name); }
            catch (Exception exception) { failures.Add(new Exception(name, exception)); }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static TileKind[,] Fixture()
        {
            TileKind[,] board = new TileKind[3, 3];
            board[0, 0] = TileKind.Ruby; board[1, 0] = TileKind.Azure; board[2, 0] = TileKind.Ruby;
            board[0, 1] = TileKind.Amber; board[1, 1] = TileKind.Ruby; board[2, 1] = TileKind.Violet;
            board[0, 2] = TileKind.Emerald; board[1, 2] = TileKind.Amber; board[2, 2] = TileKind.Azure;
            return board;
        }

        private static TileKind[,] Empty(int width, int height)
        {
            TileKind[,] board = new TileKind[width, height];
            for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) board[x, y] = TileKind.Empty;
            return board;
        }

        private static Match3Game FixtureGame(int moves = 5, TileKind target = TileKind.Ruby, int count = 100)
        {
            return new Match3Game(7, new LevelDefinition(3, 3, moves, target, count), Fixture());
        }

        private static MoveResult FixtureMove(Match3Game game) { return game.TryMove(new Cell(1, 0), new Cell(1, 1)); }

        private static void HorizontalRuns()
        {
            TileKind[,] board = Empty(5, 3);
            for (int x = 0; x < 3; x++) board[x, 0] = TileKind.Ruby;
            for (int x = 0; x < 4; x++) board[x, 2] = TileKind.Amber;
            Assert(BoardRules.FindMatches(board).Count == 7, "Expected all seven tiles.");
        }

        private static void VerticalRun()
        {
            TileKind[,] board = Empty(3, 4);
            for (int y = 0; y < 4; y++) board[1, y] = TileKind.Azure;
            Assert(BoardRules.FindMatches(board).Count == 4, "Expected four vertical tiles.");
        }

        private static void CrossMatch()
        {
            TileKind[,] board = Empty(3, 3);
            for (int i = 0; i < 3; i++) { board[i, 1] = TileKind.Emerald; board[1, i] = TileKind.Emerald; }
            Assert(BoardRules.FindMatches(board).Count == 5, "Cross must count five unique cells.");
        }

        private static void DiagonalAndEmpty()
        {
            TileKind[,] board = Empty(3, 3);
            for (int i = 0; i < 3; i++) board[i, i] = TileKind.Violet;
            Assert(BoardRules.FindMatches(board).Count == 0, "Only horizontal/vertical non-empty runs match.");
        }

        private static void Gravity()
        {
            TileKind[,] board = Empty(3, 6);
            board[0, 1] = TileKind.Ruby; board[0, 3] = TileKind.Azure; board[0, 5] = TileKind.Amber;
            board[2, 4] = TileKind.Violet;
            BoardRules.Collapse(board);
            Assert(board[0, 0] == TileKind.Ruby && board[0, 1] == TileKind.Azure && board[0, 2] == TileKind.Amber, "Survivors changed order.");
            Assert(board[0, 3] == TileKind.Empty && board[0, 5] == TileKind.Empty && board[2, 0] == TileKind.Violet && board[2, 4] == TileKind.Empty, "Holes should move to top.");
        }

        private static void Refill()
        {
            TileKind[,] board = Empty(3, 3);
            board[0, 0] = TileKind.Violet;
            BoardRules.Refill(board, new Random(1));
            Assert(board[0, 0] == TileKind.Violet, "Refill replaced a surviving tile.");
            foreach (TileKind tile in board) Assert((int)tile >= 0 && (int)tile < 5, "Unfilled or invalid tile.");
        }

        private static void Generation()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                TileKind[,] board = new Match3Game(seed).Snapshot();
                Assert(board.GetLength(0) == 8 && board.GetLength(1) == 8, "Default board must be 8x8.");
                Assert(BoardRules.FindMatches(board).Count == 0, "Initial free match at seed " + seed);
                Assert(BoardRules.HasLegalMove(board), "Deadlock at seed " + seed);
            }
        }

        private static void Equal(TileKind[,] a, TileKind[,] b)
        {
            Assert(a.GetLength(0) == b.GetLength(0) && a.GetLength(1) == b.GetLength(1), "Dimensions differ.");
            for (int x = 0; x < a.GetLength(0); x++) for (int y = 0; y < a.GetLength(1); y++) Assert(a[x, y] == b[x, y], "Tiles differ.");
        }

        private static void SearchDoesNotMutate()
        {
            TileKind[,] board = Fixture();
            BoardRules.HasLegalMove(board);
            Equal(board, Fixture());
        }

        private static void InvalidSwap()
        {
            Match3Game game = FixtureGame();
            MoveResult result = game.TryMove(new Cell(0, 2), new Cell(1, 2));
            Assert(!result.Accepted && result.Frames.Count == 2 && result.Frames[1].Kind == FrameKind.Rollback, "Expected rollback frames.");
            Assert(game.MovesLeft == 5 && game.Collected == 0, "Invalid swap spent a move or collected gems.");
            Equal(game.Snapshot(), Fixture());
        }

        private static void DeadlockDetection()
        {
            TileKind[,] board = new TileKind[3, 3];
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) board[x, y] = (TileKind)((x + y) % 3);
            Assert(BoardRules.FindMatches(board).Count == 0, "Deadlock fixture must be stable.");
            Assert(!BoardRules.HasLegalMove(board), "Deadlock fixture incorrectly has a move.");
        }

        private static void DeadlockRefresh()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Match3Game game = new Match3Game(seed, new LevelDefinition(3, 3, 5, TileKind.Ruby, 999), Fixture());
                MoveResult result = FixtureMove(game);
                BoardFrame last = result.Frames[result.Frames.Count - 1];
                if (last.Kind != FrameKind.Refresh) continue;
                BoardFrame before = result.Frames[result.Frames.Count - 2];
                Assert(game.MovesLeft == 4 && last.MovesLeft == before.MovesLeft, "Refresh spent a move.");
                Assert(last.Collected == before.Collected && game.Collected == last.Collected, "Refresh changed collection progress.");
                Assert(BoardRules.FindMatches(game.Snapshot()).Count == 0 && BoardRules.HasLegalMove(game.Snapshot()), "Refreshed board is not stable and playable.");
                return;
            }
            throw new Exception("Expected a deadlock refresh in 100 seeds.");
        }

        private static void BadCoordinates()
        {
            Match3Game game = FixtureGame();
            Assert(!game.TryMove(new Cell(0, 0), new Cell(2, 2)).Accepted, "Diagonal accepted.");
            Assert(!game.TryMove(new Cell(-1, 0), new Cell(0, 0)).Accepted, "Out of range accepted.");
            Assert(!game.TryMove(new Cell(0, 0), new Cell(0, 0)).Accepted, "Same cell accepted.");
            Equal(game.Snapshot(), Fixture());
            Assert(game.MovesLeft == 5, "Rejected coordinates spent a move.");
        }

        private static void ValidMove()
        {
            Match3Game game = FixtureGame();
            Assert(FixtureMove(game).Accepted, "Known match was rejected.");
            Assert(game.MovesLeft == 4, "Valid move must cost exactly one.");
            Assert(BoardRules.FindMatches(game.Snapshot()).Count == 0, "Unresolved match remains.");
        }

        private static void Objective()
        {
            Match3Game game = FixtureGame();
            MoveResult result = FixtureMove(game);
            Assert(result.Frames[1].Kind == FrameKind.Clear && result.Frames[1].Collected == 3, "First match must collect exactly three rubies.");
            Assert(game.Collected >= 3, "Collected target was lost during refill.");
        }

        private static void FinalMoveWin()
        {
            Match3Game game = FixtureGame(1, TileKind.Ruby, 3);
            FixtureMove(game);
            Assert(game.MovesLeft == 0 && game.Status == GameStatus.Won, "Objective on final move must win.");
        }

        private static void FinalMoveLose()
        {
            Match3Game game = FixtureGame(1, TileKind.Violet, 999);
            FixtureMove(game);
            Assert(game.MovesLeft == 0 && game.Status == GameStatus.Lost, "Missed objective must lose.");
        }

        private static void TerminalInput()
        {
            Match3Game game = FixtureGame(1, TileKind.Ruby, 3);
            FixtureMove(game);
            TileKind[,] before = game.Snapshot();
            Assert(!FixtureMove(game).Accepted && game.MovesLeft == 0, "Terminal game accepted input.");
            Equal(before, game.Snapshot());
        }

        private static void SnapshotIsolation()
        {
            Match3Game game = FixtureGame();
            TileKind[,] snapshot = game.Snapshot(); snapshot[0, 0] = TileKind.Empty;
            Equal(game.Snapshot(), Fixture());
            MoveResult result = FixtureMove(game);
            Assert(result.Frames[0].Tiles[0, 0] == TileKind.Ruby && result.Frames[1].Tiles[0, 0] == TileKind.Empty, "Frames share mutable board data.");
            TileKind[,] settled = game.Snapshot();
            result.Frames[result.Frames.Count - 1].Tiles[0, 0] = TileKind.Empty;
            Equal(settled, game.Snapshot());
        }

        private static bool LegalSwap(TileKind[,] board, out Cell from, out Cell to)
        {
            for (int y = 0; y < board.GetLength(1); y++) for (int x = 0; x < board.GetLength(0); x++)
            {
                Cell a = new Cell(x, y);
                Cell[] candidates = { new Cell(x + 1, y), new Cell(x, y + 1) };
                foreach (Cell b in candidates)
                {
                    if (!BoardRules.Contains(board, b)) continue;
                    BoardRules.Swap(board, a, b);
                    bool match = BoardRules.FindMatches(board).Count > 0;
                    BoardRules.Swap(board, a, b);
                    if (match) { from = a; to = b; return true; }
                }
            }
            from = new Cell(); to = new Cell(); return false;
        }

        private static void Determinism()
        {
            Match3Game a = new Match3Game(42), b = new Match3Game(42);
            Equal(a.Snapshot(), b.Snapshot());
            Cell from, to;
            Assert(LegalSwap(a.Snapshot(), out from, out to), "No legal move.");
            a.TryMove(from, to); b.TryMove(from, to);
            Equal(a.Snapshot(), b.Snapshot());
            Assert(a.Collected == b.Collected && a.MovesLeft == b.MovesLeft, "Seeded results differ.");
        }

        private static void Cascades()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Match3Game game = new Match3Game(seed);
                Cell from, to;
                Assert(LegalSwap(game.Snapshot(), out from, out to), "No legal move.");
                MoveResult result = game.TryMove(from, to);
                int clears = 0;
                foreach (BoardFrame frame in result.Frames) if (frame.Kind == FrameKind.Clear) clears++;
                if (clears > 1)
                {
                    Assert(game.MovesLeft == 19, "Cascades consumed extra moves.");
                    return;
                }
            }
            throw new Exception("Expected a cascade in 100 seeds.");
        }

        private static void StressGames()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Match3Game game = new Match3Game(seed, new LevelDefinition(targetCount: 999));
                for (int turn = 0; turn < 20; turn++)
                {
                    Cell from, to;
                    Assert(LegalSwap(game.Snapshot(), out from, out to), "No available move in a playing game.");
                    Assert(game.TryMove(from, to).Accepted, "Legal move rejected.");
                    TileKind[,] board = game.Snapshot();
                    Assert(BoardRules.FindMatches(board).Count == 0, "Cascade left unresolved matches.");
                    foreach (TileKind tile in board) Assert(tile != TileKind.Empty, "Refill left holes.");
                    Assert(game.MovesLeft == 19 - turn, "Incorrect move count.");
                    if (game.Status == GameStatus.Playing) Assert(BoardRules.HasLegalMove(board), "Playing board is stuck.");
                }
                Assert(game.Status == GameStatus.Lost, "Expected loss after 20 moves.");
            }
        }

        private static void Hints()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                Match3Game game = new Match3Game(seed);
                TileKind[,] board = game.Snapshot(), before = game.Snapshot();
                Cell from, to;
                Assert(BoardRules.TryFindLegalMove(board, out from, out to), "No hint on a playable board.");
                Equal(board, before);
                Assert(BoardRules.AreAdjacent(from, to), "Hint is not adjacent.");
                BoardRules.Swap(board, from, to);
                Assert(BoardRules.FindMatches(board).Count > 0, "Hint does not produce a match.");
                Assert(game.MovesLeft == 20 && game.Collected == 0, "Hint changed game progress.");
            }
            TileKind[,] deadlock = new TileKind[3, 3];
            for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) deadlock[x, y] = (TileKind)((x + y) % 3);
            Cell a, b;
            Assert(!BoardRules.TryFindLegalMove(deadlock, out a, out b), "Deadlock should not offer a hint.");
        }

        private static void VerifyAnimation(TileKind[,] before, MoveResult result, Cell from, Cell to)
        {
            foreach (BoardFrame frame in result.Frames)
            {
                TileKind[,] original = (TileKind[,])before.Clone();
                List<GemMotion> motions = BoardAnimation.Build(before, frame, from, to);
                Equal(original, before);
                TileKind[,] landed = Empty(before.GetLength(0), before.GetLength(1));
                foreach (GemMotion motion in motions)
                {
                    if (motion.FromY < before.GetLength(1) && frame.Kind != FrameKind.Refresh)
                        Assert(BoardRules.ColorOf(before[motion.FromX, motion.FromY]) == BoardRules.ColorOf(motion.Kind), "Animation moved the wrong source gem.");
                    if (motion.Disappears) continue;
                    Assert(landed[motion.ToX, motion.ToY] == TileKind.Empty, "Two visual gems overlap at a destination.");
                    landed[motion.ToX, motion.ToY] = motion.Kind;
                }
                Equal(landed, frame.Tiles);
                before = frame.Tiles;
            }
        }

        private static void AnimationFrames()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                // Small boards force frequent refreshes and repeated same-color survivors.
                Match3Game game = new Match3Game(seed, new LevelDefinition(3, 3, 20, TileKind.Emerald, 999));
                for (int turn = 0; turn < 20; turn++)
                {
                    TileKind[,] before = game.Snapshot();
                    Cell from, to;
                    Assert(BoardRules.TryFindLegalMove(before, out from, out to), "No legal move.");
                    VerifyAnimation(before, game.TryMove(from, to), from, to);
                }
            }
        }

        private static void RollbackAnimation()
        {
            Match3Game game = FixtureGame();
            Cell from = new Cell(0, 2), to = new Cell(1, 2);
            TileKind[,] before = game.Snapshot();
            MoveResult result = game.TryMove(from, to);
            VerifyAnimation(before, result, from, to);
            Equal(game.Snapshot(), before);
        }

        private static TileKind[,] FourFixture(bool transpose = false)
        {
            int[,] rows = { { 0, 1, 0, 0 }, { 1, 0, 4, 2 }, { 2, 4, 1, 3 }, { 3, 2, 3, 4 } };
            TileKind[,] board = new TileKind[4, 4];
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
                if (transpose) board[y, x] = (TileKind)rows[y, x]; else board[x, y] = (TileKind)rows[y, x];
            return board;
        }

        private static void RowSpecial()
        {
            Match3Game game = new Match3Game(7, new LevelDefinition(4, 4, 10, TileKind.Ruby, 999), FourFixture());
            MoveResult result = game.TryMove(new Cell(1, 1), new Cell(1, 0));
            BoardFrame clear = result.Frames[1];
            Assert(clear.Tiles[1, 0] == TileKind.RubyRow, "Four must preserve a row crystal at the moved destination.");
            Assert(clear.Collected == 3 && clear.Score == 180, "Preserved crystal must not count as collected or cleared.");
            Assert(clear.Tiles[0, 0] == TileKind.Empty && clear.Tiles[2, 0] == TileKind.Empty && clear.Tiles[3, 0] == TileKind.Empty, "Other matched gems must clear.");
        }

        private static void ColumnSpecial()
        {
            Match3Game game = new Match3Game(7, new LevelDefinition(4, 4, 10, TileKind.Ruby, 999), FourFixture(true));
            MoveResult result = game.TryMove(new Cell(1, 1), new Cell(0, 1));
            Assert(result.Frames[1].Tiles[0, 1] == TileKind.RubyColumn, "Vertical four must create a column crystal.");
        }

        private static void BlastChain()
        {
            TileKind[,] board = new TileKind[5, 5];
            for (int x = 0; x < 5; x++) for (int y = 0; y < 5; y++) board[x, y] = (TileKind)((x + y) % 5);
            board[0, 2] = TileKind.RubyRow; board[3, 2] = TileKind.AzureColumn;
            TileKind[,] before = (TileKind[,])board.Clone();
            int activated;
            List<Cell> blast = BoardRules.ExpandSpecials(board, new List<Cell> { new Cell(0, 2) }, out activated);
            Assert(activated == 2 && blast.Count == 9, "Crossing blast must hit 9 unique gems and activate both specials.");
            Equal(before, board);
        }

        private static void DirectActivation()
        {
            TileKind[,] board = Fixture(); board[0, 2] = TileKind.EmeraldRow;
            Match3Game game = new Match3Game(7, new LevelDefinition(3, 3, 5, TileKind.Emerald, 999), board);
            MoveResult result = game.TryMove(new Cell(0, 2), new Cell(1, 2));
            Assert(result.Accepted && game.MovesLeft == 4, "Special activation must cost exactly one valid move.");
            Assert(result.Frames[1].ActivatedLines == 1 && result.Frames[1].Collected == 1, "Special must activate and collect its underlying color.");
            for (int x = 0; x < 3; x++) Assert(result.Frames[1].Tiles[x, 2] == TileKind.Empty, "Blast did not clear full row.");
            VerifyAnimation(board, result, new Cell(0, 2), new Cell(1, 2));
        }

        private static void Scoring()
        {
            Match3Game game = FixtureGame();
            game.TryMove(new Cell(0, 2), new Cell(1, 2));
            Assert(game.Score == 0, "Rollback must not award points.");
            MoveResult result = FixtureMove(game);
            Assert(result.Frames[1].Score == 180, "Three-gem clear must score 180.");
            int last = 0;
            foreach (BoardFrame frame in result.Frames) { Assert(frame.Score >= last, "Score decreased."); last = frame.Score; }
            Match3Game won = FixtureGame(5, TileKind.Ruby, 3);
            MoveResult win = FixtureMove(won);
            Assert(won.Score == win.Frames[win.Frames.Count - 1].Score + 400, "Win must add 100 per remaining move once.");
            int score = won.Score; FixtureMove(won); Assert(won.Score == score, "Terminal input awarded points.");
            Assert(won.Stars >= 2 && won.Stars <= 3, "Winning with 4 moves must award at least two stars.");
            Assert(game.Stars == 0, "Unfinished game must not award stars.");
        }

        private static void SpecialAnimation()
        {
            TileKind[,] board = FourFixture();
            Match3Game game = new Match3Game(7, new LevelDefinition(4, 4, 10, TileKind.Ruby, 999), board);
            Cell from = new Cell(1, 1), to = new Cell(1, 0);
            VerifyAnimation(board, game.TryMove(from, to), from, to);
        }

        private static void CampaignPlay()
        {
            int specials = 0, blasts = 0;
            for (int level = 0; level < Campaign.Count; level++) for (int seed = 0; seed < 30; seed++)
            {
                Match3Game game = new Match3Game(seed, Campaign.Level(level));
                for (int turn = 0; turn < game.Level.MoveLimit && game.Status == GameStatus.Playing; turn++)
                {
                    TileKind[,] before = game.Snapshot();
                    Cell from, to;
                    Assert(BoardRules.TryFindLegalMove(before, out from, out to), "Campaign board is stuck.");
                    MoveResult result = game.TryMove(from, to);
                    Assert(result.Accepted, "Campaign hint was rejected.");
                    VerifyAnimation(before, result, from, to);
                    foreach (BoardFrame frame in result.Frames) blasts += frame.ActivatedLines;
                    TileKind[,] settled = game.Snapshot();
                    Assert(BoardRules.FindMatches(settled).Count == 0, "Campaign board has an unresolved match.");
                    foreach (TileKind kind in settled) { Assert(kind != TileKind.Empty, "Campaign board has a hole."); if (BoardRules.IsSpecial(kind)) specials++; }
                    Assert(game.Score > 0 && game.MovesLeft == game.Level.MoveLimit - turn - 1, "Incorrect campaign budget or score.");
                }
                Assert(game.Status != GameStatus.Playing, "Campaign did not reach a terminal state.");
            }
            Assert(specials > 0 && blasts > 0, "Campaign exercise did not cover special creation and activation.");
        }
    }
}
