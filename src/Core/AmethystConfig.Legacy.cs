using BepInEx.Configuration;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    internal static ConfigEntry<KeyCode> RecapKey;

    internal static void BindLegacy(ConfigFile config)
    {
        RecapKey = config.Bind("Keys", "RecapKey", KeyCode.None, "Toggle the recap window.");
    }
}
