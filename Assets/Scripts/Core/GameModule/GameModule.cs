using UnityEngine;

public static class GameModule
{
    /// <summary>获取管理界面和弹窗的模块。</summary>
    public static ZUI.UIModule UI { get; } = new();
}
