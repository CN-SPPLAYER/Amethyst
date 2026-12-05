using HarmonyLib;
using TMPro;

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

    internal static string Wrap(string text, int index)
    {
        index = Clamp(index);
        if (index == 0 || string.IsNullOrEmpty(text)) return text;

        string asset = Assets[index];
        if (string.IsNullOrEmpty(asset)) return text;

        return "<font=\"" + asset + "\">" + text + "</font>";
    }

    internal static string AssetName(int index)
    {
        index = Clamp(index);
        return index == 0 ? string.Empty : Assets[index];
    }
}

[HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetText))]
internal static class AmethystChatFontPatch
{
    private static void Prefix(ref string chatText)
    {
        try
        {
            int font = AmethystConfig.ChatFont != null ? AmethystConfig.ChatFont.Value : 0;
            chatText = AmethystChatFont.Wrap(chatText, font);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.Update))]
internal static class AmethystChatInputFontPatch
{
    private static void Postfix(TextBoxTMP __instance)
    {
        try
        {
            if (__instance == null) return;
            if (__instance.GetComponentInParent<FreeChatInputField>() == null) return;

            int index = AmethystConfig.ChatFont != null ? AmethystConfig.ChatFont.Value : 0;
            string name = AmethystChatFont.AssetName(index);

            TMP_FontAsset font = string.IsNullOrEmpty(name)
                ? TMP_Settings.defaultFontAsset
                : FindFont(name, __instance.outputText);

            if (font == null) return;

            if (__instance.outputText != null && __instance.outputText.font != font)
                __instance.outputText.font = font;

            if (__instance.placeholderText != null && __instance.placeholderText.font != font)
                __instance.placeholderText.font = font;
        }
        catch { }
    }

    private static TMP_FontAsset FindFont(string name, TMP_Text reference)
    {
        TMP_FontAsset root = reference != null ? reference.font : null;
        if (root == null) root = TMP_Settings.defaultFontAsset;
        if (root == null) return null;

        if (root.name == name) return root;

        var list = root.fallbackFontAssetTable;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].name == name) return list[i];
        }

        return null;
    }
}
