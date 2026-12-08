// Exports the game's 50 levels (JSON) and procedural sprites (PNG with alpha; scripts/to-webp.py turns them into WebP) for the web version,
// so the browser game uses exactly the same level data and artwork as the Unity game.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using SpookyTreats.Core;
using SpookyTreats.Game;
using USprite = UnityEngine.Sprite;
using UColor = UnityEngine.Color;

static class WebExport
{
    static void Main(string[] args)
    {
        string outDir = args[0];
        Directory.CreateDirectory(outDir);

        // ---- levels
        StringBuilder sb = new StringBuilder();
        sb.Append("// Generated from the Unity project's LevelDatabase (tuned + bot-verified). Do not edit by hand.\n");
        sb.Append("export const LEVELS = [\n");
        foreach (LevelConfig l in LevelDatabase.All)
        {
            sb.Append("  { number: ").Append(l.Number)
              .Append(", colors: ").Append(l.Colors)
              .Append(", moves: ").Append(l.Moves)
              .Append(", target: ").Append(l.TargetScore)
              .Append(", difficulty: '").Append(l.DifficultyLabel).Append("'")
              .Append(", layout: [");
            for (int i = 0; i < l.Layout.Length; i++) sb.Append(i > 0 ? ", " : "").Append("'").Append(l.Layout[i]).Append("'");
            sb.Append("]");
            if (l.StartBoard != null)
            {
                sb.Append(", startBoard: [");
                for (int i = 0; i < l.StartBoard.Length; i++) sb.Append(i > 0 ? ", " : "").Append("'").Append(l.StartBoard[i]).Append("'");
                sb.Append("]");
            }
            sb.Append(", objectives: [");
            for (int i = 0; i < l.Objectives.Count; i++)
                sb.Append(i > 0 ? ", " : "").Append("{ color: ").Append(l.Objectives[i].Color).Append(", count: ").Append(l.Objectives[i].Count).Append(" }");
            sb.Append("] },\n");
        }
        sb.Append("];\n");
        File.WriteAllText(Path.Combine(outDir, "levels.js"), sb.ToString());

        // ---- sprites
        string img = Path.Combine(outDir, "img");
        Directory.CreateDirectory(img);
        List<KeyValuePair<string, USprite>> list = new List<KeyValuePair<string, USprite>>();
        Action<string, USprite> add = (n, s) => list.Add(new KeyValuePair<string, USprite>(n, s));
        for (int i = 0; i < 6; i++) add("treat" + i, CandyPainter.Paint(i));
        add("orb", CandyPainter.PaintOrb());
        add("line", CandyPainter.PaintLineOverlay());
        add("bomb", CandyPainter.PaintBombOverlay());
        add("barback", UiPainter.BarBack());
        add("barfill", UiPainter.BarFill());
        add("barfillOrange", UiPainter.BarFillOrange());
        add("hudPlank", UiPainter.HudPlank());
        add("levelBadge", UiPainter.LevelBadge());
        add("insetPill", UiPainter.InsetPill());
        add("gearButton", UiPainter.GearButton());
        add("boardframe", UiPainter.BoardFrame());
        add("tileA", UiPainter.Tile(false));
        add("tileB", UiPainter.Tile(true));
        add("cobweb", UiPainter.Cobweb());
        add("selection", UiPainter.Selection());
        add("roundbutton", UiPainter.RoundButton());
        add("badge", UiPainter.CountBadge());
        add("panel", UiPainter.Panel());
        add("ribbon", UiPainter.Ribbon());
        add("gemPurple", UiPainter.Gem("GemPurple", CandyPainter.Hex("B56CFF"), CandyPainter.Hex("4A159C")));
        add("gemGreen", UiPainter.Gem("GemGreen", CandyPainter.Hex("8CF04A"), CandyPainter.Hex("1E7A10")));
        add("gemOrange", UiPainter.Gem("GemOrange", CandyPainter.Hex("FFB04A"), CandyPainter.Hex("C2400A")));
        add("starOn", UiPainter.Star(true));
        add("starOff", UiPainter.Star(false));
        add("nodeOpen", UiPainter.LevelNode(UiPainter.NodeStyle.Open));
        add("nodeDone", UiPainter.LevelNode(UiPainter.NodeStyle.Done));
        add("nodeLocked", UiPainter.LevelNode(UiPainter.NodeStyle.Locked));
        // Same glows as ArtLibrary.BoosterGlows.
        UColor[] rims = { CandyPainter.Hex("FF8A2A"), new UColor(0.7f, 0.6f, 1f, 0f), CandyPainter.Hex("6CFF3A"), CandyPainter.Hex("C070FF") };
        for (int i = 0; i < 4; i++) add("boosterOrb" + i, UiPainter.BoosterOrb("BoosterOrb" + i, rims[i]));
        add("booster0", IconPainter.Potion());
        add("booster1", IconPainter.Broom());
        add("booster2", IconPainter.PumpkinBomb());
        add("booster3", IconPainter.GhostHand());
        add("iconGear", IconPainter.Gear());
        add("iconLevels", IconPainter.Levels());
        add("iconBack", IconPainter.Back());
        add("iconClose", IconPainter.Close());
        add("iconLock", IconPainter.Lock());
        add("iconRestart", IconPainter.Restart());
        add("iconHome", IconPainter.Home());
        add("iconSoundOn", IconPainter.Sound(true));
        add("iconSoundOff", IconPainter.Sound(false));
        add("iconMusicOn", IconPainter.Music(true));
        add("iconMusicOff", IconPainter.Music(false));
        add("iconCheck", IconPainter.Check());
        add("scene", ScenePainter.Scene());
        add("sky", ScenePainter.SkyFiller());
        add("eyes", ScenePainter.Eyes());
        add("bat0", ScenePainter.Bat(0));

        foreach (KeyValuePair<string, USprite> kv in list)
        {
            Save(kv.Value, Path.Combine(img, kv.Key + ".png"));
        }
        Console.WriteLine("exported " + LevelDatabase.All.Count + " levels and " + list.Count + " sprites to " + outDir);
    }

    static float Clamp(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

    static void Save(USprite s, string path)
    {
        UnityEngine.Texture2D t = s.texture;
        UColor[] px = t.GetPixels();
        int w = t.width, h = t.height;
        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] bytes = new byte[w * h * 4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    UColor c = px[(h - 1 - y) * w + x];
                    int i = (y * w + x) * 4;
                    bytes[i] = (byte)(Clamp(c.b) * 255);
                    bytes[i + 1] = (byte)(Clamp(c.g) * 255);
                    bytes[i + 2] = (byte)(Clamp(c.r) * 255);
                    bytes[i + 3] = (byte)(Clamp(c.a) * 255);
                }
            System.Runtime.InteropServices.Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
