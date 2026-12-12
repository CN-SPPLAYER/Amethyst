using System;
using BepInEx.Unity.IL2CPP;
using Hazel;
using InnerNet;

namespace Amethyst.Api;

public enum RpcLocalHandling
{
    None,
    Before,
    After
}

public static class Rpc<T> where T : UnsafeCustomRpc
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            if (_instance == null) throw new InvalidOperationException(typeof(T).FullName + " isn't registered");
            return _instance;
        }
        internal set
        {
            if (_instance != null) throw new InvalidOperationException(typeof(T).FullName + " is already registered");
            _instance = value;
        }
    }
}

public abstract class UnsafeCustomRpc
{
    protected UnsafeCustomRpc(BasePlugin plugin, uint id)
    {
        UnsafePlugin = plugin ?? throw new ArgumentNullException(nameof(plugin));
        Id = id;
        Mod = ModList.GetByPluginType(plugin.GetType());
    }

    internal CustomRpcManager Manager { get; set; }

    public uint Id { get; }

    public BasePlugin UnsafePlugin { get; }

    public Mod Mod { get; }

    public abstract Type InnerNetObjectType { get; }

    public virtual SendOption SendOption => SendOption.Reliable;

    public abstract RpcLocalHandling LocalHandling { get; }

    protected internal virtual bool IsSingleton => true;

    public abstract void UnsafeWrite(MessageWriter writer, object data);

    public abstract object UnsafeRead(MessageReader reader);

    public abstract void UnsafeHandle(InnerNetObject innerNetObject, object data);

    public void UnsafeSend(InnerNetObject innerNetObject, object data, int targetClientId = -1)
    {
        if (innerNetObject == null) throw new ArgumentNullException(nameof(innerNetObject));
        if (Manager == null) throw new InvalidOperationException("Can't send an unregistered CustomRpc");

        AmongUsClient client = AmongUsClient.Instance;
        if (client == null) return;

        if (LocalHandling == RpcLocalHandling.Before) UnsafeHandle(innerNetObject, data);

        MessageWriter writer = client.StartRpcImmediately(innerNetObject.NetId, CustomRpcManager.CallId, SendOption, targetClientId);
        writer.Write(Mod.Id);
        writer.WritePacked(Id);
        writer.StartMessage(0);
        UnsafeWrite(writer, data);
        writer.EndMessage();
        client.FinishRpcImmediately(writer);

        if (LocalHandling == RpcLocalHandling.After) UnsafeHandle(innerNetObject, data);
    }
}

public abstract class CustomRpc<TPlugin, TInnerNetObject, TData> : UnsafeCustomRpc
    where TPlugin : BasePlugin
    where TInnerNetObject : InnerNetObject
{
    protected CustomRpc(TPlugin plugin, uint id) : base(plugin, id)
    {
    }

    public TPlugin Plugin => (TPlugin)UnsafePlugin;

    public override Type InnerNetObjectType => typeof(TInnerNetObject);

    public abstract void Write(MessageWriter writer, TData data);

    public abstract TData Read(MessageReader reader);

    public abstract void Handle(TInnerNetObject innerNetObject, TData data);

    public override void UnsafeWrite(MessageWriter writer, object data) => Write(writer, (TData)data);

    public override object UnsafeRead(MessageReader reader) => Read(reader);

    public override void UnsafeHandle(InnerNetObject innerNetObject, object data) => Handle((TInnerNetObject)innerNetObject, (TData)data);

    public void Send(InnerNetObject innerNetObject, TData data)
    {
        UnsafeSend(innerNetObject, data);
    }

    public void SendTo(InnerNetObject innerNetObject, int targetClientId, TData data)
    {
        UnsafeSend(innerNetObject, data, targetClientId);
    }
}

public abstract class CustomRpc<TPlugin, TInnerNetObject> : UnsafeCustomRpc
    where TPlugin : BasePlugin
    where TInnerNetObject : InnerNetObject
{
    protected CustomRpc(TPlugin plugin, uint id) : base(plugin, id)
    {
    }

    public TPlugin Plugin => (TPlugin)UnsafePlugin;

    public override Type InnerNetObjectType => typeof(TInnerNetObject);

    public abstract void Handle(TInnerNetObject innerNetObject);

    public override void UnsafeWrite(MessageWriter writer, object data)
    {
    }

    public override object UnsafeRead(MessageReader reader) => null;

    public override void UnsafeHandle(InnerNetObject innerNetObject, object data) => Handle((TInnerNetObject)innerNetObject);

    public void Send(InnerNetObject innerNetObject)
    {
        UnsafeSend(innerNetObject, null);
    }

    public void SendTo(InnerNetObject innerNetObject, int targetClientId)
    {
        UnsafeSend(innerNetObject, null, targetClientId);
    }
}
