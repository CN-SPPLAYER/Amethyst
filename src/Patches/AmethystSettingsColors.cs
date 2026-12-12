using System;
using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystSettingsColors
{
    private static readonly Color PresetTabColor = new Color32(205, 255, 253, 255);
    private static readonly Color SettingsTabColor = new Color32(206, 205, 253, 255);
    private static readonly Color RolesTabColor = new Color32(185, 255, 181, 255);

    private const float BannerShade = 0.18f;
    private const float DividerShade = 0.42f;
    private const float LabelShade = 0.38f;
    private const float SurfaceShade = 0.42f;
    private const float RoleRowShade = 0.2f;
    private const float RoleHeaderShade = 0.32f;
    private const float DisabledTabShade = 0.4f;
    private const float SurfaceAlpha = 0.82f;

    private static Color AccentColor
    {
        get
        {
            Color accent = AmethystStyle.Accent;
            accent.a = 1f;
            return accent;
        }
    }

    private static bool IsHideAndSeek()
    {
        try
        {
            GameOptionsManager manager = GameOptionsManager.Instance;
            if (manager == null) return false;

            IGameOptions options = manager.CurrentGameOptions;
            if (options == null) return false;

            GameModes mode = options.GameMode;
            return mode == GameModes.HideNSeek || mode == GameModes.SeekFools;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static Color ImpostorColor
    {
        get
        {
            Color color = Palette.ImpostorRed;
            color.a = 1f;
            return color;
        }
    }

    private static Color CrewmateColor
    {
        get
        {
            Color color = Palette.CrewmateBlue;
            color.a = 1f;
            return color;
        }
    }

    private static Color PurpleColor
    {
        get
        {
            Color color = Palette.Purple;
            color.a = 1f;
            return color;
        }
    }

    private static readonly Regex ColorTag =
        new Regex("<color=#[0-9A-Fa-f]{6,8}>|</color>");

    private static string GameWord(StringNames name)
    {
        try
        {
            TranslationController controller = TranslationController.Instance;
            if (controller == null) return null;

            string word = controller.GetString(name);
            if (string.IsNullOrEmpty(word)) return null;

            word = word.Trim();
            return word.Length > 1 ? word : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void ColorWord(TextMeshPro text, string word, Color color)
    {
        if (text == null || string.IsNullOrEmpty(word)) return;

        string body = ColorTag.Replace(text.text, string.Empty);
        if (string.IsNullOrEmpty(body)) return;
        if (body.IndexOf(word, StringComparison.Ordinal) < 0) return;

        string tag = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">";
        string built = body.Replace(word, tag + word + "</color>");

        if (!string.Equals(text.text, built, StringComparison.Ordinal)) text.text = built;
        SetWhite(text);
    }

    private static void ColorRoleName(TextMeshPro text, Color color)
    {
        if (text == null) return;

        string body = ColorTag.Replace(text.text, string.Empty);
        if (string.IsNullOrEmpty(body)) return;

        string tag = "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">";
        string built = tag + body + "</color>";

        if (!string.Equals(text.text, built, StringComparison.Ordinal)) text.text = built;
        SetWhite(text);
    }

    private static Color Hue(int index)
    {
        int slot = index % 5;
        if (slot < 0) slot += 5;

        bool hideAndSeek = IsHideAndSeek();

        switch (slot)
        {
            case 0: return hideAndSeek ? CrewmateColor : ImpostorColor;
            case 1: return hideAndSeek ? ImpostorColor : CrewmateColor;
            case 2: return Color.yellow;
            case 3: return Color.green;
            default: return PurpleColor;
        }
    }

    private static Color Shade(Color color, float amount)
    {
        return Color.Lerp(color, Color.black, Mathf.Clamp01(amount));
    }

    private static Color Full(Color hue)
    {
        Color color = hue;
        color.a = 1f;
        return color;
    }

    private static Color Readable(Color color)
    {
        float luma = (0.299f * color.r) + (0.587f * color.g) + (0.114f * color.b);
        if (luma <= 0.55f || luma <= 0f) return color;

        float scale = 0.55f / luma;
        return new Color(color.r * scale, color.g * scale, color.b * scale, color.a);
    }

    private static bool IsDisabledGray(Color color)
    {
        return Mathf.Abs(color.r - 0.3f) < 0.02f
               && Mathf.Abs(color.g - 0.3f) < 0.02f
               && Mathf.Abs(color.b - 0.3f) < 0.02f;
    }

    private static void Tint(SpriteRenderer renderer, Color color)
    {
        if (renderer == null) return;

        Color tint = color;
        tint.a = renderer.color.a;
        renderer.color = tint;
    }

    private static void TintSurface(SpriteRenderer renderer, Color color)
    {
        if (renderer == null) return;

        Color tint = color;
        tint.a = Mathf.Max(renderer.color.a, SurfaceAlpha);
        renderer.color = tint;
    }

    private static void SetWhite(TextMeshPro text)
    {
        if (text == null) return;

        Color white = Color.white;
        white.a = text.color.a;
        text.color = white;
    }

    private static SpriteRenderer FindRenderer(Transform parent, string path)
    {
        if (parent == null) return null;

        Transform child = parent.Find(path);
        if (child == null) return null;

        return child.GetComponent<SpriteRenderer>();
    }

    private static bool TintNamed(Transform parent, string path, Color color)
    {
        SpriteRenderer renderer = FindRenderer(parent, path);
        if (renderer == null) return false;

        Tint(renderer, color);
        return true;
    }

    private static bool TintNamedSurface(Transform parent, string path, Color color)
    {
        SpriteRenderer renderer = FindRenderer(parent, path);
        if (renderer == null) return false;

        TintSurface(renderer, color);
        return true;
    }

    private static void TintGroup(GameObject root, Color color)
    {
        if (root == null) return;

        Transform transform = root.transform;
        if (transform == null) return;

        TintSurface(root.GetComponent<SpriteRenderer>(), color);

        int count = transform.childCount;
        for (int i = 0; i < count; i++)
        {
            Transform child = transform.GetChild(i);
            if (child == null) continue;
            TintSurface(child.GetComponent<SpriteRenderer>(), color);
        }
    }

    private static void ApplyHeader(CategoryHeaderMasked header, Color hue)
    {
        if (header == null) return;

        Transform transform = header.transform;
        Color banner = Shade(hue, BannerShade);
        Color divider = Shade(hue, DividerShade);

        TintSurface(header.Background, banner);
        TintNamedSurface(transform, "LabelSprite", banner);
        Tint(header.Divider, divider);
        TintNamed(transform, "DividerImage", divider);

        if (header.Title != null) header.Title.color = Color.white;
    }

    private static void ApplyOptionRow(OptionBehaviour option, Color hue)
    {
        if (option == null) return;

        Transform transform = option.transform;
        if (transform == null) return;

        Color label = Shade(hue, LabelShade);
        TintNamedSurface(transform, "Background", Shade(hue, SurfaceShade));
        TintSurface(option.LabelBackground, label);
        TintNamedSurface(transform, "LabelBackground", label);
        TintNamedSurface(transform, "ValueBox", Readable(hue));

        NumberOption number = option.TryCast<NumberOption>();
        if (number != null)
        {
            SetWhite(number.TitleText);
            SetWhite(number.ValueText);
            ApplyOptionButton(number.PlusBtn);
            ApplyOptionButton(number.MinusBtn);
            return;
        }

        StringOption text = option.TryCast<StringOption>();
        if (text != null)
        {
            SetWhite(text.TitleText);
            SetWhite(text.ValueText);
            ApplyOptionButton(text.PlusBtn);
            ApplyOptionButton(text.MinusBtn);
            return;
        }

        ToggleOption toggle = option.TryCast<ToggleOption>();
        if (toggle != null)
        {
            SetWhite(toggle.TitleText);
            TintNamedSurface(transform, "Toggle/InactiveSprite", Readable(hue));
        }
    }

    private static void ApplyOptionButton(GameOptionButton button)
    {
        if (button == null) return;

        button.interactableColor = Color.white;
        button.interactableHoveredColor = Color.white;
        button.interactableClickColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        button.uninteractableColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        button.uninteractableHoveredColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        button.uninteractableClickColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    }

    private static int ColorSettingsTree(Transform parent, ref Color hue, ref int headerIndex)
    {
        if (parent == null) return 0;

        int colored = 0;
        int count = parent.childCount;

        for (int i = 0; i < count; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;

            CategoryHeaderMasked header = child.GetComponent<CategoryHeaderMasked>();
            if (header != null)
            {
                if (!header.gameObject.activeSelf) continue;

                hue = Hue(headerIndex);
                headerIndex++;
                ApplyHeader(header, hue);

                CategoryHeaderRoleVariant roleHeader = child.GetComponent<CategoryHeaderRoleVariant>();
                if (roleHeader != null) Tint(roleHeader.icon, Full(hue));
                continue;
            }

            OptionBehaviour option = child.GetComponent<OptionBehaviour>();
            if (option != null)
            {
                ApplyOptionRow(option, hue);
                colored++;
                continue;
            }

            colored += ColorSettingsTree(child, ref hue, ref headerIndex);
        }

        return colored;
    }

    private static int ColorLobbyTree(Transform parent, ref Color hue, ref int headerIndex)
    {
        if (parent == null) return 0;

        int colored = 0;
        int count = parent.childCount;

        for (int i = 0; i < count; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;

            CategoryHeaderMasked header = child.GetComponent<CategoryHeaderMasked>();
            if (header != null)
            {
                if (!header.gameObject.activeSelf) continue;

                hue = Hue(headerIndex);
                headerIndex++;
                ApplyHeader(header, hue);

                CategoryHeaderRoleVariant roleHeader = child.GetComponent<CategoryHeaderRoleVariant>();
                if (roleHeader != null) Tint(roleHeader.icon, Full(hue));
                continue;
            }

            ViewSettingsInfoPanel panel = child.GetComponent<ViewSettingsInfoPanel>();
            if (panel != null)
            {
                colored++;
                if (panel.disabledBackground != null && panel.disabledBackground.gameObject.activeSelf) continue;
                if (panel.labelBackground != null && IsDisabledGray(panel.labelBackground.color)) continue;

                TintSurface(panel.background, Shade(hue, SurfaceShade));
                TintSurface(panel.labelBackground, Shade(hue, LabelShade));
                Tint(panel.checkMark, Full(hue));
                SetWhite(panel.titleText);
                SetWhite(panel.settingText);

                TintNamedSurface(child, "Value/Sprite", Readable(hue));

                ViewSettingsInfoPanelRoleVariant rolePanel = child.GetComponent<ViewSettingsInfoPanelRoleVariant>();
                if (rolePanel != null) TintSurface(rolePanel.chanceBackground, Readable(hue));
                continue;
            }

            colored += ColorLobbyTree(child, ref hue, ref headerIndex);
        }

        return colored;
    }

    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.Update))]
    [HarmonyPostfix]
    private static void GameOptions_Update_Postfix(GameOptionsMenu __instance)
    {
        ColorGameOptions(__instance);
    }

    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.Initialize))]
    [HarmonyPostfix]
    private static void GameOptions_Initialize_Postfix(GameOptionsMenu __instance)
    {
        ColorGameOptions(__instance);
    }

    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.OnEnable))]
    [HarmonyPostfix]
    private static void GameOptions_OnEnable_Postfix(GameOptionsMenu __instance)
    {
        ColorGameOptions(__instance);
    }

    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.CreateSettings))]
    [HarmonyPostfix]
    private static void GameOptions_CreateSettings_Postfix(GameOptionsMenu __instance)
    {
        ColorGameOptions(__instance);
    }

    private static void ColorGameOptions(GameOptionsMenu __instance)
    {
        if (__instance == null) return;

        try
        {
            Color hue = Hue(0);
            int headerIndex = 0;
            ColorSettingsTree(__instance.settingsContainer, ref hue, ref headerIndex);
            if (headerIndex > 0) return;

            var options = __instance.Children;
            if (options == null || options.Count == 0) return;

            OptionBehaviour first = options[0];
            if (first == null) return;

            Transform transform = first.transform;
            Transform parent = transform != null ? transform.parent : null;

            for (int depth = 0; depth < 2 && parent != null && headerIndex == 0; depth++)
            {
                hue = Hue(0);
                headerIndex = 0;
                ColorSettingsTree(parent, ref hue, ref headerIndex);
                parent = parent.parent;
            }
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void ApplyRoleRow(RoleOptionSetting row)
    {
        if (row == null) return;

        try
        {
            RoleTypes roleType;
            RoleBehaviour role = row.Role;
            if (role != null)
            {
                roleType = role.Role;
            }
            else
            {
                roleType = row.AssociatedRole;
                if (roleType == default(RoleTypes)) return;
            }

            TintSurface(row.labelSprite, Shade(AmethystRoleColors.ColorOf(roleType), RoleRowShade));

            if (row.titleText != null) row.titleText.color = Color.white;
            if (row.countText != null) row.countText.color = Color.white;
            if (row.chanceText != null) row.chanceText.color = Color.white;
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void ColorRoleRowTree(Transform parent, Transform skip)
    {
        if (parent == null) return;

        int count = parent.childCount;
        for (int i = 0; i < count; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;
            if (child == skip) continue;

            RoleOptionSetting row = child.GetComponent<RoleOptionSetting>();
            if (row != null)
            {
                ApplyRoleRow(row);
                continue;
            }

            ColorRoleRowTree(child, skip);
        }
    }

    [HarmonyPatch(typeof(ViewSettingsInfoPanel), nameof(ViewSettingsInfoPanel.SetInfo))]
    [HarmonyPostfix]
    private static void InfoPanel_TextPostfix(ViewSettingsInfoPanel __instance)
    {
        if (__instance == null) return;
        if (__instance.titleText == null) return;

        try
        {
            ColorWord(__instance.titleText, GameWord(StringNames.Impostor), AmethystRoleColors.ImpostorColor);
            ColorWord(__instance.titleText, GameWord(StringNames.Crewmate), AmethystRoleColors.CrewmateColor);
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(RoleOptionSetting), nameof(RoleOptionSetting.UpdateValuesAndText))]
    [HarmonyPostfix]
    private static void RoleOptionRow_Update_Postfix(RoleOptionSetting __instance)
    {
        if (__instance == null) return;

        try
        {
            ApplyRoleRow(__instance);
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(RolesSettingsMenu), nameof(RolesSettingsMenu.Update))]
    [HarmonyPostfix]
    private static void RolesMenu_Update_Postfix(RolesSettingsMenu __instance)
    {
        ColorRolesMenu(__instance);
    }

    private static void ColorRolesMenu(RolesSettingsMenu __instance)
    {
        if (__instance == null) return;

        try
        {
            ApplyHeader(__instance.quotaHeader, Color.green);
            ApplyHeader(__instance.advHeader, Color.blue);
            ApplyRoleTabs(__instance);
            ApplyAllButton(__instance);
            ApplyRoleHeader(__instance);
            ApplyRoleRows(__instance);
        }
        catch (Exception)
        {
            return;
        }
    }

    internal static void LateTick()
    {
        try
        {
            GameSettingMenu menu = GameSettingMenu.Instance;
            if (menu == null) return;

            GameOptionsMenu options = menu.GameSettingsTab;
            if (options != null && options.gameObject.activeInHierarchy) ColorGameOptions(options);

            RolesSettingsMenu roles = menu.RoleSettingsTab;
            if (roles != null && roles.gameObject.activeInHierarchy) ColorRolesMenu(roles);
        }
        catch (Exception)
        {
        }
    }

    private static void ApplyRoleRows(RolesSettingsMenu menu)
    {
        var rows = menu.roleChances;
        if (rows != null)
        {
            int count = rows.Count;
            for (int i = 0; i < count; i++) ApplyRoleRow(rows[i]);
        }

        GameObject advanced = menu.AdvancedRolesSettings;
        ColorRoleRowTree(menu.transform, advanced != null ? advanced.transform : null);
    }

    private static void ApplyRoleTabs(RolesSettingsMenu menu)
    {
        var tabs = menu.roleTabs;
        if (tabs == null) return;

        var rows = menu.roleChances;
        bool paired = rows != null && rows.Count == tabs.Count;

        int count = tabs.Count;
        for (int i = 0; i < count; i++)
        {
            PassiveButton button = tabs[i];
            if (button == null) continue;

            RoleSettingsTabButton tab = button.GetComponent<RoleSettingsTabButton>();
            if (tab == null) tab = button.GetComponentInParent<RoleSettingsTabButton>();
            if (tab == null) continue;

            RoleBehaviour role = FindRoleByIcon(tab.icon != null ? tab.icon.sprite : null);
            if (role == null && paired && rows[i] != null) role = rows[i].Role;
            if (role == null) continue;

            Color icon = Full(AmethystRoleColors.ColorOf(role.Role));
            Color background = Full(role.TeamColor);

            Tint(tab.icon, icon);
            TintSurface(tab.background, background);

            Transform transform = tab.transform;
            TintNamed(transform, "RoleIcon", icon);
            TintNamedSurface(transform, "SelectedHighlight", background);
            TintNamedSurface(transform, "Inactive", background);
            TintNamedSurface(transform, "HoverHighlight", background);
        }
    }

    private static void ApplyAllButton(RolesSettingsMenu menu)
    {
        PassiveButton button = menu.AllButton;
        if (button == null) return;

        Color accent = AccentColor;
        Color inactive = Shade(accent, DisabledTabShade);
        Transform transform = button.transform;

        bool tinted = TintNamedSurface(transform, "Selected", accent);
        tinted |= TintNamedSurface(transform, "Highlight", accent);
        tinted |= TintNamedSurface(transform, "Inactive", inactive);

        if (!tinted)
        {
            TintGroup(button.selectedSprites, accent);
            TintGroup(button.activeSprites, accent);
            TintGroup(button.inactiveSprites, inactive);
        }

        button.selectedTextColor = Color.white;
        button.activeTextColor = Color.white;
    }

    private static void ApplyRoleHeader(RolesSettingsMenu menu)
    {
        SpriteRenderer header = menu.roleHeaderSprite;
        if (header == null) return;

        var rows = menu.roleChances;
        var tabs = menu.roleTabs;
        int selected = menu.selectedRoleTab;

        Color color = ImpostorColor;
        if (rows != null && tabs != null && rows.Count == tabs.Count
            && selected >= 0 && selected < rows.Count
            && rows[selected] != null && rows[selected].Role != null)
        {
            color = AmethystRoleColors.ColorOf(rows[selected].Role.Role);
        }

        TintSurface(header, Shade(color, RoleHeaderShade));
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Update))]
    [HarmonyPostfix]
    private static void GameSettingMenu_Update_Postfix(GameSettingMenu __instance)
    {
        ColorTabButtons(__instance);
    }

    private static void ColorTabButtons(GameSettingMenu __instance)
    {
        if (__instance == null) return;

        try
        {
            ApplyTabButton(__instance.GamePresetsButton, PresetTabColor);
            ApplyTabButton(__instance.GameSettingsButton, SettingsTabColor);
            ApplyTabButton(__instance.RoleSettingsButton, RolesTabColor);
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void ApplyTabButton(PassiveButton button, Color color)
    {
        if (button == null) return;

        Transform transform = button.transform;
        bool tinted = TintNamedSurface(transform, "Selected", color);
        tinted |= TintNamedSurface(transform, "Highlight", color);
        tinted |= TintNamedSurface(transform, "Inactive", color);

        if (tinted) return;

        TintGroup(button.selectedSprites, color);
        TintGroup(button.activeSprites, color);
        TintGroup(button.inactiveSprites, color);
    }

    private static RoleBehaviour FindRoleByIcon(Sprite icon)
    {
        if (icon == null) return null;

        RoleManager manager = RoleManager.Instance;
        if (manager == null) return null;

        var roles = manager.AllRoles;
        if (roles == null) return null;

        int count = roles.Count;
        for (int i = 0; i < count; i++)
        {
            RoleBehaviour role = roles[i];
            if (role == null) continue;
            if (role.RoleIconSolid == icon || role.RoleIconColor == icon || role.RoleIconWhite == icon) return role;
        }

        return null;
    }

    private static void ColorLobbyRoleRows(Transform parent)
    {
        if (parent == null) return;

        int count = parent.childCount;
        for (int i = 0; i < count; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;

            ViewSettingsInfoPanelRoleVariant rolePanel = child.GetComponent<ViewSettingsInfoPanelRoleVariant>();
            if (rolePanel != null)
            {
                Sprite icon = rolePanel.iconSprite != null ? rolePanel.iconSprite.sprite : null;
                RoleBehaviour role = FindRoleByIcon(icon);

                if (role != null)
                {
                    Color roleColor = Full(AmethystRoleColors.ColorOf(role.Role));

                    TintSurface(rolePanel.labelBackground, Shade(roleColor, RoleRowShade));
                    TintNamedSurface(child, "Value/Sprite", Readable(roleColor));

                    SetWhite(rolePanel.titleText);
                    SetWhite(rolePanel.settingText);
                    SetWhite(rolePanel.chanceText);
                    SetWhite(rolePanel.chanceTitle);
                }

                continue;
            }

            if (child.GetComponent<CategoryHeaderMasked>() != null) continue;
            if (child.GetComponent<ViewSettingsInfoPanel>() != null) continue;

            ColorLobbyRoleRows(child);
        }
    }

    [HarmonyPatch(typeof(ViewSettingsInfoPanelRoleVariant), nameof(ViewSettingsInfoPanelRoleVariant.SetInfo))]
    [HarmonyPostfix]
    private static void RoleInfoPanel_TextPostfix(ViewSettingsInfoPanelRoleVariant __instance)
    {
        if (__instance == null) return;
        if (!AmethystRoleColors.Enabled) return;

        try
        {
            Sprite icon = __instance.iconSprite != null ? __instance.iconSprite.sprite : null;
            RoleBehaviour role = FindRoleByIcon(icon);
            if (role == null) return;

            ColorRoleName(__instance.titleText, AmethystRoleColors.ColorOf(role.Role));
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(LobbyViewSettingsPane), nameof(LobbyViewSettingsPane.Update))]
    [HarmonyPostfix]
    private static void LobbyView_Update_Postfix(LobbyViewSettingsPane __instance)
    {
        if (__instance == null) return;

        try
        {
            if (__instance.currentTab == StringNames.RolesCategory)
            {
                ColorLobbyRoleRows(__instance.settingsContainer);
                return;
            }

            Color hue = Hue(0);
            int headerIndex = 0;
            ColorLobbyTree(__instance.settingsContainer, ref hue, ref headerIndex);
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(RolesSettingsMenu), nameof(RolesSettingsMenu.ChangeTab))]
    [HarmonyPostfix]
    private static void RolesInfoColors_Post(RolesSettingsMenu __instance, RoleBehaviour role)
    {
        if (__instance == null || role == null) return;

        try
        {
            if (!AmethystRoleColors.Enabled) return;

            Color roleColor = Readable(AmethystRoleColors.ColorOf(role.Role));

            TextMeshPro description = __instance.roleDescriptionText;
            if (description != null)
            {
                string body = description.text;
                if (!string.IsNullOrEmpty(body) && !body.StartsWith("<color=", StringComparison.Ordinal))
                {
                    description.text = "<color=#" + ColorUtility.ToHtmlStringRGB(roleColor) + ">" + body + "</color>";
                }
            }

            TextMeshPro title = __instance.roleTitleText;
            if (title != null)
            {
                Color tint = roleColor;
                tint.a = title.color.a;
                title.color = tint;
            }
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.ChangeTab))]
    [HarmonyPrefix]
    private static void GameInfoColors_Pre(GameSettingMenu __instance, int tabNum, bool previewOnly)
    {
        if (__instance == null || previewOnly) return;
        if (tabNum == 1) ColorGameOptions(__instance.GameSettingsTab);
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.ChangeTab))]
    [HarmonyPostfix]
    private static void GameInfoColors_Post(GameSettingMenu __instance, int tabNum, bool previewOnly)
    {
        if (__instance == null || previewOnly) return;

        try
        {
            ColorTabButtons(__instance);

            if (tabNum == 1) ColorGameOptions(__instance.GameSettingsTab);

            TextMeshPro description = __instance.MenuDescriptionText;
            if (description == null) return;

            string body = description.text;
            if (string.IsNullOrEmpty(body)) return;
            if (body.StartsWith("<color=", StringComparison.Ordinal)) return;

            Color color;
            switch (tabNum)
            {
                case 0:
                    color = PresetTabColor;
                    break;
                case 1:
                    color = SettingsTabColor;
                    break;
                default:
                    color = RolesTabColor;
                    break;
            }

            description.text = "<color=#" + ColorUtility.ToHtmlStringRGB(Readable(color)) + ">" + body + "</color>";
        }
        catch (Exception)
        {
            return;
        }
    }
}
