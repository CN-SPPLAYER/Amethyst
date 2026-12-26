using System;
using UnityEngine;

namespace Amethyst.Motion;

public sealed class BubbleReveal : MonoBehaviour
{
    public BubbleReveal(IntPtr ptr) : base(ptr) { }

    public const float StartScale = 0.92f;
    public const float Duration = 0.28f;

    public float originX;
    public float anchorX;
    public float progress;

    public void Play(float senderX)
    {
        originX = transform.localPosition.x;
        anchorX = senderX;
        progress = 0f;
        enabled = true;
        SetScale(StartScale);
    }

    public void LateUpdate()
    {
        progress += Time.unscaledDeltaTime / Duration;
        if (progress >= 1f)
        {
            SetScale(1f);
            enabled = false;
        }
        else
        {
            SetScale(Mathf.LerpUnclamped(StartScale, 1f, MotionCurves.EaseOutBack(progress)));
        }
    }

    public void SetScale(float scale)
    {
        var bubble = transform;
        bubble.SetLocalX(originX + anchorX * (1f - scale));
        bubble.localScale = new Vector3(scale, scale, 1f);
    }

    public void OnDisable()
    {
        enabled = false;
        SetScale(1f);
    }
}
