using System;
using AmongUs.Data;

namespace Amethyst;

internal static class AmethystLanguage
{
    internal const string Auto = "auto";

    private static string _cached = string.Empty;
    private static float _nextDetect;

    internal static string Detect()
    {
        float now = UnityEngine.Time.realtimeSinceStartup;
        if (now < _nextDetect) return _cached;

        _nextDetect = now + 1f;
        _cached = DetectCore();
        return _cached;
    }

    internal static void Invalidate()
    {
        _nextDetect = 0f;
        _cached = string.Empty;
    }

    private static string DetectCore()
    {
        try
        {
            if (AmethystLanguageData.IsCustom) return "zh";
        }
        catch (Exception)
        {
        }

        try
        {
            if (DataManager.Settings != null && DataManager.Settings.Language != null)
                return Map(DataManager.Settings.Language.CurrentLanguage);
        }
        catch { }

        try
        {
            TranslationController tc = TranslationController.Instance;
            if (tc != null && tc.currentLanguage != null)
                return Map(tc.currentLanguage.languageID);
        }
        catch { }

        return string.Empty;
    }

    private static string Map(SupportedLangs lang)
    {
        switch (lang)
        {
            case SupportedLangs.SChinese:
            case SupportedLangs.TChinese:
                return "zh";

            case SupportedLangs.Russian:
                return "ru";

            default:
                return "en";
        }
    }
}
