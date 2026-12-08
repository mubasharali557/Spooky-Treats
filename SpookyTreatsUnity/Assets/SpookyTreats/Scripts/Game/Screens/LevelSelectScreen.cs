using System.Collections;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Level selection: a scrollable 5-column grid of all 50 levels in four difficulty sections. Completed levels
    /// show their stars, the next level to beat glows with a pumpkin marker, locked levels shake when tapped.
    /// </summary>
    public class LevelSelectScreen : MonoBehaviour
    {
        const int Columns = 5;
        const float CellW = 190f;
        const float RowH = 236f;
        const float HeadH = 120f;
        const float TopPad = 40f;
        const float BottomPad = 200f;
        const float HeaderH = 230f;

        static readonly (string Name, int From, int To, Color Top, Color Bottom)[] Sections =
        {
            ("EASY", 1, 10, new Color(0.88f, 1f, 0.7f), new Color(0.3f, 0.75f, 0.1f)),
            ("MEDIUM", 11, 25, Kit.GoldTop, Kit.GoldBottom),
            ("HARD", 26, 40, new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.12f)),
            ("NIGHTMARE", 41, 50, new Color(1f, 0.75f, 0.65f), new Color(0.85f, 0.15f, 0.2f)),
        };

        ScrollRect scroll;
        RectTransform content;
        float currentY;
        Text toast;
        CanvasGroup toastGroup;
        Coroutine toastRoutine;
        bool picked;

        public static GameObject Create(RectTransform parent)
        {
            RectTransform r = Kit.Rect("LevelSelect", parent).Stretch();
            LevelSelectScreen s = r.gameObject.AddComponent<LevelSelectScreen>();
            s.Build(r);
            return r.gameObject;
        }

        void Build(RectTransform root)
        {
            ArtLibrary art = Kit.Art;
            ProgressData progress = GameApp.I.Progress;
            int count = LevelDatabase.Count;
            int unlocked = Mathf.Clamp(progress.UnlockedLevel, 1, count);

            // Darken the scenery a little so the grid reads well
            Image shade = Kit.Image("Shade", root, art.White, new Color(0.04f, 0.02f, 0.12f, 0.38f));
            shade.rectTransform.Stretch();

            // Scroll view below the header
            RectTransform viewport = Kit.Rect("Viewport", root).Stretch(0, 0, 0, HeaderH - 10f);
            Image vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.sprite = art.White;
            vpImg.color = new Color(0, 0, 0, 0);
            vpImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            content = Kit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 60f;

            // Sections and tiles (y grows downwards from the top of the content)
            float y = TopPad;
            int tileIndex = 0;
            foreach (var sec in Sections)
            {
                AddSectionHead(sec.Name, sec.From, sec.To, sec.Top, sec.Bottom, y);
                y += HeadH;
                for (int n = sec.From; n <= sec.To && n <= count; n++)
                {
                    int k = n - sec.From;
                    float x = (k % Columns - (Columns - 1) * 0.5f) * CellW;
                    float ty = y + (k / Columns) * RowH + RowH * 0.42f;
                    bool current = n == unlocked && !(n == count && progress.Stars[n] > 0);
                    AddTile(n, progress, art, new Vector2(x, -ty), current, Mathf.Min(tileIndex++, 24) * 0.018f);
                    if (current) currentY = ty;
                }
                int rows = (sec.To - sec.From) / Columns + 1;
                y += rows * RowH;
            }
            content.sizeDelta = new Vector2(0f, y + BottomPad);

            BuildHeader(root, progress, art, count);

            // Toast for locked taps
            Image toastBg = Kit.Image("Toast", root, art.InsetPill, new Color(1f, 1f, 1f, 0.95f), true);
            toastBg.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 130), new Vector2(900, 110));
            toastGroup = toastBg.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toast = Kit.Text("Text", toastBg.transform, "", 42, Kit.TextCream, TextAnchor.MiddleCenter, 3f);
            toast.rectTransform.Stretch(30, 0, 30, 0);

            StartCoroutine(ScrollToCurrent());
        }

        void BuildHeader(RectTransform root, ProgressData progress, ArtLibrary art, int count)
        {
            int totalStars = progress.TotalStars;
            int cleared = 0;
            for (int i = 1; i <= count; i++) if (progress.Stars[i] > 0) cleared++;

            RectTransform header = Kit.Rect("Header", root);
            header.Place(new Vector2(0.5f, 1f), new Vector2(0, -HeaderH * 0.5f + 4f), new Vector2(1080, HeaderH));
            Image plank = Kit.Image("Plank", header, art.HudPlank);
            plank.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1060, 220));

            Button back = Kit.IconButton(header, art.IconBack, 130, () => { if (!GameApp.I.IsTransitioning) GameApp.I.GoToMainMenu(); });
            ((RectTransform)back.transform).Place(new Vector2(0f, 0.5f), new Vector2(118, 4), new Vector2(130, 130));

            Text title = Kit.Text("Title", header, "LEVELS", 76, Color.white, TextAnchor.MiddleCenter, 5f,
                new Color(0.25f, 0.05f, 0.02f), Kit.GoldTop, Kit.GoldBottom);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-60, 40), new Vector2(460, 96));

            // Progress: levels cleared out of 50
            Image barBack = Kit.Image("BarBack", header, art.BarBack, null, true);
            barBack.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-110, -40), new Vector2(320, 56));
            RectTransform fillArea = Kit.Rect("FillArea", barBack.transform).Stretch(10, 10, 10, 10);
            Image fill = Kit.Image("Fill", fillArea, art.BarFill, null, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Max(0.1f, cleared / (float)count), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            Text clearedText = Kit.Text("Cleared", header, cleared + "/" + count, 42, Kit.TextCream, TextAnchor.MiddleLeft, 3f);
            clearedText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(120, -40), new Vector2(150, 60));

            Image star = Kit.Image("Star", header, art.StarOn);
            star.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-210, 4), new Vector2(96, 96));
            Text stars = Kit.Text("Stars", header, totalStars.ToString(), 58, Kit.TextCream, TextAnchor.MiddleLeft, 4f);
            stars.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-85, 4), new Vector2(150, 80));
        }

        void AddSectionHead(string name, int from, int to, Color top, Color bottom, float y)
        {
            RectTransform head = Kit.Rect("Section_" + name, content);
            head.Place(new Vector2(0.5f, 1f), new Vector2(0, -y - HeadH * 0.5f), new Vector2(1000, HeadH));
            for (int side = -1; side <= 1; side += 2)
            {
                Image line = Kit.Image("Line", head, Kit.Art.White, new Color(1f, 0.76f, 0.23f, 0.6f));
                line.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(side * 360f, 0), new Vector2(230, 6));
            }
            Text t = Kit.Text("Name", head, name + "  " + from + "-" + to, 54, Color.white, TextAnchor.MiddleCenter, 4f,
                new Color(0.16f, 0.04f, 0.1f), top, bottom);
            t.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 90));
        }

        void AddTile(int n, ProgressData progress, ArtLibrary art, Vector2 pos, bool isCurrent, float delay)
        {
            bool unlocked = progress.IsUnlocked(n);
            int stars = progress.Stars[n];
            Sprite sprite = !unlocked ? art.NodeLocked : stars > 0 ? art.NodeDone : art.NodeOpen;

            if (isCurrent)
            {
                Image glow = Kit.Image("CurrentGlow", content, art.SoftDot, new Color(1f, 0.6f, 0.15f, 0.7f));
                glow.rectTransform.Place(new Vector2(0.5f, 1f), pos, new Vector2(300, 300));
                glow.gameObject.AddComponent<Pulse>().Amount = 0.12f;
            }

            int level = n;
            Button b = null;
            Image lockImg = null;
            b = Kit.Button("Level" + n, content, sprite, new Vector2(176, 176), () =>
            {
                if (GameApp.I.Progress.IsUnlocked(level))
                {
                    if (picked || GameApp.I.IsTransitioning) return;
                    picked = true;
                    GameApp.I.PlayLevel(level);
                }
                else
                {
                    GameApp.I.Audio.Play(Sfx.Invalid);
                    StartCoroutine(Shake((RectTransform)b.transform, lockImg != null ? lockImg.transform : null));
                    ShowToast("Beat level " + (level - 1) + " to unlock level " + level);
                }
            });
            RectTransform r = (RectTransform)b.transform;
            r.Place(new Vector2(0.5f, 1f), pos, new Vector2(176, 176));
            if (!unlocked) b.GetComponent<ButtonFx>().Silent = true; // the locked sound plays instead of the click

            if (unlocked)
            {
                Text num = Kit.Text("Num", r, n.ToString(), 70, Color.white, TextAnchor.MiddleCenter, 5f, new Color(0.25f, 0.05f, 0.02f));
                num.rectTransform.Stretch(0, 8, 0, 0);
            }
            else
            {
                lockImg = Kit.Image("Lock", r, art.IconLock);
                lockImg.rectTransform.Stretch(48, 46, 48, 50);
            }

            if (stars > 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    Image s = Kit.Image("Star", r, i < stars ? art.StarOn : art.StarOff);
                    float size = i == 1 ? 64f : 54f;
                    s.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2((i - 1) * 50f, i == 1 ? -6f : -14f), new Vector2(size, size));
                }
            }

            if (isCurrent)
            {
                Image marker = Kit.Image("Marker", r, art.Treats[0]);
                marker.preserveAspect = true;
                marker.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-10, -6), new Vector2(80, 80));
                Bob bob = marker.gameObject.AddComponent<Bob>();
                bob.Amount = 8f;
                bob.Speed = 3f;
                b.GetComponent<ButtonFx>().Breathe = true;
            }

            Tween.Scale(r, Vector3.one * 0.3f, Vector3.one, 0.4f, Ease.OutBack, delay);
        }

        IEnumerator Shake(RectTransform tile, Transform lockIcon)
        {
            Vector2 basePos = tile.anchoredPosition;
            float t = 0f;
            while (t < 0.42f)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - t / 0.42f;
                tile.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 55f) * 16f * k, 0f);
                tile.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 55f) * 5f * k);
                if (lockIcon != null) lockIcon.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI));
                yield return null;
            }
            tile.anchoredPosition = basePos;
            tile.localRotation = Quaternion.identity;
            if (lockIcon != null) lockIcon.localScale = Vector3.one;
        }

        void ShowToast(string text)
        {
            toast.text = text;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            Tween.Scale(toastGroup.transform, Vector3.one * 0.8f, Vector3.one, 0.3f, Ease.OutBack);
            yield return Tween.Routine(this, 0.2f, k => toastGroup.alpha = k, Ease.OutQuad);
            yield return Tween.Wait(1.5f, true);
            yield return Tween.Routine(this, 0.3f, k => toastGroup.alpha = 1f - k, Ease.InQuad);
            toastRoutine = null;
        }

        IEnumerator ScrollToCurrent()
        {
            yield return null; // let the layout settle so rect sizes are valid
            Canvas.ForceUpdateCanvases();
            float viewH = scroll.viewport.rect.height;
            float range = content.rect.height - viewH;
            if (range > 0f)
                scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01((currentY - viewH * 0.45f) / range);
        }
    }
}
