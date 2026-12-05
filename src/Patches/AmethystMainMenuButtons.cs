using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystMainMenuButtons
{
    private static PassiveButton Template;
    private static PassiveButton GitHubButton;
    private static PassiveButton QQGroupButton;
    private static PassiveButton ReportButton;
    private static PassiveButton UpdateButton;

    private const string GitHubUrl = "https://github.com/CN-SPPLAYER/Amethyst";
    private const string ReportUrl = "https://api2.elauk.top/acban/submit";
    private const string QQGroupNumber = "1031096791";

    private const float RowY = -1.3f;
    private const float ButtonSpacing = 1.8f;
    private const float GitHubX = -2.3f;
    private const float QQGroupX = -0.5f;
    private const float ReportX = QQGroupX + ButtonSpacing;
    private const float UpdateX = ReportX + ButtonSpacing;

    internal static bool ShowUpdateButton => !AmethystPlatform.IsAndroid;

    [HarmonyPatch(typeof(MainMenuManager), "Start")]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.VeryHigh)]
    private static void Start_Postfix(MainMenuManager __instance)
    {
        if (!Template) Template = __instance.quitButton;
        if (!Template) return;

        if (!GitHubButton || !GitHubButton.gameObject)
        {
            GitHubButton = CreateButton(
                "GitHubButton",
                new Vector3(GitHubX, RowY, 1f),
                new Color32(153, 153, 153, 255),
                new Color32(209, 209, 209, 255),
                () => OpenLink(GitHubUrl, "GitHub"),
                AmethystText.T("GitHub"));
        }
        if (GitHubButton != null) UpdateLabel(GitHubButton, AmethystText.T("GitHub"));

        if (!QQGroupButton || !QQGroupButton.gameObject)
        {
            QQGroupButton = CreateButton(
                "QQGroupButton",
                new Vector3(QQGroupX, RowY, 1f),
                new Color32(88, 101, 242, 255),
                new Color32(148, 161, 255, 255),
                () =>
                {
                    bool copied = TryCopy(QQGroupNumber);
                    AmethystToast.Push(AmethystText.T("QQGroup"),
                        copied ? QQGroupNumber + " (" + AmethystText.T("CopiedToClipboard") + ")" : QQGroupNumber,
                        3f, copied ? AmethystNotifyKind.Info : AmethystNotifyKind.Warning);
                },
                AmethystText.T("QQGroup"));
        }
        if (QQGroupButton != null) UpdateLabel(QQGroupButton, AmethystText.T("QQGroup"));

        if (!ReportButton || !ReportButton.gameObject)
        {
            ReportButton = CreateButton(
                "ReportButton",
                new Vector3(ReportX, RowY, 1f),
                new Color32(196, 60, 60, 255),
                new Color32(240, 110, 110, 255),
                () => OpenLink(ReportUrl, AmethystText.T("ReportCheater")),
                AmethystText.T("ReportCheater"));
            EnableAutoShrink(ReportButton);
        }
        if (ReportButton != null) UpdateLabel(ReportButton, AmethystText.T("ReportCheater"));

        if (ShowUpdateButton && (!UpdateButton || !UpdateButton.gameObject))
        {
            UpdateButton = CreateButton(
                "UpdateButton",
                new Vector3(UpdateX, RowY, 1f),
                new Color32(255, 215, 64, 255),
                new Color32(255, 229, 120, 255),
                OnUpdateClicked,
                AmethystText.T("UpdateMod"));
            EnableAutoShrink(UpdateButton);
            ApplyUpdateTextColor(UpdateButton);
        }
        UpdateUpdateLabel();

        TickLive();
    }

    internal static void TickLive()
    {
        try
        {
            if (GitHubButton != null && GitHubButton.gameObject != null)
                GitHubButton.gameObject.SetActive(true);
            if (QQGroupButton != null && QQGroupButton.gameObject != null)
                QQGroupButton.gameObject.SetActive(true);
            if (ReportButton != null && ReportButton.gameObject != null)
                ReportButton.gameObject.SetActive(true);
            if (UpdateButton != null && UpdateButton.gameObject != null)
                UpdateButton.gameObject.SetActive(ShowUpdateButton && AmethystUpdater.UpdateAvailable);

            UpdateUpdateLabel();
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void OnUpdateClicked()
    {
        try
        {
            if (AmethystUpdater.Busy)
            {
                AmethystToast.Push(AmethystText.T("CheckUpdate"),
                    AmethystText.T("UpdateBusy"), 3f, AmethystNotifyKind.Info);
                return;
            }

            AmethystUpdaterHost host = AmethystUpdaterHost.Instance;
            if (host == null) return;

            if (AmethystUpdater.State == AmethystUpdater.Phase.Found
                && !string.IsNullOrEmpty(AmethystUpdater.DownloadUrl))
            {
                host.BeginDownload();
                return;
            }

            AmethystUpdater.SilentCheck = false;
            host.BeginCheck();
            AmethystToast.Push(AmethystText.T("CheckUpdate"),
                AmethystText.T("UpdateChecking"), 2.5f, AmethystNotifyKind.Info);
        }
        catch (Exception)
        {
            return;
        }
    }

    private static void UpdateUpdateLabel()
    {
        if (UpdateButton == null || UpdateButton.gameObject == null) return;

        UpdateLabel(UpdateButton, AmethystText.T("UpdateMod"));
    }

    private static void ApplyUpdateTextColor(PassiveButton button)
    {
        if (button == null) return;

        Color32 color = new Color32(255, 255, 255, 255);
        var text = button.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TMP_Text>();

        if (text != null)
        {
            text.color = color;
            text.outlineColor = new Color32(48, 38, 8, 255);
            text.outlineWidth = 0.12f;
        }

        button.inactiveTextColor = color;
        button.activeTextColor = color;
        button.selectedTextColor = color;
    }

    private static void OpenLink(string url, string title)
    {
        bool copied = TryCopy(url);
        bool opened = TryOpen(url);
        string detail = copied ? AmethystText.T("CopiedToClipboard") : url;

        AmethystToast.Push(title, detail, 3f,
            copied || opened ? AmethystNotifyKind.Info : AmethystNotifyKind.Warning);
    }

    private static bool TryCopy(string value)
    {
        try
        {
            GUIUtility.systemCopyBuffer = value;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool TryOpen(string url)
    {
        try
        {
            Application.OpenURL(url);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void EnableAutoShrink(PassiveButton button, float min = 1.5f, float max = 3.5f)
    {
        var text = button?.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TMP_Text>();
        if (text == null) return;
        text.fontSizeMax = max;
        text.fontSizeMin = min;
        text.enableAutoSizing = true;
    }

    private static void UpdateLabel(PassiveButton button, string label)
    {
        var buttonText = button?.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TMP_Text>();
        if (buttonText != null && buttonText.text != label) buttonText.text = label;
    }

    private static PassiveButton CreateButton(string name, Vector3 localPosition, Color32 normalColor, Color32 hoverColor, Action action, string label)
    {
        PassiveButton button = UnityEngine.Object.Instantiate(Template, Template.transform.parent);
        button.name = name;

        var aspect = button.GetComponent<AspectPosition>();
        if (aspect != null) UnityEngine.Object.Destroy(aspect);
        button.transform.localPosition = localPosition;

        button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        button.OnClick.AddListener((UnityEngine.Events.UnityAction)action);

        var buttonText = button.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TMP_Text>();
        if (buttonText != null)
        {
            var translator = buttonText.GetComponent<TextTranslatorTMP>();
            if (translator != null) UnityEngine.Object.Destroy(translator);

            buttonText.fontSize = buttonText.fontSizeMax = buttonText.fontSizeMin = 3.5f;
            buttonText.enableWordWrapping = false;
            buttonText.text = label;

            Transform container = buttonText.transform.parent;
            if (container != null)
            {
                var aspectContainer = container.GetComponent<AspectPosition>();
                if (aspectContainer != null) UnityEngine.Object.Destroy(aspectContainer);
                Vector3 cPos = container.localPosition;
                container.localPosition = new Vector3(0f, cPos.y, cPos.z);
            }

            var aspectText = buttonText.GetComponent<AspectPosition>();
            if (aspectText != null) UnityEngine.Object.Destroy(aspectText);
            Vector3 tPos = buttonText.transform.localPosition;
            buttonText.transform.localPosition = new Vector3(0f, tPos.y, tPos.z);
            buttonText.horizontalAlignment = HorizontalAlignmentOptions.Center;
        }

        var normalSprite = button.inactiveSprites?.GetComponent<SpriteRenderer>();
        var hoverSprite = button.activeSprites?.GetComponent<SpriteRenderer>();
        if (normalSprite != null) normalSprite.color = normalColor;
        if (hoverSprite != null) hoverSprite.color = hoverColor;

        var collider = button.GetComponent<BoxCollider2D>();
        if (collider != null) collider.offset = Vector2.zero;

        return button;
    }
}
