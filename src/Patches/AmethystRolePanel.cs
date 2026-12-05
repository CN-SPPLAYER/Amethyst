using System;
using System.Text;
using AmongUs.GameOptions;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Amethyst;

namespace Amethyst.Patches;

internal static partial class AmethystRolePanel
{
    internal const string PanelName = "AmethystRolePanel";

    private static TaskPanelBehaviour _panel;    
    private static TaskPanelBehaviour _source;   
    private static TextMeshPro _tabText;         
    private static string _lastText;             

    private static bool _layoutBound;
    private static Sprite _bgSprite;
    private static Sprite _tabSprite;
    private static Vector3 _lastScale;
    private static Vector3 _lastBgPos;
    private static Vector3 _lastTabPos;
    private static Vector3 _bgExtents;
    private static Vector3 _tabExtents;
    private static int _textSignature = int.MinValue;
    private static int _textLang = int.MinValue;
    private static int _textFrame = -999;
    private const int TextRefreshFrames = 300;

    private const float PosSmoothSpeed = 8f;     

    internal static bool Enabled { get; set; } = true;
    internal static bool ShowDeadRoles { get; set; }
    internal static bool ShowTeamRoles { get; set; }

    internal static bool HasPanel
    {
        get { try { return _panel != null && _panel.gameObject != null; } catch { return false; } }
    }

    internal static void Tick()
    {
        try
        {
            if (!Enabled || !InMatch) { Destroy(); return; }
            if (!IsFreeplayMode() && IsHideAndSeekMode()) { Destroy(); return; }
            Ensure();
            SyncVisibility();
        }
        catch { }
    }

    internal static bool IsPanel(TaskPanelBehaviour panel)
    {
        if (ReferenceEquals(panel, null)) return false;

        TaskPanelBehaviour bound = _panel;
        if (ReferenceEquals(bound, panel)) return true;
        if (bound != null) return false;

        try { return panel.gameObject != null && panel.gameObject.name == PanelName; }
        catch { return false; }
    }

    private static bool InMatch
    {
        get
        {
            try
            {
                AmongUsClient net = AmongUsClient.Instance;
                if (net == null) return false;

                bool freeplay = net.NetworkMode == NetworkModes.FreePlay;
                if (!net.IsGameStarted && !freeplay) return false;
                if (LobbyBehaviour.Instance != null) return false;
                if (ShipStatus.Instance == null) return false;
                if (PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null) return false;
                return true;
            }
            catch { return false; }
        }
    }

    private static int _modeFrame = -999;
    private static bool _hsMode;
    private static bool _taskingMode;
    private static bool _freeplayMode;

    private static void ProbeMode()
    {
        int frame = Time.frameCount;
        if (frame >= _modeFrame && frame - _modeFrame < 10) return;

        _modeFrame = frame;
        _hsMode = ComputeHsMode();
        _taskingMode = ComputeTaskingMode();
        _freeplayMode = ComputeFreeplayMode();
    }

    private static bool IsFreeplayMode()
    {
        ProbeMode();
        return _freeplayMode;
    }

    private static bool ComputeFreeplayMode()
    {
        try
        {
            AmongUsClient net = AmongUsClient.Instance;
            return net != null && net.NetworkMode == NetworkModes.FreePlay;
        }
        catch { return false; }
    }

    private static bool IsHideAndSeekMode()
    {
        ProbeMode();
        return _hsMode;
    }

    private static bool ComputeHsMode()
    {
        try
        {
            var options = GameOptionsManager.Instance?.CurrentGameOptions;
            if (options != null)
                return options.GameMode is GameModes.HideNSeek or GameModes.SeekFools;
            return GameManager.Instance != null && GameManager.Instance.IsHideAndSeek();
        }
        catch { return false; }
    }

