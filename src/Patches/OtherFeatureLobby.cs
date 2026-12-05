using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using AmongUs.Data;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

namespace Amethyst.Patches;



[HarmonyPatch]
internal static class AmethystForceShowStartPatches
{
    private static PassiveButton _cancelButton;
    private static GameStartManager _owner;

    private static void EnsureCancelButton(GameStartManager gs)
    {
        if (_cancelButton != null && _owner == gs) return;
        if (gs == null || gs.StartButton == null) return;
        try
        {
            _cancelButton = UnityEngine.Object.Instantiate(gs.StartButton, gs.transform);
            _cancelButton.name = "AmethystForceShowStartCancel";
            _cancelButton.gameObject.SetActive(false);

            TextMeshPro label = _cancelButton.GetComponentInChildren<TextMeshPro>();
            if (label != null)
            {
                DestroyTranslators(label.gameObject);
                label.text = string.Empty;
            }

            SpriteRenderer inactive = _cancelButton.inactiveSprites.GetComponent<SpriteRenderer>();
            SpriteRenderer active = _cancelButton.activeSprites.GetComponent<SpriteRenderer>();
            if (inactive != null) inactive.color = new Color(0.8f, 0f, 0f, 1f);
            if (active != null) active.color = Color.red;
            Transform shine = _cancelButton.inactiveSprites.transform.Find("Shine");
            if (shine != null) shine.gameObject.SetActive(false);

            _cancelButton.activeTextColor = _cancelButton.inactiveTextColor = Color.white;
            _cancelButton.OnClick = new Button.ButtonClickedEvent();
            _cancelButton.OnClick.AddListener((Action)gs.ResetStartState);
            _owner = gs;
        }
        catch { }
    }

    private static void DestroyTranslators(GameObject go)
    {
        if (go == null) return;
        foreach (Transform child in go.transform)
            DestroyTranslators(child.gameObject);
        var comps = go.GetComponents<MonoBehaviour>();
        foreach (var c in comps)
        {
            if (c != null && c.GetType().Name.Contains("Translator"))
                UnityEngine.Object.Destroy(c);
        }
    }

    [HarmonyPatch(typeof(GameStartManager), "Start")]
    [HarmonyPostfix]
    private static void StartPostfix(GameStartManager __instance)
    {
        
        EnsureCancelButton(__instance);
        
        try { ApplyLobbyPaneScale(__instance); } catch { }
    }

    private static void ApplyStartButtonLayout(PassiveButton btn, GameStartManager gs)
    {
        
    }

    private const float GameStartBlockLocalY = -2.61f;
    private static GameStartManager _gsbOwner;
    private static Transform _gsbRoot;

    private static void ApplyGameStartBlockLayout(GameStartManager gs)
    {
        if (gs == null) return;
        if (_gsbOwner != gs || _gsbRoot == null)
        {
            _gsbOwner = gs;
            _gsbRoot = gs.transform;
            if (_gsbRoot == null) return;
        }

        Vector3 lp = _gsbRoot.localPosition;
        if (Mathf.Abs(lp.y - GameStartBlockLocalY) > 0.001f)
        {
            lp.y = GameStartBlockLocalY;
            _gsbRoot.localPosition = lp;
        }
    }

    private static void ApplyLocalLabelLayout(GameStartManager gs)
    {
        
    }

    private const float PaneScale = 0.775f;
    private const float PaneShiftLeftX = 0.02f;   

    private static LobbyInfoPane _paneLip;
    private static Transform _paneTransform;
    private static AspectPosition _paneAspect;
    private static SpriteRenderer _paneBg;
    private static Color _paneOrigBgColor = Color.white;
    private static Vector3 _paneOrigScale = Vector3.one;
    private static float _paneOrigEdgeX = float.NaN;
    private static float _paneAlignDelta;
    private static bool _paneApplied;
    private static readonly List<Behaviour> _paneDisabled = new List<Behaviour>();

    private static void ApplyLobbyPaneScale(GameStartManager gs)
    {
        LobbyInfoPane lip = null;
        try { if (gs != null) lip = gs.LobbyInfoPane; } catch { }
        if (lip == null) { try { lip = LobbyInfoPane.Instance; } catch { } }
        ApplyLobbyPaneScale(lip);
    }

