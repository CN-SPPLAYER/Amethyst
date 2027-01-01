using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amethyst;

public sealed class AmethystGuiHost : MonoBehaviour
{
    private Action[] _draw;
    private int[] _errs;

    private void Awake() => useGUILayout = false;

    private void Bind()
    {
        if (_draw != null) return;

        var toast = GetComponent<AmethystToast>();
        var menu = GetComponent<AmethystMenu>();

        var order = new List<Action>(4);
        if (toast != null) order.Add(toast.DrawGui);
        order.Add(AmethystMiniMap.DrawGui);
        order.Add(Patches.AmethystLiveVoteReveal.DrawGui);
        order.Add(AmethystRecapWindow.DrawGui);
        order.Add(AmethystMenuButton.DrawGui);
        if (menu != null) order.Add(menu.DrawGui);
        order.Add(Patches.AmethystLoadingScreen.DrawGui);

        _draw = order.ToArray();
        _errs = new int[_draw.Length];
    }

    public void OnGUI()
    {
        int probe = AmethystPerfProbe.Begin(Section.S_Other);
        try { OnGUIInner(); }
        finally { AmethystPerfProbe.End(probe, Section.S_Other); }
    }

    public void OnGUIInner()
    {
        Bind();
        if (_draw == null) return;

        Event ev = Event.current;
        if (ev != null)
        {
            EventType et = ev.type;
            if (et != EventType.Repaint && et != EventType.MouseDown && et != EventType.MouseUp
                && et != EventType.MouseDrag && et != EventType.ScrollWheel && et != EventType.KeyDown)
                return;
        }

        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;

        for (int i = 0; i < _draw.Length; i++)
        {
            try { _draw[i](); }
            catch (Exception ex)
            {
                GUI.matrix = matrix;
                int n = ++_errs[i];
                if (n == 1 || n % 1000 == 0)
                    AmethystPlugin.Logger?.LogWarning("[Gui] draw action " + i + " threw (" + n + "): " + ex);
            }
            GUI.matrix = matrix;
            GUI.color = color;
        }
    }
}
