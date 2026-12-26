using HarmonyLib;
using UnityEngine;

namespace Amethyst.Motion;

[HarmonyPatch]
internal static class MotionPatches
{
    private static void AttachReveal(GameObject target)
    {
        if (target == null) return;
        if (target.GetComponent<MenuReveal>() == null)
            target.AddComponent<MenuReveal>();
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Awake))]
    private static void ChatControllerAwakePostfix(ChatController __instance)
    {
        const float duration = 0.22f;
        __instance.chatAnimationIn = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 3f / duration),
            new Keyframe(duration, 1f, 0f, 0f));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
    private static void ChatBubbleSetTextPostfix(ChatBubble __instance, string chatText)
    {
        if (string.IsNullOrEmpty(chatText) || __instance.NameText == null || !__instance.NameText.isActiveAndEnabled)
            return;

        if (__instance.Player == null)
            return;

        if (AmethystConfig.BetterChat != null && AmethystConfig.BetterChat.Value
            && AmethystConfig.BubbleAnim != null && AmethystConfig.BubbleAnim.Value)
            return;

        var reveal = __instance.GetComponent<BubbleReveal>();
        if (reveal == null)
            reveal = __instance.gameObject.AddComponent<BubbleReveal>();

        reveal.Play(__instance.Player.transform.localPosition.x);
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Open))]
    private static void OptionsMenuBehaviourOpenPrefix(OptionsMenuBehaviour __instance)
    {
        var transition = __instance.GetComponent<TransitionOpen>();
        if (transition != null)
            transition.duration = 0.14f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GenericPopup), nameof(GenericPopup.Show))]
    private static void GenericPopupShowPostfix(GenericPopup __instance)
    {
        AttachReveal(__instance.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.Show))]
    private static void DialogueBoxShowPostfix(DialogueBox __instance)
    {
        AttachReveal(__instance.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(PopupDialog), nameof(PopupDialog.Start))]
    private static void PopupDialogStartPostfix(PopupDialog __instance)
    {
        AttachReveal(__instance.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(WaitForHostPopup), nameof(WaitForHostPopup.Show))]
    private static void WaitForHostPopupShowPostfix(WaitForHostPopup __instance)
    {
        if (__instance.Content != null)
            AttachReveal(__instance.Content);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.SetText))]
    private static void DisconnectPopupSetTextPostfix(DisconnectPopup __instance)
    {
        var transition = __instance.GetComponent<TransitionOpen>();
        if (transition != null)
            transition.duration = 0.18f;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameDiscovery), nameof(GameDiscovery.Start))]
    private static void GameDiscoveryStartPostfix(GameDiscovery __instance)
    {
        AttachReveal(__instance.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(FriendsListUI), nameof(FriendsListUI.Open))]
    private static void FriendsListUIOpenPostfix(FriendsListUI __instance)
    {
        if (!__instance.IsOpen || __instance.FriendCodeText == null)
            return;

        var menu = __instance.FriendCodeText.transform.parent;
        if (menu != null)
            AttachReveal(menu.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LobbyInfoPane), nameof(LobbyInfoPane.Awake))]
    private static void LobbyInfoPaneAwakePostfix(LobbyInfoPane __instance)
    {
        if (__instance.LobbyViewSettingsPane != null)
            AttachReveal(__instance.LobbyViewSettingsPane.gameObject);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start))]
    private static void OptionsMenuBehaviourStartPostfix(OptionsMenuBehaviour __instance)
    {
        if (__instance.Tabs == null)
            return;

        var buttons = new System.Collections.Generic.List<PassiveButton>();
        foreach (var tab in __instance.Tabs)
        {
            if (tab != null && tab.TryGetComponent(out PassiveButton button))
                buttons.Add(button);
        }

        TabSlideIndicator.Attach(buttons);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start))]
    private static void GameSettingMenuStartPostfix(GameSettingMenu __instance)
    {
        TabSlideIndicator.Attach([__instance.GamePresetsButton, __instance.GameSettingsButton, __instance.RoleSettingsButton], vertical: true);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.ChangeTab))]
    private static void GameSettingMenuChangeTabPostfix(GameSettingMenu __instance, int tabNum)
    {
        var root = __instance.GamePresetsButton != null ? __instance.GamePresetsButton.transform.parent : null;
        var tracker = root != null ? root.GetComponent<TabSlideIndicator>() : null;
        if (tracker != null)
            tracker.SelectIndex(tabNum);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
    private static void MainMenuManagerStartPostfix(MainMenuManager __instance)
    {
        if (__instance.createGameScreen != null && __instance.createGameScreen.tabButtons != null)
            TabSlideIndicator.Attach(__instance.createGameScreen.tabButtons);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(FindAGameManager), nameof(FindAGameManager.Start))]
    private static void FindAGameManagerStartPostfix(FindAGameManager __instance)
    {
        if (__instance.filterPopUp != null && __instance.filterPopUp.tabButtons != null)
            TabSlideIndicator.Attach(__instance.filterPopUp.tabButtons);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ServerDropdown), nameof(ServerDropdown.FillServerOptions))]
    private static void ServerDropdownFillServerOptionsPostfix(ServerDropdown __instance)
    {
        if (__instance.background != null)
            DropdownReveal.Attach(__instance.background, __instance.transform);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(LanguageSetter), nameof(LanguageSetter.Start))]
    private static void LanguageSetterStartPostfix(LanguageSetter __instance)
    {
        if (__instance.ButtonParent == null)
            return;

        var bg = __instance.ButtonParent.GetComponent<SpriteRenderer>();
        if (bg != null)
            DropdownReveal.Attach(bg, __instance.ButtonParent.transform);
    }
}
