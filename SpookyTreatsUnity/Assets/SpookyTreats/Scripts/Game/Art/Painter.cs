using UnityEngine;

namespace SpookyTreats.Game
{
    /// <summary>Signed distance: negative inside the shape, positive outside (in pixels).</summary>
    public delegate float SdfFn(float x, float y);

    /// <summary>Colour for a pixel at (x, y) whose signed distance to the shape is d.</summary>
    public delegate Color ShadeFn(float x, float y, float d);

    /// <summary>
    /// Small software rasteriser used to paint every sprite in the game at startup:
    /// anti-aliased SDF shapes, soft shadows, glows and gradients, composited "over" in straight alpha.
    /// Origin is bottom-left, matching Unity textures.
    /// </summary>
    public sealed class Painter
    {
        public readonly int W;
        public readonly int H;
        readonly Color[] buf;

        public Painter(int w, int h)
        {
            W = w;
            H = h;
            buf = new Color[w * h];
        }

        public Color Get(int x, int y) { return buf[y * W + x]; }

        public void Set(int x, int y, Color c) { buf[y * W + x] = c; }

        public void Clear(Color c)
        {
            for (int i = 0; i < buf.Length; i++) buf[i] = c;
        }

        public void Blend(int x, int y, Color c)
        {
            if (c.a <= 0f) return;
            int i = y * W + x;
            Color d = buf[i];
            float a = c.a;
            float outA = a + d.a * (1f - a);
            if (outA <= 0.0001f) return;
            float k = d.a * (1f - a);
            buf[i] = new Color(
                (c.r * a + d.r * k) / outA,
                (c.g * a + d.g * k) / outA,
                (c.b * a + d.b * k) / outA,
                outA);
        }

        /// <summary>Additive light; also raises alpha so light can be seen on transparent sprites.</summary>
        public void Add(int x, int y, Color c, float k)
        {
            int i = y * W + x;
            Color d = buf[i];
            float a = c.a * k;
            d.r = Mathf.Min(1f, d.r + c.r * a);
            d.g = Mathf.Min(1f, d.g + c.g * a);
            d.b = Mathf.Min(1f, d.b + c.b * a);
            d.a = Mathf.Min(1f, d.a + a * 0.6f);
            buf[i] = d;
        }

        void Bounds(float x0, float y0, float x1, float y1, out int ix0, out int iy0, out int ix1, out int iy1)
        {
            ix0 = Mathf.Max(0, Mathf.FloorToInt(x0));
            iy0 = Mathf.Max(0, Mathf.FloorToInt(y0));
            ix1 = Mathf.Min(W - 1, Mathf.CeilToInt(x1));
            iy1 = Mathf.Min(H - 1, Mathf.CeilToInt(y1));
        }

        /// <summary>Fills a shape with a shader. softness widens the anti-aliased edge (1 = crisp).</summary>
        public void Fill(SdfFn sdf, ShadeFn shade, float softness = 1f)
        {
            Fill(sdf, shade, softness, 0, 0, W - 1, H - 1);
        }

        public void Fill(SdfFn sdf, ShadeFn shade, float softness, float x0, float y0, float x1, float y1)
        {
            int ix0, iy0, ix1, iy1;
            Bounds(x0, y0, x1, y1, out ix0, out iy0, out ix1, out iy1);
            float inv = 1f / Mathf.Max(0.5f, softness);
            for (int y = iy0; y <= iy1; y++)
            {
                float py = y + 0.5f;
                for (int x = ix0; x <= ix1; x++)
                {
                    float px = x + 0.5f;
                    float d = sdf(px, py);
                    float cov = Mathf.Clamp01(0.5f - d * inv);
                    if (cov <= 0f) continue;
                    Color c = shade(px, py, d);
                    c.a *= cov;
                    Blend(x, y, c);
                }
            }
        }

        public void Fill(SdfFn sdf, Color color, float softness = 1f)
        {
            Fill(sdf, (x, y, d) => color, softness);
        }

        public void Fill(SdfFn sdf, Color color, float softness, float x0, float y0, float x1, float y1)
        {
            Fill(sdf, (x, y, d) => color, softness, x0, y0, x1, y1);
        }

