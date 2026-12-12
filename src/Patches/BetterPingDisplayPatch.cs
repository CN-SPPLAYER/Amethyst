using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.Attributes;
using InnerNet;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystBetterPingState
{
    internal static int CurrentFps = 60;

    private const int TopSortingOrder = 32000;
    private const int PingSnap = 100;
    private const int FpsSnap = 25;
    private const float StepStart = 0.12f;
    private const float StepMin = 0.02f;
    private const float StepGain = 0.75f;

    private static int _frames;
    private static float _accum;
    private static float _pingAt;
    private static int _ping = -1;
    private static string _lastText;

    private static int _shownPing = -1;
    private static int _shownFps = 60;
    private static int _pingDir;
    private static int _fpsDir;
    private static float _pingGap = StepStart;
    private static float _fpsGap = StepStart;
    private static float _pingStepAt;
    private static float _fpsStepAt;

    private static int _lastPing = int.MinValue;
    private static int _lastFps = int.MinValue;
    private static string _lastLang;
    private static int _lastMask = int.MinValue;
    private static string _lastServer;
    private static string _lastHost;
    private static string _lastFpsColor;
    private static int _lastP = int.MinValue;
    private const int GradSteps = 32;
    private const float GradSpeed = 12f;

    private static int Wrap(int i) => (i % GradSteps + GradSteps) % GradSteps;

    private static int _aspectId;
    private static Vector3 _edge;
    private static AspectPosition.EdgeAlignments _alignment;
    private static bool _topRight;
    private static bool _aligned;

    internal static void Tick()
    {
        _frames++;
        _accum += Mathf.Max(Time.deltaTime, 0f);
        if (_accum >= 0.25f)
        {
            CurrentFps = Mathf.Clamp(Mathf.RoundToInt(_frames / Mathf.Max(_accum, 0.0001f)), 1, 999);
            _frames = 0;
            _accum = 0f;
        }
    }

    [HideFromIl2Cpp]
    internal static void Render(PingTracker tracker)
    {
        if (tracker == null || tracker.text == null) return;
        try
        {
            EnsureTopLayer(tracker);

            AspectPosition ap = tracker.GetComponent<AspectPosition>();
            if (ap != null)
            {
                int id = ap.GetInstanceID();
                if (id != _aspectId)
                {
                    _aspectId = id;
                    _edge = ap.DistanceFromEdge;
                    _alignment = ap.Alignment;
                    _aligned = false;
                }

                bool running = false;
                bool inGame = false;
                try
                {
                    AmongUsClient net = AmongUsClient.Instance;
                    running = net != null && (net.IsGameStarted || net.NetworkMode == NetworkModes.FreePlay);
                    inGame = running && !AmethystGameState.MeetingActive()
                        && (LobbyBehaviour.Instance == null || !LobbyBehaviour.Instance.gameObject.activeInHierarchy)
                        && (IntroCutscene.Instance == null || !IntroCutscene.Instance.gameObject.activeInHierarchy);
                }
                catch { }

                Vector3 bottom = _edge;
                try
                {
                    bottom = running ? tracker.gamePos : tracker.lobbyPos;
                    bottom.y = BottomEdge(tracker);
                }
                catch { }

                Vector3 topRight = bottom;
                _topRight = inGame && TryTopRight(out topRight, tracker, ap);

                Vector3 want = _topRight ? topRight : bottom;
                AspectPosition.EdgeAlignments aligned = _topRight ? AspectPosition.EdgeAlignments.RightTop : _alignment;
                if (ap.Alignment != aligned)
                {
                    ap.Alignment = aligned;
                    _aligned = false;
                }

                if (!_aligned || (ap.DistanceFromEdge - want).sqrMagnitude > 1e-6f)
                {
                    ap.DistanceFromEdge = want;
                    ap.AdjustPosition();
                    _aligned = true;
                }
            }

            float now = Time.unscaledTime;

            if (now - _pingAt >= 0.1f)
            {
                _pingAt = now;
                _ping = AmongUsClient.Instance == null ? -1 : ((InnerNetClient)AmongUsClient.Instance).Ping;
            }

            _shownPing = Slide(_shownPing, _ping, PingSnap, ref _pingDir, ref _pingGap, ref _pingStepAt, now);
            int fps = Slide(_shownFps, CurrentFps, FpsSnap, ref _fpsDir, ref _fpsGap, ref _fpsStepAt, now);
            _shownFps = fps;
            int p = (int)(now * GradSpeed);
            TMP_Text target = tracker.text;

            string lang = null;
            try { if (AmethystConfig.Language != null) lang = AmethystConfig.Language.Value; } catch { }

            bool showLatency = On(AmethystConfig.PingShowLatency);
            bool showFps = On(AmethystConfig.PingShowFps);
            bool showServer = On(AmethystConfig.PingShowServer);
            bool showHost = On(AmethystConfig.PingShowHost);

            string host = string.Empty;
            string hostHex = "#9FD3FF";
            if (showHost) TryHost(out host, out hostHex);
            int mask = (showLatency ? 1 : 0) | (showFps ? 2 : 0) | (showServer ? 4 : 0) | (showHost ? 8 : 0);

            string server = showServer ? AmethystServerInfo.RegionName() : string.Empty;

            int cap = Application.targetFrameRate;
            if (cap <= 0) cap = 60;
            string fc = fps < cap * 0.5f ? "FF0000"
                : fps < cap * 0.75f ? "FFFF00"
                : "00A5FF";

            if (_shownPing == _lastPing
                && fps == _lastFps
                && string.Equals(fc, _lastFpsColor)
                && p == _lastP
                && string.Equals(lang, _lastLang)
                && mask == _lastMask
                && string.Equals(server, _lastServer)
                && string.Equals(host, _lastHost)
                && string.Equals(target.text, _lastText))
                return;

            string ping = _shownPing < 0 ? "--" : _shownPing.ToString();
            string pc = _shownPing < 0 ? "9AA7B4"
                : _shownPing < 30 ? "44DFCC"
                : _shownPing < 100 ? "7BC690"
                : _shownPing < 200 ? "F3920E"
                : _shownPing < 400 ? "FF146E"
                : "FF4500";

            string header = "<b>" + Band(
                "Amethyst v" + AmethystPlugin.PluginVersion + " by Spplayer",
                AmethystStyle.Accent, p) + "</b>";

            string latency = showLatency
                ? Band(AmethystText.T("PingLatency") + "：" + ping, ParseColor(pc), p)
                : null;
            string fpsPart = showFps
                ? Band(AmethystText.T("PingFps") + "：" + fps.ToString().PadLeft(3), ParseColor(fc), p)
                : null;
            string serverPart = string.IsNullOrEmpty(server)
                ? null
                : Band(AmethystText.T("PingServer") + "：" + server, ParseColor("FFD740"), p);
            string hostPart = string.IsNullOrEmpty(host)
                ? null
                : Band(AmethystText.T("PingHost") + "：" + host, ParseColor(hostHex), p);

            string text;
            if (_topRight)
            {
                string row1 = Join(latency, fpsPart);
                string row2 = Join(serverPart, hostPart);

                text = "<size=82%>" + header;
                if (!string.IsNullOrEmpty(row1)) text += "\n" + row1;
                if (!string.IsNullOrEmpty(row2)) text += "\n" + row2;
                text += "</size>";
            }
            else
            {
                string info = Join(latency, fpsPart, serverPart, hostPart);
                text = "<size=82%>" + header + (string.IsNullOrEmpty(info) ? string.Empty : "\n" + info) + "</size>";
            }

            _lastPing = _shownPing;
            _lastFps = fps;
            _lastFpsColor = fc;
            _lastP = p;
            _lastLang = lang;
            _lastMask = mask;
            _lastServer = server;
            _lastHost = host;
            if (text == _lastText) return;
            _lastText = text;

            target.richText = true;
            target.enableWordWrapping = false;
            target.alignment = _topRight ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            target.overflowMode = TextOverflowModes.Overflow;
            target.text = text;
        }
        catch { }
    }

    private static bool On(ConfigEntry<bool> entry)
    {
        try { return entry == null || entry.Value; } catch { return false; }
    }

    private static int Slide(int shown, int target, int snap, ref int dir, ref float gap, ref float stepAt, float now)
    {
        if (target < 0) return -1;
        if (shown < 0)
        {
            gap = StepStart;
            dir = 0;
            return target;
        }

        int diff = target - shown;
        if (diff == 0)
        {
            gap = StepStart;
            dir = 0;
            return shown;
        }

        if (Mathf.Abs(diff) >= snap)
        {
            gap = StepStart;
            dir = 0;
            return target;
        }

        int next = diff > 0 ? 1 : -1;
        if (next != dir)
        {
            dir = next;
            gap = StepStart;
            stepAt = now;
        }

        if (now < stepAt) return shown;

        shown += next;
        stepAt = now + gap;
        gap = Mathf.Max(StepMin, gap * StepGain);
        return shown;
    }

    private const string Sep = " <color=#3B4E5C>-</color> ";

    private static string Join(params string[] parts)
    {
        var list = new List<string>(parts.Length);
        for (int i = 0; i < parts.Length; i++)
            if (!string.IsNullOrEmpty(parts[i])) list.Add(parts[i]);

        return string.Join(Sep, list);
    }

    private static string Band(string text, Color baseColor, float p)
    {
        if (string.IsNullOrEmpty(text)) return text;

        Color.RGBToHSV(baseColor, out float h, out float s, out float v);
        s = Mathf.Max(s, 0.72f);
        v = Mathf.Max(v, 0.88f);

        var sb = new System.Text.StringBuilder(text.Length * 24);

        for (int c = 0; c < text.Length; c++)
        {
            int idx = Wrap((int)p - c);
            float t = idx / (float)GradSteps;
            float w = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f);
            float spark = Mathf.Pow(w, 6f);
            float deep = Mathf.Pow(1f - w, 3f);

            float hh = Mathf.Repeat(h + Mathf.Lerp(-0.06f, 0.06f, w), 1f);
            float ss = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(s, 1f, deep * 0.35f), s * 0.5f, spark));
            float vv = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(v, v * 0.78f, deep), 1f, spark));

            sb.Append("<color=#");
            sb.Append(ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(hh, ss, vv)));
            sb.Append('>');
            sb.Append(text[c]);
            sb.Append("</color>");
        }

        return sb.ToString();
    }

    private static Color ParseColor(string hex)
    {
        if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out Color color))
            color = Color.white;

        return color;
    }

    private static void TryHost(out string name, out string hex)
    {
        name = string.Empty;
        hex = "#9FD3FF";

        try
        {
            AmongUsClient net = AmongUsClient.Instance;
            if (net == null) return;

            ClientData host = ((InnerNetClient)net).GetHost();
            if (host == null) return;

            string playerName = host.PlayerName;
            if (string.IsNullOrEmpty(playerName)) return;

            name = playerName;

            int colorId = -1;
            try
            {
                if (host.Character != null && host.Character.Data != null && host.Character.Data.DefaultOutfit != null)
                    colorId = host.Character.Data.DefaultOutfit.ColorId;
            }
            catch { }

            string found = colorId >= 0 ? AmethystColors.Hex(colorId) : null;
            if (!string.IsNullOrEmpty(found)) hex = found;
        }
        catch
        {
            return;
        }
    }

    private static bool TryTopRight(out Vector3 value, PingTracker tracker, AspectPosition ap)
    {
        value = default;

        try
        {
            HudManager hud = HudManager.Instance;
            if (hud == null || hud.SettingsButton == null) return false;

            Camera cam = ap != null && ap.parentCam != null ? ap.parentCam : Camera.main;
            if (cam == null) return false;

            float height = cam.orthographicSize;
            float width = height * cam.aspect;
            if (height <= 0.01f || width <= 0.01f) return false;

            Vector3 settings = hud.SettingsButton.transform.localPosition;
            float gap = 1.58f;

            if (AmethystTopRightButtonGroup.TryGetLeftEdge(out float leftWorld))
            {
                float settingsWorld = hud.SettingsButton.transform.position.x;
                float span = settingsWorld - leftWorld;
                if (span > 0.1f) gap = span + 0.4f;
            }

            value = new Vector3(width - (settings.x - gap), height - settings.y - RectHalf(tracker), _edge.z);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static float RectHalf(PingTracker tracker)
    {
        try
        {
            TMP_Text text = tracker != null ? tracker.text : null;
            if (text == null) return 0f;

            return Mathf.Max(0f, text.rectTransform.sizeDelta.y * text.transform.localScale.y * 0.5f);
        }
        catch
        {
            return 0f;
        }
    }

    private static float BottomEdge(PingTracker tracker)
    {
        try
        {
            TMP_Text text = tracker != null ? tracker.text : null;
            if (text == null) return tracker != null ? tracker.gamePos.y : 0f;

            float inkHalf = Mathf.Max(0f, text.textBounds.size.y * text.transform.localScale.y * 0.5f);
            return RectHalf(tracker) + inkHalf + 0.015f;
        }
        catch
        {
            return tracker != null ? tracker.gamePos.y : 0f;
        }
    }

    private static void EnsureTopLayer(PingTracker tracker)
    {
        try
        {
            Canvas c = tracker.GetComponent<Canvas>();
            if (c == null) c = tracker.gameObject.AddComponent<Canvas>();

            if (!c.overrideSorting) c.overrideSorting = true;
            if (c.sortingOrder != TopSortingOrder) c.sortingOrder = TopSortingOrder;
        }
        catch { }
    }
}

[HarmonyPatch(typeof(PingTracker), "Update")]
internal static class AmethystBetterPingTrackerPatch
{
    public static bool Prefix(PingTracker __instance)
    {
        if (AmethystCompat.OtherPing) return true;   
        if (!AmethystConfig.BetterPingDisplay.Value) return true;
        AmethystBetterPingState.Render(__instance);
        return false;
    }
}
