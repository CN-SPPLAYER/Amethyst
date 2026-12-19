using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using AmongUs.Data;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Amethyst;

internal sealed class AmethystCustomLanguage
{
    internal string Name;
    internal string FilePath;
    internal Dictionary<string, string> Strings;
    internal LanguageButton Button;
}

internal static class AmethystLanguageData
{
    private const string ResourcePrefix = "Amethyst.Resources.LanguageData.";
    private const string LastFile = "LastLanguage.dat";
    private const string TranslationFile = "Translation.json";

    private static readonly (string Resource, string Folder)[] Bundled =
    {
        ("mama_simplified", "妈妈版翻译"),
        ("mama_traditional", "媽媽版翻譯"),
        ("wenyan_simplified", "文言文版"),
        ("wenyan_traditional", "文言文版（繁體）")
    };

    private static readonly List<AmethystCustomLanguage> Languages = new List<AmethystCustomLanguage>();
    private static AmethystCustomLanguage _current;
    private static bool _loaded;

    internal static string DataDir => Path.Combine(AmethystPlatform.DataRoot, "Language_Data");

    internal static AmethystCustomLanguage Current => _current;

    internal static bool IsCustom => _current != null;

    internal static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        try
        {
            Directory.CreateDirectory(DataDir);
            InstallBundled();
            LoadFolders();
            LoadSelection();
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[Language] load failed: " + ex.Message);
        }
    }

    private static void InstallBundled()
    {
        Assembly assembly = typeof(AmethystLanguageData).Assembly;

        for (int i = 0; i < Bundled.Length; i++)
        {
            (string resource, string folder) = Bundled[i];
            string target = Path.Combine(DataDir, folder, TranslationFile);
            if (File.Exists(target)) continue;

            string name = ResourcePrefix + resource + ".json";
            try
            {
                using Stream stream = assembly.GetManifestResourceStream(name);
                if (stream == null)
                {
                    AmethystPlugin.Logger?.LogWarning("[Language] missing bundled resource " + name);
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(target));
                using FileStream file = File.Create(target);
                stream.CopyTo(file);
            }
            catch (Exception ex)
            {
                AmethystPlugin.Logger?.LogWarning("[Language] install " + folder + " failed: " + ex.Message);
            }
        }
    }

    private static void LoadFolders()
    {
        Languages.Clear();

        foreach (string directory in Directory.EnumerateDirectories(DataDir))
        {
            string name = new DirectoryInfo(directory).Name;
            if (string.IsNullOrEmpty(name) || name.StartsWith("@", StringComparison.Ordinal)) continue;

            string path = Path.Combine(directory, TranslationFile);
            if (!File.Exists(path)) continue;

            Dictionary<string, string> map = Parse(path);
            if (map == null || map.Count == 0) continue;

            Languages.Add(new AmethystCustomLanguage
            {
                Name = name,
                FilePath = path,
                Strings = map
            });
        }
    }

    private static Dictionary<string, string> Parse(string path)
    {
        try
        {
            string text = File.ReadAllText(path, Encoding.UTF8);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(text);
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[Language] parse " + path + " failed: " + ex.Message);
            return null;
        }
    }

    private static void LoadSelection()
    {
        string path = Path.Combine(DataDir, LastFile);
        if (!File.Exists(path)) return;

        try
        {
            string text = File.ReadAllText(path, Encoding.UTF8).Trim();
            if (text.StartsWith("{", StringComparison.Ordinal))
            {
                using JsonDocument doc = JsonDocument.Parse(text);
                if (doc.RootElement.TryGetProperty("lastLanguage", out JsonElement value))
                    text = value.GetString() ?? string.Empty;
            }

            if (string.IsNullOrEmpty(text)) return;

            AmethystCustomLanguage language = Find(text);
            if (language == null) return;

            _current = language;
            ApplyCurrent(false);
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[Language] read selection failed: " + ex.Message);
        }
    }

    internal static void Select(AmethystCustomLanguage language)
    {
        _current = language;
        SaveSelection();
        ApplyCurrent(true);

        AmethystLanguage.Invalidate();
        AmethystText.RefreshLanguage();
        RefreshUi();
    }

    internal static void Clear()
    {
        if (_current == null) return;
        _current = null;
        SaveSelection();
        AmethystLanguage.Invalidate();
        AmethystText.RefreshLanguage();
    }

    private static void RefreshUi()
    {
        try
        {
            LanguageSetter setter = UnityEngine.Object.FindObjectOfType<LanguageSetter>(true);
            if (setter != null)
            {
                if (setter.AllButtons != null)
                {
                    for (int i = 0; i < setter.AllButtons.Length; i++)
                    {
                        LanguageButton button = setter.AllButtons[i];
                        if (button == null || button.Title == null) continue;
                        bool selected = _current != null && ReferenceEquals(button, _current.Button);
                        button.Title.color = selected ? Color.green : Color.white;
                    }
                }
                if (setter.parentLangButton != null)
                {
                    setter.parentLangButton.text = _current != null ? _current.Name : string.Empty;
                }
            }

            SettingsLanguageMenu menu = UnityEngine.Object.FindObjectOfType<SettingsLanguageMenu>(true);
            if (menu != null && menu.selectedLangText != null && _current != null)
            {
                menu.selectedLangText.text = _current.Name;
            }
        }
        catch
        {
        }
    }

    private static void ApplyCurrent(bool refreshTexts)
    {
        try
        {
            TranslationController controller = TranslationController.Instance;
            if (controller == null) return;

            controller.SetLanguage((SupportedLangs)0);

            if (!refreshTexts) return;

            var texts = controller.ActiveTexts;
            if (texts == null) return;

            for (int i = 0; i < texts.Count; i++)
            {
                try { texts[i].ResetText(); } catch { }
            }
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[Language] apply failed: " + ex.Message);
        }
    }

    private static void SaveSelection()
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(Path.Combine(DataDir, LastFile), _current != null ? _current.Name : string.Empty, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[Language] save selection failed: " + ex.Message);
        }
    }

    internal static AmethystCustomLanguage Find(string name)
    {
        for (int i = 0; i < Languages.Count; i++)
        {
            if (string.Equals(Languages[i].Name, name, StringComparison.Ordinal)) return Languages[i];
        }
        return null;
    }

    internal static string Translate(string id)
    {
        if (_current == null || string.IsNullOrEmpty(id)) return null;
        return _current.Strings.TryGetValue(id, out string value) ? value : null;
    }

    internal static void AttachButtons(LanguageSetter setter)
    {
        EnsureLoaded();
        if (setter == null || setter.AllButtons == null || setter.ButtonPrefab == null) return;

        int count = setter.AllButtons.Length;
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            LanguageButton vanilla = setter.AllButtons[i];
            if (vanilla == null || vanilla.Button == null) continue;

            try
            {
                vanilla.Button.OnClick.AddListener((UnityAction)(() =>
                {
                    if (!IsCustom) return;
                    Clear();
                    setter.SetLanguage(vanilla);
                }));
            }
            catch
            {
            }
        }

        LanguageButton template = setter.AllButtons[count - 1];
        if (template == null) return;

        for (int i = 0; i < Languages.Count; i++)
        {
            AmethystCustomLanguage language = Languages[i];
            if (language.Button != null) continue;

            TranslatedImageSet baseSet = null;
            try { baseSet = TranslationController.Instance.Languages[(SupportedLangs)0]; } catch { }
            if (baseSet == null) continue;

            LanguageButton button = UnityEngine.Object.Instantiate(template, template.transform.parent);
            if (button == null) continue;

            button.Title.text = language.Name;
            button.Language = baseSet;

            button.Button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.Button.OnClick.AddListener((UnityAction)(() =>
            {
                Select(language);
                setter.Close();
            }));

            Vector3 position = new Vector3(
                0f,
                setter.ButtonStart - (float)setter.AllButtons.Length * setter.ButtonHeight,
                -0.5f);
            button.transform.localPosition = position;
            button.gameObject.SetActive(true);

            List<LanguageButton> buttons = new List<LanguageButton>();
            for (int j = 0; j < setter.AllButtons.Length; j++) buttons.Add(setter.AllButtons[j]);
            buttons.Add(button);
            setter.AllButtons = new Il2CppReferenceArray<LanguageButton>(buttons.ToArray());

            language.Button = button;

            try
            {
                button.Title.color = ReferenceEquals(language, _current) ? Color.green : Color.white;
            }
            catch
            {
            }
        }

        try
        {
            setter.ButtonParent.SetBoundsMax(
                (float)setter.AllButtons.Length * setter.ButtonHeight - 2f * setter.ButtonStart - 0.1f,
                0f);
        }
        catch
        {
        }
    }
}
