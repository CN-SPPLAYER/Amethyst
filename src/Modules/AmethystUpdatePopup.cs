using System;
using TMPro;
using Twitch;
using UnityEngine;

namespace Amethyst;

internal static class AmethystUpdatePopup
{
    private static GenericPopup _popup;
    private static GameObject _primary;
    private static GameObject _secondary;
    private static AmethystUpdater.Phase _phase = AmethystUpdater.Phase.Idle;
    private static float _nextRefresh;

    internal static void Tick()
    {
        AmethystUpdater.Phase state = AmethystUpdater.State;

        bool visible = state == AmethystUpdater.Phase.Found && AmethystUpdater.NeedConfirm
            || state == AmethystUpdater.Phase.Downloading
            || state == AmethystUpdater.Phase.Ready && AmethystUpdater.NeedRestart
            || state == AmethystUpdater.Phase.Failed;

        if (!visible)
        {
            Close();
            return;
        }

        if (_popup == null || _phase != state)
        {
            Build(state);
            return;
        }

        if (state != AmethystUpdater.Phase.Downloading) return;
        if (Time.unscaledTime < _nextRefresh) return;

        _nextRefresh = Time.unscaledTime + 0.25f;
        SetBody(Message(state));
    }

    private static void Build(AmethystUpdater.Phase phase)
    {
        Close();

        try
        {
            TwitchManager manager = TwitchManager.Instance;
            if (manager == null || manager.TwitchPopup == null) return;

            _popup = UnityEngine.Object.Instantiate(manager.TwitchPopup);
            _popup.name = "AmethystUpdatePopup";
            _popup.destroyOnClose = false;

            if (_popup.TextAreaTMP != null)
            {
                RectTransform area = _popup.TextAreaTMP.GetComponent<RectTransform>();
                if (area != null) area.sizeDelta = new Vector2(2.5f, 2f);
            }

            Transform template = _popup.transform.Find("ExitGame");
            if (template != null)
            {
                template.gameObject.SetActive(false);
                _primary = Clone(template, "AmethystUpdatePrimary", -1f);
                _secondary = Clone(template, "AmethystUpdateSecondary", 1f);
            }

            _phase = phase;
            _popup.Show(Message(phase));
            Apply(phase);
        }
        catch (Exception)
        {
            Close();
        }
    }

    private static GameObject Clone(Transform template, string name, float offset)
    {
        GameObject go = UnityEngine.Object.Instantiate(template.gameObject, template.parent);
        go.name = name;
        go.SetActive(true);

        Transform tr = go.transform;
        Vector3 position = tr.localPosition;
        tr.localPosition = new Vector3(position.x + offset, -0.7f, position.z);
        tr.localScale *= 1.2f;

        return go;
    }

    private static void Apply(AmethystUpdater.Phase phase)
    {
        switch (phase)
        {
            case AmethystUpdater.Phase.Found:
                SetButton(_primary, AmethystText.T("UpdateDownloadNow"), OnDownload);
                SetButton(_secondary, AmethystText.T("UpdateLater"), OnLater);
                break;
            case AmethystUpdater.Phase.Ready:
                SetButton(_primary, AmethystText.T("UpdateApplyNow"), OnApply);
                SetButton(_secondary, AmethystText.T("UpdateLater"), OnLater);
                break;
            case AmethystUpdater.Phase.Failed:
                SetButton(_primary, AmethystText.T("Close"), OnDismiss);
                SetButton(_secondary, null, null);
                break;
            default:
                SetButton(_primary, null, null);
                SetButton(_secondary, null, null);
                break;
        }
    }

    private static void SetButton(GameObject root, string label, Action action)
    {
        if (root == null) return;

        bool show = !string.IsNullOrEmpty(label);
        root.SetActive(show);
        if (!show) return;

        TextMeshPro text = root.GetComponentInChildren<TextMeshPro>();
        if (text != null)
        {
            TextTranslatorTMP translator = text.GetComponent<TextTranslatorTMP>();
            if (translator != null) UnityEngine.Object.Destroy(translator);
            text.text = label;
        }

        PassiveButton button = root.GetComponent<PassiveButton>();
        if (button != null)
        {
            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            if (action != null) button.OnClick.AddListener((UnityEngine.Events.UnityAction)action);
        }
    }

    private static string Message(AmethystUpdater.Phase phase)
    {
        switch (phase)
        {
            case AmethystUpdater.Phase.Found:
                return AmethystText.T("UpdateConfirm", AmethystPlugin.PluginVersion, AmethystUpdater.RemoteVersion);
            case AmethystUpdater.Phase.Downloading:
                return AmethystText.T("UpdateDownloading", Mathf.RoundToInt(Mathf.Clamp01(AmethystUpdater.Progress) * 100f));
            case AmethystUpdater.Phase.Ready:
                return AmethystText.T("UpdateReady", AmethystUpdater.RemoteVersion) + "\n" + AmethystText.T("UpdateApplyHint");
            case AmethystUpdater.Phase.Failed:
                return AmethystText.T("UpdateFailedBody", AmethystUpdater.Error ?? string.Empty);
            default:
                return AmethystText.T("UpdateUpToDate", AmethystPlugin.PluginVersion);
        }
    }

    private static void SetBody(string text)
    {
        if (_popup == null || _popup.TextAreaTMP == null) return;
        if (_popup.TextAreaTMP.text != text) _popup.TextAreaTMP.text = text;
    }

    private static void OnDownload()
    {
        AmethystUpdater.NeedConfirm = false;
        Close();
        try { AmethystUpdaterHost.Instance?.BeginDownload(); } catch { }
    }

    private static void OnLater()
    {
        if (AmethystUpdater.State == AmethystUpdater.Phase.Found) AmethystUpdater.NeedConfirm = false;
        else AmethystUpdater.NeedRestart = false;

        Close();
    }

    private static void OnApply()
    {
        AmethystUpdater.BeginReplace();
        Close();
    }

    private static void OnDismiss()
    {
        AmethystUpdater.Reset();
        Close();
    }

    private static void Close()
    {
        if (_popup != null)
        {
            try { _popup.Close(); } catch { }
            try { UnityEngine.Object.Destroy(_popup.gameObject); } catch { }
        }

        _popup = null;
        _primary = null;
        _secondary = null;
        _phase = AmethystUpdater.Phase.Idle;
    }
}
