using System.Collections.Generic;
using TMPro;

namespace Amethyst;

internal static class AmethystTextVisibility
{
    private static readonly HashSet<byte> ModHidden = new HashSet<byte>();

    internal static void MarkHidden(byte id) => ModHidden.Add(id);

    internal static bool WasModHidden(byte id) => ModHidden.Contains(id);

    internal static void ClearModHidden(byte id) => ModHidden.Remove(id);

    internal static bool For(AmethystPlayerCache cache)
    {
        if (cache == null) return false;
        if (Hidden(cache)) return false;
        if (cache.Id == AmethystPlayerCacheStore.LocalId) return true;
        if (!AmethystPlayerCacheStore.LocalDead && cache.Dead) return false;
        return true;
    }

    private static bool Hidden(AmethystPlayerCache cache)
    {
        PlayerControl pc = cache.Pc;
        if (pc == null) return cache.InVent;

        try { if (pc.inVent) return true; }
        catch { if (cache.InVent) return true; }

        bool dead = cache.Dead;
        try { if (pc.Data != null) dead = pc.Data.IsDead; } catch { }
        if (dead) return false;

        try { if (pc.shouldAppearInvisible) return true; } catch { }
        try { if (pc.PhantomFadeActive) return true; } catch { }
        try { if (pc.invisibilityAlpha < 0.9f) return true; } catch { }
        try { if (!pc.Visible) return true; } catch { }
        try
        {
            CosmeticsLayer cosmetics = pc.cosmetics;
            if (cosmetics != null && !cosmetics.visible) return true;
        }
        catch { }

        return false;
    }

    internal static bool GameNameVisible(AmethystPlayerCache cache)
    {
        if (cache == null || cache.Pc == null) return true;
        try
        {
            CosmeticsLayer cosmetics = cache.Pc.cosmetics;
            if (cosmetics == null) return true;
            return cosmetics.isNameVisible;
        }
        catch { return true; }
    }

    internal static bool NameVisible(AmethystPlayerCache cache)
    {
        if (cache == null) return true;
        if (WasModHidden(cache.Id)) return true;
        return GameNameVisible(cache);
    }

    internal static bool NameShown(AmethystPlayerCache cache)
    {
        if (cache == null) return false;

        TextMeshPro name = cache.NameText;
        if (name == null) return true;

        try
        {
            if (!name.enabled || !name.gameObject.activeInHierarchy) return false;
            if (name.color.a <= 0.01f) return false;
            return true;
        }
        catch { return true; }
    }

    internal static bool ColorBlindVisible(AmethystPlayerCache cache)
    {
        if (!For(cache)) return false;
        if (cache.Id == AmethystPlayerCacheStore.LocalId) return true;
        return NameVisible(cache) && NameShown(cache);
    }
}