    internal static void ApplyLobbyPaneScale(LobbyInfoPane lip)
    {
        bool on = true;

        if (lip == null) return;

        if (_paneLip != null && _paneLip != lip)
        {
            RestoreLobbyPane();
        }

        if (_paneLip != lip)
        {
            _paneLip = lip;
            _paneApplied = false;
            _paneAlignDelta = 0f;
            _paneTransform = lip.transform;
            _paneOrigScale = _paneTransform.localScale;
            _paneAspect = lip.GetComponent<AspectPosition>();
            if (_paneAspect != null) _paneOrigEdgeX = _paneAspect.DistanceFromEdge.x;
            _paneBg = lip.InfoPaneBackground;
            if (_paneBg != null) _paneOrigBgColor = _paneBg.color;

        }

        if (on)
        {
            
            if (!_paneApplied)
            {
                _paneApplied = true;
                _paneDisabled.Clear();
                foreach (var ap in lip.GetComponentsInChildren<AspectPosition>(true))
                {
                    if (ap == null || !ap.enabled) continue;
                    if (ap.gameObject == lip.gameObject) continue; 
                    ap.enabled = false;
                    _paneDisabled.Add(ap);
                }
                foreach (var asz in lip.GetComponentsInChildren<AspectSize>(true))
                {
                    if (asz == null || !asz.enabled) continue;
                    if (asz.gameObject == lip.gameObject) continue;
                    asz.enabled = false;
                    _paneDisabled.Add(asz);
                }
            }

            if (_paneTransform == null) _paneTransform = lip.transform;
            if (_paneAspect == null) _paneAspect = lip.GetComponent<AspectPosition>();

            var wantScale = _paneOrigScale * PaneScale;
            if ((_paneTransform.localScale - wantScale).sqrMagnitude > 1e-6f)
                _paneTransform.localScale = wantScale;

            Transform aspect = _paneTransform != null ? _paneTransform.Find("AspectSize") : null;
            if (aspect != null)
            {
                Transform bgTransform = aspect.Find("Background");
                if (bgTransform != null)
                {
                    SpriteRenderer bgRenderer = bgTransform.GetComponent<SpriteRenderer>();
                    if (bgRenderer != null)
                    {
                        Color bg = new Color(1f, 1f, 1f, 0.4f);
                        if (bgRenderer.color != bg) bgRenderer.color = bg;
                    }
                }
            }

            var paneAp = _paneAspect;
            if (paneAp != null && !float.IsNaN(_paneOrigEdgeX))
            {
                float wantX = _paneOrigEdgeX + PaneShiftLeftX + _paneAlignDelta;
                if (Mathf.Abs(paneAp.DistanceFromEdge.x - wantX) > 0.002f)
                {
                    var v = paneAp.DistanceFromEdge;
                    v.x = wantX;
                    paneAp.DistanceFromEdge = v;
                    paneAp.AdjustPosition();
                }

                if (AmethystTopRightButtonGroup.TryGetRightEdge(out float groupRight))
                {
                    float paneRight = PaneRightEdge(lip);
                    if (!float.IsNaN(paneRight))
                    {
                        float delta = paneRight - groupRight;
                        if (Mathf.Abs(delta) > 0.003f)
                        {
                            _paneAlignDelta += delta;
                            var v2 = paneAp.DistanceFromEdge;
                            v2.x += delta;
                            paneAp.DistanceFromEdge = v2;
                            paneAp.AdjustPosition();
                        }
                    }
                }
            }
        }
        else if (_paneApplied)
        {
            RestoreLobbyPane();
        }
    }

