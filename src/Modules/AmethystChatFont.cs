using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst;

internal static class AmethystChatFont
{
    private static readonly string[] Assets =
    {
        "", "Barlow-Light SDF", "Barlow-Regular SDF", "Barlow-Medium SDF", "Barlow-SemiBold SDF",
        "Barlow-Bold SDF", "Barlow-ExtraBold SDF", "Barlow-Italic SDF", "Barlow-BoldItalic SDF",
        "Brook SDF", "LiberationSans SDF", "NotoSansJP-Regular SDF", "CONSOLA SDF",
        "digital-7 SDF", "OCRAEXT SDF", "VCR SDF",
    };

    private static readonly string[] Titles =
    {
        "Default", "Barlow Light", "Barlow Regular", "Barlow Medium", "Barlow SemiBold",
        "Barlow Bold", "Barlow ExtraBold", "Barlow Italic", "Barlow BoldItalic",
        "Brook", "Liberation Sans", "Noto Sans", "Consolas",
        "Digital-7", "OCR-A", "VCR",
    };

    private static TMP_FontAsset _cached;
    private static int _cachedIndex = -1;
    private static float _nextSearchAt;
    private static bool _loggedMissing;

    internal static int Clamp(int index)
    {
        if (index < 0 || index >= Assets.Length) return 0;
        return index;
    }

    internal static int Next(int index)
    {
        int next = Clamp(index) + 1;
        return next >= Assets.Length ? 0 : next;
    }

    internal static string Title(int index) => Titles[Clamp(index)];

    internal static string AssetName(int index)
    {
        index = Clamp(index);
        return index == 0 ? string.Empty : Assets[index];
    }

    internal static TMP_FontAsset Resolve(int index, TMP_FontAsset reference = null)
    {
        index = Clamp(index);
        TMP_FontAsset root = null;
        try { root = TMP_Settings.defaultFontAsset; } catch (Exception) { }
        if (root == null) return null;
        if (index == 0) return root;
        if (_cachedIndex == index && _cached != null) return _cached;

        string name = AssetName(index);
        if (string.IsNullOrEmpty(name)) return root;
        float now = Time.realtimeSinceStartup;
        if (now < _nextSearchAt) return root;

        TMP_FontAsset found = FindFont(name, reference, root);
        if (found != null)
        {
            _cached = found;
            _cachedIndex = index;
            _nextSearchAt = 0f;
            return found;
        }

        _nextSearchAt = now + 2f;
        if (!_loggedMissing)
        {
            _loggedMissing = true;
            AmethystPlugin.Logger?.LogWarning("[ChatFont] font asset not found: " + name);
        }
        return root;
    }

    private static TMP_FontAsset FindFont(string name, TMP_FontAsset reference, TMP_FontAsset root)
    {
        var seen = new HashSet<int>();
        var queue = new Queue<TMP_FontAsset>();

        void Add(TMP_FontAsset font)
        {
            if (font == null) return;
            int id = font.GetInstanceID();
            if (seen.Add(id)) queue.Enqueue(font);
        }

        void AddList(Il2CppSystem.Collections.Generic.List<TMP_FontAsset> list)
        {
            if (list == null) return;
            for (int i = 0; i < list.Count; i++) Add(list[i]);
        }

        try { if (reference != null) Add(reference); } catch (Exception) { }
        Add(root);
        try { AddList(root.fallbackFontAssetTable); } catch (Exception) { }
        try { AddList(TMP_Settings.fallbackFontAssets); } catch (Exception) { }
        try
        {
            TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (loaded != null)
                for (int i = 0; i < loaded.Length; i++) Add(loaded[i]);
        }
        catch (Exception) { }

        while (queue.Count > 0)
        {
            TMP_FontAsset current = queue.Dequeue();
            try
            {
                if (current.name == name) return current;
                AddList(current.fallbackFontAssetTable);
                AddList(current.fallbackFontAssets);
            }
            catch (Exception) { }
        }
        return null;
    }

