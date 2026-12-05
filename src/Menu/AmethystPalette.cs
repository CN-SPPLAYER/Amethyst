using UnityEngine;

namespace Amethyst;

internal sealed class AmethystPalette
{
    internal string Id { get; }
    internal string Name { get; }
    internal Color Window { get; }
    internal Color Panel { get; }
    internal Color Accent { get; }
    internal Color AccentSoft { get; }
    internal Color Button { get; }
    internal Color ButtonHover { get; }
    internal Color Text { get; }
    internal Color Muted { get; }

    internal AmethystPalette(string id, string name, Color window, Color panel, Color accent, Color accentSoft, Color button, Color buttonHover, Color text, Color muted)
    {
        Id = id;
        Name = name;
        Window = window;
        Panel = panel;
        Accent = accent;
        AccentSoft = accentSoft;
        Button = button;
        ButtonHover = buttonHover;
        Text = text;
        Muted = muted;
    }
}
