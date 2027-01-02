using System;
using BepInEx.Configuration;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystConfig
{
    internal static ConfigFile File;

    internal static ConfigEntry<KeyCode> CopyCodeKey;

    internal static ConfigEntry<bool> Toasts;

    internal static ConfigEntry<bool> BlockTelemetry;

    internal static ConfigEntry<bool> AccessBanEnabled;
    internal static ConfigEntry<bool> CloudBanEnabled;
    internal static ConfigEntry<string> BanList;
    internal static ConfigEntry<bool> AntiCheat;
    internal static ConfigEntry<string> AntiCheatAction;
    internal static ConfigEntry<bool> AntiCheatNotify;
    internal static ConfigEntry<bool> AntiCheatDiscard;
    internal static ConfigEntry<bool> AntiCheatPlatform;
    internal static ConfigEntry<int> CheatActionThreshold;
    internal static ConfigEntry<bool> AntiCrashProtect;
    internal static ConfigEntry<bool> AntiKickProtect;
    internal static ConfigEntry<bool> AntiOverloadProtect;
    internal static ConfigEntry<bool> BlockServerTeleportsProtect;
    internal static ConfigEntry<bool> BlockUnauthorizedUpdatesProtect;
    internal static ConfigEntry<bool> BypassDisconnectPenaltyProtect;
    internal static ConfigEntry<bool> ForceDtlsProtect;
    internal static ConfigEntry<bool> MinLevelEnabled;
    internal static ConfigEntry<int> MinLevel;
    internal static ConfigEntry<string> MinLevelAction;
    internal static ConfigEntry<bool> MaxLevelEnabled;
    internal static ConfigEntry<int> MaxLevel;
    internal static ConfigEntry<string> MaxLevelAction;
    

    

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
    internal static ConfigEntry<bool> AllowActivatingCompletedCosmicubes;
    internal static ConfigEntry<bool> RoomInfoDisplay;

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
    internal static ConfigEntry<bool> LiquidGlassUi;
    internal static ConfigEntry<bool> PanelWinterEffect;
    internal static ConfigEntry<bool> RoleTag;
    internal static ConfigEntry<bool> RecapInfo;
    internal static ConfigEntry<bool> NameColors;
    
    internal static ConfigEntry<bool> RoleColors;

    internal static ConfigEntry<bool> MapRoleColor;

    internal static ConfigEntry<bool> FixLobbyMusic;
    
    internal static ConfigEntry<bool> MuteLobbyMusic;

    internal static ConfigEntry<int> MeetingSound;

    internal static ConfigEntry<bool> ModClientDetection;
    
    internal static ConfigEntry<bool> WinnerRoleReveal;
    
    internal static ConfigEntry<bool> LobbyPlayerInfo;
    
    internal static ConfigEntry<bool> KickSlowJoiners;
    internal static ConfigEntry<float> SlowJoinSeconds;

    internal static ConfigEntry<bool> PerfLowLoad;
    internal static ConfigEntry<bool> PerfHideConsole;
    internal static ConfigEntry<bool> PerfProbe;

    internal static ConfigEntry<int> RoleAlgorithm;

    internal static ConfigEntry<bool> MeetingTaskPanel;
    internal static ConfigEntry<bool> CooldownDecimals;
    internal static ConfigEntry<bool> ColorSnipe;
    internal static ConfigEntry<int> ColorSnipeId;

    internal static ConfigEntry<string> Language;

    internal static ConfigEntry<bool> ScaleLobbyPane;

}
