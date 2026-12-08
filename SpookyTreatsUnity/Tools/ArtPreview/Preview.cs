// Renders the procedural sprites to PNG contact sheets for visual review.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using SpookyTreats.Game;
using UColor = UnityEngine.Color;

static class Preview
{
    static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : ".";
        string which = args.Length > 1 ? args[1] : "candies";
        List<UnityEngine.Sprite> sprites = new List<UnityEngine.Sprite>();
        DateTime t0 = DateTime.Now;
        if (which == "candies")
        {
            for (int i = 0; i < 6; i++) sprites.Add(CandyPainter.Paint(i));
            sprites.Add(CandyPainter.PaintOrb());
            sprites.Add(CandyPainter.PaintLineOverlay());
            sprites.Add(CandyPainter.PaintBombOverlay());
        }
        else
        {
            foreach (UnityEngine.Sprite s in PreviewSets.Get(which)) sprites.Add(s);
        }
        Console.WriteLine("painted " + sprites.Count + " sprites in " + (DateTime.Now - t0).TotalMilliseconds.ToString("0") + " ms");
        Sheet(sprites, System.IO.Path.Combine(outDir, which + ".png"));
    }

    static void Sheet(List<UnityEngine.Sprite> sprites, string path)
    {
        int cols = Math.Min(sprites.Count, 5);
        int cell = 0;
        foreach (UnityEngine.Sprite s in sprites) cell = Math.Max(cell, Math.Max(s.texture.width, s.texture.height));
        int scaleDown = cell > 600 ? 2 : 1;
        int c = cell / scaleDown + 12;
        int rows = (sprites.Count + cols - 1) / cols;
        using (Bitmap bmp = new Bitmap(cols * c, rows * c, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    bool chk = ((x / 16) + (y / 16)) % 2 == 0;
                    bmp.SetPixel(x, y, chk ? System.Drawing.Color.FromArgb(46, 34, 92) : System.Drawing.Color.FromArgb(38, 28, 78));
                }
            for (int i = 0; i < sprites.Count; i++)
            {
                UnityEngine.Texture2D tex = sprites[i].texture;
                UColor[] px = tex.GetPixels();
                int ox = (i % cols) * c + 6, oy = (i / cols) * c + 6;
                for (int y = 0; y < tex.height; y += scaleDown)
                    for (int x = 0; x < tex.width; x += scaleDown)
                    {
                        UColor p = px[y * tex.width + x];
                        int bx = ox + x / scaleDown, by = oy + (tex.height - 1 - y) / scaleDown;
                        System.Drawing.Color bg = bmp.GetPixel(bx, by);
                        float a = Clamp(p.a);
                        int r = (int)(bg.R + (Clamp(p.r) * 255 - bg.R) * a);
                        int g = (int)(bg.G + (Clamp(p.g) * 255 - bg.G) * a);
                        int b = (int)(bg.B + (Clamp(p.b) * 255 - bg.B) * a);
                        bmp.SetPixel(bx, by, System.Drawing.Color.FromArgb(255, r, g, b));
                    }
            }
            bmp.Save(path, ImageFormat.Png);
        }
        Console.WriteLine("wrote " + path);
    }

    static float Clamp(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
}
