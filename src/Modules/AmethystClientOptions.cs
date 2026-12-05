using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst.Modules;

internal sealed class AmethystClientOptionItem
{
    private const int Columns = 2;
    private const float ColumnX = 1.3f;
    private const float StartY = 1.75f;
    private const float RowHeight = 0.48f;
    private const float NavY = -1.55f;
    private const float Z = -6f;

    private static Color32 OnEdge => AmethystStyle.AccentOn;
    private static Color32 HoverEdge => AmethystStyle.AccentHover;
    private static Color32 OffEdge => AmethystStyle.ToggleOff;

    private static readonly List<AmethystClientOptionItem> Items = new List<AmethystClientOptionItem>();
    private static int _page;
    private static bool _hidden;

    private ToggleButtonBehaviour _toggle;
    private ConfigEntry<bool> _config;
    private Func<string> _text;
    private Action _click;
    private int _pageOf;

    internal static void CreateToggle(string labelKey, ConfigEntry<bool> config, Action onToggle, int page)
    {
        AmethystClientOptionItem item = Spawn(page);
        if (item == null) return;

        item._config = config;
        item._text = () => AmethystText.T(labelKey) + ": " + StateText(config != null && config.Value);
        item._click = () =>
        {
            if (item._config == null) return;
            item._config.Value = !item._config.Value;
            onToggle?.Invoke();
            RefreshAll();
        };

        item.Apply();
        Items.Add(item);
    }

    internal static void CreateCycle(Func<string> text, Action next, int page)
    {
        AmethystClientOptionItem item = Spawn(page);
        if (item == null) return;

        item._text = text;
        item._click = () =>
        {
            next?.Invoke();
            RefreshAll();
        };

        item.Apply();
        Items.Add(item);
    }

    internal static void CreateNav(string label, Action action, float x)
    {
        AmethystClientOptionItem item = Spawn(-1);
        if (item == null) return;

        item._text = () => label;
        item._click = () => action?.Invoke();
        item._toggle.transform.localPosition = new Vector3(x, NavY, Z);

        ScaleNavBackground(item._toggle.transform);
        item.Apply();
        Items.Add(item);
    }

    internal static void CreateFooterButton(string labelKey, Action action, float y)
    {
        AmethystClientOptionItem item = Spawn(-1);
        if (item == null) return;

        item._text = () => AmethystText.T(labelKey);
        item._click = () => action?.Invoke();
        item._toggle.transform.localPosition = new Vector3(0f, y, Z);
        item.Apply();
        Items.Add(item);
    }

    internal static void SetHidden(bool hidden)
    {
        _hidden = hidden;
        Layout();
    }

    internal static void CreatePageLabel()
    {
        AmethystClientOptionItem item = Spawn(-1);
        if (item == null) return;

        item._text = () => Mathf.Clamp(_page + 1, 1, PageCount) + " / " + PageCount;
        item._click = null;
        item._toggle.transform.localPosition = new Vector3(0f, NavY, Z);

        try { if (item._toggle.Background != null) item._toggle.Background.enabled = false; } catch { }
        try
        {
            PassiveButton button = item._toggle.GetComponent<PassiveButton>();
            if (button != null) button.enabled = false;
        }
        catch { }

        item.Apply();
        Items.Add(item);
    }

    internal static void Reset()
    {
        Items.Clear();
        _page = 0;
    }

    internal static void StepPage(int delta)
    {
        int count = PageCount;
        if (count <= 1) return;
        _page = ((_page + delta) % count + count) % count;
        Layout();
    }

    internal static void RefreshAll()
    {
        for (int i = 0; i < Items.Count; i++)
        {
            if (Items[i] != null) Items[i].Apply();
        }

        Layout();
    }

