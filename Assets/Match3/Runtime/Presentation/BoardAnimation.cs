using System.Collections.Generic;
using Match3Workshop.Core;

namespace Match3Workshop.Presentation
{
    public struct GemMotion
    {
        public TileKind Kind;
        public int FromX, FromY, ToX, ToY;
        public bool Disappears;
        public GemMotion(TileKind kind, int fromX, int fromY, int toX, int toY, bool disappears = false)
        {
            Kind = kind; FromX = fromX; FromY = fromY; ToX = toX; ToY = toY; Disappears = disappears;
        }
    }

    // Maps model snapshots to visual motion; never changes either board.
    public static class BoardAnimation
    {
        public static List<GemMotion> Build(TileKind[,] before, BoardFrame frame, Cell swapFrom, Cell swapTo)
        {
            List<GemMotion> motions = new List<GemMotion>();
            int width = before.GetLength(0), height = before.GetLength(1);
            for (int x = 0; x < width; x++)
            {
                int landing = 0, holes = 0;
                for (int y = 0; y < height; y++) if (before[x, y] == TileKind.Empty) holes++;
                for (int y = 0; y < height; y++)
                {
                    TileKind kind = before[x, y];
                    if (frame.Kind == FrameKind.Refresh)
                    {
                        motions.Add(new GemMotion(frame.Tiles[x, y], x, y + height, x, y));
                        continue;
                    }
                    if (kind == TileKind.Empty)
                    {
                        if (frame.Kind == FrameKind.Refill && frame.Tiles[x, y] != TileKind.Empty)
                            motions.Add(new GemMotion(frame.Tiles[x, y], x, y + holes, x, y));
                        continue;
                    }
                    int toX = x, toY = y;
                    if (frame.Kind == FrameKind.Swap || frame.Kind == FrameKind.Rollback)
                    {
                        if (swapFrom.Equals(new Cell(x, y))) { toX = swapTo.X; toY = swapTo.Y; }
                        else if (swapTo.Equals(new Cell(x, y))) { toX = swapFrom.X; toY = swapFrom.Y; }
                    }
                    else if (frame.Kind == FrameKind.Drop) toY = landing++;
                    bool disappears = frame.Kind == FrameKind.Clear && frame.Tiles[x, y] == TileKind.Empty;
                    if (frame.Kind == FrameKind.Clear && !disappears) kind = frame.Tiles[x, y];
                    motions.Add(new GemMotion(kind, x, y, toX, toY, disappears));
                }
            }
            return motions;
        }
    }
}
