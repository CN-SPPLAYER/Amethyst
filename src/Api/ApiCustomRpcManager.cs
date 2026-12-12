using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Hazel;
using InnerNet;

namespace Amethyst.Api;

public sealed class CustomRpcManager
{
    public const byte CallId = byte.MaxValue;

    private readonly List<UnsafeCustomRpc> _list = new List<UnsafeCustomRpc>();
    private readonly Dictionary<Type, Dictionary<string, Dictionary<uint, UnsafeCustomRpc>>> _map =
        new Dictionary<Type, Dictionary<string, Dictionary<uint, UnsafeCustomRpc>>>();

    internal static CustomRpcManager Instance { get; private set; }

    internal static CustomRpcManager Ensure()
    {
        if (Instance == null) Instance = new CustomRpcManager();
        return Instance;
    }

    public IReadOnlyList<UnsafeCustomRpc> List => _list;

    public void Register(UnsafeCustomRpc customRpc)
    {
        if (customRpc == null) throw new ArgumentNullException(nameof(customRpc));
        if (customRpc.Manager != null) return;

        customRpc.Manager = this;
        _list.Add(customRpc);

        Type target = customRpc.InnerNetObjectType;
        if (!_map.TryGetValue(target, out Dictionary<string, Dictionary<uint, UnsafeCustomRpc>> byMod))
        {
            byMod = new Dictionary<string, Dictionary<uint, UnsafeCustomRpc>>(StringComparer.Ordinal);
            _map[target] = byMod;
        }

        string modId = customRpc.Mod.Id;
        if (!byMod.TryGetValue(modId, out Dictionary<uint, UnsafeCustomRpc> byId))
        {
            byId = new Dictionary<uint, UnsafeCustomRpc>();
            byMod[modId] = byId;
        }

        byId[customRpc.Id] = customRpc;

        if (!customRpc.IsSingleton) return;

        try
        {
            typeof(Rpc<>)
                .MakeGenericType(customRpc.GetType())
                .GetProperty(nameof(Rpc<UnsafeCustomRpc>.Instance))
                .SetValue(null, customRpc);
        }
        catch (Exception)
        {
        }
    }

    internal static bool HandleRpc(InnerNetObject innerNetObject, byte callId, MessageReader reader)
    {
        if (callId != CallId || innerNetObject == null || reader == null) return false;

        CustomRpcManager manager = Instance;
        if (manager == null) return true;

        int position = reader.Position;
        try
        {
            if (!manager._map.TryGetValue(innerNetObject.GetType(), out Dictionary<string, Dictionary<uint, UnsafeCustomRpc>> byMod))
                return true;

            string modId = reader.ReadString();
            uint id = reader.ReadPackedUInt32();

            if (!byMod.TryGetValue(modId, out Dictionary<uint, UnsafeCustomRpc> byId)) return true;
            if (!byId.TryGetValue(id, out UnsafeCustomRpc customRpc)) return true;

            MessageReader payload = reader.ReadMessage();
            try
            {
                customRpc.UnsafeHandle(innerNetObject, customRpc.UnsafeRead(payload));
            }
            finally
            {
                try { payload.Recycle(); } catch (Exception) { }
            }

            return true;
        }
        catch (Exception)
        {
            try { reader.Position = position; } catch (Exception) { }
            return true;
        }
    }
}

[HarmonyPatch]
internal static class AmethystCustomRpcHandlePatch
{
    public static IEnumerable<MethodBase> TargetMethods()
    {
        Type[] types;
        try { types = typeof(InnerNetObject).Assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { types = ex.Types; }

        for (int i = 0; i < types.Length; i++)
        {
            Type type = types[i];
            if (type == null || type == typeof(LobbyBehaviour)) continue;
            if (!type.IsSubclassOf(typeof(InnerNetObject))) continue;

            MethodInfo method = null;
            try { method = type.GetMethod(nameof(InnerNetObject.HandleRpc), AccessTools.allDeclared); }
            catch (Exception) { }

            if (method != null) yield return method;
        }
    }

    public static bool Prefix(InnerNetObject __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        try { return !CustomRpcManager.HandleRpc(__instance, callId, reader); }
        catch (Exception) { return true; }
    }
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public sealed class RegisterCustomRpcAttribute : Attribute
{
    private static readonly HashSet<Assembly> Registered = new HashSet<Assembly>();

    public RegisterCustomRpcAttribute(uint id)
    {
        Id = id;
    }

    public uint Id { get; }

    public static void Register(Assembly assembly, BepInEx.Unity.IL2CPP.BasePlugin plugin)
    {
        if (assembly == null || plugin == null) return;
        if (!Registered.Add(assembly)) return;

        Type[] types;
        try { types = assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { types = ex.Types; }

        CustomRpcManager manager = CustomRpcManager.Ensure();

        for (int i = 0; i < types.Length; i++)
        {
            Type type = types[i];
            if (type == null || type.IsAbstract) continue;

            object[] attributes = type.GetCustomAttributes(typeof(RegisterCustomRpcAttribute), false);
            if (attributes.Length == 0) continue;

            if (!type.IsSubclassOf(typeof(UnsafeCustomRpc)))
                throw new InvalidOperationException(type.FullName + " has RegisterCustomRpc but doesn't extend UnsafeCustomRpc");

            RegisterCustomRpcAttribute attribute = (RegisterCustomRpcAttribute)attributes[0];
            UnsafeCustomRpc rpc = (UnsafeCustomRpc)Activator.CreateInstance(type, plugin, attribute.Id);
            manager.Register(rpc);
        }
    }

    internal static void Initialize()
    {
        try
        {
            BepInEx.Unity.IL2CPP.IL2CPPChainloader chainloader = BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance;
            if (chainloader == null) return;

            foreach (BepInEx.PluginInfo info in chainloader.Plugins.Values)
            {
                if (info == null || info.Instance == null) continue;
                Register(info.Instance.GetType().Assembly, (BepInEx.Unity.IL2CPP.BasePlugin)info.Instance);
            }

            chainloader.PluginLoad += (info, assembly, plugin) => Register(assembly, plugin);
        }
        catch (Exception)
        {
        }
    }
}
