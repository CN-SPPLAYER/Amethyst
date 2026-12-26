#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amethyst.Motion;

public sealed class TabSlideIndicator : MonoBehaviour
{
    public TabSlideIndicator(IntPtr ptr) : base(ptr) { }

    public SpriteRenderer Indicator = null!;
    public Vector3 Target;
    public Vector3 Velocity;
    public List<PassiveButton> Buttons = new();

    public static void Attach(ICollection<PassiveButton> buttons, bool vertical = false, Transform? container = null)
    {
        if (buttons == null || buttons.Count == 0)
            return;

        var list = new List<PassiveButton>(buttons.Count);
        foreach (var button in buttons)
        {
            if (button != null && button.gameObject.activeSelf)
                list.Add(button);
        }

        if (list.Count == 0)
            return;

        var first = list[0];
        var root = container ?? first.transform.parent;
        if (root == null || root.GetComponent<TabSlideIndicator>() != null)
            return;

        var tracker = root.gameObject.AddComponent<TabSlideIndicator>();
        var rendererGo = new GameObject("TabSlideIndicator") { layer = first.gameObject.layer };
        rendererGo.transform.SetParent(root, false);
        var sr = rendererGo.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
        var accent = AmethystStyle.Accent;
        sr.color = new Color(accent.r, accent.g, accent.b, vertical ? 0.45f : 0.50f);
        var firstSr = first.GetComponentInChildren<SpriteRenderer>(true);
        if (firstSr != null)
        {
            sr.sortingLayerID = firstSr.sortingLayerID;
            sr.sortingOrder = firstSr.sortingOrder + 1;
        }
        sr.enabled = false;
        tracker.Indicator = sr;
        tracker.Buttons = list;
        tracker.enabled = false;

        foreach (var button in list)
        {
            var captured = button;
            button.OnClick.AddListener((Action)(() => tracker.Select(captured)));
        }

        tracker.Select(first);
    }

    public void Select(PassiveButton button)
    {
        if (button == null || Indicator == null)
            return;

        var bounds = Measure(button);
        Target = bounds.center + Vector3.back * 0.05f;
        var spriteSize = Indicator.sprite != null ? Indicator.sprite.bounds.size : Vector3.one;
        var sx = spriteSize.x > 0f ? bounds.size.x / spriteSize.x : bounds.size.x;
        var sy = spriteSize.y > 0f ? bounds.size.y / spriteSize.y : bounds.size.y;
        Indicator.transform.localScale = new Vector3(sx, sy, 1f);
        if (!Indicator.enabled)
        {
            Indicator.transform.localPosition = Target;
            Indicator.enabled = true;
            return;
        }

        enabled = Indicator.transform.localPosition != Target || Velocity != Vector3.zero;
    }

    public void SelectIndex(int index)
    {
        if (index >= 0 && index < Buttons.Count)
            Select(Buttons[index]);
    }

    private Bounds Measure(PassiveButton button)
    {
        var root = transform;
        var center = Vector3.zero;
        var box = button.GetComponent<BoxCollider2D>();
        var size = box != null ? (Vector3)box.size : Vector3.one;
        if (box != null)
            center = box.offset;

        for (var node = button.transform; node != null && node != root; node = node.parent)
        {
            var scale = node.localScale;
            center = node.localPosition + Vector3.Scale(center, scale);
            size = Vector3.Scale(size, scale);
        }

        return new Bounds(center, size);
    }

    public void LateUpdate()
    {
        if (Indicator == null)
        {
            enabled = false;
            return;
        }

        var node = Indicator.transform;
        var position = Vector3.SmoothDamp(node.localPosition, Target, ref Velocity, 0.085f, Mathf.Infinity, Time.unscaledDeltaTime);
        if ((position - Target).sqrMagnitude < 0.000001f)
        {
            position = Target;
            Velocity = Vector3.zero;
            enabled = false;
        }

        var x = Mathf.Min(0.12f, Mathf.Abs(Velocity.x) * 0.012f);
        var y = Mathf.Min(0.12f, Mathf.Abs(Velocity.y) * 0.024f);
        node.localPosition = position;
        var baseSize = Indicator.sprite != null ? Indicator.sprite.bounds.size : Vector3.one;
        if (Buttons.Count > 0 && Indicator.enabled)
        {
            var scale = node.localScale;
            scale.x = Mathf.Max(0.01f, Mathf.Abs(scale.x));
            scale.y = Mathf.Max(0.01f, Mathf.Abs(scale.y));
            if (Velocity == Vector3.zero)
                return;
            node.localScale = new Vector3(scale.x * (1f + x * 0.05f - y * 0.02f), scale.y * (1f + y * 0.05f - x * 0.02f), 1f);
        }
    }
}
