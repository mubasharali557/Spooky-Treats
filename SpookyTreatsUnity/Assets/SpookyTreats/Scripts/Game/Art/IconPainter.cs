using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>Golden UI icons (128px) and booster pictures (256px).</summary>
    public static class IconPainter
    {
        static Color Hex(string h) { return CandyPainter.Hex(h); }

        /// <summary>Icon look: soft shadow, dark ink outline, golden gradient, gloss.</summary>
        static Sprite Icon(string name, SdfFn shape, float bottom, float top)
        {
            Painter p = new Painter(128, 128);
            p.Fill(Sdf.Move(shape, 0, -6), new Color(0.05f, 0.01f, 0.1f, 0.5f), 7f);
            p.Fill(Sdf.Offset(shape, 6f), UiPainter.Ink);
            UiPainter.GoldFill(p, shape, bottom, top);
            float cut = bottom + (top - bottom) * 0.62f;
            p.Fill(Sdf.Intersect(shape, (x, y) => cut - y), new Color(1, 1, 1, 0.22f), 1f);
            return p.ToSprite(name);
        }

        public static Sprite Gear()
        {
            SdfFn teeth = Sdf.RotBox(64, 64, 9, 50, 0f, 4f);
            for (int i = 1; i < 6; i++) teeth = Sdf.Union(teeth, Sdf.RotBox(64, 64, 9, 50, i * 30f, 4f));
            SdfFn gear = Sdf.Union(Sdf.Circle(64, 64, 36), Sdf.Intersect(teeth, Sdf.Circle(64, 64, 48)));
            gear = Sdf.Subtract(gear, Sdf.Circle(64, 64, 14));
            return Icon("IconGear", gear, 16, 112);
        }

        /// <summary>Level map: a 3x3 grid of rounded tiles.</summary>
        public static Sprite Levels()
        {
            SdfFn grid = null;
            for (int gx = 0; gx < 3; gx++)
                for (int gy = 0; gy < 3; gy++)
                {
                    SdfFn tile = Sdf.Box(30 + gx * 34, 30 + gy * 34, 13, 13, 5);
                    grid = grid == null ? tile : Sdf.Union(grid, tile);
                }
            return Icon("IconLevels", grid, 14, 114);
        }

        public static Sprite Restart()
        {
            SdfFn arc = Sdf.Arc(Sdf.Ring(Sdf.Circle(64, 60, 32), 8f), 64, 60, 110f, 40f);
            SdfFn head = Sdf.Offset(Sdf.Polygon(Sdf.V(74, 96), Sdf.V(104, 88), Sdf.V(80, 66)), 3f);
            return Icon("IconRestart", Sdf.Union(arc, head), 20, 112);
        }

        public static Sprite Home()
        {
            SdfFn roof = Sdf.Offset(Sdf.Polygon(Sdf.V(20, 66), Sdf.V(64, 106), Sdf.V(108, 66)), 4f);
            SdfFn house = Sdf.Subtract(Sdf.Union(roof, Sdf.Box(64, 50, 32, 28, 4)), Sdf.Box(64, 38, 10, 16, 3));
            return Icon("IconHome", house, 20, 110);
        }

        static SdfFn Speaker()
        {
            return Sdf.Union(Sdf.Box(30, 64, 12, 16, 3), Sdf.Offset(Sdf.Polygon(Sdf.V(36, 76), Sdf.V(62, 100), Sdf.V(62, 28), Sdf.V(36, 52)), 3f));
        }

        public static Sprite Sound(bool on)
        {
            SdfFn shape;
            if (on)
            {
                SdfFn w1 = Sdf.Arc(Sdf.Ring(Sdf.Circle(62, 64, 20), 5f), 62, 64, 300f, 60f);
                SdfFn w2 = Sdf.Arc(Sdf.Ring(Sdf.Circle(62, 64, 38), 5f), 62, 64, 305f, 55f);
                shape = Sdf.Union(Speaker(), w1, w2);
            }
            else
            {
                shape = Sdf.Union(Speaker(), Sdf.Capsule(78, 46, 108, 82, 6f), Sdf.Capsule(78, 82, 108, 46, 6f));
            }
            return Icon(on ? "IconSoundOn" : "IconSoundOff", shape, 26, 104);
        }

        public static Sprite Music(bool on)
        {
            SdfFn note = Sdf.Union(
                Sdf.Ellipse(44, 38, 16, 12), Sdf.Ellipse(88, 48, 16, 12),
                Sdf.Box(57, 70, 4.5f, 34, 2), Sdf.Box(101, 80, 4.5f, 34, 2),
                Sdf.Offset(Sdf.Polygon(Sdf.V(54, 104), Sdf.V(105, 114), Sdf.V(105, 98), Sdf.V(54, 88)), 2f));
            if (!on) note = Sdf.Union(note, Sdf.Capsule(22, 22, 108, 108, 6f));
            return Icon(on ? "IconMusicOn" : "IconMusicOff", note, 22, 116);
        }

        public static Sprite Back()
        {
            return Icon("IconBack", Sdf.Offset(Sdf.Polygon(Sdf.V(106, 52), Sdf.V(66, 52), Sdf.V(66, 30), Sdf.V(24, 64), Sdf.V(66, 98), Sdf.V(66, 76), Sdf.V(106, 76)), 4f), 26, 102);
        }

        public static Sprite Close()
        {
            return Icon("IconClose", Sdf.Union(Sdf.Capsule(38, 38, 90, 90, 9f), Sdf.Capsule(38, 90, 90, 38, 9f)), 26, 102);
        }

        public static Sprite Check()
        {
            return Icon("IconCheck", Sdf.Union(Sdf.Capsule(28, 66, 52, 40, 9f), Sdf.Capsule(52, 40, 100, 92, 9f)), 26, 104);
        }

        public static Sprite Lock()
        {
            SdfFn shackle = Sdf.Arc(Sdf.Ring(Sdf.Circle(64, 74, 22), 7f), 64, 74, 0f, 180f);
            SdfFn legs = Sdf.Union(Sdf.Box(42, 66, 7, 10), Sdf.Box(86, 66, 7, 10));
            SdfFn body = Sdf.Subtract(Sdf.Box(64, 46, 34, 26, 8), Sdf.Union(Sdf.Circle(64, 50, 6), Sdf.Box(64, 40, 3, 8)));
            return Icon("IconLock", Sdf.Union(shackle, legs, body), 18, 104);
        }

        // ------------------------------------------------------------------ boosters (256px)

        public static Sprite Potion()
        {
            Painter p = new Painter(256, 256);
            SdfFn flask = Sdf.SmoothUnion(Sdf.Circle(128, 98, 70), Sdf.Box(128, 176, 24, 34, 8), 14f);
            p.Fill(Sdf.Move(flask, 0, -8), new Color(0, 0, 0, 0.45f), 10f);
            p.Fill(Sdf.Offset(flask, 5f), Hex("1A0A2A"));
            p.Fill(flask, (x, y, d) =>
            {
                Color glass = new Color(0.75f, 0.85f, 1f, 1f);
                bool liquid = y < 120f + Mathf.Sin(x * 0.08f) * 4f;
                Color c = liquid
                    ? Color.Lerp(Hex("7A10B8"), Hex("E26AFF"), Mathf.Clamp01((y - 30f) / 90f))
                    : Color.Lerp(Hex("3A2A6A"), Hex("6A5AA0"), (y - 120f) / 100f);
                float edge = Mathf.Clamp01(1f + d / 12f);
                return Color.Lerp(c, glass, edge * edge * 0.5f);
            });
            p.Glow(Sdf.Circle(128, 80, 30), new Color(0.85f, 0.45f, 1f, 0.3f), 40f);
            p.Fill(Sdf.Circle(108, 82, 8), new Color(1, 1, 1, 0.6f));
            p.Fill(Sdf.Circle(140, 64, 5), new Color(1, 1, 1, 0.5f));
            p.Fill(Sdf.Circle(150, 96, 4), new Color(1, 1, 1, 0.45f));
            p.Fill(Sdf.Ellipse(90, 112, 10, 26), new Color(1, 1, 1, 0.35f), 4f);
            p.Fill(Sdf.Offset(Sdf.Box(128, 218, 22, 14, 5), 4f), Hex("2A1206"));
            p.Fill(Sdf.Box(128, 218, 22, 14, 5), (x, y, d) => Color.Lerp(Hex("8A4A1A"), Hex("D49050"), (y - 204f) / 28f));
            return p.ToSprite("BoosterPotion");
        }

        public static Sprite Broom()
        {
            Painter p = new Painter(256, 256);
            SdfFn handle = Sdf.Capsule(204, 226, 118, 104, 9f);
            SdfFn straw = Sdf.Offset(Sdf.Polygon(Sdf.V(128, 118), Sdf.V(100, 94), Sdf.V(28, 44), Sdf.V(42, 22), Sdf.V(98, 28)), 8f);
            SdfFn all = Sdf.Union(handle, straw);
            p.Fill(Sdf.Move(all, 0, -8), new Color(0, 0, 0, 0.45f), 10f);
            p.Fill(Sdf.Offset(all, 5f), Hex("1E0C04"));
            p.Fill(handle, (x, y, d) => Color.Lerp(Hex("B06A30"), Hex("6A3412"), Mathf.Clamp01(1f + d / 9f)));
            p.Fill(straw, (x, y, d) =>
            {
                float s = Mathf.Sin((x * 0.7f + y * 0.9f) * 0.6f);
                Color c = Color.Lerp(Hex("C8901E"), Hex("FFD86A"), 0.5f + s * 0.3f);
                float edge = Mathf.Clamp01(1f + d / 12f);
                return Color.Lerp(c, Hex("7A4A08"), edge * 0.6f);
            });
            p.Fill(Sdf.RotBox(116, 106, 24, 9, 40f, 4f), (x, y, d) => Color.Lerp(Hex("6A1A8A"), Hex("B05AE0"), (y - 94f) / 24f));
            for (int i = 0; i < 3; i++) p.Fill(Sdf.Star(40 + i * 26, 70 - i * 12, 7, 2.6f), new Color(1f, 0.95f, 0.7f, 0.9f));
            return p.ToSprite("BoosterBroom");
        }

        public static Sprite PumpkinBomb()
        {
            Painter p = new Painter(256, 256);
            // carved jack-o'-lantern with a lit fuse
            p.Fill(Sdf.Capsule(112, 200, 104, 232, 5f), Hex("2A1A0A"));
            p.Fill(Sdf.Capsule(112, 200, 104, 232, 3.2f), Hex("6A5030"));
            CandyPainter.Pumpkin(p, true);
            p.Glow(Sdf.Circle(102, 236, 6), new Color(1f, 0.6f, 0.1f, 0.95f), 24f);
            p.Fill(Sdf.Polygon(Sdf.V(92, 236), Sdf.V(102, 258), Sdf.V(112, 236), Sdf.V(102, 226)), Hex("FF7A10"));
            p.Fill(Sdf.Star(102, 238, 11, 4), Hex("FFF6C8"));
            return p.ToSprite("BoosterPumpkinBomb");
        }

        public static Sprite GhostHand()
        {
            Painter p = new Painter(256, 256);
            SdfFn palm = Sdf.Box(128, 96, 50, 52, 26);
            SdfFn fingers = Sdf.Union(
                Sdf.Capsule(94, 130, 88, 200, 13f), Sdf.Capsule(118, 140, 116, 218, 13f),
                Sdf.Capsule(142, 140, 144, 214, 13f), Sdf.Capsule(166, 130, 172, 194, 12f),
                Sdf.Capsule(82, 96, 46, 140, 13f));
            SdfFn wisp = Sdf.Offset(Sdf.Polygon(Sdf.V(86, 60), Sdf.V(170, 60), Sdf.V(150, 20), Sdf.V(128, 34), Sdf.V(108, 14)), 6f);
            SdfFn hand = Sdf.SmoothUnion(Sdf.SmoothUnion(palm, fingers, 8f), wisp, 10f);
            p.Glow(hand, new Color(0.6f, 0.85f, 1f, 0.5f), 22f);
            p.Fill(Sdf.Offset(hand, 5f), Hex("23305A"));
            p.Fill(hand, (x, y, d) =>
            {
                Color c = Color.Lerp(Hex("A9C2FF"), Color.white, Mathf.Clamp01((y - 30f) / 160f));
                float edge = Mathf.Clamp01(1f + d / 14f);
                c = Color.Lerp(c, Hex("6A86D8"), edge * 0.6f);
                c.a = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((y - 14f) / 60f));
                return c;
            });
            return p.ToSprite("BoosterHand");
        }
    }
}
