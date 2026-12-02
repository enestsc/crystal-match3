using System;

namespace Match3Workshop.Presentation
{
    // Top-down RGBA pixels, shared by Unity and the local artwork preview exporter.
    public static class GemArt
    {
        public static readonly int[] Colors = { 0xF46891, 0xFFBD62, 0x59E3B0, 0x69BCFF, 0xBC96FF };

        public static byte[] Render(int kind, int size)
        {
            if (kind < 0 || kind >= Colors.Length || size < 8) throw new ArgumentOutOfRangeException("kind");
            double[,] polygon = Polygon(kind);
            byte[] rgba = new byte[size * size * 4];
            int rgb = Colors[kind];
            double red = (rgb >> 16) & 255, green = (rgb >> 8) & 255, blue = rgb & 255;
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                double px = (x + 0.5) / size, py = (y + 0.5) / size;
                double distance = EdgeDistance(px, py, polygon);
                bool inside = Inside(px, py, polygon);
                double alpha = Clamp(0.5 + (inside ? distance : -distance) * size);
                if (alpha <= 0) continue;
                bool face = Inside((px - 0.5) / 0.64 + 0.5, (py - 0.5) / 0.64 + 0.5, polygon);
                double angle = Math.Atan2(py - 0.5, px - 0.5);
                double facet = Math.Floor((angle + Math.PI) * polygon.GetLength(0) / (2 * Math.PI));
                double light = face ? 0.93 + (0.5 - py) * 0.3 : 0.66 + 0.29 * Math.Cos(facet * 1.91) + (0.5 - py) * 0.35;
                double bevel = distance < 0.022 ? (py < 0.5 ? 0.30 : -0.18) : 0;
                double shine = Math.Exp(-((px - 0.34) * (px - 0.34) * 100 + (py - 0.26) * (py - 0.26) * 140)) * 0.48;
                double streak = Math.Max(0, 1 - Math.Abs(px + py * 0.65 - 0.57) * 85) * (py < 0.55 && face ? 0.16 : 0);
                int index = (y * size + x) * 4;
                rgba[index] = Channel(red, light + bevel, shine + streak);
                rgba[index + 1] = Channel(green, light + bevel, shine + streak);
                rgba[index + 2] = Channel(blue, light + bevel, shine + streak);
                rgba[index + 3] = (byte)(alpha * 255);
            }
            return rgba;
        }

        private static byte Channel(double value, double light, double white)
        {
            return (byte)(Clamp((value * light * (1 - white) + 255 * white) / 255) * 255);
        }
        private static double Clamp(double value) { return Math.Max(0, Math.Min(1, value)); }

        private static double[,] Polygon(int kind)
        {
            switch (kind)
            {
                case 0: return new double[,] { { .50, .06 }, { .92, .50 }, { .50, .94 }, { .08, .50 } };
                case 1: return new double[,] { { .27, .12 }, { .73, .12 }, { .95, .50 }, { .73, .88 }, { .27, .88 }, { .05, .50 } };
                case 2: return new double[,] { { .29, .08 }, { .71, .08 }, { .90, .28 }, { .90, .72 }, { .71, .92 }, { .29, .92 }, { .10, .72 }, { .10, .28 } };
                case 3: return new double[,] { { .50, .05 }, { .72, .32 }, { .90, .55 }, { .84, .79 }, { .66, .92 }, { .34, .92 }, { .16, .79 }, { .10, .55 }, { .28, .32 } };
                default:
                    double[,] star = new double[10, 2];
                    for (int i = 0; i < 10; i++)
                    {
                        double angle = -Math.PI / 2 + i * Math.PI / 5;
                        double radius = i % 2 == 0 ? .46 : .25;
                        star[i, 0] = .5 + Math.Cos(angle) * radius;
                        star[i, 1] = .5 + Math.Sin(angle) * radius;
                    }
                    return star;
            }
        }

        private static bool Inside(double x, double y, double[,] polygon)
        {
            bool result = false;
            for (int i = 0, j = polygon.GetLength(0) - 1; i < polygon.GetLength(0); j = i++)
            {
                double ax = polygon[i, 0], ay = polygon[i, 1], bx = polygon[j, 0], by = polygon[j, 1];
                if ((ay > y) != (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) result = !result;
            }
            return result;
        }

        private static double EdgeDistance(double x, double y, double[,] polygon)
        {
            double best = 10;
            for (int i = 0, j = polygon.GetLength(0) - 1; i < polygon.GetLength(0); j = i++)
            {
                double ax = polygon[i, 0], ay = polygon[i, 1];
                double dx = polygon[j, 0] - ax, dy = polygon[j, 1] - ay;
                double t = Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy));
                double ex = x - ax - t * dx, ey = y - ay - t * dy;
                best = Math.Min(best, Math.Sqrt(ex * ex + ey * ey));
            }
            return best;
        }
    }
}