    private static void Ensure()
    {
        try
        {
            if (_panel != null) return;

            HudManager hud = HudManager.Instance;
            if (hud == null || hud.TaskStuff == null) return;

            Transform root = hud.TaskStuff.transform;
            if (root == null) return;

            Transform t = root.FindChild("TaskPanel");
            if (t == null) return;

            _source = t.gameObject.GetComponent<TaskPanelBehaviour>();
            if (_source == null) return;

            GameObject clone = UnityEngine.Object.Instantiate(_source.gameObject, _source.transform.parent);
            if (clone == null) return;
            clone.name = PanelName;

            _panel = clone.GetComponent<TaskPanelBehaviour>();
            if (_panel == null)
            {
                UnityEngine.Object.Destroy(clone);
                return;
            }

            if (_source != null && _source.GetComponent<AmethystRolePanelWatcher>() == null)
                _source.gameObject.AddComponent<AmethystRolePanelWatcher>();

            _panel.open = false;
            _panel.timer = 0f;
            BindTabClick(_panel);

            try { DestroyTranslators(_panel.tab != null ? _panel.tab.gameObject : null); } catch { }

            _panel.transform.localPosition = _source.transform.localPosition - new Vector3(0f, 1f, 0f);

            _tabText = null;
            try
            {
                if (_panel.tab != null)
                    _tabText = _panel.tab.gameObject.GetComponentInChildren<TextMeshPro>();
            }
            catch { }
            if (_tabText == null)
            {
                try
                {
                    Transform tab = clone.transform.FindChild("Tab");
                    if (tab != null) _tabText = tab.gameObject.GetComponentInChildren<TextMeshPro>();
                }
                catch { }
            }

            _lastText = null;
            _textSignature = int.MinValue;
            _textLang = int.MinValue;
            _layoutBound = false;
            _bgSprite = null;
            _tabSprite = null;
        }
        catch { }
    }

    private static void DestroyTranslators(GameObject go)
    {
        if (go == null) return;
        try
        {
            foreach (Transform child in go.transform)
                DestroyTranslators(child.gameObject);

            var comps = go.GetComponents<MonoBehaviour>();
            if (comps != null)
            {
                for (int i = 0; i < comps.Length; i++)
                {
                    MonoBehaviour c = comps[i];
                    if (c != null && c.GetType().Name.Contains("Translator"))
                        UnityEngine.Object.Destroy(c);
                }
            }
        }
        catch { }
    }

    internal static void Destroy()
    {
        try
        {
            if (_panel != null && _panel.gameObject != null)
                UnityEngine.Object.Destroy(_panel.gameObject);
        }
        catch { }
        _panel = null;
        _source = null;
        _tabText = null;
        _lastText = null;
        _layoutBound = false;
        _bgSprite = null;
        _tabSprite = null;
        _textSignature = int.MinValue;
        _textLang = int.MinValue;
        _meetingZAdjustedTo = null;
    }

    private const float MeetingOverlayZ = -20f;
    private static TaskPanelBehaviour _meetingZAdjustedTo;

    internal static void ShowDuringMeeting()
    {
        try
        {
            if (IsHideAndSeekMode()) { Destroy(); return; }
            if (_panel == null || _panel.gameObject == null)
            {
                _meetingZAdjustedTo = null;
                return;
            }

            if (!ReferenceEquals(_meetingZAdjustedTo, _panel))
            {
                _meetingZAdjustedTo = _panel;
                try
                {
                    Vector3 openPos = _panel.openPosition;
                    openPos.z = MeetingOverlayZ;
                    _panel.openPosition = openPos;
                }
                catch { }
            }

            if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
        }
        catch { }
    }

    private const float HideNSeekDropPixels = 140f;



