using Audio;
using Core.Scenes;
using UnityEngine;

public static class GameModule
{
    /// <summary>获取管理界面和弹窗的模块。</summary>
    public static ZUI.UIModule UI { get; private set; }
    public static SceneLoader Scenes { get; private set; }
    /// <summary>在首个场景的 Awake 和 OnEnable 之前初始化的音频资源服务。</summary>
    public static IAudioResourceProvider AudioResourceManager { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Scenes = new SceneLoader();
        UI = new ZUI.UIModule();
        AudioResourceManager = new AudioResourceManager();
    }
}
