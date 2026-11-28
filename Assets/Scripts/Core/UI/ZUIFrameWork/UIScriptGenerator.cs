using UnityEngine;

namespace ZUI
{
    /// <summary>保存窗口脚本设置和已审阅的控件引用。</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("ZUI/UI Script Generator")]
    public sealed class UIScriptGenerator : MonoBehaviour
    {
#if UNITY_EDITOR
        [System.Serializable]
        public sealed class Binding
        {
            public string fieldName;
            public string typeName;
            public string path;
            public Object target;
            public string error;
        }

        public string className;
        public string outputDirectory = "Assets/Scripts/UI/Generated";
        public UIType windowType = UIType.Page;
        public bool isModal;

        [HideInInspector] public string reviewId;
        [HideInInspector] public System.Collections.Generic.List<Binding> bindings = new();
        [HideInInspector] public string generatedScriptGuid;
#endif
    }
}