    private static void UpdateTargetPositions(TaskPanelBehaviour panel)
    {
        try
        {
            if (panel == null || _source == null) return;

            float y = 0f;
            try { y = _source.taskText.textBounds.size.y + 1f; } catch { }

            bool taskingGm = IsTaskingGameMode();
            float defaultPos = taskingGm ? 2f : 0.6f;
            float drop = DropUnits();

            Vector3 targetClosed = new Vector3(
                _source.closedPosition.x,
                (taskingGm && _source.open ? y + 0.2f : defaultPos) + drop,
                _source.closedPosition.z);

            Vector3 targetOpen = new Vector3(
                _source.openPosition.x,
                (taskingGm && _source.open ? y : defaultPos) + drop,
                _source.openPosition.z);

            float t = 1f - Mathf.Exp(-PosSmoothSpeed * Time.deltaTime);

            panel.closedPosition = Vector3.Lerp(panel.closedPosition, targetClosed, t);
            panel.openPosition = Vector3.Lerp(panel.openPosition, targetOpen, t);
        }
        catch { }
    }

    private static bool IsTaskingGameMode()
    {
        ProbeMode();
        return _taskingMode;
    }

    private static bool ComputeTaskingMode()
    {
        try { if (GameManager.Instance != null && GameManager.Instance.IsHideAndSeek()) return true; } catch { }

        try
        {
            GameOptionsManager gom = GameOptionsManager.Instance;
            if (gom != null && gom.CurrentGameOptions != null)
            {
                GameModes mode = gom.CurrentGameOptions.GameMode;
                return mode is GameModes.Normal or GameModes.NormalFools
                    or GameModes.HideNSeek or GameModes.SeekFools;
            }
        }
        catch { }

        try
        {
            NetworkedPlayerInfo data = PlayerControl.LocalPlayer != null ? PlayerControl.LocalPlayer.Data : null;
            return data != null && data.Tasks != null && data.Tasks.Count > 0;
        }
        catch { return false; }
    }

    internal static void PortUpdate(TaskPanelBehaviour panel)
    {
        try
        {
            if (IsHideAndSeekMode() && !IsFreeplayMode()) { Destroy(); return; }
            if (panel == null || panel.taskText == null || panel.background == null || panel.tab == null) return;

            UpdateTextNow(panel);

            Transform bg = panel.background.transform;

            Sprite bgSprite = panel.background.sprite;
            if (bgSprite == null) return;
            if (!ReferenceEquals(bgSprite, _bgSprite))
            {
                _bgSprite = bgSprite;
                _bgExtents = bgSprite.bounds.extents;
            }

            Sprite tabSprite = panel.tab.sprite;
            if (tabSprite == null) return;
            if (!ReferenceEquals(tabSprite, _tabSprite))
            {
                _tabSprite = tabSprite;
                _tabExtents = tabSprite.bounds.extents;
            }

            Vector3 size = panel.taskText.textBounds.size;
            Vector3 scale = size.x > 0f
                ? new Vector3(size.x + 0.4f, size.y + 0.3f, 1f)
                : Vector3.zero;
            if (!_layoutBound || scale != _lastScale)
            {
                _lastScale = scale;
                bg.localScale = scale;
            }

            Vector3 bgPos = _bgExtents;
            bgPos.y = -bgPos.y;
            bgPos = Mul(bgPos, scale);
            if (!_layoutBound || bgPos != _lastBgPos)
            {
                _lastBgPos = bgPos;
                panel.background.transform.localPosition = bgPos;
            }

            Vector3 tabPos = Mul(_tabExtents, panel.tab.transform.localScale);
            tabPos.y = -tabPos.y;
            tabPos.x += bgPos.x * 2f;
            if (!_layoutBound || tabPos != _lastTabPos)
            {
                _lastTabPos = tabPos;
                panel.tab.transform.localPosition = tabPos;
            }
            _layoutBound = true;

            if (GameManager.Instance == null) return;

            UpdateTargetPositions(panel);

            panel.closedPosition = new Vector3(
                -_bgExtents.x * 2f * scale.x,
                panel.closedPosition.y,
                panel.closedPosition.z);

            panel.timer = panel.open
                ? Mathf.Min(1f, panel.timer + (Time.deltaTime / panel.animationTimeSeconds))
                : Mathf.Max(0f, panel.timer - (Time.deltaTime / panel.animationTimeSeconds));

            Vector3 relativePos = new Vector3(
                Mathf.SmoothStep(panel.closedPosition.x, panel.openPosition.x, panel.timer),
                Mathf.SmoothStep(panel.closedPosition.y, panel.openPosition.y, panel.timer),
                panel.openPosition.z);

            panel.transform.localPosition = AspectPosition.ComputePosition(
                AspectPosition.EdgeAlignments.LeftTop, relativePos);
        }
        catch { }
    }

