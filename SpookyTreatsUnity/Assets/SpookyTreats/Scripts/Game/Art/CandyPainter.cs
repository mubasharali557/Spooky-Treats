using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Paints the six Halloween treats plus special-treat overlays as glossy, lit 256px sprites.
    /// Colour ids match the core: 0 pumpkin, 1 candy corn, 2 ghost, 3 franken, 4 cat, 5 skull.
    /// </summary>
    public static class CandyPainter
    {
        public const int Size = 256;

        public static readonly Color[] Theme =
        {
            Hex("FF8A1A"), // pumpkin
            Hex("FFC21A"), // candy corn
            Hex("B57CFF"), // ghost
            Hex("6BCB3A"), // franken
            Hex("4E5BB0"), // cat
            Hex("E0283A"), // skull
        };

        public static readonly string[] Names = { "Pumpkin", "Candy Corn", "Ghost", "Franken", "Black Cat", "Skull" };

        public static Color Hex(string hex)
        {
            int v = System.Convert.ToInt32(hex, 16);
            return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
        }

        public static Color WithA(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static Sprite Paint(int color)
        {
            Painter p = new Painter(Size, Size);
            switch (color)
            {
                case 0: Pumpkin(p, true); break;
                case 1: CandyCorn(p); break;
                case 2: Ghost(p); break;
                case 3: Franken(p); break;
                case 4: Cat(p); break;
                default: Skull(p); break;
            }
            return p.ToSprite("Treat_" + Names[color]);
        }

        // ------------------------------------------------------------------ shared lighting

        /// <summary>Soft drop shadow, dark outline and a lit glossy body with rim darkening and bounce light.</summary>
        static void Body(Painter p, SdfFn shape, Color baseC, Color darkC, Color lightC, float bottom, float top)
        {
            p.Fill(Sdf.Move(shape, 0, -9), new Color(0.03f, 0.01f, 0.08f, 0.45f), 12f);
            p.Fill(Sdf.Offset(shape, 5f), Color.Lerp(darkC, Color.black, 0.55f));
            float span = Mathf.Max(1f, top - bottom);
            p.Fill(shape, (x, y, d) =>
            {
                float t = Mathf.Clamp01((y - bottom) / span);
                Color c = Color.Lerp(darkC, baseC, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.25f + 0.05f)));
                c = Color.Lerp(c, lightC, Mathf.Clamp01((t - 0.55f) * 1.6f) * 0.55f);
                float edge = Mathf.Clamp01(1f + d / 16f);
                c = Color.Lerp(c, darkC, edge * edge * 0.6f);
                if (t < 0.32f) c = Color.Lerp(c, lightC, edge * (0.32f - t) * 1.4f);
                return c;
            });
        }

        static void Highlight(Painter p, float cx, float cy, float rx, float ry, float strength)
        {
            p.Fill(Sdf.Ellipse(cx, cy, rx, ry), (x, y, d) =>
            {
                float t = Mathf.Clamp01(-d / (Mathf.Min(rx, ry) * 0.9f));
                return new Color(1f, 1f, 1f, strength * Mathf.SmoothStep(0f, 1f, t));
            }, 2f);
            p.Fill(Sdf.Circle(cx - rx * 0.15f, cy + ry * 0.2f, Mathf.Min(rx, ry) * 0.32f), new Color(1f, 1f, 1f, Mathf.Min(1f, strength + 0.35f)), 1.5f);
        }

        static void Eye(Painter p, float cx, float cy, float rx, float ry)
        {
            p.Fill(Sdf.Ellipse(cx, cy, rx, ry), Hex("1A0F24"));
            p.Fill(Sdf.Circle(cx - rx * 0.3f, cy + ry * 0.35f, rx * 0.38f), Color.white);
            p.Fill(Sdf.Circle(cx + rx * 0.25f, cy - ry * 0.3f, rx * 0.16f), new Color(1, 1, 1, 0.8f));
        }

        static Color FireShade(float x, float y, float cx, float cy, float r)
        {
            float t = Mathf.Clamp01(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r);
            Color a = Hex("FFF8C8"), b = Hex("FFC83A"), c = Hex("FF7A00");
            return t < 0.5f ? Color.Lerp(a, b, t * 2f) : Color.Lerp(b, c, (t - 0.5f) * 2f);
        }

        // ------------------------------------------------------------------ treats

        public static void Pumpkin(Painter p, bool face)
        {
            SdfFn left = Sdf.Ellipse(86, 112, 58, 74);
            SdfFn right = Sdf.Ellipse(170, 112, 58, 74);
            SdfFn mid = Sdf.Ellipse(128, 114, 50, 80);
            SdfFn body = Sdf.Union(left, right, mid);
            Color baseC = Hex("FF8A1A"), dark = Hex("A3380A"), light = Hex("FFCB6B");
            Body(p, body, baseC, dark, light, 34, 194);
            // lobe grooves
            p.Fill(Sdf.Intersect(Sdf.Ring(mid, 2.2f), body), WithA(dark, 0.55f), 2f);
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Ellipse(128, 114, 92, 80), 2f), Sdf.Offset(body, -4f)), WithA(dark, 0.35f), 2f);
            // stem + curl
            p.Fill(Sdf.Offset(Sdf.Taper(126, 182, 136, 218, 13, 10), 4f), Hex("1E2E0A"));
            p.Fill(Sdf.Taper(126, 182, 136, 218, 13, 10), (x, y, d) => Color.Lerp(Hex("3E6618"), Hex("8CC43E"), Mathf.Clamp01((x - 118f) / 24f)));
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Circle(154, 206, 13), 3f), (x, y) => 196f - y), Hex("7DB236"));
            Highlight(p, 92, 158, 16, 24, 0.5f);
            if (!face) return;
            SdfFn eyes = Sdf.Union(
                Sdf.Polygon(Sdf.V(72, 116), Sdf.V(114, 112), Sdf.V(97, 152)),
                Sdf.Polygon(Sdf.V(184, 116), Sdf.V(142, 112), Sdf.V(159, 152)));
            SdfFn nose = Sdf.Polygon(Sdf.V(118, 100), Sdf.V(138, 100), Sdf.V(128, 116));
            SdfFn mouth = Sdf.Subtract(Sdf.Ellipse(128, 86, 62, 32), Sdf.Ellipse(128, 104, 70, 28));
            mouth = Sdf.Subtract(mouth, Sdf.Box(106, 82, 9, 9, 3));
            mouth = Sdf.Subtract(mouth, Sdf.Box(150, 82, 9, 9, 3));
            mouth = Sdf.Subtract(mouth, Sdf.Box(128, 52, 8, 9, 3));
            SdfFn faceAll = Sdf.Union(eyes, nose, mouth);
            p.Glow(faceAll, new Color(1f, 0.8f, 0.2f, 0.45f), 14f);
            p.Fill(Sdf.Offset(faceAll, 2.5f), Hex("6A2304"));
            p.Fill(faceAll, (x, y, d) => FireShade(x, y, 128, 105, 70));
        }

        public static void CandyCorn(Painter p)
        {
            SdfFn shape = Sdf.Offset(Sdf.Polygon(Sdf.V(128, 210), Sdf.V(64, 62), Sdf.V(192, 62)), 22f);
            Color yellow = Hex("FFC21A"), orange = Hex("FF7A12"), white = Hex("FFF6E2");
            p.Fill(Sdf.Move(shape, 0, -9), new Color(0.03f, 0.01f, 0.08f, 0.45f), 12f);
            p.Fill(Sdf.Offset(shape, 5f), Hex("5A2A06"));
            p.Fill(shape, (x, y, d) =>
            {
                Color c = y < 100f ? yellow : (y < 160f ? orange : white);
                // soften band edges
                if (Mathf.Abs(y - 100f) < 2f) c = Color.Lerp(yellow, orange, (y - 98f) / 4f);
                if (Mathf.Abs(y - 160f) < 2f) c = Color.Lerp(orange, white, (y - 158f) / 4f);
                float side = Mathf.Clamp01(Mathf.Abs(x - 128f) / 110f);
                c = Color.Lerp(c, Color.Lerp(c, Hex("8A3A05"), 0.55f), side * side);
                float edge = Mathf.Clamp01(1f + d / 14f);
                c = Color.Lerp(c, Hex("9A4A08"), edge * edge * 0.45f);
                float lift = Mathf.Clamp01(1f - Mathf.Abs(x - 110f) / 40f) * 0.25f;
                return Color.Lerp(c, Color.white, lift);
            });
            // stripes of gloss
            p.Fill(Sdf.Ellipse(104, 150, 9, 40), new Color(1, 1, 1, 0.35f), 4f);
            p.Fill(Sdf.Circle(118, 196, 6), new Color(1, 1, 1, 0.8f), 1.5f);
            // single green eyeball
            SdfFn ball = Sdf.Circle(128, 118, 31);
            p.Fill(Sdf.Offset(ball, 3.5f), Hex("5A2A06"));
            p.Fill(ball, (x, y, d) => Color.Lerp(Hex("FFFFFF"), Hex("D8D0C8"), Mathf.Clamp01(1f + d / 14f)));
            SdfFn iris = Sdf.Circle(128, 116, 19);
            p.Fill(Sdf.Offset(iris, 1.5f), Hex("163A08"));
            p.Fill(iris, (x, y, d) => Color.Lerp(Hex("9AE84A"), Hex("2E8A14"), Mathf.Clamp01(1f + d / 12f)));
            p.Fill(Sdf.Circle(128, 116, 9), Hex("0C1004"));
            p.Fill(Sdf.Circle(121, 124, 5), new Color(1, 1, 1, 0.9f));
            p.Fill(Sdf.Circle(134, 110, 2.4f), new Color(1, 1, 1, 0.7f));
        }

        public static void Ghost(Painter p)
        {
            SdfFn head = Sdf.Circle(128, 146, 80);
            SdfFn skirt = Sdf.Box(128, 100, 80, 46);
            SdfFn scallops = Sdf.Union(Sdf.Circle(68, 58, 21), Sdf.Circle(108, 56, 21), Sdf.Circle(148, 56, 21), Sdf.Circle(188, 58, 21));
            SdfFn body = Sdf.Union(head, skirt, scallops);
            Body(p, body, Hex("C08CFF"), Hex("5F2FAE"), Hex("F2E4FF"), 36, 226);
            Highlight(p, 92, 186, 20, 26, 0.55f);
            // sad face: droopy dark eyes, worried brows, little frown
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = 128 + s * 28;
                p.Fill(Sdf.Ellipse(ex, 140, 12, 16), Hex("2A0E44"));
                p.Fill(Sdf.Circle(ex - 3, 147, 4), new Color(1, 1, 1, 0.85f));
                p.Fill(Sdf.Capsule(ex - s * 4, 168, ex + s * 14, 160, 3.2f), Hex("4A1E7A"));
            }
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Circle(128, 96, 13), 3f), (x, y) => 99f - y), Hex("2A0E44"));
        }

        public static void Franken(Painter p)
        {
            SdfFn head = Sdf.Box(128, 110, 76, 84, 26);
            Color grey = Hex("8A8FA8"), greyDark = Hex("3B3F55");
            // bolts behind the head
            SdfFn bolts = Sdf.Union(Sdf.Box(42, 96, 16, 11, 4), Sdf.Box(214, 96, 16, 11, 4));
            SdfFn studs = Sdf.Union(Sdf.Box(24, 96, 6, 17, 3), Sdf.Box(232, 96, 6, 17, 3));
            p.Fill(Sdf.Offset(Sdf.Union(bolts, studs), 4f), Hex("1A1A26"));
            p.Fill(Sdf.Union(bolts, studs), (x, y, d) => Color.Lerp(greyDark, grey, Mathf.Clamp01((y - 80f) / 30f)));
            Body(p, head, Hex("6BCB3A"), Hex("245A14"), Hex("C6F58A"), 26, 194);
            // hair with jagged fringe
            SdfFn hair = Sdf.Offset(Sdf.Polygon(
                Sdf.V(50, 210), Sdf.V(206, 210), Sdf.V(206, 168), Sdf.V(188, 152), Sdf.V(170, 170), Sdf.V(150, 148),
                Sdf.V(128, 168), Sdf.V(106, 148), Sdf.V(86, 170), Sdf.V(66, 152), Sdf.V(50, 168)), 6f);
            p.Fill(Sdf.Offset(hair, 4f), Hex("0C0814"));
            p.Fill(hair, (x, y, d) => Color.Lerp(Hex("1C1630"), Hex("3E3460"), Mathf.Clamp01((y - 150f) / 60f)));
            p.Fill(Sdf.Ellipse(96, 196, 22, 5), new Color(1, 1, 1, 0.25f), 3f);
            // brow, eyes, stitched mouth, scar
            p.Fill(Sdf.Box(128, 140, 62, 7, 4), Hex("1E3A10"));
            p.Fill(Sdf.Circle(100, 118, 17), Hex("F4F1E0"));
            p.Fill(Sdf.Circle(156, 118, 17), Hex("F4F1E0"));
            Eye(p, 102, 113, 8, 9);
            Eye(p, 154, 113, 8, 9);
            p.Fill(Sdf.Intersect(Sdf.Circle(100, 118, 18), (x, y) => 120f - y), Hex("5DB232"));
            p.Fill(Sdf.Intersect(Sdf.Circle(156, 118, 18), (x, y) => 120f - y), Hex("5DB232"));
            p.Fill(Sdf.Box(100, 120, 18, 2.2f, 1), Hex("1E3A10"));
            p.Fill(Sdf.Box(156, 120, 18, 2.2f, 1), Hex("1E3A10"));
            p.Fill(Sdf.Box(128, 70, 40, 3.2f, 2), Hex("1E3A10"));
            for (int i = 0; i < 5; i++) p.Fill(Sdf.Box(100 + i * 14, 70, 2.4f, 9, 1), Hex("1E3A10"));
            p.Fill(Sdf.Capsule(170, 52, 186, 70, 2.4f), Hex("1E3A10"));
            p.Fill(Sdf.Capsule(172, 64, 184, 58, 1.6f), Hex("1E3A10"));
            Highlight(p, 84, 86, 10, 22, 0.35f);
        }

        public static void Cat(Painter p)
        {
            SdfFn head = Sdf.Circle(128, 108, 80);
            SdfFn ears = Sdf.Union(
                Sdf.Offset(Sdf.Polygon(Sdf.V(54, 140), Sdf.V(70, 226), Sdf.V(120, 178)), 6f),
                Sdf.Offset(Sdf.Polygon(Sdf.V(202, 140), Sdf.V(186, 226), Sdf.V(136, 178)), 6f));
            SdfFn body = Sdf.SmoothUnion(head, ears, 6f);
            Body(p, body, Hex("2C3266"), Hex("0C0E26"), Hex("6670B8"), 28, 232);
            p.Fill(Sdf.Offset(Sdf.Polygon(Sdf.V(74, 168), Sdf.V(80, 208), Sdf.V(106, 182)), 2f), Hex("161A3E"));
            p.Fill(Sdf.Offset(Sdf.Polygon(Sdf.V(182, 168), Sdf.V(176, 208), Sdf.V(150, 182)), 2f), Hex("161A3E"));
            // glowing eyes with slit pupils
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = 128 + s * 30;
                SdfFn eye = Sdf.Ellipse(ex, 116, 22, 25);
                p.Glow(eye, new Color(1f, 0.9f, 0.2f, 0.4f), 12f);
                p.Fill(Sdf.Offset(eye, 3f), Hex("0D0A1C"));
                float cx = ex;
                p.Fill(eye, (x, y, d) => Color.Lerp(Hex("FFF07A"), Hex("FF9E00"), Mathf.Clamp01(((x - cx) * (x - cx) + (y - 122) * (y - 122)) / 700f)));
                p.Fill(Sdf.Ellipse(ex + 2, 114, 6, 20), Hex("0D0A1C"));
                p.Fill(Sdf.Circle(ex - 7, 126, 5), Color.white);
            }
            p.Fill(Sdf.Polygon(Sdf.V(118, 88), Sdf.V(138, 88), Sdf.V(128, 77)), Hex("8A4A70"));
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Circle(120, 74, 8), 2f), (x, y) => y - 74f), Hex("0D0A1C"));
            p.Fill(Sdf.Intersect(Sdf.Ring(Sdf.Circle(136, 74, 8), 2f), (x, y) => y - 74f), Hex("0D0A1C"));
            Highlight(p, 92, 160, 16, 20, 0.4f);
        }

        public static void Skull(Painter p)
        {
            SdfFn cranium = Sdf.Circle(128, 134, 82);
            SdfFn jaw = Sdf.Box(128, 66, 54, 36, 18);
            SdfFn body = Sdf.SmoothUnion(cranium, jaw, 10f);
            Body(p, body, Hex("E3283C"), Hex("5E0716"), Hex("FF8C96"), 28, 216);
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = 128 + s * 33;
                SdfFn socket = Sdf.Ellipse(ex, 126, 26, 29);
                p.Fill(Sdf.Offset(socket, 2f), Hex("3A040E"));
                p.Fill(socket, (x, y, d) => Color.Lerp(Hex("12020A"), Hex("3A0612"), Mathf.Clamp01(1f + d / 20f)));
            }
            p.Fill(Sdf.Offset(Sdf.Polygon(Sdf.V(116, 100), Sdf.V(140, 100), Sdf.V(128, 82)), 2f), Hex("2A030A"));
            p.Fill(Sdf.Box(128, 60, 44, 2.6f, 1), Hex("4A0812"));
            for (int i = -1; i <= 1; i++) p.Fill(Sdf.Box(128 + i * 22, 52, 2.6f, 14, 1), Hex("4A0812"));
            p.Fill(Sdf.Capsule(176, 190, 168, 170, 2f), Hex("7A0F1E"));
            p.Fill(Sdf.Capsule(168, 170, 178, 160, 1.6f), Hex("7A0F1E"));
            Highlight(p, 94, 180, 20, 24, 0.5f);
        }

        // ------------------------------------------------------------------ specials

        /// <summary>Spirit orb: swirling rainbow crystal ball.</summary>
        public static Sprite PaintOrb()
        {
            Painter p = new Painter(Size, Size);
            SdfFn ball = Sdf.Circle(128, 128, 92);
            p.Glow(ball, new Color(0.85f, 0.4f, 1f, 0.6f), 26f);
            p.Fill(Sdf.Offset(ball, 5f), Hex("1A0830"));
            p.Fill(ball, (x, y, d) =>
            {
                float dx = x - 128, dy = y - 128;
                float r = Mathf.Sqrt(dx * dx + dy * dy) / 92f;
                float ang = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f) + 0.5f;
                float hue = Mathf.Repeat(ang + r * 0.9f, 1f);
                Color rainbow = Color.HSVToRGB(hue, 0.75f, 1f);
                float swirl = 0.5f + 0.5f * Mathf.Sin((ang * 6f + r * 5f) * Mathf.PI * 2f);
                Color core = Hex("2A0E4E");
                Color c = Color.Lerp(core, rainbow, Mathf.Clamp01(r * 1.3f) * (0.55f + 0.45f * swirl));
                c = Color.Lerp(c, Color.white, Mathf.Clamp01(1f - r * 3f) * 0.85f);
                float edge = Mathf.Clamp01(1f + d / 18f);
                return Color.Lerp(c, Hex("12041F"), edge * edge * 0.5f);
            });
            Highlight(p, 96, 168, 24, 16, 0.65f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.4f;
                float sx = 128 + Mathf.Cos(a) * 56, sy = 128 + Mathf.Sin(a) * 56;
                p.Fill(Sdf.Star(sx, sy, 9, 3.5f), new Color(1, 1, 1, 0.9f));
            }
            return p.ToSprite("Special_Orb");
        }

        /// <summary>Glowing ribbon with arrow tips; rotate 90° for vertical line treats.</summary>
        public static Sprite PaintLineOverlay()
        {
            Painter p = new Painter(Size, Size);
            for (int s = -1; s <= 1; s += 2)
            {
                float y = 128 + s * 22;
                SdfFn band = Sdf.Box(128, y, 96, 6, 6);
                p.Glow(band, new Color(1f, 1f, 0.85f, 0.55f), 10f);
                p.Fill(band, new Color(1f, 1f, 1f, 0.92f));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float tip = 128 + s * 122, back = 128 + s * 96;
                SdfFn arrow = Sdf.Polygon(Sdf.V(tip, 128), Sdf.V(back, 160), Sdf.V(back, 96));
                p.Glow(arrow, new Color(1f, 0.9f, 0.4f, 0.7f), 10f);
                p.Fill(Sdf.Offset(arrow, 2f), Hex("8A4A00"));
                p.Fill(arrow, (x, y, d) => Color.Lerp(Hex("FFE36A"), Color.white, Mathf.Clamp01(-d / 12f)));
            }
            return p.ToSprite("Special_Line");
        }

        /// <summary>Wrapped "bomb" aura: sparkling golden ring with a lit fuse.</summary>
        public static Sprite PaintBombOverlay()
        {
            Painter p = new Painter(Size, Size);
            SdfFn ring = Sdf.Ring(Sdf.Circle(128, 128, 106), 7f);
            p.Glow(ring, new Color(1f, 0.6f, 0.1f, 0.6f), 16f);
            p.Fill(ring, (x, y, d) => Color.Lerp(Hex("FFB42A"), Hex("FFF3B0"), Mathf.Clamp01((y - 40f) / 180f)));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                p.Fill(Sdf.Star(128 + Mathf.Cos(a) * 106, 128 + Mathf.Sin(a) * 106, 13, 5), new Color(1f, 1f, 0.9f, 1f));
            }
            p.Fill(Sdf.Capsule(170, 214, 188, 236, 4f), Hex("5A3A1A"));
            p.Glow(Sdf.Circle(190, 238, 6), new Color(1f, 0.8f, 0.2f, 0.9f), 16f);
            p.Fill(Sdf.Star(190, 238, 12, 4), Hex("FFF6C8"));
            return p.ToSprite("Special_Bomb");
        }
    }
}
