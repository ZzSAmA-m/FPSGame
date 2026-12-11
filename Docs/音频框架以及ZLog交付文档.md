#  音频模块以及ZLog



## 1. 导入交付包

在目标项目中选择 **Assets → Import Package → Custom Package**，导入 `FPSGame.AudioFramework.unitypackage`。导入后的目录是 `Assets/FPSGameAudioFramework`。首次接入可以选一个空项目，或先核对项目中已有的同名类型和程序集。 [Unity 导入本地资源包说明](https://docs.unity3d.com/cn/current/Manual/AssetPackagesImport.html)

交付包已在 Unity `6000.5.0f1` 空项目验证导入、编译和 Channel 路由。`MixerManager` 的快照保存与 ZLog 的 Console 按钮使用 Unity 编辑器内部接口，换用其他 Unity 版本时可分别验证这两项。

| 包内目录 | 内容 |
| --- | --- |
| `Audio/` | `AudioManager`、`AudioPlayer`、资源包和 Mixer API |
| `Audio/Editor/` | `EditChannels`、`MixerManager` 和路由查看 |
| `Mixer/` | 配置好分组和音量参数的 `TotalAudioMixer.mixer` |
| `Dependencies/RuntimeID/` | 名称到运行时整数 ID 的注册 |
| `Dependencies/ZLog/` | 日志输出和 Console 过滤 |
| `Dependencies/Singleton/` | 基于 `MonoBehaviour` 的 `Singleton<T>` |

## 2. 在场景中播放音频

### 配置场景

1. 确保主相机上有一个启用的 `AudioListener`。导入一段短 WAV 或其他可用的 `AudioClip`。
2. 新建 `AudioSystem` 对象并挂上 `AudioManager`，把 `Assets/FPSGameAudioFramework/Mixer/TotalAudioMixer.mixer` 拖到 **Main Mixer**。`AudioManager.Instance` 会查找场景里已有的组件，因此应在要使用音频服务的场景中配置一个可用的实例。
3. 在发声对象上添加 `AudioPlayer`。点击 Inspector 的 **EditChannels**，勾选 `Player.DEFAULT`，右侧选择 `Default`，点击 **Generate**。保存场景或应用对应的 Prefab 覆盖。
4. 创建 `AudioQuickStart.cs`，挂到发声对象，把 Clip 拖到 **Clip** 字段。进入 Play Mode 后，示例会播放一次 2D 音效。

```csharp
using Audio;
using Core.ZLog;
using UnityEngine;

[RequireComponent(typeof(AudioPlayer))]
public sealed class AudioQuickStart : MonoBehaviour
{
    [SerializeField] private AudioClip clip;

    private void Start()
    {
        if (clip == null)
        {
            ZLog.LogWarning<AudioQuickStart>("请在 Inspector 指定 Clip。");
            return;
        }

        GetComponent<AudioPlayer>().PlayOneShot(
            AudioChannelType.Player.DEFAULT, clip, spatialize: false);
    }
}
```

**Generate** 保存 Channel 和输出分组。进入运行时后，`AudioPlayer` 在 `Awake` 为每个已选 Channel 自动创建一个 `AudioSource`。业务代码可以在 `Start` 或之后传入有效的 Clip 和已生成的 Channel ID。

### 选择播放接口和输出

| 接口 | 用法 |
| --- | --- |
| `Play(id, clip, spatialize)` | 设置 Channel 的主 Clip 并开始播放 |
| `PlayOneShot(id, clip, spatialize)` | 在同一 Channel 追加一次短音，适合叠放按钮声、脚步或其他瞬时音效 |
| `Channels` | 获取当前已生成的 Channel ID 集合快照，用于诊断配置 |

`spatialize: false` 将音源设为 2D。`true` 将 `spatialBlend` 设为 `1` 并开启空间化标志，位置取自发声对象。同一个 Channel 上的声音共用 `AudioSource` 的空间设置，适合统一使用 2D 或 3D。 [Unity PlayOneShot 文档](https://docs.unity3d.com/cn/current/ScriptReference/AudioSource.PlayOneShot.html)

**Channel 是播放入口，Mixer Group 是混音输出。** 内置 Channel 有 `Player.DEFAULT`、`Player.FOOTSTEP`、`Weapon.DEFAULT`、`Weapon.FIRE` 和 `Weapon.RELOAD`。例如，可以让 `Weapon.FIRE` 输出到 `Weapon`，让 `Player.FOOTSTEP` 输出到 `FootStep`。未显式选择 Group 的 Channel 默认使用 `MainMixer` 中的 `Default` 组。

## 3. 用资源包按名称取 Clip

对于直接配置到对象上的 Clip，可以按第二节从 Inspector 引用。需要集中管理时，用 `AudioResourcePack` 注册资源，再由 `AudioResourceManager` 按键查找。

1. 在 `Assets/Resources/AudioPacks` 中右键选择 **Create → ZAudio → AudioResourcePack**。
2. 把资产命名为 `Demo`，在 **Clips** 列表中加入名为 `click` 的 Clip。资源键采用 `包名.Clip名`，此处是 `Demo.click`，区分大小写。
3. 在项目的启动层创建并复用一个 `AudioResourceManager`，或通过 `IAudioResourceProvider` 把它传给需要取音频的组件。构造时会扫描 `Resources/AudioPacks` 下的资源包。

以下示例可以保存为 `AudioPackExample.cs`，挂到已经配置 `Player.DEFAULT` 的发声对象上。

```csharp
using Audio;
using Core.ZLog;
using UnityEngine;

[RequireComponent(typeof(AudioPlayer))]
public sealed class AudioPackExample : MonoBehaviour
{
    private static IAudioResourceProvider resources;

    private void Start()
    {
        resources ??= new AudioResourceManager();

        if (resources.TryRequestClip("Demo.click", out var clip))
        {
            GetComponent<AudioPlayer>().PlayOneShot(
                AudioChannelType.Player.DEFAULT, clip, spatialize: false);
        }
        else
        {
            ZLog.LogWarning<AudioPackExample>("资源键 Demo.click 不可用。");
        }
    }
}
```

`TryRequestClip` 查找失败时返回 `false`。`RequestClip` 查找失败时输出错误并返回 `null`。调用播放前先确认取到了有效 Clip。

通过 **Tools → FPSGame → Validate Audio Packs** 扫描资源包，并在 Console 查看警告。扫描会跳过空槽和同名包，同包中的重复 Clip 键会被标为不可用。修改资源后，重新构造资源服务即可重建索引。

## 4. 调整 Mixer 音量和查看路由

### Mixer Group 层级

```text
Master
├─ SFX
│  ├─ Weapon
│  └─ FootStep
├─ UI
├─ Music
└─ Default
```

调节父组会影响它的子组。例如，声音经过 `Weapon → SFX → Master`，三个组的衰减都会作用到这路声音。`Default` 直接挂在 `Master` 下，走这条路的声音可用 `Default` 或 `Master` 调节。

### 从代码调节

在 `Start` 或之后调用 `SetVol`，例如在音量滑块的事件处理方法里调用下例的 `Apply`。 [Unity AudioMixer.SetFloat 调用时机](https://docs.unity3d.com/cn/current/ScriptReference/Audio.AudioMixer.SetFloat.html)

```csharp
using Audio;
using Core.ZLog;

public static class AudioVolumeExample
{
    public static void Apply()
    {
        var manager = AudioManager.Instance;
        if (manager == null)
        {
            ZLog.LogWarning("场景中找不到 AudioManager。");
            return;
        }

        var mixer = manager.MixerManager;
        mixer.SetVol(MixerVolumeGroup.Default, 0.5f);
        mixer.SetVol(SFX.Weapon, 0.5f);

        if (mixer.TryGetVol(MixerVolumeGroup.Weapon, out var volume))
        {
            ZLog.Log($"Weapon 当前音量为 {volume:0.00}");
        }
    }
}
```

`SetVol` 使用 `0–1` 的线性振幅，有限数会限制在这个范围内。`1` 对应 `0 dB`，`0.5` 约为 `-6.02 dB`，`0` 对应 `-80 dB`。`SetVol` 返回 `false` 时，检查 Mixer 引用、暴露参数和输入值。

- `SetVol(MixerVolumeGroup group, float volume)` 支持内置的七个组。`SFX.Weapon` 和 `SFX.FootStep` 是两个子组的快捷写法。
- `SetVol(string groupName, float volume)` 可以直接传组名，例如 `SetVol("Weapon", 0.5f)`。
- `TryGetVol(MixerVolumeGroup group, out float volume)` 读取 `0–1` 的当前音量设置。
- 使用自定义 Mixer 时，给要控制的组暴露衰减器的音量参数，按 `<GroupName>Volume` 命名，例如 `WeaponVolume`。默认路由会查找名为 `Default` 的 Group。

### 从 MixerManager 面板调节

打开 **工具 → FPSGAME → MixerManager**，也可通过 **Tools → FPSGame → MixerManager** 进入。

- **编辑模式**的滑块修改 Mixer 的初始快照。支持撤销，点击 **保存默认音量** 后写入 Mixer 资源。
- **播放模式**的滑块调整当前运行音量。需要保存玩家设置时，由接入项目保存滑块值，并在下一次运行时调用 `SetVol` 应用。
- 展开某组的 **直接路由的通道**，可以查看已加载场景和项目 Prefab 中直接指向它的 `AudioPlayer`。点击条目定位对象。编辑 Channel 配置后，点 **刷新通道** 更新列表。比如 `Weapon` 经过父组 `SFX`，其直接路由记录显示在 `Weapon` 下。

## 5. 新增 Channel

在与内置 `AudioChannelType` 相同的运行时程序集里新建 `AudioChannelType.Interface.cs`。下面定义一个能在编辑器里选择的 `Interface.CONFIRM`。

```csharp
namespace Audio
{
    public static partial class AudioChannelType
    {
        public sealed class Interface
        {
            private Interface() { }

            public static readonly int CONFIRM =
                GenerateChannelName<Interface>(nameof(CONFIRM));
        }
    }
}
```

编译后，在 **EditChannels** 里勾选 `Interface.CONFIRM`，例如把它输出到 `UI`，再点击 **Generate**。播放时传入 `AudioChannelType.Interface.CONFIRM`。Channel 配置保存名称，运行时按名称重新解析 ID。重命名 Channel 后，在使用旧名称的场景和 Prefab 中重新勾选并生成。

包内 Audio 默认编译进 `Assembly-CSharp`。若业务代码使用自定义 `asmdef`，可以为 Audio 建立运行时程序集，引用 `Core.RuntimeID` 和 `ZLog`，并把包内 `Singleton<T>` 放入该运行时程序集。`Audio/Editor` 则用单独的 Editor-only 程序集引用运行时。调整程序集后，将 `Audio/link.xml` 的程序集名改成实际名称，保留通过反射发现的 Channel 字段。

## 6. RuntimeID 使用方法

`Core.RuntimeID` 把字符串注册为当前脚本域内唯一的 `int`，适合事件表、Channel 或临时运行时字典。常用做法是用 `static readonly` 注册一次，后续直接读取字段。

```csharp
using Core;

public static class DemoRuntimeIds
{
    public static readonly int InventoryOpened =
        RuntimeID.ToRuntimeID("Demo.Inventory.Opened");

    public static readonly int InventoryClosed =
        RuntimeID.ToRuntimeID("Demo.Inventory.Closed");
}
```

- 同名再次注册会抛出 `InvalidOperationException`，`null` 会抛出 `ArgumentNullException`。名称区分大小写，建议使用带业务前缀的完整名。
- 内部从字符串哈希开始分配，冲突时递增寻找空闲 ID。注册过程由锁保护，碰撞时的结果可能受注册顺序影响。
- ID 的有效范围是当前脚本域。存档、网络协议和 Inspector 序列化请保存稳定名称或显式约定的编号。关闭 Domain Reload 时，静态注册状态可能跨多轮 Play Mode 保留。
- 音频的内置 Channel 已由框架注册。业务代码直接用 `AudioChannelType.Player.DEFAULT` 等字段即可。

## 7. ZLog 使用方法

### 输出日志

添加 `using Core.ZLog;`，即可调用 `Log`、`LogWarning` 和 `LogError`。这三个入口都提供泛型写法，泛型版本会在输出里加上类型名。

```csharp
using Core.ZLog;

public sealed class UiLogExample
{
    public void WriteExamples()
    {
        ZLog.Log("界面服务已初始化");
        ZLog.Log<UiLogExample>("背包打开", LogChannel.UI, LogFrequency.Low);
        ZLog.LogWarning("面板配置缺少图标", LogChannel.UI);
        ZLog.LogError<UiLogExample>("找不到面板资源", LogChannel.UI);
    }
}
```

| 参数 | 可用值 | 默认值 |
| --- | --- | --- |
| `LogChannel` | `Default`、`Input`、`Network`、`GamePlay`、`Event`、`UI` | `Default` |
| `LogFrequency` | `Default`、`Low`、`Medium`、`High`、`Extreme` | `Default` |

示例中的第二条输出为 `[UI][Low][UiLogExample] 背包打开`。Frequency 是显隐标签，每次调用都按标签判断。高频路径可以先用 `ShouldLog`，再计算或拼接日志正文。

```csharp
using Core.ZLog;
using UnityEngine;

public static class AudioLogExample
{
    public static void TraceEmitter(Transform emitter)
    {
        if (emitter == null || !ZLog.ShouldLog(LogChannel.GamePlay, LogFrequency.High))
            return;

        ZLog.Log($"发声位置 {emitter.position}", LogChannel.GamePlay, LogFrequency.High);
    }
}
```

### Console 过滤与运行时开关

打开 **Window → General → Console**，点击顶栏的 **ZLog**。Channel 和 Frequency 都勾选时，之后的日志才会进入 Console，警告和错误也参与过滤。有隐藏项时按钮显示为 `ZLog*`。面板设置写入本地 `EditorPrefs`，脚本重载后会恢复。

| API | 用法 |
| --- | --- |
| `ZLog.Enable` | 控制整个 ZLog 的输出 |
| `IsChannelVisible` / `SetChannelVisible` | 查询或设置单个分类 |
| `IsFrequencyVisible` / `SetFrequencyVisible` | 查询或设置单个频率 |
| `SetAllChannelsVisible` / `SetAllFrequenciesVisible` | 批量设置分类或频率 |
| `ShouldLog(channel, frequency)` | 在构造复杂消息前查询是否允许输出 |

过滤对之后的 `ZLog` 调用生效。普通 `Debug.Log` 继续走 Unity 自己的输出路径。玩家构建启动时默认启用全部分类和频率，可以用上表的 API 调整该次运行的显隐。若编辑器里看不到按钮，可以先拉宽 Console，再用代码接口检查过滤状态。

需要项目专用分类时，在 `LogChannel.cs` 末尾追加一个非负的新枚举值，例如 `Audio`。保留已有名称和整数值，以便现有代码和本地过滤设置继续对应。新增分类会以枚举名显示。

## 8. 常见检查

| 现象 | 优先检查 |
| --- | --- |
| Play 后没有声音 | 确认 Clip 已赋值、`AudioListener` 已启用、`AudioPlayer` 已生成对应 Channel。先用 `spatialize: false` 排除听者距离因素。 |
| Console 报「无此channel id」 | 检查代码使用的 Channel 是否在当前对象的 **EditChannels** 中勾选并生成。Prefab 实例还要确认覆盖已保存。 |
| 代码找不到 `Demo.click` | 核对 `Resources/AudioPacks` 路径、包名和 Clip 名的大小写，再用 **Validate Audio Packs** 查看警告。 |
| 调 Weapon 音量时试听没有变化 | 用 **MixerManager** 查看测试 Channel 是否直接路由到 `Weapon`。如果使用本文的 `Player.DEFAULT → Default` 配置，调节 `Default` 或 `Master`。 |
| RuntimeID 报重复名称 | 把同名注册整理为一个共享的 `static readonly` 字段，然后在各个调用点读取字段。 |
| ZLog 没有输出 | 依次检查 `ZLog.Enable`、Channel、Frequency 和 Console 自带的日志级别过滤。 |
