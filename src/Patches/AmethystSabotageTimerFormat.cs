using System;
using System.Globalization;

namespace Amethyst.Patches;

internal static class AmethystSabotageTimerFormat
{
    internal static string Of(int remaining, float exact)
    {
        if (float.IsNaN(exact) || float.IsInfinity(exact)) return null;

        if (exact > 10f) return remaining.ToString(CultureInfo.InvariantCulture);

        int tenths = (int)Math.Floor(Math.Max(0f, exact) * 10f);
        if (tenths <= 0) return null;
        if (tenths > 99) tenths = 99;

        return (tenths / 10f).ToString("0.0", CultureInfo.InvariantCulture);
    }
}
