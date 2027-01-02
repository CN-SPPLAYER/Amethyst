using System;
using BepInEx.Configuration;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    
    internal static void Bind(ConfigFile config)
    {
        File = config;
        CopyCodeKey = config.Bind("Keys", "CopyCodeKey", KeyCode.F6, "Copy the lobby code.");
        ScaleLobbyPane = config.Bind("Other", "ScaleLobbyPane", true, "Scale the lobby room settings panel to 0.7x.");
        

        Toasts = config.Bind("QoL", "Toasts", true, "Pop-up notifications.");

        BlockTelemetry = config.Bind("Privacy", "BlockTelemetry", true, "Disable analytics, crash reports and performance reporting.");

        AccessBanEnabled = config.Bind("Guard", "AccessBanEnabled", true, "Kick/ban players from the ban list on join.");
        CloudBanEnabled = config.Bind("Guard", "CloudBanEnabled", true, "Kick/ban players from the cloud ban list on join.");
        BanList = config.Bind("Guard", "BanList", "", "Ban list (FriendCode, comma-separated).");
        AntiCheat = config.Bind("AntiCheat", "Enabled", true, "Enable RPC and game-data validation.");
        AntiCheatAction = config.Bind("AntiCheat", "Action", "Null", "Action on a detected cheater: Null, Kick, ErrorKick, Ban.");
        AntiCheatNotify = config.Bind("AntiCheat", "Notify", true, "Show a notification when a check triggers.");
        AntiCheatDiscard = config.Bind("AntiCheat", "Discard", true, "Block the invalid RPC or game-data message.");
        AntiCheatPlatform = config.Bind("AntiCheat", "PlatformSpoof", true, "Detect spoofed platform data on player start.");
        CheatActionThreshold = config.Bind("AntiCheat", "ViolationLimit", 3, "How many violations by the same player before kick or ban (1-8).");
        CheatActionThreshold.Value = Mathf.Clamp(CheatActionThreshold.Value, 1, 8);
        AntiCrashProtect = config.Bind("AntiCheat", "AntiCrash", true, "Block reports while the match is still loading.");
        AntiKickProtect = config.Bind("AntiCheat", "AntiKick", true, "Block the VentilationSystem kick exploit and vote-kick abuse.");
        AntiOverloadProtect = config.Bind("AntiCheat", "AntiOverload", true, "Hardening against oversized, malformed and allocation-flood messages.");
        BlockServerTeleportsProtect = config.Bind("AntiCheat", "BlockServerTeleports", true, "Ignore SnapTo RPCs sent for your own player.");
        BlockUnauthorizedUpdatesProtect = config.Bind("AntiCheat", "BlockUnauthorizedUpdates", true, "Drop system and door updates sent by non-hosts.");
        BypassDisconnectPenaltyProtect = config.Bind("AntiCheat", "BypassDisconnectPenalty", true, "Clear the local disconnect-penalty points.");
        ForceDtlsProtect = config.Bind("AntiCheat", "ForceDtls", true, "Force DTLS on the network endpoint.");
        MinLevelEnabled = config.Bind("Guard", "MinLevelEnabled", false, "React to players below the minimum level.");
        MinLevel = config.Bind("Guard", "MinLevel", 1, "Minimum level.");
        MinLevel.Value = Mathf.Clamp(MinLevel.Value, 1, 500);
        MinLevelAction = config.Bind("Guard", "MinLevelAction", "Kick", "Action on low level: Kick, Ban.");
        MaxLevelEnabled = config.Bind("Guard", "MaxLevelEnabled", false, "React to players above the maximum level.");
        MaxLevel = config.Bind("Guard", "MaxLevel", 500, "Maximum level.");
        MaxLevel.Value = Mathf.Clamp(MaxLevel.Value, 1, 999);
        MaxLevelAction = config.Bind("Guard", "MaxLevelAction", "Kick", "Action on high level: Kick, Ban.");
        
        

        
        var legacyFpsUnlock = config.Bind("QoL", "UnlockFps240", false, "Legacy frame rate option used for migration.");
        FpsLimit = config.Bind("QoL", "FpsLimit", 60, "Frame rate cap (60-240).");
        var fpsCapMigrated = config.Bind("QoL", "FpsCapMigrated", false, "Legacy frame rate settings migrated.");
        if (!fpsCapMigrated.Value)
        {
            if (!legacyFpsUnlock.Value) FpsLimit.Value = 60;
            fpsCapMigrated.Value = true;
        }
        FpsLimit.Value = Mathf.Clamp(FpsLimit.Value, 60, 240);
        AutoReturnLobby = config.Bind("QoL", "AutoReturnLobby", true, "Auto-return to the lobby from the post-match screen.");
        AutoRejoinLobby = config.Bind("QoL", "AutoRejoinLobby", false, "Automatically rejoin after an online lobby network timeout.");
        ChatFont = config.Bind("QoL", "ChatFont", 0, "Chat font: 0 default, 1-15 built-in game fonts.");
        MiniMap = config.Bind("QoL", "MiniMap", false, "In-game mini map in the bottom-left corner showing your position and your unfinished task locations (crewmates only).");
        MiniMapScale = config.Bind("QoL", "MiniMapScale", 1.0f, "Mini map size, range 0.5 - 1.5. Default 1.0.");
        MiniMapScale.Value = Mathf.Clamp(MiniMapScale.Value, 0.5f, 1.5f);
        MiniMapPosX = config.Bind("QoL", "MiniMapPosX", -1f, "Mini map X position in pixels (-1 = automatic).");
        MiniMapPosY = config.Bind("QoL", "MiniMapPosY", -1f, "Mini map Y position in pixels (-1 = automatic).");
        FestiveDecor = config.Bind("Other", "FestiveDecor", 0, "Map decorations: 0 vanilla, 1 Halloween, 2 anniversary.");
        FestiveDecor.Value = Mathf.Clamp(FestiveDecor.Value, 0, 2);
        UnlockMatchKickBan = config.Bind("Guard", "UnlockMatchKickBan", true, "As host, allow kick/ban during the match.");
        NoWinConditions = config.Bind("Host", "NoWinConditions", false, "Disable win-condition checks (the game won't end by itself).");
        BetterChat = config.Bind("Chat", "BetterChat", true, "Better chat: richer input, copy/paste, bubble animation.");
        DarkChatTheme = config.Bind("Chat", "DarkChatTheme", true, "Dark chat theme matching the mod colors.");
        VisualAlwaysShowChat = config.Bind("Chat", "VisualAlwaysShowChat", false, "Always show chat overlay.");
        BubbleAnim = config.Bind("Chat", "BubbleAnim", true, "Chat bubble animation: slide/rise/pop in, avatar bounce, staggered name and text, background flash and fade.");
        BubbleAnimSpeed = config.Bind("Chat", "BubbleAnimSpeed", 1.0f, "Chat bubble animation speed, range 0.5 - 2.0. Default 1.0.");
        BubbleCascade = config.Bind("Chat", "BubbleCascade", true, "Replay the newest bubbles, one after another, when the chat window opens.");
        BubbleReflow = config.Bind("Chat", "BubbleReflow", true, "Glide bubbles into place when the chat list re-aligns instead of snapping.");

        ChatHistoryLimit = config.Bind("Chat", "ChatHistoryLimit", 80, "Maximum chat messages kept (20-120). Default 80.");
        AbilityUiScale = config.Bind("Other", "AbilityUiScale", 0.85f,
            "Scale of the in-game action buttons (Use / Kill / Report / Ability / Vent / Sabotage), range 0.1 - 1.5. Default 0.85.");
        
        ShowKeyGuide = config.Bind("Other", "ShowKeyGuide", true,
            "Show the bound key mapping on each action button (Kill / Use / Pet / Sabotage / Vent / Report / Map). Keys are read from the game's own key bindings.");
        SkipKillAnimation = config.Bind("Other", "SkipKillAnimation", false, "Skip kill and death animations.");
        BodyShape = config.Bind("Other", "BodyShape", 0, "Body shape: 0 default, 1 classic, 2 horse, 3 long bean.");
        BodyShape.Value = Mathf.Clamp(BodyShape.Value, 0, 3);
        SabotageCooldownDisplay = config.Bind("Other", "SabotageCooldownDisplay", true, "Show sabotage cooldowns on the map.");
        OutfitSaver = config.Bind("Other", "OutfitSaver", true, "Enable outfit saving and quick outfit switching.");
        BetterPingDisplay = config.Bind("Other", "BetterPingDisplay", true, "Show the improved ping display.");
        PingShowLatency = config.Bind("Other", "PingShowLatency", true, "Better ping display: show latency.");
        PingShowFps = config.Bind("Other", "PingShowFps", true, "Better ping display: show FPS.");
        PingShowServer = config.Bind("Other", "PingShowServer", true, "Better ping display: show the server/region.");
        PingShowHost = config.Bind("Other", "PingShowHost", true, "Better ping display: show the host's name.");
        BetterCooldownDisplay = config.Bind("Other", "BetterCooldownDisplay", true, "Use improved cooldown colors and values.");
        UnlockAllCosmetics = config.Bind("Other", "UnlockAllCosmetics", false, "Unlock all cosmetics (hats, skins, pets, visors, nameplates).");
        AllowActivatingCompletedCosmicubes = config.Bind("Other", "AllowActivatingCompletedCosmicubes", false, "Allow activating completed Cosmicubes.");
        RoomInfoDisplay = config.Bind("Other", "RoomInfoDisplay", true, "Find Game: show host name, host platform and room code on each lobby row.");
        RoomSortByPlayerCount = config.Bind("Other", "RoomSortByPlayerCount", true, "Find Game: sort lobby rows by player count (most crowded first), then by host name (reference: BetterAmongUs 1.3.4 row sorting).");
        ExpandLobbySearch = config.Bind("Other", "ExpandLobbySearch", true, "Find Game: show up to 10 lobbies in a scrollable list (applies after reopening the Find Game screen).");
        ShowRolesWhenDead = config.Bind("Other", "ShowRolesWhenDead", true, "After you die as a Crewmate Ghost, show everyone's role above their name (impostors also show kill count). Not shown for other dead roles (Guardian Angel, Spirit Guide, Impostor Ghost) - they can still act on the living.");
        LiveVoteReveal = config.Bind("Other", "LiveVoteReveal", true, "While dead as a Crewmate Ghost or Impostor Ghost (not Guardian Angel, not Spirit Guide), list who voted for whom the moment each vote is cast, instead of waiting for the meeting result. Individual votes are only known to the host: the server never broadcasts them before the meeting ends, so this takes effect when you are the host.");
        ShowVotedForWhom = config.Bind("Other", "ShowVotedForWhom", true, "While dead (not Guardian Angel, not Spirit Guide), the meeting result shows each ballot: who voted for whom, and who skipped. Un-anonymises the vote summary on your own client only.");
        DeadZoom = config.Bind("Other", "DeadZoom", true, "After you die (not Guardian Angel, not Spirit Guide), scroll the mouse wheel to zoom the camera out and see more of the map. Zoom is restored as soon as you cannot use it.");
        LobbyZoom = config.Bind("Other", "LobbyZoom", true, "In the lobby, scroll the mouse wheel to zoom the camera. Separate from the dead-player zoom; the camera is restored when the game starts.");
        ShowSelfRole = config.Bind("Other", "ShowSelfRole", true, "Show your own role above your name while alive (crew shows task count, impostor shows kill count).");
        ShowImpostorTeammateRole = config.Bind("Other", "ShowImpostorTeammateRole", true, "Show impostor teammates' role and kill count above their name. Impostors only.");
        RolePanel = config.Bind("Other", "RolePanel", true, "In-game role info panel: a second task-like panel showing roles; click its tab to collapse/expand.");
        ShowMeetingHost = config.Bind("Other", "ShowMeetingHost", true, "In a meeting, show who the host is (host icon + name, top-left).");
        ShowLeftPlayers = config.Bind("Other", "ShowLeftPlayers", true, "In a meeting, mark players who left or disconnected with a grey 'Left' label and disable their vote area (reference: BetterAmongUs).");
        MeetingRelayout = config.Bind("Other", "MeetingRelayout", true, "When a player leaves during a meeting, hide the empty vote plate and re-lay out the remaining names so no hole is left (reference: Nebula More15Helpers).");
        ColorBlindText = config.Bind("Other", "ColorBlindText", true, "Show the color name (color-blind text) next to each player, colored by their color (reference: BetterAmongUs).");
        TopRightButtonGroup = config.Bind("Other", "TopRightButtonGroup", true, "Merge the top-right HUD buttons into one panel.");
        MainMenuOptimize = config.Bind("Other", "MainMenuOptimize", true, "Main menu optimization: hide the clutter (background texture, panel fill, window shine, tint, friend-request badge) while keeping the Among Us logo.");
        MainMenuArt = config.Bind("Other", "MainMenuArt", true, "Main menu image: draw a custom picture behind the main menu (built-in art, embedded in the DLL).");
        MainMenuStyle = config.Bind("Other", "MainMenuStyle", true, "Main menu EHR-style restyle: recolor the menu buttons into three purple tiers, hide the left panel plate, make the friends bar transparent and tint the Friends button (reference: EndlessHostRoles 8.0.2 TitleLogoPatch / FinalSuspect AccountManagerPatch).");
        UnlockFriends = config.Bind("Guest", "UnlockFriends", true, "Guest unlock: allow the friends list (removes EOSManager.IsFriendsListAllowed gate; reference AUnlocker / Onyx AccountPatches).");
        UnlockFreeChat = config.Bind("Guest", "UnlockFreeChat", true, "Guest unlock: allow free chat instead of quick chat only (EOSManager.IsFreechatAllowed).");
        ForceAdult = config.Bind("Guest", "ForceAdult", true, "Force the account to be treated as an ADULT: keep EOSManager.isKWSMinor = false so minor/waiting limits never kick in (fixes 'free chat disabled / login looks lost' on minor-flagged accounts). Enforced 4x/second. Reference: OnyxMenu RemoveMinorLimits.");
        SnowEffect = config.Bind("Other", "SnowEffect", true, "Snow effect: make snow fall around the camera in every scene (main menu, lobby and in-game).");
        LiquidGlassUi = config.Bind("Other", "LiquidGlassUi", true, "Use the liquid glass style for the Amethyst control panel.");
        PanelWinterEffect = config.Bind("Other", "PanelWinterEffect", true, "Winter snowfall inside the Amethyst control panel.");
        RoleTag = config.Bind("Other", "RoleTag", true, "Meeting role tag: an EditTag button next to each player in the meeting. Click it to pick a role from the game's shapeshifter menu and mark that player; the mark shows in the meeting and above their name in game (local only; impostors red, crewmates blue).");
        RecapInfo = config.Bind("Other", "RecapInfo", true, "Recap info window: view roles, kills/tasks, death causes and results in the lobby or results screen. Toggle with the top-left button or recap hotkey.");
        NameColors = config.Bind("Other", "NameColors", true, "Render player names (self and others) in their color; if you are an impostor, teammates are shown in red.");
        RoleColors = config.Bind("Other", "RoleColors", true, "Role colors: render each VANILLA role in its own color (reference: EndlessHostRoles). E.g. Noisemaker orange-red, Engineer orange, Scientist light green, instead of the flat impostor-red/crewmate-blue.");
        MapRoleColor = config.Bind("Other", "MapRoleColor", true, "Map role color: tint the map with your role color (reference: FinalSuspect MapRealTimeLocationPatch).");

        FixLobbyMusic = config.Bind("Other", "FixLobbyMusic", true,
            "Restore the lobby ambient/music volume after meetings and games, so it no longer stays quiet after entering a game.");
        MuteLobbyMusic = config.Bind("Other", "MuteLobbyMusic", false,
            "Lobby only: mute the lobby background music.");
        var legacyAirshipMeetingSound = config.Bind("Other", "ForceAirshipMeetingSound", false,
            "Legacy switch that forced the Airship meeting sound on every map; read once to migrate MeetingSound.");
        var meetingSoundMigrated = config.Bind("Other", "MeetingSoundMigrated", false,
            "Legacy meeting sound settings migrated.");
        MeetingSound = config.Bind("Other", "MeetingSound", 0,
            "Meeting sound: 0 vanilla (each map keeps its own), 1 The Skeld, 2 Mira HQ, 3 Polus, 4 The Airship, 5 The Fungle.");
        if (!meetingSoundMigrated.Value)
        {
            if (legacyAirshipMeetingSound.Value) MeetingSound.Value = (int)MapNames.Airship;
            meetingSoundMigrated.Value = true;
        }
        MeetingSound.Value = Mathf.Clamp(MeetingSound.Value, 0, 5);
        ModClientDetection = config.Bind("Other", "ModClientDetection", true,
            "Show the Amethyst tag and version above players' names in the lobby. Other Amethyst clients see the same tag, so this also reveals that you run this mod.");
        WinnerRoleReveal = config.Bind("Other", "WinnerRoleReveal", true,
            "On the game-over screen, show the winning players' role under their name.");
        LobbyPlayerInfo = config.Bind("Other", "LobbyPlayerInfo", true,
            "In the lobby, show each player's platform / level / friend code above their name.");
        KickSlowJoiners = config.Bind("Guard", "KickSlowJoiners", false,
            "As host: kick players whose player data is still not ready a few seconds after joining (slow or incomplete join).");
        SlowJoinSeconds = config.Bind("Guard", "SlowJoinSeconds", 5f,
            "Seconds to wait for a joining player's data before kicking them (KickSlowJoiners).");
        SlowJoinSeconds.Value = Mathf.Clamp(SlowJoinSeconds.Value, 1f, 30f);

        PerfLowLoad = config.Bind("Performance", "LowLoadMode", true,
            "Performance: round-robin player updates under load -- only one player is fully updated per frame, the rest are skipped (reference: EndlessHostRoles LowLoadMode).");
        PerfHideConsole = config.Bind("Performance", "HideConsole", true,
            "Performance: hide the black console window at startup.");

        PerfProbe = config.Bind("Performance", "PerfProbe", false,
            "Performance probe: measure per-subsystem frame cost and write a summary to the BepInEx log every few seconds. Use it when the game stutters.");

        RoleAlgorithm = config.Bind("Host", "RoleAlgorithm", 0,
            "Role assignment: 0 = vanilla, 1 = shuffle the player list before roles are assigned. Host only.");
        RoleAlgorithm.Value = Mathf.Clamp(RoleAlgorithm.Value, 0, 1);

        MeetingTaskPanel = config.Bind("Other", "MeetingTaskPanel", true,
            "Show the task panel (your task list) during meetings (reference: AUnlocker). The panel is raised above the meeting UI.");
        CooldownDecimals = config.Bind("Other", "CooldownDecimals", true, "Show one decimal place on ability cooldown/duration when it is within 10 seconds.");
        ColorSnipe = config.Bind("Other", "ColorSnipe", false, "Lobby only: automatically claim the desired color when it becomes free.");
        ColorSnipeId = config.Bind("Other", "ColorSnipeId", 0, "Desired color id for color snipe (0-17).");
        Language = config.Bind("General", "Language", "auto", "Language: auto, en, ru, zh. 'auto' follows the game language every launch.");
        
        BindMenu(config);
        BindLegacy(config);
        try
        {
            System.Collections.IDictionary orphaned = config.GetType()
                .GetProperty("OrphanedEntries",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?
                .GetValue(config) as System.Collections.IDictionary;
            orphaned?.Clear();
        }
        catch (Exception error)
        {
            AmethystPlugin.Logger?.LogWarning("[Config] orphan cleanup failed: " + error.Message);
        }

        try
        {
            config.Save();
        }
        catch (Exception error)
        {
            AmethystPlugin.Logger?.LogWarning("[Config] save failed: " + error.Message);
        }
    }

}