    internal static void OnTaskPanelVisibility(bool visible)
    {
        try
        {
            if (_panel == null || _panel.gameObject == null) return;
            if (_source == null) return;

            bool show = visible || IsFreeplayMode();
            if (!visible && MapBehaviour.Instance != null && MapBehaviour.Instance.gameObject.activeInHierarchy) show = false;
            if (MeetingHud.Instance != null) show = true;

            if (_panel.gameObject.activeSelf != show) _panel.gameObject.SetActive(show);
        }
        catch { }
    }

    internal static void SyncVisibility()
    {
        if (_source == null) return;
        OnTaskPanelVisibility(_source.gameObject.activeSelf);
    }

    private static void BindTabClick(TaskPanelBehaviour panel)
    {
        try
        {
            if (panel == null || panel.tab == null) return;

            PassiveButton button = panel.tab.GetComponent<PassiveButton>();
            if (button == null) button = panel.tab.GetComponentInParent<PassiveButton>();
            if (button == null) return;

            button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            button.OnClick.AddListener((Action)panel.ToggleOpen);
        }
        catch { }
    }

    private static void UpdateTextNow(TaskPanelBehaviour panel)
    {
        try
        {
            int lang = LangToken();
            if (lang != _textLang)
            {
                _textLang = lang;
                _textSignature = int.MinValue;

                string title = AmethystText.T("RolePanel");
                if (_tabText != null && _tabText.text != title) _tabText.text = title;
            }

            int signature = BuildSignature();
            int frame = Time.frameCount;
            if (signature == _textSignature && frame - _textFrame < TextRefreshFrames) return;
            _textSignature = signature;
            _textFrame = frame;

            string body = Build();
            if (body == _lastText) return;
            _lastText = body;

            panel.SetTaskText(body);
        }
        catch { }
    }







}

[HarmonyPatch(typeof(TaskPanelBehaviour), "Update")]
internal static class AmethystRolePanelUpdatePatch
{
    private static bool Prefix(TaskPanelBehaviour __instance)
    {
        try
        {
            if (!AmethystRolePanel.IsPanel(__instance)) return true;

            AmethystRolePanel.PortUpdate(__instance);
            return false;
        }
        catch { return true; }
    }
}

public sealed class AmethystRolePanelWatcher : MonoBehaviour
{
    public AmethystRolePanelWatcher(IntPtr ptr) : base(ptr) { }

    private void OnEnable() => AmethystRolePanel.OnTaskPanelVisibility(true);

    private void OnDisable() => AmethystRolePanel.OnTaskPanelVisibility(false);
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.ToggleMapVisible))]
internal static class AmethystRolePanelMapPatch
{
    private static void Postfix() => AmethystRolePanel.SyncVisibility();
}

[HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Close))]
internal static class AmethystRolePanelMapClosePatch
{
    private static void Postfix() => AmethystRolePanel.SyncVisibility();
}

[HarmonyPatch(typeof(HudManager), "SetHudActive", typeof(bool))]
internal static class AmethystRolePanelHudPatch
{
    private static void Postfix() => AmethystRolePanel.SyncVisibility();
}

[HarmonyPatch(typeof(HudManager), "SetHudActive", typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool))]
internal static class AmethystRolePanelHudRolePatch
{
    private static void Postfix() => AmethystRolePanel.SyncVisibility();
}
