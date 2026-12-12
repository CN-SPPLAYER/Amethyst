using System;
using System.Collections.Generic;
using Hazel;

namespace Amethyst.Api;

public static class AmethystApiProtocol
{
    public const string Marker = "AMETHYST_API_V1";

    public static void WriteModList(MessageWriter writer)
    {
        if (writer == null) return;

        IReadOnlyList<Mod> mods = ModList.Current;
        writer.WritePacked(mods.Count);

        for (int i = 0; i < mods.Count; i++)
        {
            Mod mod = mods[i];
            writer.Write(mod.Id);
            writer.Write(mod.Version);
            writer.Write((ushort)mod.Flags);
            if (mod.IsRequiredOnAllClients) writer.Write(mod.Name ?? mod.Id);
        }
    }

    public static IReadOnlyList<Mod> ReadModList(MessageReader reader)
    {
        if (reader == null) return Array.Empty<Mod>();

        List<Mod> mods = new List<Mod>();

        int count = reader.ReadPackedInt32();
        if (count <= 0 || count > 256) return mods;

        for (int i = 0; i < count; i++)
        {
            string id = reader.ReadString();
            string version = reader.ReadString();
            ModFlags flags = (ModFlags)reader.ReadUInt16();
            string name = (flags & ModFlags.RequireOnAllClients) != 0 ? reader.ReadString() : null;
            mods.Add(new Mod(id, version, flags, name));
        }

        return mods;
    }
}