    internal static void Layout()
    {
        int index = 0;

        for (int i = 0; i < Items.Count; i++)
        {
            AmethystClientOptionItem item = Items[i];
            if (item == null || item._toggle == null) continue;

            bool always = item._pageOf < 0;
            bool visible = !_hidden && (always || item._pageOf == _page);
            item._toggle.gameObject.SetActive(visible);
            if (!visible) continue;

            item.Apply();
            if (always) continue;

            int column = index % Columns;
            int row = index / Columns;
            item._toggle.transform.localPosition = new Vector3(column == 0 ? -ColumnX : ColumnX, StartY - RowHeight * row, Z);
            index++;
        }
    }

    private static int PageCount
    {
        get
        {
            int max = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i] != null && Items[i]._pageOf >= max) max = Items[i]._pageOf + 1;
            }

            return max;
        }
    }

    private static AmethystClientOptionItem Spawn(int page)
    {
        GameObject parent = AmethystClientOptionsTabPatch.ContentParent;
        ToggleButtonBehaviour template = AmethystClientOptionsTabPatch.Template;
        if (parent == null || template == null) return null;

        ToggleButtonBehaviour toggle = null;
        try { toggle = UnityEngine.Object.Instantiate(template, parent.transform); } catch { }
        if (toggle == null) return null;

        toggle.name = "AmethystOption";
        toggle.gameObject.SetActive(false);

        try
        {
            var translators = toggle.GetComponentsInChildren<TextTranslatorTMP>(true);
            if (translators != null)
            {
                for (int i = 0; i < translators.Length; i++)
                    if (translators[i] != null) UnityEngine.Object.Destroy(translators[i]);
            }
        }
        catch { }

        AmethystClientOptionItem item = new AmethystClientOptionItem
        {
            _toggle = toggle,
            _pageOf = page
        };

        PassiveButton button = toggle.GetComponent<PassiveButton>();
        if (button != null)
        {
            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.OnClick.AddListener((Action)(() =>
            {
                try { item._click?.Invoke(); } catch { }
            }));
        }

        return item;
    }

    private void Apply()
    {
        if (_toggle == null) return;

        bool state = _config != null && _config.Value;
        try { _toggle.UpdateText(state); } catch { }

        try
        {
            if (_toggle.Text != null && _text != null) _toggle.Text.text = _text();
            if (_config == null && _toggle.Text != null) _toggle.Text.color = Color.white;
        }
        catch { }

        try
        {
            ButtonRolloverHandler hover = _toggle.GetComponent<ButtonRolloverHandler>();
            if (hover != null) hover.OverColor = HoverEdge;
        }
        catch { }

        if (_config == null) return;

        try
        {
            Color32 color = state ? OnEdge : OffEdge;
            if (_toggle.Background != null) _toggle.Background.color = color;
            if (_toggle.Text != null) _toggle.Text.color = state ? Color.white : new Color(1f, 1f, 1f, 0.5f);
        }
        catch { }
    }

    private static void ScaleNavBackground(Transform root)
    {
        if (root == null) return;

        try
        {
            Transform background = root.Find("Background");
            if (background != null) background.localScale = new Vector3(0.5f, 1f, 1f);

            Transform highlight = root.Find("ButtonHighlight");
            if (highlight != null) highlight.localScale = new Vector3(0.5f, 0.95f, 1f);
        }
        catch { }
    }

    private static string StateText(bool state)
    {
        string key = state ? "ToggleOn" : "ToggleOff";
        string text = AmethystText.T(key);
        if (string.IsNullOrEmpty(text) || text == key) return state ? "ON" : "OFF";
        return text;
    }
}

[HarmonyPatch]
internal static class AmethystClientOptionsTabPatch
{
    private static readonly int[] FpsSteps = { 60, 90, 120, 144, 165, 240 };
    private const int ColorCount = 18;

    internal static GameObject ContentParent { get; private set; }
    internal static ToggleButtonBehaviour Template { get; private set; }

    private static TabGroup _ownTab;
    private static TextMeshPro _ownLabel;

