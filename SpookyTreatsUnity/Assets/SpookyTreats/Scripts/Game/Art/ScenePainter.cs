using System.Collections.Generic;
using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Paints the haunted-castle backdrop: night sky, full moon, castle on the hill, dead trees,
    /// graveyard with fence and tombstones, glowing jack-o'-lanterns and fog.
    /// The main scene is 900x1280 (portrait composition in the middle 720px, soft edges),
    /// plus side scenery for wide screens and small animated pieces (bats, eyes, fog).
    /// </summary>
    public static class ScenePainter
    {
        public const int SceneW = 900;
        public const int SceneH = 1280;

        static Color Hex(string h) { return CandyPainter.Hex(h); }
        static Color A(Color c, float a) { return CandyPainter.WithA(c, a); }

        static readonly Color Silhouette = CandyPainter.Hex("120B26");

        // Sky colour stops (y = 0 bottom .. 1 top): misty blue graveyard, violet night, deep purple top.
        static Color Sky(float t)
        {
            Color c0 = Hex("081428"), c1 = Hex("123458"), c2 = Hex("1C2A62"), c3 = Hex("3A2A86"), c4 = Hex("33207A"), c5 = Hex("241452");
            if (t < 0.12f) return Color.Lerp(c0, c1, t / 0.12f);
            if (t < 0.32f) return Color.Lerp(c1, c2, (t - 0.12f) / 0.2f);
            if (t < 0.6f) return Color.Lerp(c2, c3, (t - 0.32f) / 0.28f);
            if (t < 0.86f) return Color.Lerp(c3, c4, (t - 0.6f) / 0.26f);
            return Color.Lerp(c4, c5, (t - 0.86f) / 0.14f);
        }

        public static Sprite SkyFiller()
        {
            Painter p = new Painter(4, 256);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 4; x++)
                {
                    Color c = Sky(y / 255f);
                    c = Color.Lerp(c, Hex("0A0618"), 0.25f);
                    p.Blend(x, y, c);
                }
            return p.ToSprite("SkyFiller", default(Vector4), false);
        }

        // ------------------------------------------------------------------ main scene

        public static Sprite Scene()
        {
            Painter p = new Painter(SceneW, SceneH);
            System.Random rng = new System.Random(1031);
            // Layout (scene px, origin bottom-left; at 1080x1920 the scene is scaled x1.5 and centred):
            // moon + haunted house between the HUD and the board, trees at the sides, graveyard below the board.
            float mx = 452, my = 1058, mr = 146;

            // sky with a cold moon-lit bloom
            for (int y = 0; y < SceneH; y++)
                for (int x = 0; x < SceneW; x++)
                {
                    Color c = Sky(y / (float)(SceneH - 1));
                    float dx = x - mx, dy = (y - my) * 1.1f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float bloom = Mathf.Clamp01(1f - dist / 470f);
                    c = Color.Lerp(c, Hex("5FA8F0"), bloom * bloom * 0.8f);
                    p.Blend(x, y, c);
                }

            // stars
            for (int i = 0; i < 120; i++)
            {
                float sx = (float)rng.NextDouble() * SceneW, sy = 880 + (float)rng.NextDouble() * 400;
                float r = 0.7f + (float)rng.NextDouble() * 1.4f;
                float a = 0.3f + (float)rng.NextDouble() * 0.5f;
                if ((sx - mx) * (sx - mx) + (sy - my) * (sy - my) < (mr + 70) * (mr + 70)) continue;
                p.Fill(Sdf.Circle(sx, sy, r), new Color(1, 1, 1, a), 1f, sx - 4, sy - 4, sx + 4, sy + 4);
            }

            // clouds around the top corners
            Cloud(p, 130, 1180, 1.4f, 0.55f);
            Cloud(p, 790, 1200, 1.5f, 0.5f);
            Cloud(p, 90, 1000, 1.1f, 0.45f);
            Cloud(p, 820, 1010, 1.2f, 0.45f);

            // big pale-blue full moon
            p.Light(Sdf.Circle(mx, my, mr), Hex("9CD6FF"), 230f, mx - 400, my - 400, mx + 400, my + 230);
            p.Fill(Sdf.Circle(mx, my, mr), (x, y, d) =>
            {
                float dx = x - (mx - 30), dy = y - (my + 30);
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / (mr * 1.6f));
                Color c = Color.Lerp(Hex("EEFAFF"), Hex("BFE6FA"), t * 1.3f);
                c = Color.Lerp(c, Hex("86C4EA"), Mathf.Clamp01(t * 1.6f - 0.7f));
                return c;
            }, 1.5f, mx - mr - 4, my - mr - 4, mx + mr + 4, my + mr + 4);
            float[][] craters = { new float[] { -60, 40, 26 }, new float[] { 50, 70, 16 }, new float[] { 70, -30, 30 }, new float[] { -50, -70, 14 }, new float[] { 10, 110, 10 }, new float[] { -95, -10, 12 } };
            foreach (float[] cr in craters)
                p.Fill(Sdf.Circle(mx + cr[0], my + cr[1], cr[2]), new Color(0.55f, 0.72f, 0.86f, 0.28f), 6f, mx - mr, my - mr, mx + mr, my + mr);

            // dead trees framing the board (behind the graveyard hill)
            Tree(p, rng, 84, 300, 97f, 250f, 26f);
            Tree(p, rng, 818, 300, 83f, 260f, 27f);

            // hill and haunted house silhouetted against the moon
            House(p, rng);

            // graveyard ground: a misty blue hill
            p.Fill((x, y) => y - (318f + Mathf.Sin(x * 0.011f + 0.6f) * 22f + Mathf.Sin(x * 0.029f) * 8f), (x, y, d) =>
            {
                float t = Mathf.Clamp01(y / 330f);
                Color c = Color.Lerp(Hex("08122A"), Hex("1C4670"), t * t);
                return Color.Lerp(c, Hex("2E92BE"), Mathf.Clamp01(1f + d / 40f) * 0.45f);
            }, 2f, 0, 0, SceneW, 360);
            // distant fog band over the far hill
            for (int i = 0; i < 8; i++)
                p.Fill(Sdf.Ellipse(i * 120, 330 + (i % 2) * 14, 150, 30), new Color(0.25f, 0.75f, 0.95f, 0.22f), 30f, 0, 260, SceneW, 400);

            // lantern light first, so stones in front stay solid and only catch a warm rim
            float[][] lanterns = { new float[] { 305, 193, 1.0f }, new float[] { 608, 222, 1.3f }, new float[] { 108, 92, 1.6f }, new float[] { 772, 70, 1.5f } };
            foreach (float[] l in lanterns)
                p.Light(Sdf.Circle(l[0], l[1], 26 * l[2]), CandyPainter.WithA(Hex("FF8A1A"), 0.7f), 85f * l[2], l[0] - 140 * l[2], l[1] - 120 * l[2], l[0] + 140 * l[2], l[1] + 140 * l[2]);
            Fence(p, 236, 336, 262);
            Fence(p, 598, 690, 268);
            Cross(p, 150, 290, 1.1f);
            Cross(p, 772, 300, 1.0f);
            Tomb(p, 368, 232, 27, 64);
            Cross(p, 552, 238, 1.05f);
            Tomb(p, 205, 132, 46, 150);
            Cross(p, 205, 132 + 150 * 0.8f + 46 - 6, 0.75f);
            Tomb(p, 720, 136, 48, 156);
            foreach (float[] l in lanterns) Lantern(p, l[0], l[1], l[2]);

            // low fog
            for (int i = 0; i < 9; i++)
                p.Fill(Sdf.Ellipse(i * 110, 120 + (i % 3) * 22, 150, 34), new Color(0.3f, 0.7f, 0.95f, 0.12f), 36f, 0, 30, SceneW, 240);

            // soften the outer columns so the scene melts into the filler / side scenery on wide screens
            for (int y = 0; y < SceneH; y++)
                for (int x = 0; x < 60; x++)
                {
                    float k = Mathf.SmoothStep(0f, 1f, x / 60f);
                    FadeAlpha(p, x, y, k);
                    FadeAlpha(p, SceneW - 1 - x, y, k);
                }
            return p.ToSprite("Scene", default(Vector4), false);
        }

        /// <summary>Victorian haunted house on a hill, in front of the moon, with lit windows.</summary>
        static void House(Painter p, System.Random rng)
        {
            float x0 = 300, y0 = 900, x1 = 640, y1 = 1180;
            // hill with tiny graves
            p.Fill(Sdf.Ellipse(462, 905, 330, 52), (x, y, d) => Color.Lerp(Hex("1C1646"), Hex("2E2668"), Mathf.Clamp01(1f + d / 40f)), 10f, 100, 840, 820, 980);
            List<SdfFn> parts = new List<SdfFn>();
            parts.Add(Sdf.Box(452, 992, 70, 44));                                                    // main body
            parts.Add(Sdf.Polygon(Sdf.V(372, 1034), Sdf.V(412, 1086), Sdf.V(452, 1034)));           // left gable
            parts.Add(Sdf.Box(462, 1052, 22, 62));                                                   // central tower
            parts.Add(Sdf.Polygon(Sdf.V(432, 1110), Sdf.V(462, 1150), Sdf.V(492, 1110)));           // tower roof
            parts.Add(Sdf.Polygon(Sdf.V(448, 1110), Sdf.V(462, 1168), Sdf.V(476, 1110)));           // spire tip
            parts.Add(Sdf.Box(538, 1012, 17, 58));                                                   // right tower
            parts.Add(Sdf.Polygon(Sdf.V(514, 1066), Sdf.V(538, 1118), Sdf.V(562, 1066)));           // right roof
            parts.Add(Sdf.Box(576, 984, 12, 34));                                                    // small tower
            parts.Add(Sdf.Polygon(Sdf.V(558, 1014), Sdf.V(576, 1048), Sdf.V(594, 1014)));
            parts.Add(Sdf.Box(394, 1080, 6, 16));                                                    // chimney
            parts.Add(Sdf.Box(452, 950, 96, 8));                                                     // porch
            parts.Add(Sdf.Box(360, 975, 22, 26));                                                    // left annex
            parts.Add(Sdf.Polygon(Sdf.V(332, 998), Sdf.V(360, 1022), Sdf.V(388, 998)));
            SdfFn house = Sdf.Union(parts.ToArray());
            p.Glow(house, new Color(0.75f, 0.9f, 1f, 0.45f), 6f, x0, y0, x1, y1);
            p.Fill(house, (x, y, d) => Color.Lerp(Hex("0E0A22"), Hex("221A48"), Mathf.Clamp01((y - 940f) / 230f)), 1f, x0, y0, x1, y1);
            // weather vane
            p.Fill(Sdf.Capsule(462, 1166, 462, 1180, 1.2f), Silhouette, 1f, 456, 1160, 468, 1184);
            // lit windows and door
            float[][] windows =
            {
                new float[] { 462, 1076, 5, 10 }, new float[] { 462, 1040, 5, 9 }, new float[] { 538, 1036, 4.5f, 9 },
                new float[] { 538, 1000, 4.5f, 9 }, new float[] { 412, 1050, 5, 9 }, new float[] { 400, 1004, 5, 9 },
                new float[] { 428, 1004, 5, 9 }, new float[] { 496, 1004, 5, 9 }, new float[] { 576, 986, 3.5f, 7 },
                new float[] { 360, 978, 4, 7 },
            };
            foreach (float[] w in windows)
            {
                SdfFn win = Sdf.Union(Sdf.Box(w[0], w[1] - w[3] * 0.25f, w[2], w[3] * 0.75f), Sdf.Circle(w[0], w[1] + w[3] * 0.5f, w[2]));
                p.Light(win, Hex("FF9A2A"), 16f, w[0] - 22, w[1] - 24, w[0] + 22, w[1] + 24);
                p.Fill(win, (x, y, d) => Color.Lerp(Hex("FFE27A"), Hex("FF9A1A"), Mathf.Clamp01(-d / 4f)), 1f, w[0] - 12, w[1] - 20, w[0] + 12, w[1] + 20);
            }
            SdfFn door = Sdf.Union(Sdf.Box(462, 962, 8, 10), Sdf.Circle(462, 972, 8));
            p.Light(door, Hex("FF8A1A"), 22f, 430, 940, 494, 1000);
            p.Fill(door, (x, y, d) => Color.Lerp(Hex("FFD06A"), Hex("FF7A10"), Mathf.Clamp01(-d / 5f)), 1f, 450, 950, 474, 984);
            // tiny graves and a crooked tree on the hill
            Cross(p, 330, 940, 0.35f);
            Cross(p, 352, 936, 0.3f);
            Tomb(p, 596, 934, 7, 12);
            Branch(p, rng, 628, 930, 96f, 44f, 4.5f, 2);
        }

        static void FadeAlpha(Painter p, int x, int y, float k)
        {
            Color c = p.Get(x, y);
            c.a *= k;
            p.Set(x, y, c);
        }

        static void Cloud(Painter p, float cx, float cy, float s, float alpha)
        {
            Color c = new Color(0.36f, 0.31f, 0.7f, alpha);
            SdfFn cloud = Sdf.Union(
                Sdf.Circle(cx - 60 * s, cy, 34 * s), Sdf.Circle(cx - 20 * s, cy + 22 * s, 46 * s),
                Sdf.Circle(cx + 30 * s, cy + 12 * s, 40 * s), Sdf.Circle(cx + 70 * s, cy - 4 * s, 28 * s),
                Sdf.Box(cx, cy - 14 * s, 96 * s, 20 * s, 18 * s));
            float r = 140 * s;
            p.Fill(cloud, (x, y, d) => Color.Lerp(c, A(Hex("8A7CE0"), alpha), Mathf.Clamp01((y - cy) / (60 * s))), 10f, cx - r, cy - r, cx + r, cy + r);
        }

        /// <summary>Recursive gnarled tree made of tapered segments.</summary>
        static void Tree(Painter p, System.Random rng, float x, float y, float angleDeg, float length, float width)
        {
            Branch(p, rng, x, y, angleDeg, length, width, 0);
        }

        static void Branch(Painter p, System.Random rng, float x, float y, float angleDeg, float length, float width, int depth)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            float ex = x + Mathf.Cos(a) * length, ey = y + Mathf.Sin(a) * length;
            float w2 = Mathf.Max(1.2f, width * 0.62f);
            float pad = width + 3;
            p.Fill(Sdf.Taper(x, y, ex, ey, width, w2), Silhouette, 1.2f,
                Mathf.Min(x, ex) - pad, Mathf.Min(y, ey) - pad, Mathf.Max(x, ex) + pad, Mathf.Max(y, ey) + pad);
            if (depth >= 5 || length < 14f) return;
            int kids = depth < 2 ? 3 : 2;
            for (int i = 0; i < kids; i++)
            {
                float spread = 18f + (float)rng.NextDouble() * 32f;
                float dir = kids == 3 ? (i - 1) * spread : (i == 0 ? -spread : spread);
                float len = length * (0.55f + (float)rng.NextDouble() * 0.22f);
                float t = 0.75f + (float)rng.NextDouble() * 0.25f;
                float bx = x + (ex - x) * t, by = y + (ey - y) * t;
                Branch(p, rng, bx, by, angleDeg + dir + ((float)rng.NextDouble() - 0.5f) * 10f, len, w2, depth + 1);
            }
        }

        static void Fence(Painter p, float from, float to, float baseY)
        {
            for (float x = from; x <= to; x += 17f)
            {
                float top = baseY + 62 + ((int)(x / 17f) % 2 == 0 ? 6 : 0);
                p.Fill(Sdf.Box(x, (baseY + top) * 0.5f, 2.4f, (top - baseY) * 0.5f), Silhouette, 1f, x - 4, baseY - 2, x + 4, top + 2);
                p.Fill(Sdf.Polygon(Sdf.V(x - 6, top), Sdf.V(x, top + 14), Sdf.V(x + 6, top)), Silhouette, 1f, x - 8, top - 2, x + 8, top + 16);
            }
            p.Fill(Sdf.Box((from + to) * 0.5f, baseY + 18, (to - from) * 0.5f + 4, 3), Silhouette, 1f, from - 8, baseY + 12, to + 8, baseY + 24);
            p.Fill(Sdf.Box((from + to) * 0.5f, baseY + 52, (to - from) * 0.5f + 4, 3), Silhouette, 1f, from - 8, baseY + 46, to + 8, baseY + 58);
        }

        static void Tomb(Painter p, float cx, float by, float hw, float h)
        {
            SdfFn tomb = Sdf.Union(Sdf.Box(cx, by + h * 0.4f, hw, h * 0.4f), Sdf.Circle(cx, by + h * 0.8f, hw));
            float x0 = cx - hw - 8, x1 = cx + hw + 8, y0 = by - 6, y1 = by + h * 0.8f + hw + 8;
            p.Fill(Sdf.Offset(tomb, 3f), Hex("0A1026"), 1f, x0, y0, x1, y1);
            p.Fill(tomb, (x, y, d) =>
            {
                float lit = Mathf.Clamp01((y - by) / (h + hw)) * 0.55f + Mathf.Clamp01((cx - x) / hw) * 0.25f;
                float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                Color c = Color.Lerp(Hex("121A36"), Hex("3C4E80"), lit + (n - 0.5f) * 0.25f);
                float edge = Mathf.Clamp01(1f + d / 7f);
                return Color.Lerp(c, Hex("121A3A"), edge * 0.55f);
            }, 1f, x0, y0, x1, y1);
            if (hw < 12) return;
            p.Fill(Sdf.Box(cx, by + h * 0.55f, hw * 0.45f, 2.2f), A(Hex("141C40"), 0.8f), 1f, x0, y0, x1, y1);
            p.Fill(Sdf.Box(cx, by + h * 0.4f, hw * 0.35f, 2.2f), A(Hex("141C40"), 0.8f), 1f, x0, y0, x1, y1);
            // crack
            p.Fill(Sdf.Capsule(cx + hw * 0.35f, by + h * 0.9f, cx + hw * 0.2f, by + h * 0.7f, 1.2f), A(Hex("101634"), 0.8f), 1f, x0, y0, x1, y1);
            p.Fill(Sdf.Capsule(cx + hw * 0.2f, by + h * 0.7f, cx + hw * 0.3f, by + h * 0.55f, 1.2f), A(Hex("101634"), 0.8f), 1f, x0, y0, x1, y1);
        }

        static void Cross(Painter p, float cx, float by, float s)
        {
            SdfFn cross = Sdf.Union(Sdf.Box(cx, by + 34 * s, 6 * s, 34 * s, 2), Sdf.Box(cx, by + 50 * s, 21 * s, 6 * s, 2));
            float x0 = cx - 30 * s, x1 = cx + 30 * s, y0 = by - 4, y1 = by + 74 * s;
            p.Fill(Sdf.Offset(cross, 2f), Hex("0A1026"), 1f, x0, y0, x1, y1);
            p.Fill(cross, (x, y, d) => Color.Lerp(Hex("121A36"), Hex("3C4E80"), Mathf.Clamp01((y - by) / (70 * s)) * 0.8f + Mathf.Clamp01((cx - x) / (20 * s)) * 0.2f), 1f, x0, y0, x1, y1);
        }

        /// <summary>Glowing jack-o'-lantern sitting in the graveyard.</summary>
        static void Lantern(Painter p, float cx, float cy, float s)
        {
            p.Light(Sdf.Circle(cx, cy, 24 * s), Hex("FF9A2A"), 40f * s, cx - 70 * s, cy - 60 * s, cx + 70 * s, cy + 70 * s);
            SdfFn body = Sdf.Union(Sdf.Ellipse(cx - 12 * s, cy, 22 * s, 24 * s), Sdf.Ellipse(cx + 12 * s, cy, 22 * s, 24 * s), Sdf.Ellipse(cx, cy, 18 * s, 26 * s));
            float x0 = cx - 40 * s, x1 = cx + 40 * s, y0 = cy - 32 * s, y1 = cy + 40 * s;
            p.Fill(Sdf.Offset(body, 1.5f * s), Hex("3A1404"), 1f, x0, y0, x1, y1);
            p.Fill(body, (x, y, d) =>
            {
                Color c = Color.Lerp(Hex("B4440A"), Hex("FF9A2A"), Mathf.Clamp01((y - (cy - 24 * s)) / (48 * s)));
                return Color.Lerp(c, Hex("6A2204"), Mathf.Clamp01(1f + d / (8 * s)) * 0.6f);
            }, 1f, x0, y0, x1, y1);
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Ellipse(cx, cy, 18 * s, 26 * s), 0.8f * s), body), A(Hex("7A2A04"), 0.6f), 1f, x0, y0, x1, y1);
            p.Fill(Sdf.Capsule(cx, cy + 22 * s, cx + 3 * s, cy + 34 * s, 4 * s), Hex("3E5A16"), 1f, x0, y0, x1, y1);
            SdfFn face = Sdf.Union(
                Sdf.Polygon(Sdf.V(cx - 17 * s, cy + 3 * s), Sdf.V(cx - 4 * s, cy + 1 * s), Sdf.V(cx - 9 * s, cy + 13 * s)),
                Sdf.Polygon(Sdf.V(cx + 17 * s, cy + 3 * s), Sdf.V(cx + 4 * s, cy + 1 * s), Sdf.V(cx + 9 * s, cy + 13 * s)),
                Sdf.Subtract(Sdf.Ellipse(cx, cy - 8 * s, 18 * s, 9 * s), Sdf.Ellipse(cx, cy - 3 * s, 20 * s, 7 * s)));
            p.Glow(face, new Color(1f, 0.85f, 0.3f, 0.6f), 5f * s, x0, y0, x1, y1);
            p.Fill(face, Hex("FFE680"), 1f, x0, y0, x1, y1);
        }

        // ------------------------------------------------------------------ side scenery (wide screens)

        public static Sprite SideScenery()
        {
            int w = 512, h = 1280;
            Painter p = new Painter(w, h);
            System.Random rng = new System.Random(77);
            for (int i = 0; i < 70; i++)
            {
                float sx = (float)rng.NextDouble() * w, sy = 560 + (float)rng.NextDouble() * 700;
                p.Fill(Sdf.Circle(sx, sy, 0.8f + (float)rng.NextDouble() * 1.3f), new Color(1, 1, 1, 0.3f + (float)rng.NextDouble() * 0.5f), 1f, sx - 4, sy - 4, sx + 4, sy + 4);
            }
            Cloud(p, 160, 1000, 1.2f, 0.4f);
            Tree(p, rng, 90, 300, 86f, 360f, 34f);
            p.Fill((x, y) => y - (320f + Mathf.Sin(x * 0.015f) * 30f), (x, y, d) => Color.Lerp(Hex("0C1A38"), Hex("2A4E86"), Mathf.Clamp01(y / 340f)), 2f, 0, 0, w, 380);
            Fence(p, 200, 500, 300);
            Tomb(p, 300, 300, 30, 50);
            Cross(p, 420, 310, 0.85f);
            Lantern(p, 230, 270, 0.9f);
            for (int i = 0; i < 5; i++)
                p.Fill(Sdf.Ellipse(i * 120, 240, 150, 36), new Color(0.6f, 0.55f, 0.95f, 0.18f), 36f, 0, 150, w, 330);
            // fade towards the inner edge (x = w) and dim overall
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = p.Get(x, y);
                    float k = 1f - Mathf.SmoothStep(0f, 1f, (x - 300f) / 212f);
                    c.a *= k;
                    c = Color.Lerp(c, new Color(0.05f, 0.03f, 0.12f, c.a), 0.25f);
                    p.Set(x, y, c);
                }
            return p.ToSprite("SideScenery", default(Vector4), false);
        }

        // ------------------------------------------------------------------ animated bits

        public static Sprite Fog()
        {
            Painter p = new Painter(512, 128);
            System.Random rng = new System.Random(5);
            for (int i = 0; i < 9; i++)
            {
                float cx = 30 + i * 56 + (float)rng.NextDouble() * 20, cy = 60 + (float)rng.NextDouble() * 16;
                p.Fill(Sdf.Ellipse(cx, cy, 70, 26), new Color(0.6f, 0.78f, 1f, 0.24f), 30f);
            }
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 512; x++)
                {
                    Color c = p.Get(x, y);
                    c.a *= Mathf.Clamp01(Mathf.Min(x, 511 - x) / 70f);
                    p.Set(x, y, c);
                }
            return p.ToSprite("Fog");
        }

        /// <summary>Two-frame flapping bat (frame 0 wings up, frame 1 wings down).</summary>
        public static Sprite Bat(int frame)
        {
            Painter p = new Painter(128, 72);
            float up = frame == 0 ? 1f : -0.55f;
            SdfFn body = Sdf.Union(Sdf.Ellipse(64, 34, 8, 13), Sdf.Circle(64, 50, 7),
                Sdf.Polygon(Sdf.V(58, 52), Sdf.V(57, 66), Sdf.V(63, 56)), Sdf.Polygon(Sdf.V(70, 52), Sdf.V(71, 66), Sdf.V(65, 56)));
            SdfFn wingL = Sdf.Polygon(Sdf.V(60, 40), Sdf.V(36, 40 + 22 * up), Sdf.V(8, 36 + 26 * up), Sdf.V(18, 30 + 10 * up), Sdf.V(28, 30 + 12 * up),
                Sdf.V(36, 26 + 8 * up), Sdf.V(46, 30 + 8 * up), Sdf.V(58, 28));
            SdfFn wingR = Sdf.Polygon(Sdf.V(68, 40), Sdf.V(92, 40 + 22 * up), Sdf.V(120, 36 + 26 * up), Sdf.V(110, 30 + 10 * up), Sdf.V(100, 30 + 12 * up),
                Sdf.V(92, 26 + 8 * up), Sdf.V(82, 30 + 8 * up), Sdf.V(70, 28));
            SdfFn bat = Sdf.Union(body, wingL, wingR);
            p.Fill(bat, (x, y, d) => Color.Lerp(Hex("0E0820"), Hex("2E2056"), Mathf.Clamp01((y - 20f) / 50f)));
            p.Fill(Sdf.Circle(61, 51, 1.6f), Hex("FF6A3A"));
            p.Fill(Sdf.Circle(67, 51, 1.6f), Hex("FF6A3A"));
            return p.ToSprite("Bat" + frame);
        }

        /// <summary>A pair of glowing eyes peering from the dark.</summary>
        public static Sprite Eyes()
        {
            Painter p = new Painter(96, 48);
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = 48 + s * 18;
                SdfFn eye = Sdf.Intersect(Sdf.Circle(cx, 14, 22), Sdf.Circle(cx, 34, 22));
                p.Glow(eye, new Color(1f, 0.85f, 0.2f, 0.5f), 10f);
                p.Fill(eye, (x, y, d) => Color.Lerp(Hex("FFF27A"), Hex("FFB000"), Mathf.Clamp01(1f + d / 6f)));
                p.Fill(Sdf.Ellipse(cx, 24, 2, 7), Hex("1A0A04"));
            }
            return p.ToSprite("Eyes");
        }

        /// <summary>For the art preview tool.</summary>
        public static Sprite[] PreviewAll()
        {
            return new[] { Scene(), SideScenery(), Fog(), Bat(0), Bat(1), Eyes(), SkyFiller() };
        }
    }
}
