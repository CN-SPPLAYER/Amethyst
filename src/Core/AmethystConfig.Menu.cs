using BepInEx.Configuration;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    internal static ConfigEntry<KeyCode> MenuKey;
    internal static ConfigEntry<bool> MenuButton;
    internal static ConfigEntry<float> MenuButtonX;
    internal static ConfigEntry<float> MenuButtonY;
    internal static ConfigEntry<float> MenuScale;

    internal static void BindMenu(ConfigFile config)
    {
        MenuKey = config.Bind("Menu", "MenuKey", KeyCode.Insert, "Open or close the mod menu.");
        MenuButton = config.Bind("Menu", "MenuButton", false, "Show a floating button that opens the menu.");
        MenuButtonX = config.Bind("Menu", "MenuButtonX", 40f, "Floating button X.");
        MenuButtonY = config.Bind("Menu", "MenuButtonY", 40f, "Floating button Y.");
        MenuScale = config.Bind("Menu", "MenuScale", 1f, "Scale of the menu window.");
    }
}
