using System;
using UnityEngine;

namespace Amethyst.Motion;

internal static class MotionCurves
{
    internal static float EaseOutCubic(float x)
    {
        var t = 1f - Mathf.Clamp01(x);
        return 1f - t * t * t;
    }

    internal static float EaseOutBack(float x)
    {
        const float overshoot = 1.7f;
        var t = Mathf.Clamp01(x) - 1f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }

    internal static void SetLocalX(this Transform transform, float x)
    {
        var position = transform.localPosition;
        position.x = x;
        transform.localPosition = position;
    }
}
