using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amethyst.Api;

internal static class AmethystWorld
{
    private static readonly List<PlayerControl> Players = new List<PlayerControl>(12);

    internal static PlainShipRoom RoomOf(Vector3 position)
    {
        try
        {
            ShipStatus ship = ShipStatus.Instance;
            if (ship == null || ship.AllRooms == null) return null;

            for (int i = 0; i < ship.AllRooms.Count; i++)
            {
                PlainShipRoom room = ship.AllRooms[i];
                if (room == null || room.roomArea == null) continue;

                if (room.roomArea.OverlapPoint(position)) return room;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static string RoomNameOf(Vector3 position)
    {
        PlainShipRoom room = RoomOf(position);
        if (room == null) return string.Empty;

        try
        {
            return room.RoomId.ToString();
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    internal static string RoomNameOf(PlayerControl pc)
    {
        Vector3 position = default;
        if (!TryPosition(pc, out position)) return string.Empty;

        return RoomNameOf(position);
    }

    internal static bool TryPosition(PlayerControl pc, out Vector3 position)
    {
        position = default;
        if (pc == null) return false;

        try
        {
            position = pc.transform.position;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static List<PlayerControl> PlayersWithin(Vector3 center, float radius)
    {
        Players.Clear();
        if (radius <= 0f) return Players;

        float limit = radius * radius;

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return Players;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null) continue;

                Vector3 at;
                if (!TryPosition(pc, out at)) continue;
                if ((at - center).sqrMagnitude > limit) continue;

                Players.Add(pc);
            }
        }
        catch (Exception)
        {
        }

        return Players;
    }

    internal static List<DeadBody> BodiesWithin(Vector3 center, float radius)
    {
        List<DeadBody> found = new List<DeadBody>(8);
        if (radius <= 0f) return found;

        try
        {
            DeadBody[] all = UnityEngine.Object.FindObjectsOfType<DeadBody>();
            if (all == null) return found;

            float limit = radius * radius;

            for (int i = 0; i < all.Length; i++)
            {
                DeadBody body = all[i];
                if (body == null) continue;

                Vector3 at = default;
                try { at = body.transform.position; } catch (Exception) { continue; }

                if ((at - center).sqrMagnitude <= limit) found.Add(body);
            }
        }
        catch (Exception)
        {
        }

        return found;
    }

    internal static DeadBody BodyOf(byte playerId)
    {
        try
        {
            DeadBody[] all = UnityEngine.Object.FindObjectsOfType<DeadBody>();
            if (all == null) return null;

            for (int i = 0; i < all.Length; i++)
            {
                DeadBody body = all[i];
                if (body == null) continue;
                if (body.ParentId == playerId) return body;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }

    internal static List<DeadBody> AllBodies()
    {
        List<DeadBody> found = new List<DeadBody>(10);

        try
        {
            DeadBody[] all = UnityEngine.Object.FindObjectsOfType<DeadBody>();
            if (all == null) return found;

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null) found.Add(all[i]);
            }
        }
        catch (Exception)
        {
        }

        return found;
    }
}
