# Amethyst API

供其他 BepInEx 模组调用。命名空间 `Amethyst.Api`，全部类型为 `public`。

## 引用

```xml
<Reference Include="Amethyst">
  <HintPath>path\to\BepInEx\plugins\Amethyst.dll</HintPath>
  <Private>false</Private>
</Reference>
```

`Private=false`：不要把 Amethyst.dll 复制进你的插件目录，运行时由 BepInEx 加载。

## 自定义 RPC

RPC 走 `CallId = 255`，与 Among Us 原生 RPC 表不冲突。载荷自带模组 id，因此不同模组的同号 RPC 互不干扰。

### 声明

```csharp
using Amethyst.Api;
using Hazel;
using InnerNet;

[RegisterCustomRpc(1)]
internal sealed class SendBannerRpc : CustomRpc<MyPlugin, PlayerControl, string>
{
    public SendBannerRpc(MyPlugin plugin, uint id) : base(plugin, id) { }

    public override RpcLocalHandling LocalHandling => RpcLocalHandling.None;

    public override void Write(MessageWriter writer, string data) => writer.Write(data);

    public override string Read(MessageReader reader) => reader.ReadString();

    public override void Handle(PlayerControl player, string data)
    {
        // 收到对端数据
    }
}
```

`CustomRpc<TPlugin, TInnerNetObject>` 是不带载荷的版本，只需实现 `Handle(TInnerNetObject)`。

`LocalHandling` 决定发送方是否也执行 `Handle`：`None` 不执行、`Before` 发送前执行、`After` 发送后执行。

### 发送

```csharp
Rpc<SendBannerRpc>.Instance.Send(PlayerControl.LocalPlayer, "hello");
Rpc<SendBannerRpc>.Instance.SendTo(somePlayer, targetClientId, "hello");
```

注册是自动的：插件加载时扫描程序集里带 `[RegisterCustomRpc(id)]` 的类型。手动注册用 `CustomRpcManager.Register(rpc)`。

### 约束

- `id` 在你的模组内唯一，跨模组不需要避让。
- `TInnerNetObject` 必须是 `InnerNetObject` 子类，`LobbyBehaviour` 不支持。
- 传输默认 `SendOption.Reliable`。

## 模组清单

```csharp
IReadOnlyList<Mod> local = ModList.Current;
Mod mod = ModList.GetById("amethyst.mod");
bool has = ModList.TryGetById("some.mod", out Mod found);

IReadOnlyList<Mod> theirs = ModList.GetRemote(playerId);
bool theyHave = ModList.RemoteHas(playerId, "some.mod");
```

`Mod` 字段：`Id`、`Version`、`Flags`、`Name`、`IsRequiredOnAllClients`。

`ModFlags`：`None`、`RequireOnAllClients`、`RequireOnHost`、`DisableServerAuthority`。

用 `[AmethystModFlags(ModFlags.RequireOnAllClients)]` 标在你的插件类上，或者写在程序集的 `AssemblyMetadata` 里（Key = `Amethyst.ModFlags`）。

远程清单随 Amethyst 的版本探测一起交换：进大厅后每 8 秒一轮，双方互发 `Mod` 列表。`GetRemote` 在收到之前返回空列表。

## 本地化

```csharp
public sealed class MyStrings : ILocalizationProvider
{
    public bool TryGetString(string key, out string value)
    {
        value = key switch
        {
            "MyModTitle" => "我的模组",
            _ => null
        };
        return value != null;
    }
}

LocalizationManager.Register(new MyStrings());
```

注册后，`AmethystText.T("MyModTitle")` 在内置三语（zh/en/ru）都查不到该键时回退到你的 provider。也可以用现成的 `LocalizationManager.DictionaryProvider`。

## 主线程调度

```csharp
Dispatcher.Enqueue(() => { /* 下一帧 Unity 主线程执行 */ });
```

从后台线程（网络回调、文件 IO）碰 Unity 对象时用它。

## 查询

```csharp
PlayerSnapshot me = AmethystApi.Of(PlayerControl.LocalPlayer);
IReadOnlyList<PlayerSnapshot> all = AmethystApi.All();

bool critical = AmethystSabotage.IsCriticalActive();
bool any = AmethystSabotage.IsAnyActive();
IReadOnlyList<PlayerSnapshot> near = AmethystWorld.PlayersWithin(pos, radius);
IReadOnlyList<DeadBody> bodies = AmethystWorld.AllBodies();

AmethystZoomApi.ZoomIn();
AmethystZoomApi.ZoomOut();
AmethystZoomApi.Reset();
```

`PlayerSnapshot` 是只读快照：`Valid`、`Id`、`InstanceId`、`Name`、`ColorId`、`Color`、`RoleType`、`IsImpostor`、`IsDead`、`IsLocal`、`TasksKnown`、`TasksTotal`、`TasksDone`、`TaskRatio` 等。

`AmethystFormat`：`Tag`、`Size`、`NormalizeHex`、`ToColor`、`ToHex`、`Hash`、`HashPuid`、`HashFriendCode`。

`AmethystApi`：`Client`、`ClientOf`、`ClientIdOf`、`PlayerOfClient`、`PlayerOfNetId`、`PlayerByFriendCode`、`PlayerByProductUserId`、`FriendCode`、`ProductUserId`、`Platform`、`NameOf`、`RoleName`、`ColorName`、`TeamHex`、`Same`、`IsImpostorTeam`、`PuidHash`、`FriendCodeHash`。

`ClientOf` 先走游戏的 `GetClientFromCharacter`（O(1)），失败才退到遍历 `allClients`。`Platform` 返回 `Epic` / `Steam` / `Mac` / `MS Store` / `Itch.io` / `iOS` / `Android` / `Switch` / `Xbox` / `PS` / `Starlight`，取不到时为 `Unknown`。`NameOf` 直接读 `GameData`，不构造 `PlayerSnapshot`。

## 协议常量

`AmethystApiProtocol.Marker` = `AMETHYST_API_V1`。`WriteModList` / `ReadModList` 是清单的序列化实现，自己实现握手时可复用。

## 兼容性

- 只在 Amethyst 存在时可用。你的插件应把引用标为可选（`Private=false` 且不硬依赖），或者用反射探测。
- 未安装 Amethyst 时，`CallId=255` 的 RPC 会落到原版处理路径，不会崩溃，但也收不到任何东西。
- Amethyst 的版本探测通道用 `RpcCalls.CancelPet`，与 `CallId=255` 是两条独立通道，互不影响。
