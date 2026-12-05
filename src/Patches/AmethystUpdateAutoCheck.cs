using HarmonyLib;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(MainMenuManager), "Start")]
internal static class AmethystUpdateAutoCheck
{
    private static bool _done;

    private static void Postfix()
    {
        if (_done) return;
        _done = true;

        try
        {
            AmethystUpdaterHost host = AmethystUpdaterHost.Instance;
            if (host == null) return;

            AmethystUpdater.SilentCheck = true;
            host.BeginCheck();
        }
        catch
        {
            AmethystUpdater.SilentCheck = false;
        }
    }
}
