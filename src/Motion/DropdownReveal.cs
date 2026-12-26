#nullable enable
using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace Amethyst.Motion;

public sealed class DropdownReveal : MonoBehaviour
{
    public DropdownReveal(IntPtr ptr) : base(ptr) { }

    public Transform Dropdown = null!;
    public Vector3 FullScale;
    public Vector3 Origin;
    public Il2CppArrayBase<TextMeshPro>? Labels;
    public float Top;
    public float Progress;
    public float Velocity;

    public static void Attach(SpriteRenderer background, Transform dropdown)
    {
        if (background == null || dropdown == null)
            return;

        if (background.GetComponent<DropdownReveal>() != null)
            return;

        var reveal = background.gameObject.AddComponent<DropdownReveal>();
        reveal.Dropdown = dropdown;
    }

    public void LateUpdate()
    {
        if (Dropdown == null || Progress >= 1f)
            return;

        if (Progress == 0f)
        {
            FullScale = Dropdown.localScale;
            Origin = Dropdown.localPosition;
            var renderer = GetComponent<SpriteRenderer>();
            Top = renderer != null ? renderer.size.y * 0.5f : 0.5f;
            if (transform != Dropdown)
                Top += transform.localPosition.y;

            Labels = Dropdown.GetComponentsInChildren<TextMeshPro>(true);
        }

        Progress = Mathf.SmoothDamp(Progress, 1f, ref Velocity, 0.095f, Mathf.Infinity, Time.unscaledDeltaTime);
        if (Progress > 0.999f)
            Progress = 1f;

        SetProgress(Progress);
    }

    public void SetProgress(float progress)
    {
        if (Dropdown == null)
            return;

        var height = Mathf.Lerp(0.32f, 1f, progress);
        Dropdown.localScale = Vector3.Scale(FullScale, new Vector3(1f, height, 1f));
        Dropdown.localPosition = Origin + Vector3.up * (Top * FullScale.y * (1f - height));
        if (Labels == null)
            return;

        var fade = MotionCurves.EaseOutCubic(Mathf.InverseLerp(0.58f, 1f, progress));
        for (var i = 0; i < Labels.Length; i++)
        {
            if (Labels[i] != null)
                Labels[i].alpha = fade;
        }
    }

    public void OnDisable()
    {
        if (Progress > 0f && Progress < 1f)
            SetProgress(1f);

        Progress = Velocity = 0f;
    }
}
