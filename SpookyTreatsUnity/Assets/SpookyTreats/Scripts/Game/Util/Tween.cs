using System;
using System.Collections;
using UnityEngine;

namespace SpookyTreats.Game
{
    public static class Ease
    {
        public static float Linear(float t) { return t; }
        public static float InQuad(float t) { return t * t; }
        public static float OutQuad(float t) { return 1f - (1f - t) * (1f - t); }
        public static float OutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }
        public static float InOutSine(float t) { return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f; }

        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float InBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }

        public static float OutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = 2f * Mathf.PI / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static float OutBounce(float t)
        {
            const float n1 = 7.5625f, d1 = 2.75f;
            if (t < 1f / d1) return n1 * t * t;
            if (t < 2f / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
            if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
            t -= 2.625f / d1;
            return n1 * t * t + 0.984375f;
        }
    }

    /// <summary>Hidden runner that hosts tween coroutines so any object can animate.</summary>
    public class TweenRunner : MonoBehaviour
    {
        static TweenRunner instance;

        public static TweenRunner Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("TweenRunner");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<TweenRunner>();
                }
                return instance;
            }
        }
    }

    /// <summary>
    /// Lightweight coroutine tweens. Every tween has an owner: if the owner is destroyed the tween stops,
    /// so screens can be torn down mid-animation safely.
    /// </summary>
    public static class Tween
    {
        public static Coroutine Run(UnityEngine.Object owner, float duration, Action<float> step,
            Func<float, float> ease = null, float delay = 0f, bool unscaled = true, Action done = null)
        {
            return TweenRunner.Instance.StartCoroutine(Routine(owner, duration, step, ease, delay, unscaled, done));
        }

        public static IEnumerator Routine(UnityEngine.Object owner, float duration, Action<float> step,
            Func<float, float> ease = null, float delay = 0f, bool unscaled = true, Action done = null)
        {
            if (delay > 0f) yield return Wait(delay, unscaled);
            float t = 0f;
            while (t < duration)
            {
                if (owner == null) yield break;
                float k = Mathf.Clamp01(t / duration);
                step(ease != null ? ease(k) : k);
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
            if (owner == null) yield break;
            step(ease != null ? ease(1f) : 1f);
            if (done != null) done();
        }

        public static IEnumerator Wait(float seconds, bool unscaled)
        {
            float t = 0f;
            while (t < seconds)
            {
                yield return null;
                t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            }
        }

        public static Coroutine Delay(UnityEngine.Object owner, float seconds, Action action, bool unscaled = true)
        {
            return Run(owner, seconds, k => { }, null, 0f, unscaled, action);
        }

        // ---- convenience helpers

        public static Coroutine Scale(Transform t, Vector3 from, Vector3 to, float duration, Func<float, float> ease = null, float delay = 0f, bool unscaled = true, Action done = null)
        {
            if (t == null) return null;
            t.localScale = from;
            return Run(t, duration, k => { if (t != null) t.localScale = Vector3.LerpUnclamped(from, to, k); }, ease, delay, unscaled, done);
        }

        public static Coroutine Move(RectTransform rt, Vector2 from, Vector2 to, float duration, Func<float, float> ease = null, float delay = 0f, bool unscaled = true, Action done = null)
        {
            if (rt == null) return null;
            rt.anchoredPosition = from;
            return Run(rt, duration, k => { if (rt != null) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k); }, ease, delay, unscaled, done);
        }

        public static Coroutine Fade(CanvasGroup g, float from, float to, float duration, Func<float, float> ease = null, float delay = 0f, bool unscaled = true, Action done = null)
        {
            if (g == null) return null;
            g.alpha = from;
            return Run(g, duration, k => { if (g != null) g.alpha = Mathf.LerpUnclamped(from, to, k); }, ease, delay, unscaled, done);
        }

        /// <summary>Quick scale "punch" (grow then settle back to the original scale).</summary>
        public static Coroutine Punch(Transform t, float amount = 0.18f, float duration = 0.3f, bool unscaled = true)
        {
            if (t == null) return null;
            Vector3 baseScale = Vector3.one;
            return Run(t, duration, k =>
            {
                if (t == null) return;
                float s = 1f + Mathf.Sin(k * Mathf.PI) * amount * (1f - k * 0.5f);
                t.localScale = baseScale * s;
            }, null, 0f, unscaled);
        }
    }
}
