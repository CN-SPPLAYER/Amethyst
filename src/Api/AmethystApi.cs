using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using InnerNet;
using UnityEngine;

namespace Amethyst.Api;

internal static class AmethystApi
{
    private static readonly List<PlayerSnapshot> Buffer = new List<PlayerSnapshot>(20);

    internal static bool AmHost
    {
        get
        {
            try
            {
                AmongUsClient client = AmongUsClient.Instance;
                return client != null && client.AmHost;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    internal static bool InLobby
    {
        get
        {
            try
            {
                AmongUsClient client = AmongUsClient.Instance;
                return client != null && !client.IsGameStarted;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    internal static bool InMeeting
    {
        get
        {
            try { return MeetingHud.Instance != null; }
            catch (Exception) { return false; }
        }
    }

    internal static bool InGame
    {
        get
        {
            try
            {
                if (ShipStatus.Instance == null) return false;
                if (LobbyBehaviour.Instance != null) return false;
                AmongUsClient client = AmongUsClient.Instance;
                return client != null && client.IsGameStarted;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    internal static bool InFreePlay
    {
        get
        {
            try
            {
                AmongUsClient client = AmongUsClient.Instance;
                if (client == null || client.NetworkMode != NetworkModes.FreePlay) return false;
                if (ShipStatus.Instance == null) return false;
                return LobbyBehaviour.Instance == null;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    internal static int MapId
    {
        get
        {
            try
            {
                ShipStatus ship = ShipStatus.Instance;
                return ship != null ? (int)ship.Type : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }

    internal static PlayerSnapshot Local => Of(PlayerControl.LocalPlayer);

    internal static bool LocalIsFreeSoul
    {
        get
        {
            PlayerSnapshot me = Local;
            return me.Valid && me.IsDead && !me.IsGuardianAngel;
        }
    }

    internal static PlayerSnapshot Of(PlayerControl pc)
    {
        if (pc == null) return PlayerSnapshot.Empty;

        int instanceId = 0;
        try { instanceId = pc.GetInstanceID(); } catch (Exception) { instanceId = 0; }

        byte id = byte.MaxValue;
        try { id = pc.PlayerId; } catch (Exception) { id = byte.MaxValue; }

        NetworkedPlayerInfo data = null;
        try { data = pc.Data; } catch (Exception) { data = null; }

        bool isLocal = false;
        try
        {
            PlayerControl local = PlayerControl.LocalPlayer;
            isLocal = local != null && local.PlayerId == id;
        }
        catch (Exception)
        {
            isLocal = false;
        }

        if (data == null)
        {
            return new PlayerSnapshot(
                true, id, instanceId, string.Empty, -1, Color.white,
                RoleTypes.Crewmate, false, false, isLocal, false, 0, 0,
                false, false, byte.MaxValue, false,
                string.Empty, string.Empty, string.Empty);
        }

        string name = string.Empty;
        try { name = data.PlayerName ?? string.Empty; } catch (Exception) { name = string.Empty; }

        int colorId = -1;
        try
        {
            if (data.DefaultOutfit != null) colorId = data.DefaultOutfit.ColorId;
        }
        catch (Exception)
        {
            colorId = -1;
        }

        Color color = Color.white;
        if (colorId >= 0) color = AmethystColors.ColorOf(colorId);

        RoleTypes roleType = RoleTypes.Crewmate;
        try { roleType = data.RoleType; } catch (Exception) { roleType = RoleTypes.Crewmate; }

        bool impostor = false;
        try
        {
            RoleBehaviour role = data.Role;
            if (role != null) impostor = role.IsImpostor;
        }
        catch (Exception)
        {
            impostor = false;
        }

        bool dead = false;
        try { dead = data.IsDead; } catch (Exception) { dead = false; }

        bool tasksKnown = false;
        int total = 0;
        int done = 0;
        try
        {
            var tasks = data.Tasks;
            if (tasks != null)
            {
                total = tasks.Count;
                for (int i = 0; i < total; i++)
                {
                    if (tasks[i].Complete) done++;
                }

                tasksKnown = true;
            }
        }
        catch (Exception)
        {
            tasksKnown = false;
            total = 0;
            done = 0;
        }

        bool inVent = false;
        try { inVent = pc.inVent; } catch (Exception) { inVent = false; }

        bool shifting = false;
        byte shiftTarget = byte.MaxValue;
        try
        {
            int target = pc.shapeshiftTargetPlayerId;
            if (target >= 0 && target != 255)
            {
                shifting = true;
                shiftTarget = (byte)target;
            }
        }
        catch (Exception)
        {
            shifting = false;
        }

        bool vanished = false;
        try
        {
            PhantomRole phantom = data.Role != null ? data.Role.TryCast<PhantomRole>() : null;
            if (phantom != null) vanished = phantom.IsInvisible;
        }
        catch (Exception)
        {
            vanished = false;
        }

        string room = string.Empty;
        try
        {
            Vector3 position;
            if (AmethystWorld.TryPosition(pc, out position)) room = AmethystWorld.RoomNameOf(position);
        }
        catch (Exception)
        {
            room = string.Empty;
        }

        string fcHash = string.Empty;
        string puidHash = string.Empty;
        try
        {
            ClientData client = ClientOf(pc);
            if (client != null)
            {
                string fc = client.FriendCode;
                string puid = client.ProductUserId;
                if (!string.IsNullOrEmpty(fc)) fcHash = AmethystFormat.Hash(fc);
                if (!string.IsNullOrEmpty(puid)) puidHash = AmethystFormat.Hash(puid);
            }
        }
        catch (Exception)
        {
            fcHash = string.Empty;
            puidHash = string.Empty;
        }

        return new PlayerSnapshot(
            true, id, instanceId, name, colorId, color,
            roleType, impostor, dead, isLocal, tasksKnown, total, done,
            inVent, shifting, shiftTarget, vanished,
            room, fcHash, puidHash);
    }

    internal static PlayerSnapshot Of(byte playerId)
    {
        try
        {
            GameData data = GameData.Instance;
            if (data == null) return PlayerSnapshot.Empty;

            NetworkedPlayerInfo info = data.GetPlayerById(playerId);
            if (info == null) return PlayerSnapshot.Empty;

            PlayerControl pc = info.Object;
            if (pc != null) return Of(pc);
        }
        catch (Exception)
        {
        }

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return PlayerSnapshot.Empty;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null) continue;

                byte id = byte.MaxValue;
                try { id = pc.PlayerId; } catch (Exception) { continue; }
                if (id == playerId) return Of(pc);
            }
        }
        catch (Exception)
        {
        }

        return PlayerSnapshot.Empty;
    }

    internal static List<PlayerSnapshot> All()
    {
        Buffer.Clear();

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return Buffer;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null) continue;

                PlayerSnapshot snapshot = Of(pc);
                if (snapshot.Valid) Buffer.Add(snapshot);
            }
        }
        catch (Exception)
        {
        }

        return Buffer;
    }

    internal static ClientData Client(int clientId)
    {
        try
        {
            InnerNetClient net = AmongUsClient.Instance;
            if (net == null || net.allClients == null) return null;

            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData c = e.Current;
                if (c != null && c.Id == clientId) return c;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static ClientData ClientOf(PlayerControl pc)
    {
        if (pc == null) return null;

        try
        {
            InnerNetClient net = AmongUsClient.Instance;
            if (net == null || net.allClients == null) return null;

            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData c = e.Current;
                if (c == null) continue;

                PlayerControl character = null;
                try { character = c.Character; } catch (Exception) { character = null; }
                if (character == null) continue;

                if (Same(character, pc)) return c;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static int ClientIdOf(PlayerControl pc)
    {
        ClientData c = ClientOf(pc);
        if (c == null) return -1;

        try { return c.Id; }
        catch (Exception) { return -1; }
    }

    internal static PlayerControl PlayerOfClient(int clientId)
    {
        ClientData c = Client(clientId);
        if (c == null) return null;

        try { return c.Character; }
        catch (Exception) { return null; }
    }

    internal static string FriendCode(PlayerControl pc)
    {
        ClientData c = ClientOf(pc);
        if (c == null) return string.Empty;

        try { return (c.FriendCode ?? string.Empty).Trim(); }
        catch (Exception) { return string.Empty; }
    }

    internal static string ProductUserId(PlayerControl pc)
    {
        ClientData c = ClientOf(pc);
        if (c == null) return string.Empty;

        try { return (c.ProductUserId ?? string.Empty).Trim(); }
        catch (Exception) { return string.Empty; }
    }

    internal static string Platform(PlayerControl pc)
    {
        ClientData c = ClientOf(pc);
        if (c == null) return string.Empty;

        try
        {
            if (c.PlatformData == null) return string.Empty;
            return c.PlatformData.Platform.ToString();
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    internal static PlayerControl PlayerOfNetId(uint netId)
    {
        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return null;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null) continue;

                uint netObjectId = 0;
                try
                {
                    NetworkedPlayerInfo data = pc.Data;
                    if (data != null) netObjectId = data.NetId;
                }
                catch (Exception)
                {
                    netObjectId = 0;
                }

                if (netObjectId == netId) return pc;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static PlayerControl PlayerByFriendCode(string friendCode)
    {
        if (string.IsNullOrEmpty(friendCode)) return null;

        string wanted = friendCode.Trim();

        try
        {
            InnerNetClient net = AmongUsClient.Instance;
            if (net == null || net.allClients == null) return null;

            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData c = e.Current;
                if (c == null) continue;

                string fc = null;
                try { fc = (c.FriendCode ?? string.Empty).Trim(); } catch (Exception) { fc = string.Empty; }
                if (!string.Equals(fc, wanted, StringComparison.OrdinalIgnoreCase)) continue;

                PlayerControl character = null;
                try { character = c.Character; } catch (Exception) { character = null; }
                if (character != null) return character;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static PlayerControl PlayerByProductUserId(string puid)
    {
        if (string.IsNullOrEmpty(puid)) return null;

        string wanted = puid.Trim();

        try
        {
            InnerNetClient net = AmongUsClient.Instance;
            if (net == null || net.allClients == null) return null;

            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData c = e.Current;
                if (c == null) continue;

                string id = null;
                try { id = (c.ProductUserId ?? string.Empty).Trim(); } catch (Exception) { id = string.Empty; }
                if (!string.Equals(id, wanted, StringComparison.OrdinalIgnoreCase)) continue;

                PlayerControl character = null;
                try { character = c.Character; } catch (Exception) { character = null; }
                if (character != null) return character;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static string TeamHex(string hex)
        => AmethystFormat.NormalizeHex(hex);

    internal static string TeamHex(PlayerControl pc)
    {
        try
        {
            NetworkedPlayerInfo data = pc != null ? pc.Data : null;
            if (data == null || data.Role == null) return string.Empty;

            return AmethystFormat.ToHex(data.Role.TeamColor);
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    internal static string PuidHash(PlayerControl pc)
        => AmethystFormat.HashPuid(ProductUserId(pc));

    internal static string FriendCodeHash(PlayerControl pc)
        => AmethystFormat.HashFriendCode(FriendCode(pc));

    internal static string NameOf(byte playerId)
    {
        PlayerSnapshot player = Of(playerId);
        return string.IsNullOrEmpty(player.Name) ? "?" : player.Name;
    }

    internal static string RoleName(RoleTypes role)
        => Patches.AmethystDeadRoleReveal.GetRoleLabel(role, null) ?? role.ToString();

    internal static string ColorName(int colorId)
        => colorId < 0 ? string.Empty : AmethystColors.ColoredColorName(colorId);

    internal static bool Same(PlayerControl a, PlayerControl b)
    {
        if (a == null || b == null) return false;

        try { return a.PlayerId == b.PlayerId; }
        catch (Exception) { return false; }
    }

    internal static bool IsImpostorTeam(RoleTypes role)
        => role == RoleTypes.Impostor || role == RoleTypes.Shapeshifter
        || role == RoleTypes.Phantom || role == RoleTypes.Viper
        || role == RoleTypes.ImpostorGhost;
}
