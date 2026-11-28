using UnityEngine;

namespace ZUI
{
    public interface IUIResourceLoader
    {
        /// <summary>获取指定窗口类型的预制体，找不到时返回 null。</summary>
        GameObject GetUIInstance<T>() where T : UINode;
    }
}
