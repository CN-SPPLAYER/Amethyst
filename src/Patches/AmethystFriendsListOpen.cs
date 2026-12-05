using System;
using System.Text;
using HarmonyLib;
using Il2CppSystem.Collections;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(FriendsListUI), "Open")]
internal static class AmethystFriendsListOpenPatch
{
    
    private static bool Prefix(FriendsListUI __instance)
    {
        try
        {
            if (__instance == null) return true;
            if (!VanillaWouldThrow()) return true;

            ManualOpen(__instance);
            return false;   
        }
        catch
        {
            return true;
        }
    }

    private static Exception Finalizer(FriendsListUI __instance, Exception __exception)
    {
        if (!(__exception is NullReferenceException)) return __exception;

        try
        {
            if (__instance == null) return __exception;

            ManualOpen(__instance);
            return null;
        }
        catch
        {
            return __exception;
        }
    }

    private static bool VanillaWouldThrow()
    {
        try
        {
            HudManager hud = HudManager.Instance;
            return hud != null && hud.Chat == null;
        }
        catch
        {
            return false;
        }
    }

    private static void ManualOpen(FriendsListUI ui)
    {
        
        DestroyBars<FriendsListBar>(ui);
        DestroyBars<LobbyPlayerBar>(ui);

        try { ui.friendBars = new List<FriendsListBar>(); } catch { }
        try { ui.lobbyBars = new List<LobbyPlayerBar>(); } catch { }
        try { ui.notifBars = new List<FriendsListBar>(); } catch { }
        try { ui.platformFriendBars = new List<FriendsListBar>(); } catch { }

        try { ui.UpdateFriendCodeUI(); } catch { }

        GameObject go = null;
        try
        {
            go = ui.gameObject;
            if (go != null && !go.activeSelf) go.SetActive(true);
        }
        catch { }

        try { if (ui.LobbyPlayersTab != null) ui.LobbyPlayersTab.SetActive(true); } catch { }
        try { if (ui.LobbyPlayersInactiveTab != null) ui.LobbyPlayersInactiveTab.SetActive(false); } catch { }
        try { ui.OpenTab(0); } catch { }

        try
        {
            FriendsListManager mgr = FriendsListManager.Instance;
            if (mgr != null) ui.StartCoroutine(mgr.RefreshFriendsList(null, true));
        }
        catch { }

        try
        {
            ControllerManager cm = ControllerManager.Instance;
            if (cm != null)
            {
                cm.OpenOverlayMenu(go != null ? go.name : string.Empty,
                                   ui.BackButton, ui.DefaultButtonSelected, ui.ControllerSelectable);
            }
        }
        catch { }
    }

    private static void DestroyBars<T>(FriendsListUI ui) where T : Component
    {
        try
        {
            T[] bars = ui.GetComponentsInChildren<T>(true);
            if (bars == null) return;

            for (int i = 0; i < bars.Length; i++)
            {
                try
                {
                    if (bars[i] != null && bars[i].gameObject != null)
                        UnityEngine.Object.Destroy(bars[i].gameObject);
                }
                catch { }
            }
        }
        catch { }
    }
}

[HarmonyPatch(typeof(FriendsListManager), "OpenUi")]
internal static class AmethystFriendsListOpenUiShowPanelPatch
{
    private static void Prefix()
    {
        try { AmethystMainMenuSlide.Hide(); } catch { }
    }
}
