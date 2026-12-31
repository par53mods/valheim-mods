using System;

namespace PincessBride
{
    // White map symbols, drawn from simple shapes so each pin can be tinted
    // any colour. Pure maths, no Unity, so the shapes can be previewed
    // outside the game. Coordinates run 0 to 64, with y pointing up.
    internal static class Glyphs
    {
        internal const int Size = 64;
        private const int Samples = 4;

        // Alpha for each pixel, row by row from the bottom, from 0 to 1.
        internal static float[] Render(Kind kind)
        {
            float[] alpha = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < Samples; sy++)
                    {
                        for (int sx = 0; sx < Samples; sx++)
                        {
                            float px = x + (sx + 0.5f) / Samples;
                            float py = y + (sy + 0.5f) / Samples;
                            if (Inside(kind, px, py))
                            {
                                hits++;
                            }
                        }
                    }
                    alpha[y * Size + x] = hits / (float)(Samples * Samples);
                }
            }
            return alpha;
        }

        private static bool Inside(Kind kind, float x, float y)
        {
            switch (kind)
            {
                case Kind.Dungeon: return Doorway(x, y);
                case Kind.Portal: return Portal(x, y);
                case Kind.Chest: return Chest(x, y);
                case Kind.Copper:
                case Kind.Silver:
                case Kind.Flametal: return Ore(x, y);
                case Kind.FireHole: return Flame(x, y);
                case Kind.TarPit: return TarDrop(x, y);
                case Kind.Leviathan: return Leviathan(x, y);
                case Kind.GiantSkull: return Skull(x, y);
                case Kind.MysteriousRock: return PetRock(x, y);
                case Kind.Vegvisir: return Runestone(x, y);
                case Kind.Boat: return Boat(x, y);
                default: return false;
            }
        }

        // An arched doorway on a step.
        private static bool Doorway(float x, float y)
        {
            bool outer = Arch(x, y, 32f, 8f, 36f, 22f);
            bool inner = Arch(x, y, 32f, 8f, 36f, 12f);
            bool step = Rect(x, y, 4f, 2f, 60f, 8f);
            return (outer && !inner) || step;
        }

        // An upright stone ring on a base.
        private static bool Portal(float x, float y)
        {
            bool ring = Ellipse(x, y, 32f, 35f, 19f, 26f) && !Ellipse(x, y, 32f, 35f, 11f, 18f);
            bool spark = Circle(x, y, 32f, 35f, 4f);
            bool basePlate = Rect(x, y, 12f, 3f, 52f, 9f);
            return ring || spark || basePlate;
        }

        // A chest with a rounded lid and a lock.
        private static bool Chest(float x, float y)
        {
            bool body = Rect(x, y, 7f, 8f, 57f, 33f);
            bool lid = Rect(x, y, 7f, 36f, 57f, 44f) || (y >= 44f && Ellipse(x, y, 32f, 44f, 25f, 12f));
            bool lockHole = Rect(x, y, 28f, 22f, 36f, 40f);
            return (body || lid) && !lockHole;
        }

        // A faceted lump of ore.
        private static bool Ore(float x, float y)
        {
            bool rock = Polygon(x, y, new float[] { 10, 14, 24, 5, 46, 8, 58, 24, 50, 48, 30, 58, 8, 40 });
            bool facets = Segment(x, y, 30f, 30f, 24f, 5f, 1.5f)
                       || Segment(x, y, 30f, 30f, 58f, 24f, 1.5f)
                       || Segment(x, y, 30f, 30f, 8f, 40f, 1.5f);
            return rock && !facets;
        }

        // A flame with a hollow heart.
        private static bool Flame(float x, float y)
        {
            bool outer = Circle(x, y, 32f, 20f, 16f)
                      || Triangle(x, y, 16f, 22f, 48f, 22f, 37f, 61f)
                      || Triangle(x, y, 17f, 18f, 27f, 30f, 11f, 44f);
            bool heart = Circle(x, y, 32f, 17f, 7f) || Triangle(x, y, 25.5f, 18f, 38.5f, 18f, 33f, 38f);
            return outer && !heart;
        }

        // A drop over a puddle.
        private static bool TarDrop(float x, float y)
        {
            bool drop = Circle(x, y, 32f, 30f, 14f) || Triangle(x, y, 19.5f, 35f, 44.5f, 35f, 32f, 61f);
            bool shine = Circle(x, y, 26f, 31f, 4f);
            bool puddle = Ellipse(x, y, 32f, 7f, 27f, 5f);
            return (drop && !shine) || puddle;
        }

        // A domed shell above a wave.
        private static bool Leviathan(float x, float y)
        {
            bool dome = y >= 20f && Ellipse(x, y, 32f, 20f, 27f, 26f);
            bool ridges = Segment(x, y, 32f, 20f, 18f, 41f, 1.5f)
                       || Segment(x, y, 32f, 20f, 32f, 46f, 1.5f)
                       || Segment(x, y, 32f, 20f, 46f, 41f, 1.5f);
            float wave = 9f + 3f * (float)Math.Sin(x * 0.35f);
            bool sea = x >= 3f && x <= 61f && y >= wave - 3f && y <= wave + 3f;
            return (dome && !ridges) || sea;
        }

        // A skull with a jaw.
        private static bool Skull(float x, float y)
        {
            bool head = Circle(x, y, 32f, 38f, 22f) || Rect(x, y, 19f, 8f, 45f, 26f);
            bool eyes = Circle(x, y, 23f, 37f, 6f) || Circle(x, y, 41f, 37f, 6f);
            bool nose = Triangle(x, y, 28.5f, 23f, 35.5f, 23f, 32f, 30f);
            bool teeth = Rect(x, y, 26f, 8f, 28.5f, 15f) || Rect(x, y, 35.5f, 8f, 38f, 15f);
            return head && !eyes && !nose && !teeth;
        }

        // A smooth pebble with a smiling face.
        private static bool PetRock(float x, float y)
        {
            bool pebble = Ellipse(x, y, 32f, 28f, 28f, 21f) || Ellipse(x, y, 28f, 36f, 20f, 17f);
            bool eyes = Circle(x, y, 23f, 34f, 4f) || Circle(x, y, 41f, 34f, 4f);
            bool smile = y <= 26f && Ellipse(x, y, 32f, 26f, 12f, 9f) && !Ellipse(x, y, 32f, 26f, 8.5f, 5.5f);
            return pebble && !eyes && !smile;
        }

        // A standing stone with an arrow rune cut into it.
        private static bool Runestone(float x, float y)
        {
            bool stone = Polygon(x, y, new float[] { 13, 8, 51, 8, 49, 44, 38, 61, 22, 57, 14, 42 });
            bool ground = Rect(x, y, 5f, 2f, 59f, 8f);
            bool rune = Segment(x, y, 32f, 16f, 32f, 49f, 2.5f)
                     || Segment(x, y, 32f, 49f, 22f, 37f, 2.5f)
                     || Segment(x, y, 32f, 49f, 42f, 37f, 2.5f);
            return (stone || ground) && !rune;
        }

        // A longship with a square sail.
        private static bool Boat(float x, float y)
        {
            bool hull = Polygon(x, y, new float[] { 3, 27, 9, 12, 18, 5, 46, 5, 55, 12, 61, 27, 51, 19, 13, 19 });
            bool mast = Rect(x, y, 30f, 18f, 34f, 61f);
            bool sail = Polygon(x, y, new float[] { 14, 55, 50, 55, 53, 40, 50, 26, 14, 26, 17, 40 });
            bool stripes = Rect(x, y, 24f, 26f, 27f, 55f) || Rect(x, y, 37f, 26f, 40f, 55f);
            return hull || mast || (sail && !stripes);
        }

        // ---- Shapes ----

        private static bool Rect(float x, float y, float x0, float y0, float x1, float y1)
        {
            return x >= x0 && x <= x1 && y >= y0 && y <= y1;
        }

        private static bool Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx;
            float dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }

        private static bool Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        // A rectangle from bottom up to the spring line, topped by a half circle.
        private static bool Arch(float x, float y, float cx, float bottom, float springLine, float halfWidth)
        {
            if (y < bottom)
            {
                return false;
            }
            if (y <= springLine)
            {
                return Math.Abs(x - cx) <= halfWidth;
            }
            return Circle(x, y, cx, springLine, halfWidth);
        }

        private static bool Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = Cross(x, y, ax, ay, bx, by);
            float d2 = Cross(x, y, bx, by, cx, cy);
            float d3 = Cross(x, y, cx, cy, ax, ay);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        private static float Cross(float px, float py, float ax, float ay, float bx, float by)
        {
            return (px - bx) * (ay - by) - (ax - bx) * (py - by);
        }

        // Points as x0, y0, x1, y1, ...; any simple polygon.
        private static bool Polygon(float x, float y, float[] pts)
        {
            bool inside = false;
            int n = pts.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = pts[i * 2], yi = pts[i * 2 + 1];
                float xj = pts[j * 2], yj = pts[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi)
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        // Within halfWidth of the line segment from a to b.
        private static bool Segment(float x, float y, float ax, float ay, float bx, float by, float halfWidth)
        {
            float vx = bx - ax, vy = by - ay;
            float t = ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy);
            t = Math.Max(0f, Math.Min(1f, t));
            float dx = x - (ax + t * vx), dy = y - (ay + t * vy);
            return dx * dx + dy * dy <= halfWidth * halfWidth;
        }
    }
}
