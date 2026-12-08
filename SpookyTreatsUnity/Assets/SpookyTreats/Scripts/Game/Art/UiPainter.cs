using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>Paints panels, buttons, HUD wood, board frame, level-map nodes and stars.</summary>
    public static class UiPainter
    {
        static Color Hex(string h) { return CandyPainter.Hex(h); }
        static Color A(Color c, float a) { return CandyPainter.WithA(c, a); }

        public static readonly Color Ink = CandyPainter.Hex("3A1404");
        public static readonly Color GoldLight = CandyPainter.Hex("FFF4C2");
        public static readonly Color Gold = CandyPainter.Hex("FFC23A");
        public static readonly Color GoldDark = CandyPainter.Hex("C2650A");

        // ------------------------------------------------------------------ helpers

        public static void GoldFill(Painter p, SdfFn shape, float bottom, float top)
        {
            float span = Mathf.Max(1f, top - bottom);
            p.Fill(shape, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - bottom) / span);
                Color c = t > 0.5f ? Color.Lerp(Gold, GoldLight, (t - 0.5f) * 2f) : Color.Lerp(GoldDark, Gold, t * 2f);
                float edge = Mathf.Clamp01(1f + d / 6f);
                return Color.Lerp(c, GoldDark, edge * 0.5f);
            });
        }

        // ------------------------------------------------------------------ basic

        public static Sprite White()
        {
            Painter p = new Painter(8, 8);
            p.Clear(Color.white);
            return p.ToSprite("White", default(Vector4), false);
        }

        public static Sprite SoftDot()
        {
            Painter p = new Painter(64, 64);
            p.Glow(Sdf.Circle(32, 32, 1), new Color(1, 1, 1, 1), 31f);
            return p.ToSprite("SoftDot");
        }

        public static Sprite Sparkle()
        {
            Painter p = new Painter(64, 64);
            p.Glow(Sdf.Circle(32, 32, 3), new Color(1, 1, 1, 0.7f), 18f);
            SdfFn star = Sdf.Union(Sdf.Polygon(Sdf.V(32, 62), Sdf.V(36, 32), Sdf.V(32, 2), Sdf.V(28, 32)),
                                   Sdf.Polygon(Sdf.V(2, 32), Sdf.V(32, 36), Sdf.V(62, 32), Sdf.V(32, 28)));
            p.Fill(star, Color.white);
            return p.ToSprite("Sparkle");
        }

        public static Sprite Confetti()
        {
            Painter p = new Painter(24, 14);
            p.Fill(Sdf.Box(12, 7, 10, 5, 2), Color.white);
            return p.ToSprite("Confetti");
        }

        public static Sprite Ring()
        {
            Painter p = new Painter(128, 128);
            SdfFn r = Sdf.Ring(Sdf.Circle(64, 64, 52), 6f);
            p.Glow(r, new Color(1, 1, 1, 0.6f), 10f);
            p.Fill(r, Color.white);
            return p.ToSprite("Ring");
        }

        /// <summary>Horizontal light beam used for line blasts (stretched in the view).</summary>
        public static Sprite Beam()
        {
            Painter p = new Painter(128, 64);
            p.Fill((x, y) => -1f, (x, y, d) =>
            {
                float t = Mathf.Abs(y - 32f) / 32f;
                float a = Mathf.Clamp01(1f - t);
                float fx = Mathf.Clamp01(Mathf.Min(x, 128f - x) / 30f);
                return new Color(1, 1, 1, a * a * fx);
            });
            return p.ToSprite("Beam", new Vector4(40, 0, 40, 0));
        }

        // ------------------------------------------------------------------ panels & buttons

        /// <summary>Dark violet stone panel with a gold rim (9-sliced).</summary>
        public static Sprite Panel()
        {
            Painter p = new Painter(256, 256);
            SdfFn outer = Sdf.Box(128, 128, 120, 120, 46);
            SdfFn inner = Sdf.Box(128, 128, 104, 104, 34);
            p.Fill(Sdf.Move(outer, 0, -8), new Color(0, 0, 0, 0.5f), 10f);
            p.Fill(Sdf.Offset(outer, 3f), Ink);
            GoldFill(p, outer, 8, 248);
            p.Fill(Sdf.Offset(inner, 3f), Hex("2A0E3A"));
            p.Fill(inner, (x, y, d) =>
            {
                float t = y / 256f;
                Color c = Color.Lerp(Hex("2A1656"), Hex("4A2C8E"), t);
                float edge = Mathf.Clamp01(1f + d / 22f);
                return Color.Lerp(c, Hex("1A0B36"), edge * 0.7f);
            });
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Box(128, 128, 96, 96, 28), 1.5f), (x, y) => 140f - y), new Color(1, 0.85f, 0.5f, 0.25f));
            return p.ToSprite("Panel", new Vector4(72, 72, 72, 72));
        }

        /// <summary>Gem-shaped button like the title-screen PLAY button.</summary>
        public static Sprite Gem(string name, Color top, Color bottom)
        {
            Painter p = new Painter(320, 128);
            SdfFn outer = Sdf.Offset(Sdf.Polygon(Sdf.V(14, 64), Sdf.V(46, 18), Sdf.V(274, 18), Sdf.V(306, 64), Sdf.V(274, 110), Sdf.V(46, 110)), 6f);
            SdfFn inner = Sdf.Offset(Sdf.Polygon(Sdf.V(32, 64), Sdf.V(56, 30), Sdf.V(264, 30), Sdf.V(288, 64), Sdf.V(264, 98), Sdf.V(56, 98)), 4f);
            p.Fill(Sdf.Move(outer, 0, -7), new Color(0.1f, 0.02f, 0.2f, 0.6f), 8f);
            p.Fill(Sdf.Offset(outer, 3f), Ink);
            GoldFill(p, outer, 12, 116);
            p.Fill(Sdf.Offset(inner, 3f), Hex("7A3006"));
            p.Fill(inner, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 26f) / 76f);
                Color c = Color.Lerp(bottom, top, t);
                float edge = Mathf.Clamp01(1f + d / 10f);
                return Color.Lerp(c, Color.Lerp(bottom, Color.black, 0.35f), edge * 0.45f);
            });
            p.Fill(Sdf.Intersect(Sdf.Offset(inner, -4f), (x, y) => 70f - y), new Color(1, 1, 1, 0.28f), 2f);
            p.Fill(Sdf.Circle(26, 64, 3), GoldLight);
            p.Fill(Sdf.Circle(294, 64, 3), GoldLight);
            return p.ToSprite(name, new Vector4(72, 40, 72, 40));
        }

        /// <summary>Round button base (wood with gold rim) for icon buttons.</summary>
        public static Sprite RoundButton()
        {
            Painter p = new Painter(160, 160);
            SdfFn disc = Sdf.Circle(80, 82, 70);
            p.Fill(Sdf.Move(disc, 0, -6), new Color(0, 0, 0, 0.55f), 8f);
            p.Fill(Sdf.Offset(disc, 3f), Ink);
            GoldFill(p, disc, 10, 152);
            SdfFn inner = Sdf.Circle(80, 82, 58);
            p.Fill(inner, (x, y, d) =>
            {
                float grain = Mathf.Sin(y * 0.5f + Mathf.Sin(x * 0.06f) * 2f);
                Color c = Color.Lerp(Hex("4A2210"), Hex("7A3E1C"), 0.5f + grain * 0.15f + (y - 24f) / 260f);
                float edge = Mathf.Clamp01(1f + d / 14f);
                return Color.Lerp(c, Hex("1E0C04"), edge * 0.8f);
            });
            p.Fill(Sdf.Intersect(Sdf.Circle(80, 82, 52), (x, y) => 92f - y), new Color(1, 1, 1, 0.12f), 2f);
            return p.ToSprite("RoundButton");
        }

        /// <summary>Booster orb: chunky stone ring around a dark violet well, with an optional coloured glow.</summary>
        public static Sprite BoosterOrb(string name, Color glow)
        {
            Painter p = new Painter(220, 220);
            SdfFn disc = Sdf.Circle(110, 110, 86);
            if (glow.a > 0f)
            {
                p.Glow(disc, A(glow, 0.7f * glow.a), 22f);
                p.Fill(Sdf.Ring(Sdf.Circle(110, 110, 88), 3f), A(Color.Lerp(glow, Color.white, 0.25f), glow.a));
            }
            p.Fill(Sdf.Offset(disc, 3f), Hex("0C0816"));
            p.Fill(disc, (x, y, d) =>
            {
                float n = Mathf.PerlinNoise(x * 0.07f, y * 0.07f);
                Color c = Color.Lerp(Hex("4A4660"), Hex("B2AEC6"), Mathf.Clamp01((y - 24f) / 176f) * 0.7f + n * 0.3f);
                float edge = Mathf.Clamp01(1f + d / 5f);
                return Color.Lerp(c, Hex("DCD8EC"), edge * 0.3f);
            });
            SdfFn well = Sdf.Circle(110, 110, 68);
            p.Fill(Sdf.Offset(well, 3f), Hex("140E26"));
            p.Fill(well, (x, y, d) =>
            {
                float dx = x - 110, dy = y - 124;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 80f;
                Color c = Color.Lerp(Hex("4A2C86"), Hex("1A0E34"), Mathf.Clamp01(r));
                float edge = Mathf.Clamp01(1f + d / 16f);
                return Color.Lerp(c, Hex("0E0820"), edge * 0.6f);
            });
            p.Fill(Sdf.Intersect(Sdf.Ellipse(110, 150, 50, 26), well), new Color(1, 1, 1, 0.12f), 3f);
            return p.ToSprite(name);
        }

        public static Sprite CountBadge()
        {
            Painter p = new Painter(80, 80);
            SdfFn disc = Sdf.Circle(40, 41, 32);
            p.Fill(Sdf.Move(disc, 0, -3), new Color(0, 0, 0, 0.5f), 4f);
            p.Fill(Sdf.Offset(disc, 3f), Ink);
            p.Fill(disc, (x, y, d) => Color.Lerp(Hex("D24A08"), Hex("FFA43A"), Mathf.Clamp01((y - 10f) / 60f)));
            p.Fill(Sdf.Intersect(Sdf.Circle(40, 41, 26), (x, y) => 46f - y), new Color(1, 1, 1, 0.3f), 2f);
            return p.ToSprite("CountBadge");
        }

        /// <summary>Progress-bar trough: dark inside a chunky grey metal rim (9-sliced).</summary>
        public static Sprite BarBack()
        {
            Painter p = new Painter(256, 72);
            SdfFn rim = Sdf.Box(128, 36, 124, 32, 32);
            SdfFn inner = Sdf.Box(128, 36, 114, 23, 23);
            p.Fill(Sdf.Offset(rim, 3f), Hex("120A18"));
            p.Fill(rim, (x, y, d) => Color.Lerp(Hex("4E4A5E"), Hex("B4B0C4"), Mathf.Clamp01((y - 6f) / 62f)));
            p.Fill(Sdf.Offset(inner, 2f), Hex("100818"));
            p.Fill(inner, (x, y, d) => Color.Lerp(Hex("1A1028"), Hex("2E2040"), Mathf.Clamp01((y - 14f) / 46f)));
            p.Fill(Sdf.Intersect(Sdf.Ring(rim, 1.2f), (x, y) => 44f - y), new Color(1, 1, 1, 0.35f));
            return p.ToSprite("BarBack", new Vector4(40, 0, 40, 0));
        }

        public static Sprite BarFill() { return BarFill("BarFill", Hex("2E8A12"), Hex("9BF04A"), Hex("E8FFB0")); }

        public static Sprite BarFillOrange() { return BarFill("BarFillOrange", Hex("C2440A"), Hex("FFA43A"), Hex("FFE8A0")); }

        public static Sprite BarFill(string name, Color dark, Color light, Color shine)
        {
            Painter p = new Painter(256, 64);
            SdfFn bar = Sdf.Box(128, 32, 120, 20, 20);
            p.Fill(bar, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 12f) / 40f);
                Color c = Color.Lerp(dark, light, t);
                return Color.Lerp(c, shine, Mathf.Clamp01((t - 0.7f) * 3f) * 0.6f);
            });
            p.Fill(Sdf.Box(128, 40, 108, 4, 4), new Color(1, 1, 1, 0.35f), 2f);
            for (int i = 0; i < 9; i++) p.Fill(Sdf.Star(24 + i * 26, 28 + (i % 2) * 6, 4, 1.6f), new Color(1, 1, 1, 0.35f));
            return p.ToSprite(name, new Vector4(28, 0, 28, 0));
        }

        /// <summary>Orange ribbon banner for popup titles.</summary>
        public static Sprite Ribbon()
        {
            Painter p = new Painter(512, 140);
            SdfFn tailL = Sdf.Polygon(Sdf.V(6, 40), Sdf.V(90, 40), Sdf.V(90, 110), Sdf.V(6, 110), Sdf.V(34, 75));
            SdfFn tailR = Sdf.Polygon(Sdf.V(506, 40), Sdf.V(422, 40), Sdf.V(422, 110), Sdf.V(506, 110), Sdf.V(478, 75));
            p.Fill(Sdf.Offset(Sdf.Union(tailL, tailR), 3f), Ink);
            p.Fill(Sdf.Union(tailL, tailR), (x, y, d) => Color.Lerp(Hex("8A2A04"), Hex("C2500A"), (y - 40f) / 70f));
            SdfFn band = Sdf.Box(256, 84, 190, 46, 10);
            p.Fill(Sdf.Move(band, 0, -6), new Color(0, 0, 0, 0.4f), 8f);
            p.Fill(Sdf.Offset(band, 3f), Ink);
            p.Fill(band, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 38f) / 92f);
                Color c = Color.Lerp(Hex("D6500A"), Hex("FFA43A"), t);
                float edge = Mathf.Clamp01(1f + d / 10f);
                return Color.Lerp(c, Hex("8A2A04"), edge * 0.5f);
            });
            p.Fill(Sdf.Box(256, 112, 180, 5, 4), new Color(1, 1, 1, 0.3f), 2f);
            return p.ToSprite("Ribbon", new Vector4(140, 0, 140, 0));
        }

        // ------------------------------------------------------------------ board

        /// <summary>Size in pixels of the board frame sprite (drawn 1:1 around an 800px 7x7 grid).</summary>
        public const int FrameSize = 880;
        public const float FrameBorder = 40f;

        /// <summary>Weathered grey stone frame with thorny vines and ember lights (not sliced).</summary>
        public static Sprite BoardFrame()
        {
            int S = FrameSize;
            float c = S * 0.5f;
            Painter p = new Painter(S, S);
            System.Random rng = new System.Random(9);
            SdfFn outer = Sdf.Box(c, c, c - 4, c - 4, 34);
            SdfFn hole = Sdf.Box(c, c, c - FrameBorder, c - FrameBorder, 8);
            SdfFn rough = (x, y) => outer(x, y) + (Mathf.PerlinNoise(x * 0.06f, y * 0.06f) - 0.5f) * 5f;
            SdfFn frame = Sdf.Subtract(rough, hole);
            p.Fill(Sdf.Move(Sdf.Subtract(outer, Sdf.Offset(hole, -30f)), 0, -10), new Color(0, 0, 0, 0.5f), 14f);
            p.Fill(Sdf.Offset(frame, 3.5f), Hex("0C0816"));
            p.Fill(frame, (x, y, d) =>
            {
                float n = Mathf.PerlinNoise(x * 0.035f + 3f, y * 0.035f) * 0.6f + Mathf.PerlinNoise(x * 0.12f, y * 0.12f + 7f) * 0.4f;
                float dOut = outer(x, y), dIn = -hole(x, y);
                float across = Mathf.Clamp01(-dOut / (FrameBorder - 2f));
                float bevel = Mathf.Sin(across * Mathf.PI);
                Color col = Color.Lerp(Hex("55516C"), Hex("BEBAD2"), n * 0.75f + bevel * 0.25f + (y / S) * 0.12f);
                float lip = Mathf.Clamp01(1f + dOut / 5f);
                col = Color.Lerp(col, Hex("CFCBE0"), lip * 0.25f);
                float pit = Mathf.Clamp01(1f - dIn / 6f);
                return Color.Lerp(col, Hex("16122A"), pit * 0.7f);
            });
            // cracks between stones
            for (int i = 0; i < 44; i++)
            {
                float t = (float)rng.NextDouble();
                int side = i % 4;
                float along = 40 + t * (S - 80);
                float off = 6 + (float)rng.NextDouble() * (FrameBorder - 12);
                Vector2 a = side == 0 ? new Vector2(along, off) : side == 1 ? new Vector2(along, S - off) : side == 2 ? new Vector2(off, along) : new Vector2(S - off, along);
                Vector2 b = a + new Vector2(((float)rng.NextDouble() - 0.5f) * 22f, ((float)rng.NextDouble() - 0.5f) * 22f);
                p.Fill(Sdf.Intersect(Sdf.Capsule(a.x, a.y, b.x, b.y, 1.1f), frame), A(Hex("1A162C"), 0.75f), 1f, Mathf.Min(a.x, b.x) - 4, Mathf.Min(a.y, b.y) - 4, Mathf.Max(a.x, b.x) + 4, Mathf.Max(a.y, b.y) + 4);
            }
            // thorny vines creeping along the stone
            Vine(p, Corner(18, S - 260, 18, S - 18, 260, S - 16), 4f, rng, true);
            Vine(p, Corner(S - 18, S - 240, S - 18, S - 18, S - 250, S - 16), 4f, rng, true);
            Vine(p, Corner(16, 230, 18, 18, 230, 20), 4f, rng, true);
            Vine(p, Corner(S - 16, 250, S - 18, 18, S - 220, 20), 4f, rng, true);
            Vine(p, Wave(380, 520, S - 14, 6, 0.06f, 1f, 16), 3f, rng, true);
            Vine(p, Wave(400, 560, 14, 5, 0.06f, 2f, 16), 3f, rng, true);
            // ember lights
            float[][] embers = { new float[] { 24, 24 }, new float[] { S - 24, 24 }, new float[] { 24, S - 24 }, new float[] { S - 24, S - 24 },
                new float[] { c, S - 10 }, new float[] { 10, 300 }, new float[] { S - 10, 560 }, new float[] { 300, 10 }, new float[] { S - 200, S - 12 } };
            foreach (float[] e in embers)
            {
                p.Glow(Sdf.Circle(e[0], e[1], 3), new Color(1f, 0.55f, 0.1f, 0.85f), 16f, e[0] - 22, e[1] - 22, e[0] + 22, e[1] + 22);
                p.Fill(Sdf.Circle(e[0], e[1], 4.5f), Hex("FFD27A"), 1f, e[0] - 8, e[1] - 8, e[0] + 8, e[1] + 8);
            }
            return p.ToSprite("BoardFrame");
        }

        static Vector2[] Corner(float ax, float ay, float cx, float cy, float bx, float by)
        {
            System.Collections.Generic.List<Vector2> v = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i <= 18; i++)
            {
                float t = i / 18f;
                Vector2 q = Vector2.Lerp(Vector2.Lerp(new Vector2(ax, ay), new Vector2(cx, cy), t), Vector2.Lerp(new Vector2(cx, cy), new Vector2(bx, by), t), t);
                q += new Vector2(Mathf.Sin(t * 19f) * 4f, Mathf.Cos(t * 17f) * 4f);
                v.Add(q);
            }
            return v.ToArray();
        }

        public static Sprite Tile(bool alt)
        {
            Painter p = new Painter(128, 128);
            SdfFn tile = Sdf.Box(64, 64, 60, 60, 10);
            Color a = alt ? Hex("2A2052") : Hex("231A46"), b = alt ? Hex("372A66") : Hex("2E2258");
            p.Fill(tile, (x, y, d) =>
            {
                Color c = Color.Lerp(a, b, y / 128f);
                float edge = Mathf.Clamp01(1f + d / 9f);
                c = Color.Lerp(c, Hex("140E2C"), edge * 0.6f);
                c.a = 0.92f;
                return c;
            });
            p.Fill(Sdf.Intersect(Sdf.Ring(tile, 1f), (x, y) => 70f - y), new Color(0.7f, 0.6f, 1f, 0.12f));
            return p.ToSprite(alt ? "TileB" : "TileA");
        }

        public static Sprite Cobweb()
        {
            Painter p = new Painter(160, 160);
            Color web = new Color(0.9f, 0.88f, 1f, 0.55f);
            for (int i = 0; i <= 5; i++)
            {
                float a = i * 18f * Mathf.Deg2Rad;
                p.Fill(Sdf.Capsule(4, 156, 4 + Mathf.Sin(a) * 150, 156 - Mathf.Cos(a) * 150, 1.1f), web);
            }
            for (int k = 1; k <= 4; k++)
                p.Fill(Sdf.Arc(Sdf.Ring(Sdf.Circle(4, 156, k * 32f), 1f), 4, 156, 270f, 360f), web);
            p.Fill(Sdf.Capsule(70, 96, 70, 152, 0.8f), web);
            p.Fill(Sdf.Circle(70, 92, 7), Hex("140A20"));
            p.Fill(Sdf.Circle(70, 82, 5), Hex("140A20"));
            return p.ToSprite("Cobweb");
        }

        public static Sprite Selection()
        {
            Painter p = new Painter(160, 160);
            SdfFn r = Sdf.Ring(Sdf.Box(80, 80, 66, 66, 22), 4f);
            p.Glow(r, new Color(1f, 0.85f, 0.3f, 0.75f), 12f);
            p.Fill(r, Hex("FFF0A8"));
            return p.ToSprite("Selection");
        }

        // ------------------------------------------------------------------ gameplay HUD (reference layout)

        /// <summary>Thorny vine following a polyline, with little thorns and an optional curl at the end.</summary>
        public static void Vine(Painter p, Vector2[] pts, float thick, System.Random rng, bool curlEnd)
        {
            Color dark = Hex("1E1408"), mid = Hex("3E2C14"), lite = Hex("6E5428");
            System.Collections.Generic.List<Vector2> path = new System.Collections.Generic.List<Vector2>(pts);
            if (curlEnd && pts.Length >= 2)
            {
                Vector2 end = pts[pts.Length - 1], prev = pts[pts.Length - 2];
                Vector2 dir = (end - prev).normalized;
                float a0 = Mathf.Atan2(dir.y, dir.x) + Mathf.PI * 0.5f;
                float r0 = thick * 4.5f;
                Vector2 centre = end + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r0;
                for (int i = 1; i <= 16; i++)
                {
                    float t = i / 16f;
                    float a = a0 + Mathf.PI - t * Mathf.PI * 1.7f;
                    float r = r0 * (1f - t * 0.6f);
                    path.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < path.Count - 1; i++)
                {
                    Vector2 a = path[i], b = path[i + 1];
                    float k = 1f - 0.55f * i / Mathf.Max(1, path.Count - 1);
                    float w = thick * k;
                    float pad = w + 6;
                    float x0 = Mathf.Min(a.x, b.x) - pad, y0 = Mathf.Min(a.y, b.y) - pad, x1 = Mathf.Max(a.x, b.x) + pad, y1 = Mathf.Max(a.y, b.y) + pad;
                    if (pass == 0) p.Fill(Sdf.Capsule(a.x, a.y, b.x, b.y, w + 1.6f), dark, 1f, x0, y0, x1, y1);
                    else
                    {
                        p.Fill(Sdf.Capsule(a.x, a.y, b.x, b.y, w), mid, 1f, x0, y0, x1, y1);
                        p.Fill(Sdf.Capsule(a.x, a.y + w * 0.35f, b.x, b.y + w * 0.35f, w * 0.35f), A(lite, 0.7f), 1f, x0, y0, x1, y1);
                    }
                }
            }
            // thorns
            for (int i = 1; i < pts.Length - 1; i++)
            {
                if (rng.NextDouble() < 0.35) continue;
                Vector2 a = pts[i - 1], b = pts[i + 1];
                Vector2 dir = (b - a).normalized;
                Vector2 n = new Vector2(-dir.y, dir.x) * (rng.NextDouble() < 0.5 ? 1f : -1f);
                Vector2 c = pts[i];
                Vector2 tip = c + n * thick * 2.4f + dir * thick * 0.8f;
                SdfFn thorn = Sdf.Polygon(c - dir * thick * 0.7f, tip, c + dir * thick * 0.7f);
                p.Fill(thorn, dark, 1f, Mathf.Min(c.x, tip.x) - 10, Mathf.Min(c.y, tip.y) - 10, Mathf.Max(c.x, tip.x) + 10, Mathf.Max(c.y, tip.y) + 10);
            }
        }

        static Vector2[] Wave(float x0, float x1, float y, float amp, float freq, float phase, int steps)
        {
            Vector2[] v = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)steps);
                v[i] = new Vector2(x, y + Mathf.Sin(x * freq + phase) * amp);
            }
            return v;
        }

        /// <summary>The wide wooden HUD board with thorny vines (1060x220, drawn 1:1, not sliced).</summary>
        public static Sprite HudPlank()
        {
            int w = 1060, h = 220;
            Painter p = new Painter(w, h);
            System.Random rng = new System.Random(42);
            SdfFn box = Sdf.Box(530, 110, 516, 80, 30);
            SdfFn plank = (x, y) => box(x, y) + (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 5f;
            p.Fill(Sdf.Move(box, 0, -8), new Color(0, 0, 0, 0.55f), 12f);
            p.Fill(Sdf.Offset(plank, 4f), Hex("1E0C04"));
            p.Fill(plank, (x, y, d) =>
            {
                float grain = Mathf.Sin(y * 0.5f + Mathf.Sin(x * 0.012f) * 4f + Mathf.Sin(x * 0.047f) * 0.9f);
                float n = Mathf.PerlinNoise(x * 0.02f, y * 0.1f);
                Color c = Color.Lerp(Hex("6A3416"), Hex("9A5A2A"), 0.45f + grain * 0.16f + (n - 0.5f) * 0.55f);
                float t = (y - 30f) / 160f;
                c = Color.Lerp(c, Hex("3A1A08"), Mathf.Clamp01(0.3f - t) * 1.8f);
                c = Color.Lerp(c, Hex("C08048"), Mathf.Clamp01(t - 0.84f) * 3.5f);
                float edge = Mathf.Clamp01(1f + d / 12f);
                return Color.Lerp(c, Hex("2A1206"), edge * 0.7f);
            }, 1.2f);
            // seams between the three boards
            foreach (float sx in new[] { 305f, 695f })
            {
                p.Fill(Sdf.Intersect(Sdf.Box(sx, 110, 3f, 90), plank), Hex("2A1206"));
                p.Fill(Sdf.Intersect(Sdf.Box(sx + 4, 110, 1.2f, 90), plank), new Color(1f, 0.75f, 0.45f, 0.25f));
            }
            // nails
            foreach (float nx in new[] { 28f, 292f, 318f, 682f, 708f, 1032f })
                foreach (float ny in new[] { 54f, 166f })
                {
                    p.Fill(Sdf.Circle(nx, ny, 6), Hex("1E0C04"));
                    p.Fill(Sdf.Circle(nx, ny, 4.5f), (x, y, d) => Color.Lerp(Hex("5A5A6A"), Hex("C8C8D8"), Mathf.Clamp01((y - ny + 4f) / 9f)));
                }
            // thorny vines along the top and bottom edges, curling at the ends
            Vine(p, Wave(330, 40, 196, 7, 0.035f, 0.5f, 36), 4.2f, rng, true);
            Vine(p, Wave(700, 1020, 197, 7, 0.032f, 1.7f, 38), 4.2f, rng, true);
            Vine(p, Wave(420, 600, 194, 5, 0.05f, 2.2f, 18), 3.4f, rng, true);
            Vine(p, Wave(250, 30, 26, 6, 0.04f, 0.2f, 26), 3.8f, rng, true);
            Vine(p, Wave(800, 1035, 25, 6, 0.04f, 2.9f, 28), 3.8f, rng, true);
            return p.ToSprite("HudPlank");
        }

        /// <summary>Level badge: orange banner (for "Level") over a purple shield with a bat and a skull.</summary>
        public static Sprite LevelBadge()
        {
            Painter p = new Painter(220, 210);
            SdfFn shield = Sdf.Offset(Sdf.Polygon(Sdf.V(28, 156), Sdf.V(192, 156), Sdf.V(192, 70), Sdf.V(110, 16), Sdf.V(28, 70)), 6f);
            p.Fill(Sdf.Move(shield, 0, -7), new Color(0, 0, 0, 0.5f), 9f);
            p.Fill(Sdf.Offset(shield, 12f), Ink);
            p.Fill(Sdf.Offset(shield, 9f), (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 8f) / 170f);
                Color c = Color.Lerp(Hex("C2500A"), Hex("FFA63A"), t);
                return Color.Lerp(c, Hex("FFD27A"), Mathf.Clamp01(-d / 3f - 1.5f) * 0.0f + Mathf.Clamp01(1f - Mathf.Abs(d + 4.5f) / 2f) * 0.35f);
            });
            p.Fill(Sdf.Offset(shield, 1.5f), Hex("3A0E04"));
            p.Fill(shield, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 20f) / 140f);
                Color c = Color.Lerp(Hex("3A1678"), Hex("6A38C0"), t);
                float edge = Mathf.Clamp01(1f + d / 18f);
                return Color.Lerp(c, Hex("1E0A44"), edge * 0.75f);
            });
            p.Fill(Sdf.Intersect(Sdf.Offset(shield, -10f), (x, y) => 128f - y), new Color(1, 1, 1, 0.08f), 3f);
            // bat
            float bx = 50, by = 104;
            SdfFn bat = Sdf.Union(Sdf.Ellipse(bx, by, 6, 9), Sdf.Circle(bx, by + 9, 5),
                Sdf.Polygon(Sdf.V(bx - 4, by + 12), Sdf.V(bx - 5, by + 19), Sdf.V(bx - 1, by + 13)),
                Sdf.Polygon(Sdf.V(bx + 4, by + 12), Sdf.V(bx + 5, by + 19), Sdf.V(bx + 1, by + 13)),
                Sdf.Polygon(Sdf.V(bx - 3, by + 5), Sdf.V(bx - 18, by + 13), Sdf.V(bx - 34, by + 10), Sdf.V(bx - 27, by + 3), Sdf.V(bx - 20, by + 4), Sdf.V(bx - 14, by - 2), Sdf.V(bx - 6, by + 1)),
                Sdf.Polygon(Sdf.V(bx + 3, by + 5), Sdf.V(bx + 18, by + 13), Sdf.V(bx + 34, by + 10), Sdf.V(bx + 27, by + 3), Sdf.V(bx + 20, by + 4), Sdf.V(bx + 14, by - 2), Sdf.V(bx + 6, by + 1)));
            p.Fill(Sdf.Offset(bat, 2.5f), Hex("140830"));
            p.Fill(bat, (x, y, d) => Color.Lerp(Hex("5A4AB0"), Hex("9A8AF0"), Mathf.Clamp01((y - by + 4f) / 22f)));
            p.Fill(Sdf.Circle(bx - 2, by + 10, 1.3f), Hex("FFD040"));
            p.Fill(Sdf.Circle(bx + 2, by + 10, 1.3f), Hex("FFD040"));
            // skull near the point
            float sx = 110, sy = 38;
            SdfFn skull = Sdf.SmoothUnion(Sdf.Circle(sx, sy + 3, 13), Sdf.Box(sx, sy - 9, 8, 6, 3), 3f);
            p.Fill(Sdf.Offset(skull, 2.5f), Hex("2A1206"));
            p.Fill(skull, (x, y, d) => Color.Lerp(Hex("D8CCB0"), Hex("FFF8E8"), Mathf.Clamp01((y - sy + 12f) / 26f)));
            p.Fill(Sdf.Circle(sx - 5, sy + 2, 3.6f), Hex("2A1206"));
            p.Fill(Sdf.Circle(sx + 5, sy + 2, 3.6f), Hex("2A1206"));
            p.Fill(Sdf.Polygon(Sdf.V(sx - 2, sy - 5), Sdf.V(sx + 2, sy - 5), Sdf.V(sx, sy - 1)), Hex("2A1206"));
            // banner
            SdfFn band = Sdf.Box(110, 172, 100, 25, 8);
            p.Fill(Sdf.Move(band, 0, -5), new Color(0, 0, 0, 0.45f), 6f);
            p.Fill(Sdf.Offset(band, 3.5f), Ink);
            p.Fill(band, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - 147f) / 50f);
                Color c = Color.Lerp(Hex("D85A0A"), Hex("FFAA3A"), t);
                float edge = Mathf.Clamp01(1f + d / 7f);
                return Color.Lerp(c, Hex("8A2A04"), edge * 0.55f);
            });
            p.Fill(Sdf.Box(110, 189, 92, 3, 2), new Color(1, 1, 1, 0.3f), 2f);
            return p.ToSprite("LevelBadge");
        }

        /// <summary>Dark inset pill for the score readout (9-sliced).</summary>
        public static Sprite InsetPill()
        {
            Painter p = new Painter(256, 96);
            SdfFn pill = Sdf.Box(128, 48, 122, 40, 40);
            p.Fill(Sdf.Offset(pill, 3f), new Color(0.75f, 0.5f, 0.28f, 0.45f));
            p.Fill(pill, (x, y, d) =>
            {
                Color c = Color.Lerp(Hex("1E0C06"), Hex("3A1E10"), Mathf.Clamp01((y - 8f) / 80f));
                float edge = Mathf.Clamp01(1f + d / 10f);
                float topShade = Mathf.Clamp01((y - 60f) / 30f);
                return Color.Lerp(c, Hex("0E0602"), edge * (0.4f + topShade * 0.5f));
            });
            return p.ToSprite("InsetPill", new Vector4(48, 0, 48, 0));
        }

        /// <summary>Round orange button with an embossed gear (settings / pause).</summary>
        public static Sprite GearButton()
        {
            Painter p = new Painter(160, 160);
            SdfFn disc = Sdf.Circle(80, 82, 70);
            p.Fill(Sdf.Move(disc, 0, -6), new Color(0, 0, 0, 0.55f), 8f);
            p.Fill(Sdf.Offset(disc, 3.5f), Ink);
            p.Fill(disc, (x, y, d) =>
            {
                Color c = Color.Lerp(Hex("B8440A"), Hex("FFAE45"), Mathf.Clamp01((y - 14f) / 136f));
                float edge = Mathf.Clamp01(1f + d / 9f);
                return Color.Lerp(c, Hex("7A2A04"), edge * 0.55f);
            });
            SdfFn teeth = Sdf.RotBox(80, 82, 10, 50, 0f, 4f);
            for (int i = 1; i < 6; i++) teeth = Sdf.Union(teeth, Sdf.RotBox(80, 82, 10, 50, i * 30f, 4f));
            SdfFn gear = Sdf.Union(Sdf.Circle(80, 82, 36), Sdf.Intersect(teeth, Sdf.Circle(80, 82, 49)));
            gear = Sdf.Subtract(gear, Sdf.Circle(80, 82, 15));
            p.Fill(Sdf.Move(gear, 0, -3), new Color(0.3f, 0.08f, 0f, 0.55f), 3f);
            p.Fill(Sdf.Offset(gear, 2f), Hex("5A1E04"));
            p.Fill(gear, (x, y, d) =>
            {
                Color c = Color.Lerp(Hex("8A2E06"), Hex("C8580E"), Mathf.Clamp01((y - 30f) / 100f));
                float edge = Mathf.Clamp01(1f + d / 4f);
                return Color.Lerp(c, Hex("FFC070"), edge * 0.45f);
            });
            p.Fill(Sdf.Intersect(Sdf.Ellipse(80, 118, 46, 22), disc), new Color(1, 1, 1, 0.25f), 4f);
            return p.ToSprite("GearButton");
        }

        // ------------------------------------------------------------------ level map

        public enum NodeStyle { Open, Done, Locked }

        public static Sprite LevelNode(NodeStyle style)
        {
            Painter p = new Painter(180, 180);
            SdfFn disc = Sdf.Circle(90, 94, 72);
            Color top, bottom, rimA;
            if (style == NodeStyle.Open) { top = Hex("FFB24A"); bottom = Hex("D2500A"); rimA = Gold; }
            else if (style == NodeStyle.Done) { top = Hex("B88AFF"); bottom = Hex("5A2CB0"); rimA = Gold; }
            else { top = Hex("6E6A88"); bottom = Hex("2E2A44"); rimA = Hex("8A869E"); }
            if (style != NodeStyle.Locked) p.Glow(disc, A(top, 0.45f), 16f);
            p.Fill(Sdf.Move(disc, 0, -7), new Color(0, 0, 0, 0.55f), 8f);
            p.Fill(Sdf.Offset(disc, 4f), Ink);
            Color rim = rimA;
            p.Fill(disc, (x, y, d) => Color.Lerp(Color.Lerp(rim, Color.black, 0.35f), Color.Lerp(rim, Color.white, 0.4f), Mathf.Clamp01((y - 22f) / 144f)));
            Color bt = bottom, tp = top;
            p.Fill(Sdf.Circle(90, 94, 60), (x, y, d) =>
            {
                Color c = Color.Lerp(bt, tp, Mathf.Clamp01((y - 34f) / 120f));
                float edge = Mathf.Clamp01(1f + d / 16f);
                return Color.Lerp(c, Color.Lerp(bt, Color.black, 0.4f), edge * 0.6f);
            });
            p.Fill(Sdf.Intersect(Sdf.Ellipse(90, 124, 44, 24), Sdf.Circle(90, 94, 56)), new Color(1, 1, 1, 0.22f), 3f);
            return p.ToSprite("Node_" + style);
        }

        public static Sprite Star(bool filled)
        {
            Painter p = new Painter(128, 128);
            SdfFn star = Sdf.Offset(Sdf.Star(64, 62, 50, 21), 4f);
            p.Fill(Sdf.Move(star, 0, -5), new Color(0, 0, 0, 0.45f), 6f);
            p.Fill(Sdf.Offset(star, 4f), Ink);
            if (filled)
            {
                p.Glow(star, new Color(1f, 0.8f, 0.2f, 0.35f), 10f);
                GoldFill(p, star, 10, 118);
                p.Fill(Sdf.Intersect(star, (x, y) => 74f - y), new Color(1, 1, 1, 0.3f));
                p.Fill(Sdf.Circle(50, 86, 5), new Color(1, 1, 1, 0.9f));
            }
            else
            {
                p.Fill(star, (x, y, d) => Color.Lerp(Hex("1E1236"), Hex("3E2C66"), y / 128f));
            }
            return p.ToSprite(filled ? "StarOn" : "StarOff");
        }
    }
}
