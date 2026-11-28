using UnityEngine;

namespace ZUI
{
    public class UIResourceLoader : IUIResourceLoader
    {
        /// <summary>按窗口特性加载预制体，找不到时返回 null。</summary>
        public GameObject GetUIInstance<T>() where T : UINode
        {
            var attribute = UINodeAttribute.For<T>.Value;
            if (attribute == null)
                return null;

            return Resources.Load<GameObject>($"UI/Prefabs/{attribute.Path}");
        }
    }
}
