# FPS 音频模块代码方案

## 代码架构图

```mermaid
flowchart TD
    Shot["PlayerWeaponController.OnShot<br/>本地预测开火成功"] --> PlayerAudio
    Predicted["PlayerBrain.ExecutePredicted<br/>前向预测位移"] --> PlayerAudio
    Presented["RemotePoseInterpolator.Present<br/>远端呈现位移"] --> PlayerAudio
    Fire["ClientManager.EventReceived<br/>去重后的 FireEventMessage"] --> RemoteGunAudio

    subgraph Audio["客户端音频模块"]
        PlayerAudio["PlayerAudio<br/>本地枪声、角色脚步路由"]
        Tracker["FootstepTracker<br/>按实际位移计步"]
        RemoteGunAudio["RemoteGunAudio<br/>远端枪声、槽位选音"]
        Playback["FpsAudioPlayback<br/>2D / 3D 播放与混音"]
        Emitter["WorldAudioEmitter<br/>事件位置、声部租约"]
        PlayerAudio -->|"按移动样本计步"| Tracker
        PlayerAudio -->|"本地枪声、本地脚步 / 远端脚步"| Playback
        RemoteGunAudio -->|"远端枪声"| Playback
        Playback -->|"2D 居中"| Source2D["独立 2D AudioSource"]
        Playback -->|"3D 世界坐标"| Emitter
        Emitter --> HRTF["AudioSource + SteamAudioSource<br/>HRTF 直达声"]
    end
```

| 代码 | 职责与状态 |
| --- | --- |
| `PlayerAudio.cs` | 每个客户端角色持有一份。消费本地成功开火和角色移动样本，持有该角色的 `FootstepTracker`，选取片段并按角色身份提交播放。 |
| `RemoteGunAudio.cs` | 每个客户端会话持有一份。消费已去重的开火广播，排除本地射手，按事件中的槽位与坐标提交播放。 |
| `FootstepTracker.cs` | 普通 C# 类。保存步距余量，计算本步是否踩到了步距阈值及对应的脚底坐标。 |
| `FpsAudioPlayback.cs` | 每个客户端持有一份。管理两个本机 2D 源、四个 Mixer 分组以及 3D 声部租借。 |
| `WorldAudioEmitter.cs` | 每个池化声部持有一份，包装 `AudioSource` 和 `SteamAudioSource`，维护本次播放的对象池租约。 |

枪声片段继续由 `GunResourcePackSO` 提供。脚步片段、步距和速度门槛放在 `FootstepAudioSO`。本地枪声、本地脚步、世界枪声和世界脚步各自有混音音量，世界枪声和世界脚步各自有距离曲线与优先级。[枪械资源包](../Assets/Scripts/GamePlay/Hold/Core/GunResourcePackSO.cs)

## 具体功能实现

### 本地与远端枪声

- **本地枪声。** `PlayerAudio` 仅为本机 `PawnRole.Predicted` 角色订阅 `OnShot`，从回调里的 `Gun` 读取开火变体。成功射击后调用 2D 源的 `PlayOneShot`，允许连发的枪声尾音重叠。2D 源保持 `spatialBlend = 0`、`spatialize = false`、`panStereo = 0`，片段在导入时下混为单声道，确保左右输出一致。[PlayerWeaponController](../Assets/Scripts/GamePlay/Player/PlayerWeaponController.cs) · [Unity 音频导入设置](https://docs.unity.com/en-us/engine/6000.0/manual/audio/reference/class-audio-clip)
- **远端枪声。** 本地身份建立后，`RemoteGunAudio` 只从 `ClientManager.EventReceived` 处理 `FireEventMessage`。当 `fire.netId == localNetId` 时结束处理，避免服务器确认重播本地枪声。其他开火按 `fire.weaponSlot` 读取射手对应槽位的资源，缺少角色或资源时用该槽位的默认片段，在 `fire.origin` 创建 3D 一次性声源。远端表现也会触发 `OnShot`，本地订阅的角色限制确保它只走一条播放路径。[客户端事件接收](../Assets/Scripts/Network/Client/Manager/ClientManager.Events.cs) · [开火消息](../Assets/Scripts/Network/Common/Messages/FireEventMessage.cs)

### 脚步生成

- **本地取样。** 在 `PlayerBrain.ExecutePredicted` 中传入前向模拟的一拍起止位置、时间和接地状态，位移使用碰撞处理后的结果。预测回滚经过运动模拟层，音频回调放在它上面的实时步进层。预测基准重置时清除余量。[PlayerBrain](../Assets/Scripts/GamePlay/Player/PlayerBrain.cs)
- **远端取样。** 给 `RemotePoseInterpolator.Sample` 保留快照已有的 `grounded`，呈现时取当前呈现 Tick 对应的离散接地状态。仅在两次相邻呈现都有效且 Tick 前进时提交位移。首次呈现、快照断档、`epoch` 或 `continuity` 变化时重新取基准。脚步跟随现有快照呈现。[运动状态](../Assets/Scripts/GamePlay/Player/Simulation/PlayerSimState.cs) · [远端插值器](../Assets/Scripts/GamePlay/Player/Presentation/RemotePoseInterpolator.cs)
- **共用计步。** 角色存活、连续接地，且实际水平位移除以采样时间达到速度门槛时，`FootstepTracker` 累计 XZ 位移。达到步距时计算跨过阈值的脚底坐标，并保留余量。停止、离地、死亡、重生和传送时清零。`PlayerAudio` 以 `AudioSettings.dspTime` 限制同一角色的最短播放间隔，补帧时消耗已跨过的步距，避免积压后连播。本机走低音量 2D，远端用角色的脚底坐标走 3D。首期两者共享一组单声道混凝土片段。[项目脚步素材](../Assets/Resources/CS2/Audio/Player/Footsteps)

```text
若角色未存活、前后未连续接地或样本不连续：清空步距余量，本次结束
distance = length((to - from).xz)
若 distance / deltaSeconds 低于速度门槛：清空步距余量，本次结束
total = 步距余量 + distance
若 total >= stepDistance：
    t = (stepDistance - 步距余量) / distance
    发出从 from 到 to 插值到 t 时的脚底位置
步距余量 = total % stepDistance
```

### HRTF、混音与声部回收

- **世界声音。** 项目使用 `Steam Audio Spatializer` 和双声道输出。`WorldAudioEmitter` 接收单声道片段，以事件位置作为固定的发声点。设置 `spatialBlend = 1`、`spatialize = true`、`Direct Binaural = true`，用现有相机的 `AudioListener` 作为听者。距离衰减统一使用 `Curve Driven` 读取 `AudioSource` 曲线，脚步曲线先于枪声衰减至零。关闭遮挡、透射、反射、音频路径传播、混响和 Doppler。相同收听位置与朝向下，墙体对直达声的响度与频谱无影响。[Steam Audio Source 参数](https://valvesoftware.github.io/steam-audio/doc/unity/source.html)
- **声部管理。** 2D 源固定挂各自 Mixer 组。3D 播放先检查听距和并发，上限内从现有对象池租一个声源，绑定当前类别的 Mixer 组与曲线再播放。超出预算时，先比较候选声音与当前低优先级或较远的声部，保留更重要的声音。结束时按原 `PoolLease` 归还，清除 Clip 和临时参数。客户端退出时移除会话订阅并收回活跃声部。[对象池管理器](../Assets/Scripts/Core/ObjectPool/ObjectPoolManager.cs)
