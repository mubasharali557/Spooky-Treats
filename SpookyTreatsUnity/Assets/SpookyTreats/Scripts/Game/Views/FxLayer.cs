using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Gameplay effects drawn above the board: pooled particles, sparkles, beams, lightning bolts,
    /// shock rings, floating score text, combo banners, confetti and screen shake.
    /// Positions are local to this layer (which shares the board's coordinate space).
    /// Runs on scaled time so effects freeze while the game is paused.
    /// </summary>
    public class FxLayer : MonoBehaviour
    {
        class Particle
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Pos, Vel;
            public float Age, Life, Gravity, Drag, Spin, Angle, Size0, Size1;
            public Color Color;
            public bool Alive, Flutter;
        }

        class Timed
        {
            public GameObject Go;
            public float Age, Life;
            public System.Action<float> Step;
        }

        const int PoolSize = 260;

        RectTransform rt;
        RectTransform particleRoot, overRoot;
        ArtLibrary art;
        readonly List<Particle> pool = new List<Particle>();
        readonly List<Timed> timed = new List<Timed>();
        int cursor;

        RectTransform shakeTarget;
        Vector2 shakeBase;
        float shakeTime, shakeDuration, shakeAmount;

        public static readonly string[] ComboWords = { "Sweet!", "Spooky!", "Wicked!", "Ghoulish!", "Hauntastic!", "Boo-tiful!" };

        public static FxLayer Create(RectTransform parent, ArtLibrary art, RectTransform shakeTarget)
        {
            RectTransform r = Kit.Rect("Fx", parent).Stretch();
            r.gameObject.AddComponent<Canvas>(); // own canvas: moving particles do not rebuild the rest of the UI
            FxLayer fx = r.gameObject.AddComponent<FxLayer>();
            fx.rt = r;
            fx.art = art;
            fx.shakeTarget = shakeTarget;
            fx.particleRoot = Kit.Rect("Particles", r).Stretch();
            fx.overRoot = Kit.Rect("Over", r).Stretch();
            for (int i = 0; i < PoolSize; i++)
            {
                Particle p = new Particle();
                p.Img = Kit.Image("P", fx.particleRoot, art.SoftDot);
                p.Rt = p.Img.rectTransform;
                p.Rt.anchorMin = p.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                p.Img.enabled = false;
                fx.pool.Add(p);
            }
            return fx;
        }

        // ------------------------------------------------------------------ particles

        Particle Next()
        {
            for (int i = 0; i < pool.Count; i++)
            {
                cursor = (cursor + 1) % pool.Count;
                if (!pool[cursor].Alive) return pool[cursor];
            }
            cursor = (cursor + 1) % pool.Count;
            return pool[cursor]; // recycle the oldest slot when saturated
        }

        void Spawn(Sprite s, Vector2 pos, Vector2 vel, Color c, float life, float size0, float size1, float gravity, float drag, float spin, bool flutter)
        {
            if (GameApp.LowFx && Random.value < 0.55f) return; // low graphics quality: about half the particles
            Particle p = Next();
            p.Alive = true;
            p.Img.enabled = true;
            p.Img.sprite = s;
            p.Pos = pos;
            p.Vel = vel;
            p.Color = c;
            p.Life = Mathf.Max(0.05f, life);
            p.Age = 0f;
            p.Size0 = size0;
            p.Size1 = size1;
            p.Gravity = gravity;
            p.Drag = drag;
            p.Spin = spin;
            p.Angle = Random.Range(0f, 360f);
            p.Flutter = flutter;
            p.Rt.SetAsLastSibling();
            Apply(p, 0f);
        }

        void Apply(Particle p, float k)
        {
            float size = Mathf.Lerp(p.Size0, p.Size1, k);
            p.Rt.anchoredPosition = p.Pos;
            if (p.Flutter)
            {
                float sx = Mathf.Cos(p.Age * 9f + p.Angle) * size;
                p.Rt.sizeDelta = new Vector2(Mathf.Abs(sx) + 2f, size * 0.6f);
            }
            else
            {
                p.Rt.sizeDelta = new Vector2(size, size);
            }
            p.Rt.localRotation = Quaternion.Euler(0, 0, p.Angle);
            float fadeIn = Mathf.Clamp01(k * 12f);
            float fadeOut = 1f - Mathf.Clamp01((k - 0.55f) / 0.45f);
            Color c = p.Color;
            c.a *= fadeIn * fadeOut;
            p.Img.color = c;
        }

        /// <summary>Juicy burst of glowing bits in a treat's colour.</summary>
        public void Burst(Vector2 pos, Color color, int count = 12, float speed = 420f, float size = 26f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float sp = speed * Random.Range(0.35f, 1f);
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp + new Vector2(0, 120f);
                Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                Spawn(art.SoftDot, pos, v, c, Random.Range(0.35f, 0.7f), size * Random.Range(0.7f, 1.3f), size * 0.15f, -1100f, 2.5f, 0f, false);
            }
            for (int i = 0; i < count / 3 + 1; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.2f, 0.6f);
                Spawn(art.Sparkle, pos, v, Color.white, Random.Range(0.3f, 0.55f), size * 1.6f, 4f, 0f, 3f, Random.Range(-300f, 300f), false);
            }
        }

        public void Sparkles(Vector2 pos, float radius, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                Spawn(art.Sparkle, pos + o, o.normalized * 40f + new Vector2(0, 60f), color, Random.Range(0.4f, 0.9f), Random.Range(26f, 52f), 2f, 0f, 1f, Random.Range(-200f, 200f), false);
            }
        }

        /// <summary>Soft rising glow motes (used for lingering magic).</summary>
        public void Motes(Vector2 pos, float radius, int count, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 o = Random.insideUnitCircle * radius;
                Spawn(art.SoftDot, pos + o, new Vector2(Random.Range(-30f, 30f), Random.Range(80f, 200f)), color, Random.Range(0.6f, 1.2f), Random.Range(14f, 30f), 4f, 0f, 0.8f, 0f, false);
            }
        }

        public void Confetti(Rect area, int count)
        {
            Color[] palette = { Kit.Orange, new Color(0.7f, 0.4f, 1f), new Color(0.5f, 1f, 0.4f), new Color(1f, 0.9f, 0.3f), new Color(1f, 0.45f, 0.8f), new Color(0.45f, 0.85f, 1f) };
            for (int i = 0; i < count; i++)
            {
                Vector2 p = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax + Random.Range(0f, 200f));
                Vector2 v = new Vector2(Random.Range(-120f, 120f), Random.Range(-300f, -80f));
                Spawn(art.Confetti, p, v, palette[i % palette.Length], Random.Range(2.2f, 3.6f), Random.Range(26f, 40f), 26f, -260f, 0.6f, Random.Range(-360f, 360f), true);
            }
        }

        // ------------------------------------------------------------------ shaped effects

        GameObject Timer(GameObject go, float life, System.Action<float> step)
        {
            Timed t = new Timed();
            t.Go = go;
            t.Life = life;
            t.Step = step;
            timed.Add(t);
            step(0f);
            return go;
        }

        /// <summary>Expanding shock ring.</summary>
        public void Ring(Vector2 pos, Color color, float size, float duration = 0.45f)
        {
            Image img = Kit.Image("Ring", overRoot, art.Ring, color);
            RectTransform r = img.rectTransform;
            r.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            Timer(img.gameObject, duration, k =>
            {
                float e = Ease.OutCubic(k);
                r.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, e);
                Color c = color;
                c.a *= 1f - k;
                img.color = c;
            });
        }

        /// <summary>Soft flash of light (bomb cores, orb blasts).</summary>
        public void Flash(Vector2 pos, Color color, float size, float duration = 0.35f)
        {
            Image img = Kit.Image("Flash", overRoot, art.SoftDot, color);
            RectTransform r = img.rectTransform;
            r.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            Timer(img.gameObject, duration, k =>
            {
                r.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.2f, Ease.OutQuad(k));
                Color c = color;
                c.a *= (1f - k) * (1f - k);
                img.color = c;
            });
        }

        /// <summary>Line blast beam sweeping across a row or column.</summary>
        public void Beam(Vector2 pos, bool horizontal, float length, Color color)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                Image img = Kit.Image("Beam", overRoot, art.Beam, layer == 0 ? color : Color.white, true);
                RectTransform r = img.rectTransform;
                float thick = layer == 0 ? 120f : 46f;
                r.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(length + 160f, thick));
                if (!horizontal) r.localRotation = Quaternion.Euler(0, 0, 90f);
                Color baseC = img.color;
                Timer(img.gameObject, 0.42f, k =>
                {
                    float grow = Ease.OutCubic(Mathf.Clamp01(k * 2.5f));
                    r.sizeDelta = new Vector2((length + 160f) * grow, thick * (1f - k * 0.6f));
                    Color c = baseC;
                    c.a *= 1f - Ease.InQuad(k);
                    img.color = c;
                });
            }
            Vector2 dir = horizontal ? Vector2.right : Vector2.up;
            for (int i = 0; i < 14; i++)
            {
                float s = Random.Range(-0.5f, 0.5f) * length;
                Spawn(art.Sparkle, pos + dir * s, dir * Mathf.Sign(s) * Random.Range(200f, 700f), color, Random.Range(0.3f, 0.6f), Random.Range(22f, 40f), 3f, 0f, 2f, 0f, false);
            }
        }

        /// <summary>Crackling magic bolt from the spirit orb to a target treat.</summary>
        public void Bolt(Vector2 from, Vector2 to, Color color, float delay)
        {
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 1f) return;
            Image img = Kit.Image("Bolt", overRoot, art.Beam, color, true);
            RectTransform r = img.rectTransform;
            r.Place(new Vector2(0.5f, 0.5f), from + d * 0.5f, new Vector2(len, 34f));
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            float total = 0.5f + delay;
            Timer(img.gameObject, total, t =>
            {
                float local = Mathf.Clamp01((t * total - delay) / 0.5f);
                bool on = t * total >= delay;
                float flicker = 0.75f + 0.25f * Mathf.Sin(t * 90f);
                Color c = color;
                c.a = on ? (1f - local) * flicker : 0f;
                img.color = c;
                r.sizeDelta = new Vector2(len, 34f * (1f - local * 0.5f));
            });
        }

        /// <summary>Score number that pops and floats upward.</summary>
        public void FloatText(Vector2 pos, string text, Color color, int size = 64)
        {
            Text t = Kit.Text("Float", overRoot, text, size, Color.white, TextAnchor.MiddleCenter, 4f, new Color(0.12f, 0.04f, 0.2f),
                Color.Lerp(color, Color.white, 0.55f), color);
            RectTransform r = t.rectTransform;
            r.Place(new Vector2(0.5f, 0.5f), pos, r.sizeDelta);
            Timer(t.gameObject, 0.95f, k =>
            {
                float pop = k < 0.2f ? Ease.OutBack(k / 0.2f) : 1f;
                r.localScale = Vector3.one * Mathf.Max(0.01f, pop);
                r.anchoredPosition = pos + new Vector2(0, 110f * Ease.OutQuad(k));
                Color c = Color.white;
                c.a = 1f - Mathf.Clamp01((k - 0.65f) / 0.35f);
                t.color = c;
            });
        }

        /// <summary>Big combo word in the middle of the board.</summary>
        readonly List<GameObject> bannerParts = new List<GameObject>();

        public void Banner(string text, Color top, Color bottom, int size = 150, float hold = 0.7f)
        {
            foreach (GameObject old in bannerParts) if (old != null) Destroy(old);
            bannerParts.Clear();
            Text t = Kit.Text("Banner", overRoot, text, size, Color.white, TextAnchor.MiddleCenter, 7f, new Color(0.18f, 0.03f, 0.25f), top, bottom);
            RectTransform r = t.rectTransform;
            r.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 40), r.sizeDelta);
            Image glow = Kit.Image("Glow", overRoot, art.SoftDot, new Color(bottom.r, bottom.g, bottom.b, 0.45f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(size * text.Length * 0.75f, size * 2.2f));
            glow.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
            float life = 0.35f + hold + 0.35f;
            Timer(t.gameObject, life, k =>
            {
                float time = k * life;
                float s = time < 0.35f ? Ease.OutBack(time / 0.35f) : 1f + (time - 0.35f) * 0.06f;
                float a = time < life - 0.35f ? 1f : 1f - (time - (life - 0.35f)) / 0.35f;
                r.localScale = new Vector3(s, s, 1f);
                r.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 6f) * 3f);
                t.color = new Color(1f, 1f, 1f, a);
                if (glow != null)
                {
                    glow.color = new Color(bottom.r, bottom.g, bottom.b, 0.45f * a);
                    glow.rectTransform.localScale = Vector3.one * s;
                }
            });
            Timer(glow.gameObject, life, k => { });
            bannerParts.Add(t.gameObject);
            bannerParts.Add(glow.gameObject);
            Sparkles(new Vector2(0, 40), size * 2f, 12, top);
        }

        public void ComboBanner(int chain)
        {
            int idx = Mathf.Clamp(chain - 2, 0, ComboWords.Length - 1);
            Color[] tops = { new Color(1f, 0.95f, 0.6f), new Color(0.85f, 1f, 0.6f), new Color(1f, 0.8f, 1f), new Color(0.75f, 0.95f, 1f), new Color(1f, 0.95f, 0.6f), new Color(1f, 0.85f, 0.95f) };
            Color[] bottoms = { Kit.Orange, new Color(0.35f, 0.8f, 0.1f), new Color(0.65f, 0.25f, 1f), new Color(0.2f, 0.55f, 1f), new Color(1f, 0.35f, 0.1f), new Color(1f, 0.3f, 0.65f) };
            Banner(ComboWords[idx], tops[idx], bottoms[idx], 130 + Mathf.Min(chain, 6) * 6, 0.55f);
        }

        public void Shake(float amount, float duration)
        {
            if (shakeTarget == null) return;
            if (shakeTime <= 0f) shakeBase = shakeTarget.anchoredPosition;
            shakeAmount = Mathf.Max(amount, shakeTime > 0f ? shakeAmount : 0f);
            shakeDuration = duration;
            shakeTime = duration;
        }

        public void ClearAll()
        {
            foreach (Particle p in pool)
            {
                p.Alive = false;
                p.Img.enabled = false;
            }
            foreach (Timed t in timed) if (t.Go != null) Destroy(t.Go);
            timed.Clear();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            for (int i = 0; i < pool.Count; i++)
            {
                Particle p = pool[i];
                if (!p.Alive) continue;
                p.Age += dt;
                float k = p.Age / p.Life;
                if (k >= 1f)
                {
                    p.Alive = false;
                    p.Img.enabled = false;
                    continue;
                }
                p.Vel.y += p.Gravity * dt;
                p.Vel *= Mathf.Exp(-p.Drag * dt);
                if (p.Flutter) p.Vel.x += Mathf.Sin(p.Age * 4f + p.Angle) * 160f * dt;
                p.Pos += p.Vel * dt;
                p.Angle += p.Spin * dt;
                Apply(p, k);
            }

            for (int i = timed.Count - 1; i >= 0; i--)
            {
                Timed t = timed[i];
                if (t.Go == null)
                {
                    timed.RemoveAt(i);
                    continue;
                }
                t.Age += dt;
                float k = Mathf.Clamp01(t.Age / t.Life);
                t.Step(k);
                if (k >= 1f)
                {
                    Destroy(t.Go);
                    timed.RemoveAt(i);
                }
            }

            if (shakeTime > 0f && shakeTarget != null)
            {
                shakeTime -= dt;
                if (shakeTime <= 0f)
                {
                    shakeTarget.anchoredPosition = shakeBase;
                }
                else
                {
                    float k = shakeTime / Mathf.Max(0.01f, shakeDuration);
                    shakeTarget.anchoredPosition = shakeBase + Random.insideUnitCircle * shakeAmount * k;
                }
            }
        }
    }
}
