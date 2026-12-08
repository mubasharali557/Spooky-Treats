using System;
using System.Collections;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Visual for one treat on the board. Animations use scaled time so they pause with the game.
    /// </summary>
    public class PieceView : MonoBehaviour
    {
        public Piece Piece { get; private set; }
        public RectTransform Rt { get; private set; }

        Image body, overlay, glow;
        RectTransform visual;
        ArtLibrary art;
        float size;
        float phase;
        bool selected, hinting;
        Vector3 squash = Vector3.one;
        Coroutine moveRoutine;

        public static PieceView Create(RectTransform parent, ArtLibrary art, float size)
        {
            RectTransform rt = Kit.Rect("Piece", parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            PieceView v = rt.gameObject.AddComponent<PieceView>();
            v.Rt = rt;
            v.art = art;
            v.size = size;
            v.phase = UnityEngine.Random.value * 10f;
            v.visual = Kit.Rect("Visual", rt).Stretch();
            v.glow = Kit.Image("Glow", v.visual, art.SoftDot, new Color(1, 1, 1, 0f));
            v.glow.rectTransform.Stretch(-size * 0.25f, -size * 0.25f, -size * 0.25f, -size * 0.25f);
            v.body = Kit.Image("Body", v.visual, null);
            v.body.rectTransform.Stretch(size * 0.01f, size * 0.01f, size * 0.01f, size * 0.01f);
            v.body.preserveAspect = true;
            v.overlay = Kit.Image("Overlay", v.visual, null);
            v.overlay.rectTransform.Stretch(-size * 0.02f, -size * 0.02f, -size * 0.02f, -size * 0.02f);
            v.overlay.enabled = false;
            return v;
        }

        public void Set(Piece p)
        {
            Piece = p;
            body.sprite = art.SpriteFor(p);
            body.enabled = body.sprite != null;
            overlay.enabled = false;
            overlay.rectTransform.localRotation = Quaternion.identity;
            Color tint = Kit.TreatColor(p.Color);
            switch (p.Special)
            {
                case SpecialType.LineH:
                    overlay.sprite = art.LineOverlay;
                    overlay.enabled = true;
                    break;
                case SpecialType.LineV:
                    overlay.sprite = art.LineOverlay;
                    overlay.enabled = true;
                    overlay.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);
                    break;
                case SpecialType.Bomb:
                    overlay.sprite = art.BombOverlay;
                    overlay.enabled = true;
                    break;
                case SpecialType.Rainbow:
                    tint = new Color(0.8f, 0.6f, 1f);
                    break;
            }
            glow.color = new Color(tint.r, tint.g, tint.b, p.IsSpecial ? 0.55f : 0f);
            visual.localRotation = Quaternion.identity;
        }

        public void SetSelected(bool on)
        {
            selected = on;
            if (on) transform.SetAsLastSibling();
        }

        public void SetHint(bool on) { hinting = on; }

        public void Snap(Vector2 pos)
        {
            StopMove();
            Rt.anchoredPosition = pos;
        }

        void StopMove()
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = null;
        }

        /// <summary>Slide (used for swaps). Returns duration.</summary>
        public float MoveTo(Vector2 target, float duration, Func<float, float> ease = null)
        {
            StopMove();
            moveRoutine = StartCoroutine(MoveRoutine(target, duration, ease != null ? ease : (Func<float, float>)Ease.OutCubic, false));
            return duration;
        }

        /// <summary>Gravity fall with a little squash on landing. Returns duration.</summary>
        public float FallTo(Vector2 target, float delay)
        {
            StopMove();
            float dist = Mathf.Abs(Rt.anchoredPosition.y - target.y) / size;
            float duration = 0.12f + Mathf.Sqrt(Mathf.Max(0.01f, dist)) * 0.1f;
            moveRoutine = StartCoroutine(FallRoutine(target, duration, delay));
            return duration + delay + 0.12f;
        }

        IEnumerator MoveRoutine(Vector2 target, float duration, Func<float, float> ease, bool land)
        {
            Vector2 from = Rt.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                Rt.anchoredPosition = Vector2.LerpUnclamped(from, target, ease(t / duration));
                yield return null;
                t += Time.deltaTime;
            }
            Rt.anchoredPosition = target;
            moveRoutine = null;
        }

        IEnumerator FallRoutine(Vector2 target, float duration, float delay)
        {
            float w = 0f;
            while (w < delay)
            {
                yield return null;
                w += Time.deltaTime;
            }
            Vector2 from = Rt.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                float k = t / duration;
                Rt.anchoredPosition = Vector2.LerpUnclamped(from, target, k * k);
                squash = new Vector3(1f - k * 0.06f, 1f + k * 0.1f, 1f);
                yield return null;
                t += Time.deltaTime;
            }
            Rt.anchoredPosition = target;
            t = 0f;
            const float settle = 0.16f;
            while (t < settle)
            {
                float k = t / settle;
                float s = Mathf.Sin(k * Mathf.PI) * (1f - k);
                squash = new Vector3(1f + s * 0.18f, 1f - s * 0.2f, 1f);
                yield return null;
                t += Time.deltaTime;
            }
            squash = Vector3.one;
            moveRoutine = null;
        }

        /// <summary>Pop and vanish, then destroy the view.</summary>
        public void Pop(float delay)
        {
            StopMove();
            selected = hinting = false;
            StartCoroutine(PopRoutine(delay));
        }

        IEnumerator PopRoutine(float delay)
        {
            float w = 0f;
            while (w < delay)
            {
                yield return null;
                w += Time.deltaTime;
            }
            const float d = 0.2f;
            float t = 0f;
            Color bc = body.color;
            while (t < d)
            {
                float k = t / d;
                float s = k < 0.35f ? 1f + k / 0.35f * 0.25f : 1.25f * (1f - (k - 0.35f) / 0.65f);
                squash = new Vector3(s, s, 1f);
                body.color = new Color(bc.r, bc.g, bc.b, 1f - k * k);
                overlay.color = body.color;
                yield return null;
                t += Time.deltaTime;
            }
            Destroy(gameObject);
        }

        /// <summary>Squash-and-stretch "boing" (newly created specials, invalid swaps).</summary>
        public void Boing(float amount = 0.3f)
        {
            StartCoroutine(BoingRoutine(amount));
        }

        IEnumerator BoingRoutine(float amount)
        {
            const float d = 0.35f;
            float t = 0f;
            while (t < d)
            {
                float k = t / d;
                float s = Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * amount;
                squash = new Vector3(1f + s, 1f - s * 0.8f, 1f);
                yield return null;
                t += Time.deltaTime;
            }
            squash = Vector3.one;
        }

        void Update()
        {
            float t = Time.time + phase;
            Vector3 scale = squash;
            float rot = 0f;

            if (selected)
            {
                float s = 1.1f + Mathf.Sin(t * 10f) * 0.05f;
                scale = Vector3.Scale(scale, new Vector3(s, s, 1f));
            }
            else if (hinting)
            {
                float s = 1f + Mathf.Max(0f, Mathf.Sin(t * 7f)) * 0.12f;
                scale = Vector3.Scale(scale, new Vector3(s, s, 1f));
                rot = Mathf.Sin(t * 14f) * 7f;
            }
            else if (!GameApp.LowFx)
            {
                // Gentle idle "breathing" so the board always feels alive (skipped on low graphics quality).
                float b = Mathf.Sin(t * 1.7f) * 0.015f;
                scale = Vector3.Scale(scale, new Vector3(1f + b, 1f - b, 1f));
            }

            if (Piece.IsSpecial)
            {
                Color g = glow.color;
                g.a = 0.4f + Mathf.Sin(t * 4f) * 0.2f;
                glow.color = g;
                if (Piece.Special == SpecialType.Rainbow) rot += t * 40f % 360f;
                if (overlay.enabled)
                {
                    float o = 1f + Mathf.Sin(t * 5f) * 0.05f;
                    overlay.rectTransform.localScale = new Vector3(o, o, 1f);
                }
            }

            // Only touch the transform when something changed: a still piece then costs no canvas rebuild.
            if (scale != lastScale || rot != lastRot)
            {
                lastScale = scale;
                lastRot = rot;
                visual.localScale = scale;
                visual.localRotation = Quaternion.Euler(0, 0, rot);
            }
        }

        Vector3 lastScale = new Vector3(-1f, -1f, -1f);
        float lastRot = float.NaN;
    }
}