    private static void Start_Postfix(OptionsMenuBehaviour __instance)
    {
        if (__instance == null || __instance.Tabs == null || __instance.Tabs.Length == 0) return;

        if (__instance.DisableMouseMovement == null) return;

        for (int i = 0; i < __instance.Tabs.Length; i++)
        {
            if (__instance.Tabs[i] != null && __instance.Tabs[i].name == "AmethystOptionsButton")
                return;
        }

        AmethystClientOptionItem.Reset();

        var tabPrefab = __instance.Tabs[__instance.Tabs.Length - 1];
        if (tabPrefab == null || tabPrefab.Content == null) return;

        var newTab = UnityEngine.Object.Instantiate(tabPrefab, tabPrefab.transform.parent);
        newTab.name = "AmethystOptionsButton";
        _ownTab = newTab;

        try
        {
            var translators = newTab.GetComponentsInChildren<TextTranslatorTMP>(true);
            if (translators != null)
            {
                for (int i = 0; i < translators.Length; i++)
                    if (translators[i] != null) UnityEngine.Object.Destroy(translators[i]);
            }
        }
        catch { }

        var label = newTab.GetComponentInChildren<TextMeshPro>(true);
        if (label != null)
        {
            string tabName = AmethystText.T("ModSettings");
            if (string.IsNullOrEmpty(tabName) || tabName == "ModSettings") tabName = "Mod Settings";
            label.text = tabName;
            label.fontStyle = FontStyles.Normal;
            _ownLabel = label;

            var source = __instance.Tabs[0] != null ? __instance.Tabs[0].GetComponentInChildren<TextMeshPro>(true) : null;
            if (source != null) label.color = source.color;
        }

        newTab.gameObject.SetActive(true);

        ContentParent = new GameObject("AmethystOptionsTabContent");
        ContentParent.transform.SetParent(tabPrefab.Content.transform.parent, false);
        ContentParent.transform.localScale = Vector3.one;
        ContentParent.transform.localPosition = tabPrefab.Content.transform.localPosition;
        ContentParent.SetActive(false);
        newTab.Content = ContentParent;

        var tabsList = new List<TabGroup>(__instance.Tabs) { newTab };
        __instance.Tabs = tabsList.ToArray();

        int tabIndex = __instance.Tabs.Length - 1;
        var btn = newTab.GetComponent<PassiveButton>();
        if (btn != null)
        {
            btn.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            btn.OnClick.AddListener((Action)(() =>
            {
                try { if (newTab.Rollover != null) newTab.Rollover.SetEnabledColors(); } catch { }
                __instance.OpenTabGroup(tabIndex);
            }));
            try { btn.SelectButton(false); } catch { }
            ApplyAmethystTabColor(newTab, btn, label, false);

            try
            {
                var sourceTab = __instance.Tabs[0];
                if (sourceTab != null)
                {
                    var sourceRollover = sourceTab.GetComponent<ButtonRolloverHandler>();
                    var rollover = newTab.GetComponent<ButtonRolloverHandler>();
                    if (sourceRollover != null && rollover != null && rollover.HoverSound == null)
                        rollover.HoverSound = sourceRollover.HoverSound;
                }
            }
            catch { }
        }

        Template = __instance.DisableMouseMovement;
        BuildOptions();
        AmethystClientOptionItem.Layout();
        UpdateTabPositions(__instance);
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), "Open")]
    [HarmonyPostfix]
    private static void Open_Postfix(OptionsMenuBehaviour __instance)
    {
        if (__instance == null) return;
        UpdateTabPositions(__instance);
        RefreshOwnTabColor();
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.ResetText))]
    [HarmonyPostfix]
    private static void ResetText_Postfix()
    {
        try { AmethystClientOptionItem.RefreshAll(); } catch { }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenTabGroup))]
    [HarmonyPostfix]
    private static void OpenTabGroup_Postfix(OptionsMenuBehaviour __instance, [HarmonyArgument(0)] int index)
    {
        if (__instance == null || __instance.Tabs == null) return;

        int own = -1;
        for (int i = 0; i < __instance.Tabs.Length; i++)
        {
            if (__instance.Tabs[i] != null && __instance.Tabs[i].name == "AmethystOptionsButton")
            {
                own = i;
                break;
            }
        }

        if (own < 0) return;

        try
        {
            var button = __instance.Tabs[own].GetComponent<PassiveButton>();
            if (button != null) button.SelectButton(index == own);
            var label = __instance.Tabs[own].GetComponentInChildren<TextMeshPro>(true);
            ApplyAmethystTabColor(__instance.Tabs[own], button, label, index == own);
        }
        catch { }
    }

    internal static bool OwnsRollover(ButtonRolloverHandler handler)
    {
        if (handler == null) return false;
        try
        {
            TabGroup tab = _ownTab;
            if (tab == null || tab.Rollover == null) return false;
            return handler.Pointer == tab.Rollover.Pointer;
        }
        catch { return false; }
    }

    internal static void RefreshOwnTabColor()
    {
        try
        {
            TabGroup tab = _ownTab;
            if (tab == null) return;

            var button = tab.GetComponent<PassiveButton>();
            var label = tab.GetComponentInChildren<TextMeshPro>(true);
            bool selected = tab.Content != null && tab.Content.activeSelf;
            ApplyAmethystTabColor(tab, button, label, selected);
        }
        catch { }
    }

    internal static void RefreshOwnTabText()
    {
        try
        {
            TextMeshPro label = _ownLabel;
            if (label == null) return;

            string text = AmethystText.T("ModSettings");
            if (string.IsNullOrEmpty(text) || text == "ModSettings") text = "Mod Settings";
            label.text = text;
        }
        catch { }
    }

    private static void ApplyAmethystTabColor(TabGroup tab, PassiveButton button, TextMeshPro label, bool selected)
    {
        Color accent = AmethystStyle.Current.Accent;
        Color normal = Color.Lerp(accent, Color.black, 0.32f);
        Color tint = selected ? accent : normal;

        if (button != null)
        {
            TintSprites(button.inactiveSprites, normal);
            TintSprites(button.activeSprites, Color.Lerp(accent, Color.black, 0.18f));
            TintSprites(button.selectedSprites, accent);
            button.inactiveTextColor = Color.white;
            button.activeTextColor = Color.white;
            button.selectedTextColor = Color.white;
        }

        if (tab != null && tab.Button != null)
        {
            Color color = tint;
            color.a = tab.Button.color.a;
            tab.Button.color = color;
        }

        ButtonRolloverHandler rollover = tab != null ? tab.Rollover : null;
        if (rollover != null)
        {
            rollover.OutColor = tint;
            rollover.OverColor = AmethystStyle.AccentHover;
            rollover.UnselectedColor = normal;
            if (rollover.Target != null) rollover.Target.color = tint;
            if (rollover.TargetText != null) rollover.TargetText.color = Color.white;
        }

        if (label != null) label.color = Color.white;
    }

    private static void TintSprites(GameObject root, Color color)
    {
        if (root == null) return;

        try
        {
            var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer renderer = renderers[i];
                if (renderer == null) continue;

                Color tint = color;
                tint.a = renderer.color.a;
                renderer.color = tint;
            }
        }
        catch { }
    }

    private static void BuildOptions()
    {
        AmethystClientOptionItem.CreateToggle("AntiCheat", AmethystConfig.AntiCheat, () =>
        {
            AmethystConfig.SyncAntiCheat(AmethystConfig.AntiCheatOn);
        }, 0);

        AmethystClientOptionItem.CreateCycle(CheatActionText, NextCheatAction, 0);
        AmethystClientOptionItem.CreateCycle(ViolationLimitText, NextViolationLimit, 0);

        AmethystClientOptionItem.CreateToggle("NoWinConditions", AmethystConfig.NoWinConditions, null, 0);
        AmethystClientOptionItem.CreateCycle(FpsLabel, NextFps, 0);
        AmethystClientOptionItem.CreateToggle("ColorSnipe", AmethystConfig.ColorSnipe, null, 0);
        AmethystClientOptionItem.CreateCycle(ColorSnipeLabel, NextColor, 0);
        AmethystClientOptionItem.CreateToggle("DarkChatTheme", AmethystConfig.DarkChatTheme, null, 0);
        AmethystClientOptionItem.CreateToggle("BanListKickOnJoin", AmethystConfig.AccessBanEnabled, null, 0);
        AmethystClientOptionItem.CreateToggle("CloudBanEnabled", AmethystConfig.CloudBanEnabled, null, 0);
        AmethystClientOptionItem.CreateToggle("BetterChat", AmethystConfig.BetterChat, null, 0);
        AmethystClientOptionItem.CreateToggle("AutoRejoinLobby", AmethystConfig.AutoRejoinLobby, null, 0);

        AmethystClientOptionItem.CreateCycle(LanguageText, NextLanguage, 1);
        AmethystClientOptionItem.CreateToggle("VisualAlwaysShowChat", AmethystConfig.VisualAlwaysShowChat, null, 1);
        AmethystClientOptionItem.CreateToggle("AutoReturnLobby", AmethystConfig.AutoReturnLobby, null, 1);
        AmethystClientOptionItem.CreateToggle("SkipKillAnimation", AmethystConfig.SkipKillAnimation, null, 1);
        AmethystClientOptionItem.CreateCycle(BodyShapeLabel, NextBodyShape, 1);
        AmethystClientOptionItem.CreateToggle("UnlockAllCosmetics", AmethystConfig.UnlockAllCosmetics, null, 1);
        AmethystClientOptionItem.CreateToggle("MuteLobbyMusic", AmethystConfig.MuteLobbyMusic, null, 1);
        AmethystClientOptionItem.CreateToggle("UnlockMatchKickBan", AmethystConfig.UnlockMatchKickBan, null, 1);
        AmethystClientOptionItem.CreateToggle("KickSlowJoiners", AmethystConfig.KickSlowJoiners, null, 1);
        AmethystClientOptionItem.CreateToggle("ShowKeyGuide", AmethystConfig.ShowKeyGuide, null, 1);
        AmethystClientOptionItem.CreateToggle("MiniMap", AmethystConfig.MiniMap, null, 1);
        AmethystClientOptionItem.CreateCycle(FestiveDecorLabel, NextFestiveDecor, 1);

        AmethystClientOptionItem.CreateToggle("PerfProbe", AmethystConfig.PerfProbe, null, 2);
        AmethystClientOptionItem.CreateToggle("ForceAirshipMeetingSound", AmethystConfig.ForceAirshipMeetingSound, null, 2);
        AmethystClientOptionItem.CreateToggle("RejoinGuard", AmethystConfig.RejoinGuardOn, null, 2);
        AmethystClientOptionItem.CreateCycle(ChatFontLabel, NextChatFont, 2);

        AmethystClientOptionItem.CreateNav("\u25C0", () => AmethystClientOptionItem.StepPage(-1), -1.3f);
        AmethystClientOptionItem.CreateNav("\u25B6", () => AmethystClientOptionItem.StepPage(1), 1.3f);
        AmethystClientOptionItem.CreateFooterButton("BanListManage", AmethystBanListPage.Open, -2.10f);
        AmethystClientOptionItem.CreatePageLabel();
    }

    private static readonly string[] CheatActions = { "Warn", "Kick", "Ban", "Null" };

    private static int CheatActionIndex()
    {
        string value = AmethystConfig.RpcGuardAction != null ? AmethystConfig.RpcGuardAction.Value : null;
        if (string.IsNullOrEmpty(value)) return 1;

        for (int i = 0; i < CheatActions.Length; i++)
        {
            if (string.Equals(CheatActions[i], value.Trim(), StringComparison.OrdinalIgnoreCase)) return i;
        }
        return 1;
    }

    private static string CheatActionText()
    {
        int index = CheatActionIndex();
        string key = index == CheatActions.Length - 1 ? "CheatActionOff" : "CheatAction" + CheatActions[index];
        return AmethystText.T("CheatAction") + ": " + AmethystText.T(key);
    }

    private static void NextCheatAction()
    {
        ConfigEntry<string> entry = AmethystConfig.RpcGuardAction;
        if (entry == null) return;

        entry.Value = CheatActions[(CheatActionIndex() + 1) % CheatActions.Length];
    }

    private static string ViolationLimitText()
    {
        ConfigEntry<int> entry = AmethystConfig.CheaterActionThreshold;
        int limit = entry != null ? Mathf.Clamp(entry.Value, 1, 8) : 3;
        return AmethystText.T("ViolationLimit") + ": " + limit;
    }

    private static void NextViolationLimit()
    {
        ConfigEntry<int> entry = AmethystConfig.CheaterActionThreshold;
        if (entry == null) return;

        entry.Value = Mathf.Clamp(entry.Value, 1, 8) % 8 + 1;
    }

    private static readonly string[] LangValues = { "auto", "zh", "en", "ru" };

    private static int LangIndex()
    {
        string value = AmethystConfig.Language != null ? AmethystConfig.Language.Value : null;
        if (string.IsNullOrWhiteSpace(value)) return 0;

        value = value.Trim().ToLowerInvariant();
        if (value.StartsWith("zh")) return 1;

        for (int i = 0; i < LangValues.Length; i++)
        {
            if (LangValues[i] == value) return i;
        }
        return 0;
    }

    private static string LanguageText()
    {
        string name;
        switch (LangIndex())
        {
            case 1: name = "中文"; break;
            case 2: name = "English"; break;
            case 3: name = "Русский"; break;
            default: name = AmethystText.T("LangAuto"); break;
        }

        return AmethystText.T("ModLanguage") + ": " + name;
    }

    private static void NextLanguage()
    {
        int next = (LangIndex() + 1) % LangValues.Length;
        AmethystText.SetLanguage(LangValues[next]);
        AmethystClientOptionsTabPatch.RefreshOwnTabText();
    }

    private static void ApplyFps()
    {
        if (AmethystCompat.OtherFps) return;

        int cap = AmethystConfig.FpsLimit != null ? Mathf.Clamp(AmethystConfig.FpsLimit.Value, 60, 240) : 60;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = cap;
    }

    private static string FpsLabel()
    {
        int value = AmethystConfig.FpsLimit != null ? AmethystConfig.FpsLimit.Value : 60;
        return AmethystText.T("FpsLimit") + ": " + value;
    }

    private static void NextFps()
    {
        ConfigEntry<int> entry = AmethystConfig.FpsLimit;
        if (entry == null) return;

        int index = 0;
        for (int i = 0; i < FpsSteps.Length; i++)
        {
            if (FpsSteps[i] <= entry.Value) index = i;
        }

        index = (index + 1) % FpsSteps.Length;
        entry.Value = FpsSteps[index];

        ApplyFps();
    }

    private static string FestiveDecorLabel()
    {
        int mode = AmethystConfig.FestiveDecor != null ? Mathf.Clamp(AmethystConfig.FestiveDecor.Value, 0, 2) : 0;
        string key = mode == 1 ? "FestiveDecorHalloween" : mode == 2 ? "FestiveDecorAnniversary" : "FestiveDecorVanilla";

        return AmethystText.T("FestiveDecor") + ": " + AmethystText.T(key);
    }

    private static void NextFestiveDecor()
    {
        ConfigEntry<int> entry = AmethystConfig.FestiveDecor;
        if (entry == null) return;

        entry.Value = (Mathf.Clamp(entry.Value, 0, 2) + 1) % 3;
        Amethyst.Patches.AmethystFestiveDecor.ApplyLive();
    }

    private static string ChatFontLabel()
    {
        int font = AmethystConfig.ChatFont != null ? AmethystConfig.ChatFont.Value : 0;
        return AmethystText.T("ChatFont") + ": " + AmethystChatFont.Title(font);
    }

    private static void NextChatFont()
    {
        if (AmethystConfig.ChatFont == null) return;
        AmethystConfig.ChatFont.Value = AmethystChatFont.Next(AmethystConfig.ChatFont.Value);
    }

    private static string BodyShapeLabel()
    {
        int shape = AmethystConfig.BodyShape != null ? AmethystConfig.BodyShape.Value : 0;
        string key = shape == 1 ? "BodyClassic" : shape == 2 ? "BodyHorse" : shape == 3 ? "BodyLong" : "BodyNormal";
        return AmethystText.T("BodyShape") + ": " + AmethystText.T(key);
    }

    private static void NextBodyShape()
    {
        if (AmethystConfig.BodyShape == null) return;
        Amethyst.Patches.AmethystBodyShape.CaptureAll();
        AmethystConfig.BodyShape.Value = (AmethystConfig.BodyShape.Value + 1) % 4;
        Amethyst.Patches.AmethystBodyShape.Apply();
    }

    private static string ColorSnipeLabel()
    {
        int id = AmethystConfig.ColorSnipeId != null ? AmethystConfig.ColorSnipeId.Value : 0;
        string name = AmethystColors.ColoredColorName(id);
        if (string.IsNullOrEmpty(name)) name = id.ToString();
        return AmethystText.T("ColorSnipeId") + ": " + name;
    }

    private static void NextColor()
    {
        ConfigEntry<int> entry = AmethystConfig.ColorSnipeId;
        if (entry == null) return;
        entry.Value = (entry.Value + 1) % ColorCount;
    }

    private static bool IsInGame()
    {
        var all = PlayerControl.AllPlayerControls;
        return all != null && all.Count > 0;
    }

    private static void UpdateTabPositions(OptionsMenuBehaviour instance)
    {
        if (instance == null || instance.Tabs == null) return;

        Vector3 basePos = new Vector3(0f, IsInGame() ? 2.5f : 0f, -1f);
        const float buttonSpacing = 0.6f;
        const float buttonWidth = 1.0f;

        int activeCount = 0;
        foreach (var tabButton in instance.Tabs)
        {
            if (tabButton != null && tabButton.gameObject.activeInHierarchy) activeCount++;
        }

        if (activeCount == 0) return;

        float totalWidth = (activeCount - 1) * buttonSpacing + activeCount * buttonWidth;
        float startX = basePos.x - (totalWidth / 2f) + (buttonWidth / 2f);

        int activeIndex = 0;
        foreach (var tabButton in instance.Tabs)
        {
            if (tabButton == null || !tabButton.gameObject.activeInHierarchy) continue;

            float xPos = startX + activeIndex * (buttonWidth + buttonSpacing);
            tabButton.transform.localPosition = new Vector3(xPos, basePos.y, basePos.z);
            activeIndex++;
        }
    }
}

[HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.SetEnabledColors))]
internal static class AmethystTabRolloverEnabledPatch
{
    private static void Postfix(ButtonRolloverHandler __instance)
    {
        if (!AmethystClientOptionsTabPatch.OwnsRollover(__instance)) return;
        AmethystClientOptionsTabPatch.RefreshOwnTabColor();
    }
}

[HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.SetDisabledColors))]
internal static class AmethystTabRolloverDisabledPatch
{
    private static void Postfix(ButtonRolloverHandler __instance)
    {
        if (!AmethystClientOptionsTabPatch.OwnsRollover(__instance)) return;
        AmethystClientOptionsTabPatch.RefreshOwnTabColor();
    }
}

[HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.ChangeOutColor))]
internal static class AmethystTabRolloverOutColorPatch
{
    private static void Postfix(ButtonRolloverHandler __instance)
    {
        if (!AmethystClientOptionsTabPatch.OwnsRollover(__instance)) return;
        AmethystClientOptionsTabPatch.RefreshOwnTabColor();
    }
}

