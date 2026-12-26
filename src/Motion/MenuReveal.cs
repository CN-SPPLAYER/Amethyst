using System;
using UnityEngine;

namespace Amethyst.Motion;

public sealed class MenuReveal : MonoBehaviour
{
    public MenuReveal(IntPtr ptr) : base(ptr) { }

    public Vector3 Scale;
    public float Progress;

    public void OnEnable()
    {
        Scale = transform.localScale;
        Progress = 0f;
        transform.localScale = Scale * 0.94f;
    }

    public void LateUpdate()
    {
        if (Progress >= 1f)
            return;

        Progress = Mathf.Min(1f, Progress + Time.unscaledDeltaTime / 0.22f);
        transform.localScale = Scale * Mathf.Lerp(0.94f, 1f, MotionCurves.EaseOutCubic(Progress));
    }

    public void OnDisable()
    {
        transform.localScale = Scale;
    }
}
