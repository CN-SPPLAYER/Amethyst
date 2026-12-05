using UnityEngine;

namespace Amethyst
{
    internal static class AmethystFont
    {
        private static readonly string[] Preferred =
        {
            "MiSans",
            "HarmonyOS Sans SC",
            "OPPO Sans",
            "Source Han Sans SC",
            "Noto Sans SC",
            "Noto Sans CJK SC",
            "Microsoft YaHei UI",
            "Microsoft YaHei",
            "\u5FAE\u8F6F\u96C5\u9ED1",
            "Segoe UI",
            "Arial"
        };

        private const int BaseSize = 40;

        private static Font _font;
        private static bool _loaded;

        internal static Font GetFont()
        {
            if (_loaded) return _font;
            _loaded = true;

            try
            {
                _font = Font.CreateDynamicFontFromOSFont(Preferred, BaseSize);
                if (_font == null) return null;

                _font.hideFlags = HideFlags.HideAndDontSave;

                try
                {
                    Material mat = _font.material;
                    if (mat != null && mat.mainTexture != null)
                    {
                        mat.mainTexture.filterMode = FilterMode.Bilinear;
                        mat.mainTexture.anisoLevel = 1;
                    }
                }
                catch { }
            }
            catch
            {
                _font = null;
            }

            return _font;
        }

        internal static bool HasFont => GetFont() != null;

        internal static void ApplyTo(GUIStyle style)
        {
            if (style == null) return;
            Font font = GetFont();
            if (font != null) style.font = font;
        }
    }
}
