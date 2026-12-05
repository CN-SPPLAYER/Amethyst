using System;
using System.Collections;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace Amethyst;

[HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
internal static class AmethystAutoLobbyReturn
{
    private const float DelaySeconds = 4f;
    private const float RetrySeconds = 0.4f;
    private const int MaxAttempts = 20;
    private static readonly Vector3 CountdownPosition = new Vector3(0f, 2.5f, 10f);

    private static GameObject _countdown;
    private static TextMeshPro _text;
    private static int _shown = int.MinValue;
    private static Coroutine _routine;
    private static EndGameManager _owner;
    private static bool _running;
    private static bool _fired;
    private static int _shows;

    private static void Postfix(EndGameManager __instance)
    {
        try
        {
            if (__instance == null || __instance.Navigation == null) return;
            if (AmethystConfig.AutoReturnLobby == null || !AmethystConfig.AutoReturnLobby.Value) return;

            AmongUsClient client = AmongUsClient.Instance;
            if (client == null) return;

            _shows++;

            if (_owner == __instance && (_running || _fired))
            {
                AmethystPlugin.Logger?.LogInfo($"[AutoLobby] skip duplicate ShowButtons #{_shows} running={_running} fired={_fired}");
                return;
            }

            CleanupCountdown();
            Stop();

            _owner = __instance;
            _running = true;
            _fired = false;

            AmethystPlugin.Logger?.LogInfo($"[AutoLobby] ShowButtons #{_shows} id={__instance.GetInstanceID()} state={client.GameState} connected={client.AmConnected}");

            _routine = client.StartCoroutine(Countdown(__instance).WrapToIl2Cpp());
        }
        catch (Exception)
        {
        }
    }

    private static IEnumerator Countdown(EndGameManager manager)
    {
        float end = Time.unscaledTime + DelaySeconds;

        while (manager != null && Time.unscaledTime < end)
        {
            Show(Mathf.Max(1, Mathf.CeilToInt(end - Time.unscaledTime)));
            yield return null;
        }

        AmongUsClient client = AmongUsClient.Instance;

        if (manager == null || manager.Navigation == null || client == null || LobbyBehaviour.Instance != null)
        {
            _running = false;
            CleanupCountdown();
            yield break;
        }

        _fired = true;
        AmethystPlugin.Logger?.LogInfo($"[AutoLobby] NextGame state={client.GameState} connected={client.AmConnected} mode={client.mode}");

        if (!HostPresent(client))
        {
            try { manager.Navigation.Exit(); } catch { }
            _running = false;
            CleanupCountdown();
            yield break;
        }

        int attempts = 0;

        while (attempts <= MaxAttempts)
        {
            bool failed = false;
            string error = null;

            try
            {
                manager.Navigation.NextGame();
                break;
            }
            catch (Exception ex)
            {
                failed = true;
                error = ex.GetType().Name;
            }

            if (!failed) break;

            attempts++;
            AmethystPlugin.Logger?.LogWarning($"[AutoLobby] NextGame failed attempt {attempts}: {error}");

            if (manager == null || LobbyBehaviour.Instance != null) break;

            yield return new WaitForSecondsRealtime(RetrySeconds);
        }

        _running = false;
        CleanupCountdown();
    }

    private static bool HostPresent(AmongUsClient client)
    {
        try
        {
            if (client == null) return false;
            if (client.AmHost) return true;

            var list = client.allClients;
            if (list == null) return false;

            for (int i = 0; i < list.Count; i++)
            {
                ClientData c = list[i];
                if (c != null && c.Id == client.HostId) return true;
            }
        }
        catch
        {
            return true;
        }
        return false;
    }

    private static void Show(int remaining)
    {
        if (remaining == _shown) return;

        try
        {
            if (_text == null)
            {
                _countdown = new GameObject("AmethystAutoLobbyCountdown");
                _countdown.transform.position = CountdownPosition;

                _text = _countdown.AddComponent<TextMeshPro>();
                _text.alignment = TextAlignmentOptions.Center;
                _text.fontSize = 3f;
                _text.enableWordWrapping = false;
                _text.richText = false;
                _text.color = AmethystStyle.Current.Accent;
            }

            _shown = remaining;
            _text.text = string.Format(AmethystText.T("AutoLobbyCountdown"), remaining);
        }
        catch
        {
            _text = null;
            _countdown = null;
        }
    }

    private static void Stop()
    {
        if (_routine == null) return;

        try
        {
            AmongUsClient client = AmongUsClient.Instance;
            if (client != null) client.StopCoroutine(_routine);
        }
        catch (Exception)
        {
        }

        _routine = null;
    }

    private static void CleanupCountdown()
    {
        try
        {
            if (_countdown != null) UnityEngine.Object.Destroy(_countdown);
        }
        catch (Exception)
        {
        }

        _countdown = null;
        _text = null;
        _shown = int.MinValue;
    }

    [HarmonyPatch(typeof(EndGameNavigation), nameof(EndGameNavigation.NextGame))]
    private static class NextGamePatch
    {
        private static void Postfix() => CleanupCountdown();
    }
}
