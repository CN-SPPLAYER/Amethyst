using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace Amethyst.Api;

public static class ModList
{
    private static readonly Dictionary<string, Mod> ById = new Dictionary<string, Mod>(StringComparer.Ordinal);
    private static readonly Dictionary<Type, Mod> ByPluginType = new Dictionary<Type, Mod>();
    private static readonly Dictionary<byte, IReadOnlyList<Mod>> Remote = new Dictionary<byte, IReadOnlyList<Mod>>();
    private static readonly List<Mod> Local = new List<Mod>();

    private static bool _initialized;

    public static IReadOnlyList<Mod> Current => Local;

    public static bool TryGetById(string id, out Mod mod)
    {
        mod = default;
        return !string.IsNullOrEmpty(id) && ById.TryGetValue(id, out mod);
    }

    public static Mod GetById(string id)
    {
        if (TryGetById(id, out Mod mod)) return mod;
        throw new KeyNotFoundException("Unknown mod id: " + id);
    }

    internal static Mod GetByPluginType(Type pluginType)
    {
        if (pluginType != null && ByPluginType.TryGetValue(pluginType, out Mod mod)) return mod;
        return new Mod(pluginType?.Assembly.GetName().Name ?? "unknown", string.Empty);
    }

    public static IReadOnlyList<Mod> GetRemote(byte playerId)
    {
        return Remote.TryGetValue(playerId, out IReadOnlyList<Mod> list) ? list : Array.Empty<Mod>();
    }

    public static bool RemoteHas(byte playerId, string modId)
    {
        IReadOnlyList<Mod> list = GetRemote(playerId);
        for (int i = 0; i < list.Count; i++)
            if (string.Equals(list[i].Id, modId, StringComparison.Ordinal)) return true;
        return false;
    }

    internal static void SetRemote(byte playerId, IReadOnlyList<Mod> mods)
    {
        if (mods == null || mods.Count == 0) Remote.Remove(playerId);
        else Remote[playerId] = mods;
    }

    internal static void ForgetRemote(byte playerId) => Remote.Remove(playerId);

    internal static void ResetRemote() => Remote.Clear();

    internal static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;

        try
        {
            foreach (PluginInfo info in IL2CPPChainloader.Instance.Plugins.Values)
            {
                if (info == null || info.Instance == null) continue;
                Add(info, (BasePlugin)info.Instance);
            }
        }
        catch (Exception)
        {
        }

        try
        {
            IL2CPPChainloader.Instance.PluginLoad += (info, assembly, plugin) =>
            {
                if (info == null || plugin == null) return;
                Add(info, plugin);
            };
        }
        catch (Exception)
        {
        }
    }

    private static void Add(PluginInfo info, BasePlugin plugin)
    {
        Type pluginType = plugin.GetType();
        if (ByPluginType.ContainsKey(pluginType)) return;

        string id = ReadMetadataString(info, "GUID") ?? pluginType.Assembly.GetName().Name;
        if (string.IsNullOrEmpty(id)) return;

        string version = ReadMetadataString(info, "Version") ?? "0.0.0";
        string name = ReadMetadataString(info, "Name") ?? id;

        Mod mod = new Mod(id, version, AmethystModFlagsAttribute.GetFlags(pluginType), name);

        ByPluginType[pluginType] = mod;
        if (!ById.ContainsKey(mod.Id))
        {
            ById[mod.Id] = mod;
            Local.Add(mod);
        }
    }

    private static string ReadMetadataString(PluginInfo info, string property)
    {
        try
        {
            object metadata = info?.Metadata;
            if (metadata == null) return null;

            object value = metadata.GetType().GetProperty(property)?.GetValue(metadata);
            return value?.ToString();
        }
        catch (Exception)
        {
            return null;
        }
    }
}

[AttributeUsage(AttributeTargets.Class)]
public sealed class AmethystModFlagsAttribute : Attribute
{
    public AmethystModFlagsAttribute(ModFlags flags)
    {
        Flags = flags;
    }

    public ModFlags Flags { get; }

    internal static ModFlags GetFlags(Type type)
    {
        if (type == null) return ModFlags.None;

        object[] onType = type.GetCustomAttributes(typeof(AmethystModFlagsAttribute), false);
        if (onType.Length > 0) return ((AmethystModFlagsAttribute)onType[0]).Flags;

        object[] onAssembly = type.Assembly.GetCustomAttributes(typeof(AssemblyMetadataAttribute), false);
        for (int i = 0; i < onAssembly.Length; i++)
        {
            AssemblyMetadataAttribute metadata = (AssemblyMetadataAttribute)onAssembly[i];
            if (!string.Equals(metadata.Key, "Amethyst.ModFlags", StringComparison.Ordinal)) continue;
            if (string.IsNullOrEmpty(metadata.Value)) continue;
            if (Enum.TryParse(metadata.Value, out ModFlags parsed)) return parsed;
        }

        return ModFlags.None;
    }
}