        /// <summary>Soft halo outside (and under) a shape, fading to zero at radius.</summary>
        public void Glow(SdfFn sdf, Color color, float radius, float x0, float y0, float x1, float y1)
        {
            int ix0, iy0, ix1, iy1;
            Bounds(x0, y0, x1, y1, out ix0, out iy0, out ix1, out iy1);
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, d) / radius);
                    if (t <= 0f) continue;
                    Color c = color;
                    c.a *= t * t;
                    Blend(x, y, c);
                }
        }

        public void Glow(SdfFn sdf, Color color, float radius)
        {
            Glow(sdf, color, radius, 0, 0, W - 1, H - 1);
        }

        /// <summary>Additive light falloff (for lanterns, moon glow, windows) on opaque art.</summary>
        public void Light(SdfFn sdf, Color color, float radius, float x0, float y0, float x1, float y1)
        {
            int ix0, iy0, ix1, iy1;
            Bounds(x0, y0, x1, y1, out ix0, out iy0, out ix1, out iy1);
            for (int y = iy0; y <= iy1; y++)
                for (int x = ix0; x <= ix1; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(1f - Mathf.Max(0f, d) / radius);
                    if (t <= 0f) continue;
                    Add(x, y, color, t * t);
                }
        }

        public void VerticalGradient(Color bottom, Color top)
        {
            for (int y = 0; y < H; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (float)(H - 1));
                for (int x = 0; x < W; x++) buf[y * W + x] = c;
            }
        }

        /// <summary>Copies colour into fully transparent pixels next to opaque ones (avoids dark fringes when filtered).</summary>
        public void BleedEdges(int passes = 2)
        {
            for (int p = 0; p < passes; p++)
            {
                Color[] src = (Color[])buf.Clone();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (src[i].a > 0f) continue;
                        float r = 0, g = 0, b = 0;
                        int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                                Color s = src[ny * W + nx];
                                if (s.a <= 0f) continue;
                                r += s.r; g += s.g; b += s.b; n++;
                            }
                        if (n > 0) buf[i] = new Color(r / n, g / n, b / n, 0f);
                    }
            }
        }

        public Texture2D ToTexture(string name, bool bleed = true)
        {
            if (bleed) BleedEdges();
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SetPixels(buf);
            tex.Apply(false, true);
            return tex;
        }

        public Sprite ToSprite(string name, Vector4 border = default(Vector4), bool bleed = true)
        {
            Texture2D tex = ToTexture(name, bleed);
            Sprite s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = name;
            return s;
        }
    }

    /// <summary>Signed distance functions and combinators.</summary>
    public static class Sdf
    {
        public static SdfFn Circle(float cx, float cy, float r)
        {
            return (x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        }

        /// <summary>Approximate ellipse distance (good enough for anti-aliasing and soft effects).</summary>
        public static SdfFn Ellipse(float cx, float cy, float rx, float ry)
        {
            float m = Mathf.Min(rx, ry);
            return (x, y) =>
            {
                float nx = (x - cx) / rx, ny = (y - cy) / ry;
                return (Mathf.Sqrt(nx * nx + ny * ny) - 1f) * m;
            };
        }

        public static SdfFn Box(float cx, float cy, float hw, float hh, float radius = 0f)
        {
            return (x, y) =>
            {
                float qx = Mathf.Abs(x - cx) - hw + radius;
                float qy = Mathf.Abs(y - cy) - hh + radius;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
            };
        }

        /// <summary>Rotated rounded box (angle in degrees).</summary>
        public static SdfFn RotBox(float cx, float cy, float hw, float hh, float angleDeg, float radius = 0f)
        {
            float c = Mathf.Cos(-angleDeg * Mathf.Deg2Rad), s = Mathf.Sin(-angleDeg * Mathf.Deg2Rad);
            SdfFn box = Box(0, 0, hw, hh, radius);
            return (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                return box(dx * c - dy * s, dx * s + dy * c);
            };
        }

        /// <summary>Keeps only the part of a shape whose polar angle around (cx, cy) is inside [fromDeg, toDeg].</summary>
        public static SdfFn Arc(SdfFn shape, float cx, float cy, float fromDeg, float toDeg)
        {
            return (x, y) =>
            {
                float a = Mathf.Atan2(y - cy, x - cx) * 180f / Mathf.PI;
                if (a < 0f) a += 360f;
                bool inside = fromDeg <= toDeg ? (a >= fromDeg && a <= toDeg) : (a >= fromDeg || a <= toDeg);
                float d = shape(x, y);
                return inside ? d : Mathf.Max(d, 2f);
            };
        }

        public static SdfFn Capsule(float ax, float ay, float bx, float by, float r)
        {
            float dx = bx - ax, dy = by - ay;
            float len2 = Mathf.Max(0.0001f, dx * dx + dy * dy);
            return (x, y) =>
            {
                float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / len2);
                float px = ax + dx * t - x, py = ay + dy * t - y;
                return Mathf.Sqrt(px * px + py * py) - r;
            };
        }

        /// <summary>Tapered segment: radius ra at a, rb at b (for branches and limbs).</summary>
        public static SdfFn Taper(float ax, float ay, float bx, float by, float ra, float rb)
        {
            float dx = bx - ax, dy = by - ay;
            float len2 = Mathf.Max(0.0001f, dx * dx + dy * dy);
            return (x, y) =>
            {
                float t = Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / len2);
                float px = ax + dx * t - x, py = ay + dy * t - y;
                return Mathf.Sqrt(px * px + py * py) - Mathf.Lerp(ra, rb, t);
            };
        }

        /// <summary>Exact polygon distance (points in order, either winding).</summary>
        public static SdfFn Polygon(params Vector2[] v)
        {
            Vector2[] pts = (Vector2[])v.Clone();
            return (x, y) =>
            {
                Vector2 p = new Vector2(x, y);
                float d = (p - pts[0]).sqrMagnitude;
                float s = 1f;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i, i++)
                {
                    Vector2 e = pts[j] - pts[i];
                    Vector2 w = p - pts[i];
                    Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, e.sqrMagnitude));
                    d = Mathf.Min(d, b.sqrMagnitude);
                    bool c1 = p.y >= pts[i].y, c2 = p.y < pts[j].y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * Mathf.Sqrt(d);
            };
        }

        public static SdfFn Ring(SdfFn a, float halfWidth)
        {
            return (x, y) => Mathf.Abs(a(x, y)) - halfWidth;
        }

        public static SdfFn Offset(SdfFn a, float grow)
        {
            return (x, y) => a(x, y) - grow;
        }

        public static SdfFn Move(SdfFn a, float dx, float dy)
        {
            return (x, y) => a(x - dx, y - dy);
        }

        public static SdfFn Union(params SdfFn[] fs)
        {
            return (x, y) =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < fs.Length; i++) d = Mathf.Min(d, fs[i](x, y));
                return d;
            };
        }

        /// <summary>Smooth union (blobby join), k = blend radius.</summary>
        public static SdfFn SmoothUnion(SdfFn a, SdfFn b, float k)
        {
            return (x, y) =>
            {
                float da = a(x, y), db = b(x, y);
                float h = Mathf.Clamp01(0.5f + 0.5f * (db - da) / k);
                return Mathf.Lerp(db, da, h) - k * h * (1f - h);
            };
        }

        public static SdfFn Subtract(SdfFn a, SdfFn cut)
        {
            return (x, y) => Mathf.Max(a(x, y), -cut(x, y));
        }

        public static SdfFn Intersect(SdfFn a, SdfFn b)
        {
            return (x, y) => Mathf.Max(a(x, y), b(x, y));
        }

        /// <summary>Five-pointed star.</summary>
        public static SdfFn Star(float cx, float cy, float rOuter, float rInner, float rotationDeg = 90f)
        {
            Vector2[] pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (rotationDeg + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? rOuter : rInner;
                pts[i] = new Vector2(cx + Mathf.Cos(ang) * r, cy + Mathf.Sin(ang) * r);
            }
            return Polygon(pts);
        }

        public static Vector2 V(float x, float y) { return new Vector2(x, y); }
    }
}
