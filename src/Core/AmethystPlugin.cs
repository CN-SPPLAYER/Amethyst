using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.Analytics;
#if !ANDROID
using UnityEngine.CrashReportHandler;
#endif

namespace Amethyst;

#if !ANDROID
[BepInProcess("Among Us.exe")]
#endif
[BepInPlugin(PluginId, PluginName, PluginApiVersion)]
public sealed class AmethystPlugin : BasePlugin
{
    public const string PluginId = "amethyst.mod";
    public const string PluginName = "Amethyst";
    public const string PluginVersion = VersionInfo.PluginVersion;
    public const string PluginApiVersion = VersionInfo.PluginApiVersion;

    internal static ManualLogSource Logger { get; private set; }

    public static AmethystPlugin Instance { get; private set; }

    private readonly Harmony _harmony = new Harmony(PluginId);
    private static bool _firstPatchFailureLogged;

    public override void Load()
    {
        
        bool android = AmethystPlatform.IsAndroid;

        Instance = this;

        AmethystPlatform.MigrateLegacyDataDir();

        Logger = Log;

        AmethystPlatform.PrepareMonoModHelperPath();

        AmethystConfig.Bind(Config);
        AmethystLanguageData.EnsureLoaded();
        Amethyst.Anticheat.AnticheatSettings.Apply();

        Patches.AmethystThemeColors.ApplyPalette();

        RegisterInIl2Cpp<Patches.AmethystPlayerOverlay>();
        RegisterInIl2Cpp<Patches.AmethystRoleTagMenuScale>();
        RegisterInIl2Cpp<Motion.MenuReveal>();
        RegisterInIl2Cpp<Motion.BubbleReveal>();
        RegisterInIl2Cpp<Motion.DropdownReveal>();
        RegisterInIl2Cpp<Motion.TabSlideIndicator>();
        RegisterInIl2Cpp<Patches.AmethystSnowFlakes>();
        RegisterInIl2Cpp<Patches.AmethystMeetingInfoDisplay>();
        RegisterInIl2Cpp<Patches.AmethystJoinWatchdog>();
        RegisterInIl2Cpp<Patches.AmethystLobbyPlayerInfo>();
        RegisterInIl2Cpp<AmethystOutfitSaver>();
        RegisterInIl2Cpp<AmethystColorBlindText>();
        RegisterInIl2Cpp<AmethystColorSnipe>();
        RegisterInIl2Cpp<AmethystNameRendering>();
        RegisterInIl2Cpp<AmethystHud>();
        RegisterInIl2Cpp<Patches.AmethystRolePanelWatcher>();
        RegisterInIl2Cpp<AmethystToast>();
        RegisterInIl2Cpp<AmethystJoinDetector>();
        RegisterInIl2Cpp<AmethystJoinLogger>();
        RegisterInIl2Cpp<AmethystGuiHost>();
        RegisterInIl2Cpp<AmethystMenuButton>();
        RegisterInIl2Cpp<Patches.AmethystAccessGuard>();
        RegisterInIl2Cpp<AmethystUpdaterHost>();
        RegisterInIl2Cpp<Api.Dispatcher>();

        Api.ModList.Initialize();
        Api.CustomRpcManager.Ensure();
        Api.RegisterCustomRpcAttribute.Initialize();
        Api.Dispatcher.Ensure();

        InstallHarmonyXNoiseFilter();
        PatchAllResilient();
        AmethystCompat.Init(_harmony);
        ApplyTelemetryPreference();

        AmethystRoleColors.VerifyCoverage();



        if (!android)
        {
            try { Patches.AmethystConsoleHider.Tick(); } catch { }
        }

        AddComponent<AmethystHud>();
        AddComponent<AmethystColorBlindText>();
        AddComponent<AmethystColorSnipe>();
        AddComponent<AmethystNameRendering>();
        if (!AmethystCompat.OtherOutfitSaver) AddComponent<AmethystOutfitSaver>();
        AddComponent<AmethystToast>();
        AddComponent<AmethystJoinDetector>();
        AddComponent<AmethystJoinLogger>();
        AddComponent<AmethystMenu>();
        AddComponent<AmethystMenuButton>();
        AddComponent<AmethystGuiHost>();
        
        AddComponent<Patches.AmethystAccessGuard>();
        if (!android)
        {
            
            AddComponent<AmethystUpdaterHost>();
        }
        
        AddComponent<Patches.AmethystJoinWatchdog>();

        Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
    }

    private static void RegisterInIl2Cpp<T>() where T : class
    {
        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<T>();
        }
        catch (Exception ex)
        {
            Logger?.LogWarning($"Skipped il2cpp type registration {typeof(T).FullName}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static void InstallHarmonyXNoiseFilter()
    {
        try
        {
            var listeners = BepInEx.Logging.Logger.Listeners;
            var toWrap = new List<ILogListener>(listeners);
            var collection = (ICollection<ILogListener>)listeners;
            foreach (var listener in toWrap)
            {
                collection.Remove(listener);
                collection.Add(new HarmonyXNoiseFilter(listener));
            }
        }
        catch
        {
        }
    }

    private sealed class HarmonyXNoiseFilter : ILogListener
    {
        private readonly ILogListener _inner;

        internal HarmonyXNoiseFilter(ILogListener inner) => _inner = inner;

        public LogLevel LogLevelFilter => _inner.LogLevelFilter;

        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            if (eventArgs.Level == LogLevel.Warning && eventArgs.Source?.SourceName == "HarmonyX")
            {
                return;
            }

            _inner.LogEvent(sender, eventArgs);
        }

        public void Dispose() => _inner.Dispose();
    }

    private void PatchAllResilient()
    {
        
        var types = SafeGetTypes();
        foreach (var type in types)
        {
            try
            {
                _harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception ex)
            {
                
                if (!_firstPatchFailureLogged)
                {
                    _firstPatchFailureLogged = true;
                    try { Logger.LogWarning("First patch failure detail:\n" + ex); } catch { }
                }

                string inner = string.Empty;
                try
                {
                    if (ex.InnerException != null)
                        inner = " | inner: " + ex.InnerException.GetType().Name + ": " + ex.InnerException.Message;
                }
                catch { }

                Logger.LogWarning($"Skipped patch on {type.FullName}: {ex.GetType().Name}: {ex.Message}{inner}");
            }
        }
    }

    private static Type[] SafeGetTypes()
    {
        try
        {
            return typeof(AmethystPlugin).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t != null).ToArray();
        }
    }

    private static void ApplyTelemetryPreference()
    {
        if (!AmethystConfig.BlockTelemetry.Value || Application.platform == RuntimePlatform.Android)
        {
            return;
        }

        Analytics.enabled = false;
        Analytics.deviceStatsEnabled = false;
        Analytics.initializeOnStartup = false;
        Analytics.limitUserTracking = true;
        PerformanceReporting.enabled = false;
#if !ANDROID
        
        CrashReportHandler.enableCaptureExceptions = false;
#endif
    }
}
