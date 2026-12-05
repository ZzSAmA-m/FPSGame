using Audio;
using UnityEngine;

public static class GameModule
{
    /// <summary>获取管理界面和弹窗的模块。</summary>
    public static ZUI.UIModule UI { get; private set;} 
    public static AudioResourceManager AudioResourceManager{get;private set;}

    
    [RuntimeInitializeOnLoadMethod]

    private static void Initialize()
    {
        UI=new();
        AudioResourceManager=new();
    }
}
