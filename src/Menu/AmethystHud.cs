using Amethyst.Api;
using Amethyst.Patches;
using InnerNet;
using UnityEngine;

namespace Amethyst;

public sealed class AmethystHud : MonoBehaviour
{
    private void Start()
    {
        try { AmethystAccess.FetchCloudBans(this, true); } catch { }
    }

    private float _mainMenuNext;
    private float _perfNext;   
    
    private float _recapNext;
    
    private float _recapSyncNext;
    
    private float _keyGuideNext;

    public void Update()
    {
        int probe = AmethystPerfProbe.Begin(Section.S_Hud);
        try { UpdateInner(); }
        finally { AmethystPerfProbe.End(probe, Section.S_Hud); }

        try { AmethystPerfProbe.Flush(); } catch { }
    }

    private void UpdateInner()
    {
        try { AmethystUpdateScheduler.OnTick(); } catch { }

        try { Patches.AmethystAccountUnlock.Tick(); } catch { }

        try { AmethystLoadingTips.Tick(); } catch { AmethystLoadingTips.Hide(); }

        try { AmethystPlayerCacheStore.Tick(); } catch { }

        try { AmethystZoomApi.Tick(); } catch { }

        try { Patches.AmethystBodyShape.EnforceAll(); } catch { }

        try
        {
            if (AmethystConfig.BetterPingDisplay != null && AmethystConfig.BetterPingDisplay.Value)
                AmethystBetterPingState.Tick();
        }
        catch { }

        if (AmethystConfig.CopyCodeKey.Value != KeyCode.None && Input.GetKeyDown(AmethystConfig.CopyCodeKey.Value) && !AmethystInputGuard.TextInputActive())
            CopyLobbyCode();

        if (AmethystConfig.RecapKey != null && AmethystConfig.RecapKey.Value != KeyCode.None
            && Input.GetKeyDown(AmethystConfig.RecapKey.Value) && !AmethystInputGuard.TextInputActive())
            CopyRecap();

        if (Time.unscaledTime >= _perfNext)
        {
            _perfNext = Time.unscaledTime + 0.1f;

            if (AmethystUpdateScheduler.ShouldRun(Slot.Notifier)) { try { AmethystNotifierLayer.Apply(HudManager.Instance); } catch { } }
            
            try { Patches.ModStampState.Tick(); } catch { }

            try { Patches.AmethystAbilityButtonScale.Tick(); } catch { }

            if (Time.unscaledTime >= _keyGuideNext)
            {
                _keyGuideNext = Time.unscaledTime + 0.5f;
                try { AmethystKeyGuide.Tick(); } catch (System.Exception e) { AmethystPlugin.Logger?.LogWarning("[KeyGuide] " + e.Message); }
            }

            if (AmethystUpdateScheduler.ShouldRun(Slot.ExileName)) { try { AmethystExileName.Tick(); } catch { } }
            if (AmethystUpdateScheduler.ShouldRun(Slot.MeetingIntro)) { try { AmethystMeetingIntroNameColor.Tick(); } catch { } }

            try { AmethystIntroRoleColor.Tick(); } catch { }
            try { Patches.AmethystBodyShape.Tick(); } catch { }

            if (AmethystUpdateScheduler.ShouldRun(Slot.Console)) { try { AmethystConsoleHider.Tick(); } catch { } }

            if (!Amethyst.Patches.AmethystRolePanel.HasPanel || AmethystUpdateScheduler.ShouldRun(Slot.RolePanel))
            {
                try
                {
                    Amethyst.Patches.AmethystRolePanel.Enabled = AmethystConfig.RolePanel == null || AmethystConfig.RolePanel.Value;
                    Amethyst.Patches.AmethystRolePanel.ShowDeadRoles = AmethystConfig.ShowRolesWhenDead != null && AmethystConfig.ShowRolesWhenDead.Value;
                    Amethyst.Patches.AmethystRolePanel.ShowTeamRoles = AmethystConfig.ShowImpostorTeammateRole != null && AmethystConfig.ShowImpostorTeammateRole.Value;
                    Amethyst.Patches.AmethystRolePanel.Tick();
                }
                catch { }
            }
        }

        if (Time.unscaledTime >= _mainMenuNext)
        {
            _mainMenuNext = Time.unscaledTime + 0.5f;
            try { AmethystMainMenuOptimize.TickLive(); } catch { }
            AmethystMainMenuButtons.TickLive();
        }

        try
        {
            if ((!AmethystRecap.CanUse || !AmethystRecap.HasData) && AmethystRecapWindow.IsOpen)
                AmethystRecapWindow.Hide();
        }
        catch { }

        try { AmethystRecapButton.Tick(); } catch { }
        try { Patches.AmethystTopRightButtonGroup.Tick(); } catch { }

        if (Time.unscaledTime >= _recapSyncNext)
        {
            _recapSyncNext = Time.unscaledTime + 0.1f;
            try
            {
                AmongUsClient net = AmongUsClient.Instance;
                if (net != null && net.IsGameStarted && LobbyBehaviour.Instance == null)
                    AmethystRecap.Sync();
            }
            catch { }
        }

        if (Time.unscaledTime >= _recapNext)
        {
            _recapNext = Time.unscaledTime + 0.5f;
            try
            {
                if (AmethystRecap.TryCaptureEndGame())
                {
                    AmethystRecap.Sync();

                }
            }
            catch { }
        }

        HudManager hud = HudManager.Instance;
        if (hud != null)
        {
            try { AmethystCooldownColorState.Tick(hud); } catch { }
            try { AmethystAlwaysChatState.Tick(hud); } catch { }
            
            try { AmethystMeetingTaskPanel.Apply(hud); } catch { }
        }
    }

    public void LateUpdate()
    {
        int probe = AmethystPerfProbe.Begin(Section.S_Other);
        try { Patches.AmethystTopRightButtonGroup.LateTick(); } catch { }
        try { Patches.AmethystSettingsColors.LateTick(); } catch { }
        finally { AmethystPerfProbe.End(probe, Section.S_Other); }

        if (AmethystCompat.OtherFps) return;
        int cap = 60;
        try { if (AmethystConfig.FpsLimit != null) cap = Mathf.Clamp(AmethystConfig.FpsLimit.Value, 60, 240); } catch { }
        if (QualitySettings.vSyncCount != 0 || Application.targetFrameRate != cap)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap;
        }
    }

    private static void CopyLobbyCode()
    {
        Menu.AmethystLobbyCopyHelper.CopyRoomInfo();
    }

    private static void CopyRecap()
    {
        try
        {
            if (AmethystRecapWindow.CopyToClipboard())
            {
                AmethystToast.Push(AmethystText.T("RecapInfo"), AmethystText.T("RecapCopied"), 2.5f, AmethystNotifyKind.Info);
                return;
            }
            AmethystToast.Push(AmethystText.T("RecapInfo"), AmethystText.T("RecapNoData"), 3f, AmethystNotifyKind.Info);
        }
        catch { }
    }
}
