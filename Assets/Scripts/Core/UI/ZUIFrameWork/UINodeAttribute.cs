using System;
using System.Reflection;

namespace ZUI
{
    [AttributeUsage(AttributeTargets.Class)]
    public class UINodeAttribute : Attribute
    {
        /// <summary>窗口所属的显示层。</summary>
        public UIType Type { get; }
        /// <summary>预制体相对于 Resources/UI/Prefabs 的路径。</summary>
        public string Path { get; }
        /// <summary>弹窗显示时是否拦截下层界面的操作。</summary>
        public bool IsModal { get; set; }

        /// <summary>指定窗口的显示层和预制体路径。</summary>
        public UINodeAttribute(UIType type, string path,bool ismodal=false)
        {
            Type = type;
            Path = path;
            IsModal=ismodal;
        }

        internal static class For<T> where T : UINode
        {
            internal static readonly UINodeAttribute Value = typeof(T).GetCustomAttribute<UINodeAttribute>();
        }
    }
}