    private static float PaneRightEdge(LobbyInfoPane lip)
    {
        try
        {
            var background = lip.InfoPaneBackground;
            if (background != null && background.sprite != null) return background.bounds.max.x;
            float max = float.NaN;
            var all = lip.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < all.Length; i++)
            {
                var renderer = all[i];
                if (renderer == null || renderer.sprite == null || !renderer.enabled) continue;
                float right = renderer.bounds.max.x;
                if (float.IsNaN(max) || right > max) max = right;
            }
            return max;
        }
        catch { return float.NaN; }
    }

    private static void RestoreLobbyPane()
    {
        if (_paneLip == null) return;
        try
        {
            _paneLip.transform.localScale = _paneOrigScale;

            if (_paneBg != null) _paneBg.color = _paneOrigBgColor;

            var ap = _paneLip.GetComponent<AspectPosition>();
            if (ap != null && !float.IsNaN(_paneOrigEdgeX))
            {
                var v = ap.DistanceFromEdge;
                v.x = _paneOrigEdgeX;
                ap.DistanceFromEdge = v;
                ap.AdjustPosition();
            }

            for (int i = 0; i < _paneDisabled.Count; i++)
                if (_paneDisabled[i] != null) _paneDisabled[i].enabled = true;
            _paneDisabled.Clear();
            _paneApplied = false;
            _paneAlignDelta = 0f;
        }
        catch { }
    }

    private static string GetGameString(StringNames name)
    {
        try
        {
            if (TranslationController.Instance != null)
                return TranslationController.Instance.GetString(name);
        }
        catch { }
        return string.Empty;
    }

    [HarmonyPatch(typeof(GameStartManager), "Update")]
    [HarmonyPrefix]
    private static void StartManagerUpdatePrefix(GameStartManager __instance)
    {
        if (__instance == null) return;
        try
        {
            if (__instance.MinPlayers != 1) __instance.MinPlayers = 1;
        }
        catch { }
    }

    private static GameStartManager _uiOwner;
    private static PassiveButton _uiStartButton;
    private static GameObject _uiStartButtonObject;
    private static GameObject _uiStartTextParent;
    private static TextMeshPro _uiButtonText;
    private static string _uiLabel;
    private static string _uiText;
    private static int _uiTextKey = int.MinValue;

    [HarmonyPatch(typeof(GameStartManager), "Update")]
    [HarmonyPostfix]
    private static void StartManagerUpdatePostfix(GameStartManager __instance)
    {
        if (__instance == null) return;
        try
        {
            
            try { ApplyLobbyPaneScale(__instance); } catch { }

            try { ApplyGameStartBlockLayout(__instance); } catch { }

            if (_uiOwner != __instance)
            {
                _uiOwner = __instance;
                _uiStartButton = null;
                _uiStartButtonObject = null;
                _uiStartTextParent = null;
                _uiButtonText = null;
                _uiLabel = null;
                _uiText = null;
                _uiTextKey = int.MinValue;
            }

            if (_uiStartButton == null) _uiStartButton = __instance.StartButton;
            if (_uiStartButtonObject == null && _uiStartButton != null) _uiStartButtonObject = _uiStartButton.gameObject;
            if (_uiStartTextParent == null) _uiStartTextParent = __instance.GameStartTextParent;

            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost)
            {
                if (_uiStartButtonObject != null && _uiStartButtonObject.activeSelf)
                    _uiStartButtonObject.SetActive(false);
                return;
            }

            if (_uiStartTextParent != null && _uiStartTextParent.activeSelf)
                _uiStartTextParent.SetActive(false);
            if (_uiStartButtonObject != null && !_uiStartButtonObject.activeSelf)
                _uiStartButtonObject.SetActive(true);

            if (_uiButtonText == null && _uiStartButton != null) _uiButtonText = _uiStartButton.buttonText;
            if (_uiButtonText != null)
            {
                bool counting = __instance.startState == GameStartManager.StartingStates.Countdown;
                int key = counting ? (int)__instance.countDownTimer : int.MinValue;
                string label = counting ? GetGameString(StringNames.Cancel) : GetGameString(StringNames.StartLabel);
                if (label != _uiLabel || key != _uiTextKey || _uiText == null)
                {
                    _uiLabel = label;
                    _uiTextKey = key;
                    _uiText = counting ? string.Format("{0}: {1}", label, key + 1) : label;
                }
                if (_uiButtonText.text != _uiText) _uiButtonText.text = _uiText;
            }

            ApplyStartButtonLayout(__instance.StartButton, __instance);
            ApplyLocalLabelLayout(__instance);
        }
        catch { }
    }

    [HarmonyPatch(typeof(GameStartManager), "BeginGame")]
    [HarmonyPrefix]
    private static bool StartManagerBeginGamePrefix(GameStartManager __instance)
    {
        if (__instance == null) return true;
        
        if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return true;
        if (__instance.startState != GameStartManager.StartingStates.Countdown) return true;
        try
        {
            if (SoundManager.Instance != null && __instance.gameStartSound != null)
                SoundManager.Instance.StopSound(__instance.gameStartSound);
            __instance.ResetStartState();
        }
        catch { }
        return false;
    }

    [HarmonyPatch(typeof(GameStartManager), "ResetStartState")]
    [HarmonyPrefix]
    private static void ResetPrefix(GameStartManager __instance)
    {
        if (_cancelButton == null) return;
        try
        {
            _cancelButton.gameObject.SetActive(false);
            if (__instance.StartButton != null) __instance.StartButton.gameObject.SetActive(true);
            if (__instance.startState == GameStartManager.StartingStates.Countdown && SoundManager.Instance != null)
                SoundManager.Instance.StopSound(__instance.gameStartSound);
        }
        catch { }
    }
}
