using System;
using BepInEx.Configuration;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    internal static ConfigFile File;

    internal static void Save()
    {
        try { File?.Save(); } catch { }
    }

    internal static ConfigEntry<KeyCode> CopyCodeKey;

    internal static ConfigEntry<bool> Toasts;

    internal static ConfigEntry<bool> BlockTelemetry;

    internal static ConfigEntry<bool> AccessBanEnabled;
    internal static ConfigEntry<bool> CloudBanEnabled;
    internal static ConfigEntry<string> BanList;
    internal static ConfigEntry<bool> MinLevelEnabled;
    internal static ConfigEntry<int> MinLevel;
    internal static ConfigEntry<string> MinLevelAction;
    internal static ConfigEntry<bool> MaxLevelEnabled;
    internal static ConfigEntry<int> MaxLevel;
    internal static ConfigEntry<string> MaxLevelAction;
    internal static ConfigEntry<bool> RpcGuard;
    internal static ConfigEntry<bool> DropRPC;
    internal static ConfigEntry<string> RpcGuardAction;
    internal static ConfigEntry<bool> RpcFloodDetect;
    internal static ConfigEntry<bool> RpcGuardPlayer;
    internal static ConfigEntry<bool> UnknownRpcGuard;
    
    internal static bool AntiCheatOn => AntiCheat != null && AntiCheat.Value;

    internal static void SyncAntiCheat(bool state)
    {
        Set(RpcGuard, state);
        Set(RpcFloodDetect, state);
        Set(RpcGuardPlayer, state);
        Set(RpcGuardVent, state);
        Set(RpcGuardShip, state);
        Set(RpcGuardVoteBan, state);
        Set(RpcGameDataCheck, state);
        Set(AntiBanHost, state);
        Set(KickFortegreen, state);
        Set(BlockFakeMeetings, state);
        Set(HsSabotageGuard, state);
        Set(VentHostRules, state);
        Set(VentClientRules, state);
        Set(SpawnFloodGuard, state);
        Set(FastKillGuard, state);
        Set(CheckSabotageRepair, state);
        Set(DoorSpamGuard, state);
        Set(BlockLargeGameMessages, state);
        Set(BlockInvalidGameDataTypes, state);
        Set(BlockVotingCompleteOverload, state);
        Set(VoteKickProtect, state);
        Set(BlockDataFlood, state);
        Set(ForeignModDetect, state);
        Set(ForceDtls, state);
        Set(BlockServerTeleports, state);
        Set(BlockUnauthorizedUpdates, state);
        Set(ReportDeadBodyCrashGuard, state);
        Set(HardenPackedUInt, state);
        Set(HostOnlyRpcKickGuard, state);
        Set(BypassDisconnectPenalty, state);
        Set(DetectHostTempBan, state);
        Set(BlockEarlyMeetings, state);
        Set(DropRPC, state);
        Set(UnknownRpcGuard, state);
        Set(VentTpProtect, state);
        Set(ZiplineProtect, state);
        Set(PlatformSpoofGuard, state);
        Set(InvalidFcGuard, state);
        Set(BotGuard, state);
    }

    private static void Set(ConfigEntry<bool> entry, bool state)
    {
        if (entry != null && entry.Value != state) entry.Value = state;
    }

    internal static ConfigEntry<bool> RpcGuardVent;
    internal static ConfigEntry<bool> RpcGuardShip;
    internal static ConfigEntry<bool> RpcGuardVoteBan;
    internal static ConfigEntry<bool> RpcGameDataCheck;
    internal static ConfigEntry<int> RpcFloodThreshold;
    internal static ConfigEntry<bool> AntiBanHost;
    internal static ConfigEntry<string> AntiBanHostAction;
    internal static ConfigEntry<bool> KickFortegreen;
    internal static ConfigEntry<bool> BlockFakeMeetings;
    internal static ConfigEntry<bool> HsSabotageGuard;
    internal static ConfigEntry<bool> VentHostRules;
    internal static ConfigEntry<bool> VentClientRules;
    internal static ConfigEntry<bool> SpawnFloodGuard;

    internal static ConfigEntry<bool> FastKillGuard;
    internal static ConfigEntry<float> FastKillWindow;
    internal static ConfigEntry<bool> PlatformSpoofGuard;
    internal static ConfigEntry<bool> InvalidFcGuard;
    internal static ConfigEntry<bool> BotGuard;
    internal static ConfigEntry<int> CheaterActionThreshold;

    internal static ConfigEntry<bool> VoteKickProtect;
    internal static ConfigEntry<string> VoteKickAction;
    internal static ConfigEntry<bool> BlockDataFlood;
    internal static ConfigEntry<bool> ForeignModDetect;

    internal static ConfigEntry<bool> ForceDtls;                 
    internal static ConfigEntry<bool> BlockServerTeleports;      
    internal static ConfigEntry<bool> BlockUnauthorizedUpdates;  
    internal static ConfigEntry<bool> ReportDeadBodyCrashGuard;  
    internal static ConfigEntry<bool> HardenPackedUInt;          
    internal static ConfigEntry<bool> HostOnlyRpcKickGuard;      

    internal static ConfigEntry<bool> VentTpProtect;
    internal static ConfigEntry<bool> ZiplineProtect;

    internal static ConfigEntry<bool> CheckSabotageRepair;
    internal static ConfigEntry<float> SabotageRepairDistance;

    
    internal static ConfigEntry<bool> DoorSpamGuard;

    internal static ConfigEntry<bool> BlockLargeGameMessages;
    internal static ConfigEntry<bool> BlockInvalidGameDataTypes;
    internal static ConfigEntry<bool> BlockVotingCompleteOverload;

    internal static ConfigEntry<bool> EventConsole;
    internal static ConfigEntry<int> EventFilterMask;
    internal static ConfigEntry<bool> SecurityNotify;

    internal static ConfigEntry<int> FpsLimit;
    internal static ConfigEntry<bool> AutoReturnLobby;
    internal static ConfigEntry<bool> AutoRejoinLobby;
    internal static ConfigEntry<int> ChatFont;
    internal static ConfigEntry<bool> MiniMap;
    internal static ConfigEntry<float> MiniMapScale;
    internal static ConfigEntry<float> MiniMapPosX;
    internal static ConfigEntry<float> MiniMapPosY;
    internal static ConfigEntry<int> FestiveDecor;
    internal static ConfigEntry<bool> UnlockMatchKickBan;
    internal static ConfigEntry<bool> BlockEarlyMeetings;
    internal static ConfigEntry<bool> NoWinConditions;
    internal static ConfigEntry<bool> BetterChat;
    internal static ConfigEntry<bool> DarkChatTheme;
    internal static ConfigEntry<bool> VisualAlwaysShowChat;

    internal static ConfigEntry<bool> BubbleAnim;
    
    internal static ConfigEntry<float> BubbleAnimSpeed;
    
    internal static ConfigEntry<bool> BubbleCascade;
    
    internal static ConfigEntry<bool> BubbleReflow;

    internal static ConfigEntry<int> ChatHistoryLimit;
    
    internal static ConfigEntry<float> AbilityUiScale;
    internal static ConfigEntry<bool> TopRightButtonGroup;
    
    internal static ConfigEntry<bool> ShowKeyGuide;
    internal static ConfigEntry<bool> SkipKillAnimation;
    internal static ConfigEntry<int> BodyShape;
    internal static ConfigEntry<bool> SabotageCooldownDisplay;
    internal static ConfigEntry<bool> OutfitSaver;
    internal static ConfigEntry<bool> BetterPingDisplay;
    internal static ConfigEntry<bool> PingShowLatency;
    internal static ConfigEntry<bool> PingShowFps;
    internal static ConfigEntry<bool> PingShowServer;
    internal static ConfigEntry<bool> PingShowHost;
    internal static ConfigEntry<bool> BetterCooldownDisplay;
    internal static ConfigEntry<bool> UnlockAllCosmetics;
    internal static ConfigEntry<bool> BypassDisconnectPenalty;
    internal static ConfigEntry<bool> DetectHostTempBan;
    internal static ConfigEntry<bool> RoomInfoDisplay;

    internal static ConfigEntry<bool> ModClientDetection;
    internal static ConfigEntry<bool> ShowRolesWhenDead;
    internal static ConfigEntry<bool> LiveVoteReveal;
    internal static ConfigEntry<bool> ShowVotedForWhom;
    internal static ConfigEntry<bool> DeadZoom;
    internal static ConfigEntry<bool> LobbyZoom;
    internal static ConfigEntry<bool> ShowSelfRole;
    internal static ConfigEntry<bool> ShowImpostorTeammateRole;

    internal static ConfigEntry<bool> RolePanel;
    internal static ConfigEntry<bool> ShowMeetingHost;
    internal static ConfigEntry<bool> ShowLeftPlayers;
    internal static ConfigEntry<bool> MeetingRelayout;
    internal static ConfigEntry<bool> RoomSortByPlayerCount;
    internal static ConfigEntry<bool> ExpandLobbySearch;
    internal static ConfigEntry<bool> ColorBlindText;
    
    internal static ConfigEntry<bool> MainMenuOptimize;
    internal static ConfigEntry<bool> MainMenuArt;
    internal static ConfigEntry<bool> MainMenuStyle;   
    internal static ConfigEntry<bool> UnlockFriends;    
    internal static ConfigEntry<bool> UnlockFreeChat;   
    
    internal static ConfigEntry<bool> ForceAdult;
    internal static ConfigEntry<bool> SnowEffect;
    internal static ConfigEntry<bool> RoleTag;
    internal static ConfigEntry<bool> RecapInfo;
    internal static ConfigEntry<bool> NameColors;
    
    internal static ConfigEntry<bool> RoleColors;

    internal static ConfigEntry<bool> MapRoleColor;

    internal static ConfigEntry<bool> FixLobbyMusic;
    
    internal static ConfigEntry<bool> MuteLobbyMusic;

    internal static ConfigEntry<bool> ForceAirshipMeetingSound;
    
    internal static ConfigEntry<bool> WinnerRoleReveal;
    
    internal static ConfigEntry<bool> LobbyPlayerInfo;
    
    internal static ConfigEntry<bool> KickSlowJoiners;
    internal static ConfigEntry<float> SlowJoinSeconds;
    internal static ConfigEntry<int> RejoinGuard;
    internal static ConfigEntry<bool> RejoinGuardOn;

    internal static ConfigEntry<bool> PerfLowLoad;
    internal static ConfigEntry<bool> PerfHideConsole;
    internal static ConfigEntry<bool> PerfProbe;

    internal static ConfigEntry<int> RoleAlgorithm;

    internal static ConfigEntry<bool> MeetingTaskPanel;
    internal static ConfigEntry<bool> CooldownDecimals;
    internal static ConfigEntry<bool> ColorSnipe;
    internal static ConfigEntry<int> ColorSnipeId;
    internal static ConfigEntry<bool> AntiCheat;

    internal static ConfigEntry<string> Language;

    internal static ConfigEntry<bool> ScaleLobbyPane;

}
