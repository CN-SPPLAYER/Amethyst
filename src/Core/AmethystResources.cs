using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Amethyst
{
    internal static class AmethystResources
    {
        private static Sprite _darkReport;
        private static Sprite _darkQuickChat;
        private static Sprite _darkKeyboard;
        private static Sprite _amogusBan;
        private static Sprite _modStamp;
        private static Sprite _editTag;
        private static Sprite _mapSkeld;
        private static Sprite _mapMira;
        private static Sprite _mapPolus;
        private static Sprite _mapAirship;
        private static Sprite _mapFungle;
        private static Sprite _mapPlayer;
        private static Sprite _mapPlayerVisor;
        private static Sprite _mapTaskTick;
        private static Sprite _mapIconSabotage;
    private static Sprite _mapIconTask;

        internal static Sprite DarkReport => _darkReport ??= AmethystExternalResources.CreateSprite("DarkMode/DarkReport.png", "Amethyst.Resources.DarkMode.ImageResource.DarkReport.png");
        internal static Sprite DarkQuickChat => _darkQuickChat ??= AmethystExternalResources.CreateSprite("DarkMode/DarkQuickChat.png", "Amethyst.Resources.DarkMode.ImageResource.DarkQuickChat.png");
        internal static Sprite DarkKeyboard => _darkKeyboard ??= AmethystExternalResources.CreateSprite("DarkMode/DarkKeyboard.png", "Amethyst.Resources.DarkMode.ImageResource.DarkKeyboard.png");
        internal static Sprite AmogusBan => _amogusBan ??= AmethystExternalResources.CreateSprite("DarkMode/AmogusBan.png", "Amethyst.Resources.DarkMode.ImageResource.AmogusBan.png");
        internal static Sprite ModStamp => _modStamp ??= AmethystExternalResources.CreateSprite("ModStamp.png", "Amethyst.Resources.ModStamp.png");
        internal static Sprite EditTag => _editTag ??= AmethystExternalResources.CreateSprite("EditTag.png", "Amethyst.Resources.EditTag.png");
        internal static Sprite MapSkeld => _mapSkeld ??= AmethystExternalResources.CreateSprite("Maps/skeld.png", "Amethyst.Resources.Maps.skeld.png");
        internal static Sprite MapMira => _mapMira ??= AmethystExternalResources.CreateSprite("Maps/mira_hq.png", "Amethyst.Resources.Maps.mira_hq.png");
        internal static Sprite MapPolus => _mapPolus ??= AmethystExternalResources.CreateSprite("Maps/polus.png", "Amethyst.Resources.Maps.polus.png");
        internal static Sprite MapAirship => _mapAirship ??= AmethystExternalResources.CreateSprite("Maps/airship.png", "Amethyst.Resources.Maps.airship.png");
        internal static Sprite MapFungle => _mapFungle ??= AmethystExternalResources.CreateSprite("Maps/fungle.png", "Amethyst.Resources.Maps.fungle.png");
        internal static Sprite MapPlayer => _mapPlayer ??= AmethystExternalResources.CreateSprite("Maps/player.png", "Amethyst.Resources.Maps.player.png");
        internal static Sprite MapPlayerVisor => _mapPlayerVisor ??= AmethystExternalResources.CreateSprite("Maps/player_visor.png", "Amethyst.Resources.Maps.player_visor.png");
        internal static Sprite MapTaskTick => _mapTaskTick ??= AmethystExternalResources.CreateSprite("Maps/tick.png", "Amethyst.Resources.Maps.tick.png");
        internal static Sprite MapIconSabotage => _mapIconSabotage ??= AmethystExternalResources.CreateSprite("Maps/icon_sabotage.png", "Amethyst.Resources.Maps.icon_sabotage.png");
    internal static Sprite MapIconTask => _mapIconTask ??= AmethystExternalResources.CreateSprite("Maps/icon_task.png", "Amethyst.Resources.Maps.icon_task.png");
    }
}
