using System;
using AmongUs.Data;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Amethyst;

[HarmonyPatch]
internal static class AmethystLanguagePatches
{
    [HarmonyPatch(typeof(TranslationController), "GetString", new Type[]
    {
        typeof(string),
        typeof(string),
        typeof(Il2CppReferenceArray<Il2CppSystem.Object>)
    })]
    [HarmonyPrefix]
    private static bool GetStringPrefix(
        TranslationController __instance,
        string id,
        string defaultStr,
        Il2CppReferenceArray<Il2CppSystem.Object> parts,
        ref string __result)
    {
        if (!AmethystLanguageData.IsCustom) return true;

        string value = AmethystLanguageData.Translate(id);
        if (value == null) return true;

        __result = Format(value, parts);
        if (string.IsNullOrWhiteSpace(__result)) __result = defaultStr;
        return false;
    }

    private static string Format(string text, Il2CppReferenceArray<Il2CppSystem.Object> parts)
    {
        if (parts == null || parts.Length == 0) return text;

        try
        {
            return Il2CppSystem.String.Format(text, parts);
        }
        catch (Exception)
        {
            return text;
        }
    }

    [HarmonyPatch(typeof(TranslationController), "Initialize")]
    [HarmonyPostfix]
    private static void InitializePostfix()
    {
        AmethystLanguageData.EnsureLoaded();
    }

    [HarmonyPatch(typeof(LanguageSetter), "Start")]
    [HarmonyPostfix]
    private static void LanguageSetterStartPostfix(LanguageSetter __instance)
    {
        AmethystLanguageData.AttachButtons(__instance);
    }

    [HarmonyPatch(typeof(LanguageSetter), "SetLanguage")]
    [HarmonyPrefix]
    private static bool LanguageSetterSetLanguagePrefix()
    {
        return !AmethystLanguageData.IsCustom;
    }

    [HarmonyPatch(typeof(SettingsLanguageMenu), "Awake")]
    [HarmonyPostfix]
    private static void SettingsLanguageMenuAwakePostfix(SettingsLanguageMenu __instance)
    {
        if (!AmethystLanguageData.IsCustom) return;

        try
        {
            if (__instance.selectedLangText != null)
                __instance.selectedLangText.text = AmethystLanguageData.Current.Name;
        }
        catch (Exception)
        {
        }
    }

    [HarmonyPatch(typeof(MainMenuManager), "LateUpdate")]
    [HarmonyPostfix]
    private static void MainMenuLateUpdatePostfix()
    {
        if (!AmethystLanguageData.IsCustom) return;

        try
        {
            LanguageSetter setter = UnityEngine.Object.FindObjectOfType<LanguageSetter>(true);
            if (setter != null && setter.parentLangButton != null)
                setter.parentLangButton.text = AmethystLanguageData.Current.Name;
        }
        catch (Exception)
        {
        }
    }
}