    internal static void ApplyBubble(ChatBubble bubble)
    {
        if (bubble == null) return;

        int index = AmethystConfig.ChatFont != null ? AmethystConfig.ChatFont.Value : 0;
        TMP_FontAsset reference = null;
        try { if (bubble.TextArea != null) reference = bubble.TextArea.font; } catch (Exception) { }
        TMP_FontAsset font = Resolve(index, reference);
        if (font == null) return;

        try
        {
            TextMeshPro body = bubble.TextArea;
            if (body != null && body.font != font) body.font = font;
        }
        catch (Exception)
        {
        }
    }

    internal static void ApplyInput(FreeChatInputField field)
    {
        if (field == null) return;

        int index = AmethystConfig.ChatFont != null ? AmethystConfig.ChatFont.Value : 0;
        TMP_FontAsset reference = null;
        try { if (field.textArea != null && field.textArea.outputText != null) reference = field.textArea.outputText.font; } catch (Exception) { }
        TMP_FontAsset font = Resolve(index, reference);
        if (font == null) return;

        try
        {
            TextBoxTMP box = field.textArea;
            if (box == null) return;

            if (box.outputText != null && box.outputText.font != font) box.outputText.font = font;
            if (box.placeholderText != null && box.placeholderText.font != font) box.placeholderText.font = font;
        }
        catch (Exception)
        {
        }
    }

    internal static void ApplyChat(ChatController chat)
    {
        if (chat == null) return;

        try
        {
            ChatBubble[] bubbles = ((Component)chat).GetComponentsInChildren<ChatBubble>(true);
            for (int i = 0; i < bubbles.Length; i++) ApplyBubble(bubbles[i]);
        }
        catch (Exception)
        {
        }
    }
    internal static void RefreshAll()
    {
        _cached = null;
        _cachedIndex = -1;
        _nextSearchAt = 0f;
        _loggedMissing = false;

        ChatController chat = null;
        try { chat = HudManager.Instance != null ? HudManager.Instance.Chat : null; }
        catch (Exception) { chat = null; }

        if (chat == null) return;

        try { ApplyInput(chat.freeChatField); } catch (Exception) { }
        ApplyChat(chat);
    }
}

[HarmonyPatch(typeof(ChatBubble), "SetText")]
internal static class AmethystChatFontTextPatch
{
    private static void Postfix(ChatBubble __instance)
    {
        try { AmethystChatFont.ApplyBubble(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatBubble), "OnEnable")]
internal static class AmethystChatFontEnablePatch
{
    private static void Postfix(ChatBubble __instance)
    {
        try { AmethystChatFont.ApplyBubble(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(FreeChatInputField), "Awake")]
internal static class AmethystChatInputFontPatch
{
    private static void Postfix(FreeChatInputField __instance)
    {
        try { AmethystChatFont.ApplyInput(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatController), "Awake")]
internal static class AmethystChatInputLateFontPatch
{
    private static void Postfix(ChatController __instance)
    {
        try { AmethystChatFont.ApplyInput(__instance != null ? __instance.freeChatField : null); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatBubble), "Reset")]
internal static class AmethystChatFontPoolPatch
{
    private static void Postfix(ChatBubble __instance)
    {
        try { AmethystChatFont.ApplyBubble(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatController), "GetPooledBubble")]
internal static class AmethystChatFontPooledPatch
{
    private static void Postfix(ChatBubble __result)
    {
        try { AmethystChatFont.ApplyBubble(__result); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatController), "AddChatNote")]
internal static class AmethystChatFontNotePatch
{
    private static void Postfix(ChatController __instance)
    {
        try { AmethystChatFont.ApplyChat(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(ChatController), "SetChatBubbleName")]
internal static class AmethystChatFontNamePatch
{
    private static void Postfix(object[] __args)
    {
        try
        {
            if (__args == null || __args.Length == 0) return;
            AmethystChatFont.ApplyBubble(__args[0] as ChatBubble);
        }
        catch { }
    }
}
