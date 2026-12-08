using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Persistent animated backdrop shared by every screen: sky filler, painted haunted-castle scene,
    /// side scenery on wide screens, flapping bats, drifting fog, blinking eyes, fireflies, lantern embers
    /// and a breathing moon glow. Everything runs on unscaled time so it stays alive while paused.
    /// </summary>
    public class BackgroundView : MonoBehaviour
    {
        class Bat
        {
            public RectTransform Rt;
            public Image Img;
            public float Speed, Dir, BaseY, Phase, Flap, Size;
        }

        class Mote
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Pos, Vel;
            public float Phase, Life, Age;
            public bool Ember;
            public Color Color;
        }

        class Peeper
        {
            public RectTransform Rt;
            public Image Img;
            public float Next, Blink, Fade;
        }

        RectTransform root, scene, sideL, sideR;
        ArtLibrary art;
        Image moonGlow;
        readonly List<Bat> bats = new List<Bat>();
        readonly List<Mote> motes = new List<Mote>();
        readonly List<Peeper> peepers = new List<Peeper>();
        readonly List<RectTransform> fogs = new List<RectTransform>();
        readonly List<float> fogSpeed = new List<float>();

        public static BackgroundView Create(RectTransform parent, ArtLibrary art)
        {
            RectTransform root = Kit.Rect("BackgroundView", parent).Stretch();
            root.gameObject.AddComponent<Canvas>(); // own canvas: the ambient animation never rebuilds the screens on top
            BackgroundView v = root.gameObject.AddComponent<BackgroundView>();
            v.root = root;
            v.art = art;
            v.Build();
            return v;
        }

        void Build()
        {
            Kit.Image("SkyFiller", root, art.SkyFiller).rectTransform.Stretch();

            sideL = Kit.Image("SideLeft", root, art.SideScenery).rectTransform;
            sideL.anchorMin = sideL.anchorMax = new Vector2(0f, 0.5f);
            sideL.pivot = new Vector2(0f, 0.5f);
            sideL.sizeDelta = new Vector2(512, 1280);
            sideR = Kit.Image("SideRight", root, art.SideScenery).rectTransform;
            sideR.anchorMin = sideR.anchorMax = new Vector2(1f, 0.5f);
            sideR.pivot = new Vector2(0f, 0.5f);
            sideR.sizeDelta = new Vector2(512, 1280);

            scene = Kit.Rect("Scene", root);
            scene.anchorMin = scene.anchorMax = new Vector2(0.5f, 0.5f);
            scene.sizeDelta = new Vector2(ScenePainter.SceneW, ScenePainter.SceneH);
            Kit.Image("Painting", scene, art.Scene).rectTransform.Stretch();

            // All children below use the painting's own pixel coordinates (origin bottom-left).
            moonGlow = Add(art.SoftDot, new Vector2(450, 1040), new Vector2(760, 760), new Color(0.75f, 0.68f, 1f, 0.28f));

            float[][] fogDefs = { new float[] { 250, 0.45f, 14 }, new float[] { 330, 0.35f, -10 }, new float[] { 120, 0.4f, -16 } };
            foreach (float[] f in fogDefs)
            {
                Image img = Add(art.Fog, new Vector2(450, f[0]), new Vector2(1300, 200), new Color(1, 1, 1, f[1]));
                fogs.Add(img.rectTransform);
                fogSpeed.Add(f[2]);
            }

            // Glowing eyes beside the board and among the graves (scene pixels, matching the reference spots).
            Vector2[] eyeSpots = { new Vector2(118, 520), new Vector2(128, 430), new Vector2(778, 712), new Vector2(772, 394), new Vector2(355, 183), new Vector2(683, 183) };
            foreach (Vector2 p in eyeSpots)
            {
                Peeper e = new Peeper();
                e.Img = Add(art.Eyes, p, new Vector2(54, 27), Color.white);
                e.Rt = e.Img.rectTransform;
                e.Next = Random.Range(0.5f, 4f);
                e.Fade = Random.value;
                peepers.Add(e);
            }

            for (int i = 0; i < 6; i++) bats.Add(NewBat(true));

            for (int i = 0; i < 14; i++)
            {
                Mote m = new Mote();
                m.Img = Add(art.SoftDot, Vector2.zero, new Vector2(16, 16), Color.white);
                m.Rt = m.Img.rectTransform;
                ResetMote(m, i < 9 ? false : true, true);
                motes.Add(m);
            }
        }

        Image Add(Sprite s, Vector2 pos, Vector2 size, Color c)
        {
            Image img = Kit.Image(s != null ? s.name : "Sprite", scene, s, c);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        Bat NewBat(bool anywhere)
        {
            Bat b = new Bat();
            b.Img = Add(art.BatA, Vector2.zero, new Vector2(128, 72), Color.white);
            b.Rt = b.Img.rectTransform;
            ResetBat(b, anywhere);
            return b;
        }

        void ResetBat(Bat b, bool anywhere)
        {
            b.Dir = Random.value < 0.5f ? -1f : 1f;
            b.Speed = Random.Range(60f, 150f);
            b.BaseY = Random.Range(960f, 1240f);
            b.Phase = Random.value * 10f;
            b.Size = Random.Range(0.45f, 1.0f);
            float x = anywhere ? Random.Range(0f, ScenePainter.SceneW) : (b.Dir > 0 ? -80f : ScenePainter.SceneW + 80f);
            b.Rt.anchoredPosition = new Vector2(x, b.BaseY);
            b.Rt.localScale = new Vector3(b.Size * (b.Dir > 0 ? 1f : -1f), b.Size, 1f);
        }

        void ResetMote(Mote m, bool ember, bool anywhere)
        {
            m.Ember = ember;
            m.Age = 0f;
            m.Phase = Random.value * 10f;
            if (ember)
            {
                Vector2 src = Random.value < 0.5f ? new Vector2(305, 222) : new Vector2(608, 262);
                m.Pos = src + new Vector2(Random.Range(-20f, 20f), 0f);
                m.Vel = new Vector2(Random.Range(-8f, 8f), Random.Range(30f, 60f));
                m.Life = Random.Range(2.5f, 4.5f);
                m.Color = new Color(1f, Random.Range(0.45f, 0.75f), 0.15f);
                if (anywhere) m.Age = Random.value * m.Life;
                m.Rt.sizeDelta = new Vector2(12, 12);
            }
            else
            {
                m.Pos = new Vector2(Random.Range(40f, 860f), Random.Range(180f, 640f));
                m.Vel = Vector2.zero;
                m.Life = 9999f;
                m.Color = Random.value < 0.5f ? new Color(0.85f, 1f, 0.45f) : new Color(1f, 0.9f, 0.45f);
                m.Rt.sizeDelta = new Vector2(18, 18);
            }
        }

        bool low;
        float fittedHeight = -1f;

        /// <summary>Low graphics quality: hide the bats, fog and floating motes and stop animating them.</summary>
        public void SetLowFx(bool on)
        {
            low = on;
            foreach (Bat b in bats) b.Img.gameObject.SetActive(!on);
            foreach (Mote m in motes) m.Img.gameObject.SetActive(!on);
            foreach (RectTransform f in fogs) f.gameObject.SetActive(!on);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float t = Time.unscaledTime;

            // Fit the painting to the screen height and keep side scenery at the edges (only when the size changes).
            float h = Mathf.Max(1f, ((RectTransform)transform).rect.height);
            if (h != fittedHeight)
            {
                fittedHeight = h;
                float s = h / ScenePainter.SceneH;
                scene.localScale = new Vector3(s, s, 1f);
                sideL.localScale = new Vector3(s, s, 1f);
                sideR.localScale = new Vector3(-s, s, 1f);
            }
            if (low) return;

            moonGlow.color = new Color(0.75f, 0.68f, 1f, 0.24f + Mathf.Sin(t * 0.8f) * 0.06f);
            moonGlow.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 0.6f) * 0.03f);

            for (int i = 0; i < fogs.Count; i++)
            {
                RectTransform f = fogs[i];
                Vector2 p = f.anchoredPosition;
                p.x = 450f + Mathf.Sin(t * 0.05f * (1 + i * 0.3f) + i) * 160f + Mathf.Sin(t * fogSpeed[i] * 0.01f) * 40f;
                f.anchoredPosition = p;
            }

            foreach (Bat b in bats)
            {
                b.Flap += dt;
                if (b.Flap > 0.11f / Mathf.Max(0.5f, b.Size))
                {
                    b.Flap = 0f;
                    b.Img.sprite = b.Img.sprite == art.BatA ? art.BatB : art.BatA;
                }
                Vector2 p = b.Rt.anchoredPosition;
                p.x += b.Dir * b.Speed * dt;
                p.y = b.BaseY + Mathf.Sin(t * 2.1f + b.Phase) * 22f + Mathf.Sin(t * 0.7f + b.Phase) * 30f;
                b.Rt.anchoredPosition = p;
                if (p.x < -160f || p.x > ScenePainter.SceneW + 160f) ResetBat(b, false);
            }

            foreach (Peeper e in peepers)
            {
                e.Next -= dt;
                if (e.Next <= 0f)
                {
                    e.Blink = 0.16f;
                    e.Next = Random.Range(2.5f, 6.5f);
                }
                float open = 1f;
                if (e.Blink > 0f)
                {
                    e.Blink -= dt;
                    open = 0.08f;
                }
                e.Rt.localScale = new Vector3(1f, Mathf.Lerp(e.Rt.localScale.y, open, 1f - Mathf.Exp(-dt * 30f)), 1f);
                float a = 0.55f + 0.45f * Mathf.Sin(t * 0.35f + e.Fade * 6f);
                e.Img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }

            foreach (Mote m in motes)
            {
                if (m.Ember)
                {
                    m.Age += dt;
                    m.Pos += m.Vel * dt + new Vector2(Mathf.Sin(t * 3f + m.Phase) * 10f * dt, 0f);
                    float k = m.Age / m.Life;
                    m.Img.color = new Color(m.Color.r, m.Color.g, m.Color.b, Mathf.Clamp01(Mathf.Min(k * 5f, 1f - k)) * 0.9f);
                    if (k >= 1f) ResetMote(m, true, false);
                }
                else
                {
                    m.Pos += new Vector2(Mathf.Sin(t * 0.4f + m.Phase) * 18f, Mathf.Cos(t * 0.33f + m.Phase * 1.3f) * 12f) * dt;
                    float blink = Mathf.Max(0f, Mathf.Sin(t * 1.3f + m.Phase));
                    m.Img.color = new Color(m.Color.r, m.Color.g, m.Color.b, 0.1f + 0.9f * blink * blink * blink);
                }
                m.Rt.anchoredPosition = m.Pos;
            }
        }
    }
}
