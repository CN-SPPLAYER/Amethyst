using BepInEx.Configuration;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    internal static ConfigEntry<KeyCode> MenuKey;
    internal static ConfigEntry<bool> LiteMenu;
    internal static ConfigEntry<float> MenuOpacity;
    internal static ConfigEntry<int> MenuColumns;
    internal static ConfigEntry<float> MenuX;
    internal static ConfigEntry<float> MenuY;
    internal static ConfigEntry<float> MenuW;
    internal static ConfigEntry<float> MenuH;
    internal static ConfigEntry<int> MenuTab;
    internal static ConfigEntry<int> ThemeIndex;
    internal static ConfigEntry<bool> AccentCustom;
    internal static ConfigEntry<bool> AccentFromBg;
    internal static ConfigEntry<float> AccentHue;
    internal static ConfigEntry<float> AccentSat;
    internal static ConfigEntry<float> AccentVal;
    internal static ConfigEntry<bool> MenuBg;
    internal static ConfigEntry<float> MenuBgAlpha;
    internal static ConfigEntry<bool> MenuParallax;
    internal static ConfigEntry<float> MenuScrim;
    internal static ConfigEntry<bool> MenuButton;
    internal static ConfigEntry<float> MenuButtonX;
    internal static ConfigEntry<float> MenuButtonY;
    internal static ConfigEntry<float> HudScale;
    internal static ConfigEntry<float> MenuScale;
    internal static ConfigEntry<string> FavFeatures;
    internal static ConfigEntry<string> RadialFavorites;
    internal static ConfigEntry<string> RecentFeatures;

    internal static void BindMenu(ConfigFile config)
    {
        MenuKey = config.Bind("Menu", "MenuKey", KeyCode.Insert, "Open or close the mod menu.");
        LiteMenu = config.Bind("Menu", "LiteMenu", false, "Lite menu: flat fills, no gradients, no glow.");
        MenuOpacity = config.Bind("Menu", "MenuOpacity", 1f, "Menu opacity.");
        MenuColumns = config.Bind("Menu", "MenuColumns", 2, "Card columns.");
        MenuX = config.Bind("Menu", "WindowX", -1f, "Saved window X, -1 centers it.");
        MenuY = config.Bind("Menu", "WindowY", -1f, "Saved window Y, -1 centers it.");
        MenuW = config.Bind("Menu", "WindowW", 900f, "Saved window width.");
        MenuH = config.Bind("Menu", "WindowH", 620f, "Saved window height.");
        MenuTab = config.Bind("Menu", "WindowTab", 0, "Saved tab index.");

        ThemeIndex = config.Bind("Menu", "ThemeIndex", 14, "Accent theme index.");
        AccentCustom = config.Bind("Menu", "AccentCustom", false, "Use a custom accent color.");
        AccentFromBg = config.Bind("Menu", "AccentFromBg", false, "Take the accent from the menu background.");
        AccentHue = config.Bind("Menu", "AccentHue", 0.72f, "Custom accent hue 0-1.");
        AccentSat = config.Bind("Menu", "AccentSat", 0.58f, "Custom accent saturation 0-1.");
        AccentVal = config.Bind("Menu", "AccentVal", 1f, "Custom accent value 0.35-1.");

        MenuBg = config.Bind("Menu", "MenuBg", true, "Draw a background picture behind the menu window.");
        MenuBgAlpha = config.Bind("Menu", "MenuBgAlpha", 0.85f, "Background picture opacity.");
        MenuParallax = config.Bind("Menu", "MenuParallax", true, "Shift the background with the mouse.");
        MenuScrim = config.Bind("Menu", "MenuScrim", 0.6f, "Edge shading strength.");

        MenuButton = config.Bind("Menu", "MenuButton", false, "Show a floating button that opens the menu.");
        MenuButtonX = config.Bind("Menu", "MenuButtonX", 40f, "Floating button X.");
        MenuButtonY = config.Bind("Menu", "MenuButtonY", 40f, "Floating button Y.");

        HudScale = config.Bind("Menu", "HudScale", 1f, "Scale of menu overlays.");
        MenuScale = config.Bind("Menu", "MenuScale", 1f, "Scale of the menu window.");

        FavFeatures = config.Bind("Menu", "FavFeatures", "", "Starred features, semicolon separated.");
        RadialFavorites = config.Bind("Menu", "RadialFavorites", "", "Legacy radial favorites.");
        RecentFeatures = config.Bind("Menu", "RecentFeatures", "", "Recently used features.");
    }
}
