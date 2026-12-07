using System;
using System.Collections;
using UnityEngine;

/// <summary>Easing curves and a coroutine tween, so nothing in the game snaps.</summary>
public static class Ease
{
    public static float Linear(float t) { return t; }

    public static float OutCubic(float t)
    {
        t = 1f - t;
        return 1f - t * t * t;
    }

    public static float InCubic(float t) { return t * t * t; }

    public static float InOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        t -= 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    public static float OutElastic(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        const float c4 = 2f * Mathf.PI / 3f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }

    /// <summary>
    /// Runs <paramref name="apply"/> with an eased 0..1 value over <paramref name="duration"/> seconds.
    /// Unscaled by default so menus and feedback keep moving while the game is paused or in hit-stop.
    /// </summary>
    public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease = null, bool unscaled = true)
    {
        if (ease == null) ease = OutCubic;
        if (duration > 0f)
        {
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
            {
                apply(ease(t));
                yield return null;
            }
        }
        apply(1f);
    }

    public static IEnumerator Wait(float seconds, bool unscaled = true)
    {
        for (float t = 0f; t < seconds; t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime)
            yield return null;
    }

    /// <summary>Frame-rate independent exponential approach, for followers and smoothed values.</summary>
    public static float Damp(float current, float target, float sharpness, float dt)
    {
        return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
    }

    public static Vector3 Damp(Vector3 current, Vector3 target, float sharpness, float dt)
    {
        return Vector3.Lerp(current, target, 1f - Mathf.Exp(-sharpness * dt));
    }
}
