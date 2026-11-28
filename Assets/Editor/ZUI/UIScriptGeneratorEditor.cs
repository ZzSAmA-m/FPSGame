using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ZUI.Editor
{
    [CustomEditor(typeof(UIScriptGenerator))]
    internal sealed class UIScriptGeneratorEditor : UnityEditor.Editor
    {
        private string _message;
        private MessageType _messageType;
        private bool _expanded = true;

        public override void OnInspectorGUI()
        {
            var generator = (UIScriptGenerator)target;
            string path = UIScriptGeneration.PrefabPath(generator);
            serializedObject.Update();
            var className = serializedObject.FindProperty(nameof(generator.className));
            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.TextField("窗口类名", UIScriptGeneration.ClassName(generator, path));
            if (EditorGUI.EndChangeCheck())
                className.stringValue = name;
            DrawDirectory(serializedObject.FindProperty(nameof(generator.outputDirectory)));
            var windowType = serializedObject.FindProperty(nameof(generator.windowType));
            EditorGUILayout.PropertyField(windowType, new GUIContent("窗口层级"));
            if ((UIType)windowType.intValue == UIType.Popup)
            {
                using var indent = new EditorGUI.IndentLevelScope();
                var isModal = serializedObject.FindProperty(nameof(generator.isModal));
                EditorGUILayout.PropertyField(isModal, new GUIContent("模态弹窗 (IsModal)", "勾选后，此弹窗会拦截下层界面的输入。"));
            }
            serializedObject.ApplyModifiedProperties();

            string key = UIScriptGeneration.ResourceKey(path);
            EditorGUILayout.LabelField("窗口资源路径", string.IsNullOrEmpty(key) ? "需要 Resources/UI/Prefabs/ 下的预制体" : key);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel("项目命名规则");
                if (GUILayout.Button("查看或编辑规则"))
                    Selection.activeObject = UIScriptGeneratorSettings.Load();
            }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
            {
                if (GUILayout.Button("收集引用"))
                    Run(() => UIReferenceCollector.Collect(generator), "已收集引用。");
                DrawBindings(generator, path);
                if (GUILayout.Button("生成代码"))
                    Run(() => UIScriptGeneration.Generate(generator), "已提交生成和绑定。");
            }
            var job = string.IsNullOrEmpty(path) ? null : UIBindingQueue.instance.Find(AssetDatabase.AssetPathToGUID(path));
            if (job != null)
            {
                string status = !string.IsNullOrEmpty(job.error) ? job.error : EditorUtility.scriptCompilationFailed ?
                    "绑定等待脚本编译成功，请检查 Console。" : "正在等待编译和引用回填…";
                EditorGUILayout.HelpBox(status, string.IsNullOrEmpty(job.error) ? MessageType.Info : MessageType.Error);
            }
            if (!string.IsNullOrEmpty(_message))
                EditorGUILayout.HelpBox(_message, _messageType);
            if (!string.IsNullOrEmpty(generator.generatedScriptGuid))
                EditorGUILayout.LabelField("已绑定脚本", AssetDatabase.GUIDToAssetPath(generator.generatedScriptGuid), EditorStyles.wordWrappedLabel);
        }

        private static void DrawDirectory(SerializedProperty directory)
        {
            using var line = new EditorGUILayout.HorizontalScope();
            EditorGUILayout.PropertyField(directory, new GUIContent("脚本输出目录"));
            if (!GUILayout.Button("选择", GUILayout.Width(44)))
                return;
            string start = Directory.Exists(directory.stringValue) ? Path.GetFullPath(directory.stringValue) : Application.dataPath;
            string folder = EditorUtility.OpenFolderPanel("选择脚本输出目录", start, "");
            if (!string.IsNullOrEmpty(folder))
            {
                string relative = FileUtil.GetProjectRelativePath(folder);
                directory.stringValue = string.IsNullOrEmpty(relative) ? folder : relative;
            }
        }

        private void DrawBindings(UIScriptGenerator generator, string prefabPath)
        {
            if (string.IsNullOrEmpty(generator.reviewId))
                return;
            _expanded = EditorGUILayout.Foldout(_expanded, $"已收集的引用（{generator.bindings.Count}）", true);
            if (!_expanded)
                return;
            foreach (var row in generator.bindings)
            {
                using var box = new EditorGUILayout.VerticalScope(EditorStyles.helpBox);
                var type = Type.GetType(row.typeName, false);
                EditorGUILayout.LabelField(row.fieldName, type?.Name ?? row.typeName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(row.path, EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUI.DisabledScope(row.target == null))
                {
                    var reference = row.target;
                    var label = new GUIContent(EditorGUIUtility.ObjectContent(reference, type ?? typeof(Object)));
                    label.tooltip = "在预制体层级中定位";
                    if (GUILayout.Button(label, EditorStyles.objectField))
                        EditorApplication.delayCall += () =>
                        {
                            if (generator && reference)
                                Locate(generator, reference, prefabPath);
                        };
                }
                if (!string.IsNullOrEmpty(row.error))
                    EditorGUILayout.HelpBox(row.error, MessageType.Error);
            }
        }

        private static void Locate(UIScriptGenerator generator, Object reference, string prefabPath)
        {
            var go = reference is Component component ? component.gameObject : (GameObject)reference;
            if (EditorUtility.IsPersistent(go) && !string.IsNullOrEmpty(prefabPath) && go.transform.IsChildOf(generator.transform))
            {
                var indices = new Stack<int>();
                for (var item = go.transform; item != generator.transform; item = item.parent)
                    indices.Push(item.GetSiblingIndex());
                var stage = PrefabStageUtility.OpenPrefab(prefabPath);
                if (stage == null)
                    return;
                var itemInStage = stage.prefabContentsRoot.transform;
                foreach (int index in indices)
                    itemInStage = itemInStage.GetChild(index);
                go = itemInStage.gameObject;
            }
            Selection.activeGameObject = go;
            EditorGUIUtility.PingObject(go);
        }

        private void Run(Action action, string success)
        {
            try
            {
                action();
                _message = success;
                _messageType = MessageType.Info;
            }
            catch (Exception e)
            {
                _message = e.Message;
                _messageType = MessageType.Error;
            }
        }
    }
}
