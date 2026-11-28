using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZUI.Editor
{
    // 脚本编译会重载编辑器，按预制体 GUID 恢复待绑定的窗口。
    [FilePath("Library/ZUI/PendingBindings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class UIBindingQueue : ScriptableSingleton<UIBindingQueue>
    {
        [Serializable]
        internal sealed class Job
        {
            public string prefabGuid;
            public string scriptPath;
            public string reviewId;
            public string error;
        }

        [SerializeField] private List<Job> jobs = new();

        internal Job Find(string guid) => jobs.Find(job => job.prefabGuid == guid);

        internal Job ConflictingJob(string guid, string className) => jobs.Find(job => job.prefabGuid != guid &&
            Path.GetFileNameWithoutExtension(job.scriptPath) == className);

        internal void Put(string guid, string path, string reviewId)
        {
            var job = Find(guid);
            if (job == null)
            {
                job = new Job { prefabGuid = guid };
                jobs.Add(job);
            }
            job.scriptPath = path;
            job.reviewId = reviewId;
            job.error = "";
            Save(true);
        }

        [InitializeOnLoadMethod]
        internal static void Schedule()
        {
            EditorApplication.update -= ProcessWhenReady;
            EditorApplication.update += ProcessWhenReady;
        }

        private static void ProcessWhenReady()
        {
            if (instance.jobs.Count > 0 &&
                (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode))
                return;
            EditorApplication.update -= ProcessWhenReady;
            if (EditorUtility.scriptCompilationFailed || instance.jobs.Count == 0)
                return;
            foreach (var job in instance.jobs.ToArray())
            {
                string path = AssetDatabase.GUIDToAssetPath(job.prefabGuid);
                try
                {
                    if (!string.IsNullOrEmpty(path))
                        BindPrefab(job, path);
                    instance.jobs.Remove(job);
                }
                catch (Exception e)
                {
                    job.error = e.Message;
                }
            }
            instance.Save(true);
        }

        private static void BindPrefab(Job job, string path)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            bool open = stage != null && stage.assetPath == path;
            var root = open ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.TryGetComponent<UIScriptGenerator>(out var generator))
                    return;
                if (generator.reviewId != job.reviewId)
                    throw new InvalidOperationException("清单已重新收集，请核对后再次生成。");
                UIReferenceCollector.CheckReview(generator);
                string className = UIScriptGeneration.ClassName(generator, path);
                if (UIScriptGeneration.ScriptPath(generator, className) != job.scriptPath ||
                    !UIScriptGeneration.IsOwned(job.scriptPath, job.prefabGuid) ||
                    !UIScriptGeneration.SourceMatches(job.scriptPath, UIScriptGeneration.Render(generator, path, job.prefabGuid)))
                    throw new InvalidOperationException("窗口设置、模板或生成文件已变化，请重新生成。");
                var type = AssetDatabase.LoadAssetAtPath<MonoScript>(job.scriptPath)?.GetClass();
                if (type == null || type.FullName != className || !typeof(UINode).IsAssignableFrom(type) ||
                    type.Assembly.GetName().Name != UIScriptGeneration.AssemblyName(job.scriptPath))
                    throw new InvalidOperationException($"等待 {className} 成功编译，请检查 Console。");
                UIScriptGeneration.CheckAssembly(generator, job.scriptPath);
                var attribute = type.GetCustomAttribute<UINodeAttribute>();
                if (attribute == null || attribute.Path != UIScriptGeneration.ResourceKey(path) ||
                    attribute.Type != generator.windowType || attribute.IsModal != (generator.windowType == UIType.Popup && generator.isModal))
                    throw new InvalidOperationException($"已编译的 {className} 窗口设置与预制体不一致，请检查生成模板。");
                var existing = root.GetComponent<UINode>();
                if (existing != null && existing.GetType() != type)
                    throw new InvalidOperationException($"根节点已挂载 {existing.GetType().Name}，无法绑定 {className}。");
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                foreach (var row in generator.bindings)
                {
                    var field = type.GetField(row.fieldName, flags);
                    if (field?.FieldType != Type.GetType(row.typeName, true) || !field.IsDefined(typeof(SerializeField), false))
                        throw new InvalidOperationException($"编译字段与已审阅的 {row.fieldName} 不一致。");
                }

                var component = existing != null ? existing :
                    (open ? Undo.AddComponent(root, type) : root.AddComponent(type));
                using var serialized = new SerializedObject(component);
                foreach (var row in generator.bindings)
                    serialized.FindProperty(row.fieldName).objectReferenceValue = row.target;
                serialized.ApplyModifiedProperties();
                generator.generatedScriptGuid = AssetDatabase.AssetPathToGUID(job.scriptPath);
                EditorUtility.SetDirty(generator);
                if (PrefabUtility.IsPartOfPrefabInstance(generator))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(generator);
                if (open)
                    UIScriptGeneration.SaveAuthoringPrefab(generator, path);
                else
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                    if (!saved)
                        throw new IOException("无法保存预制体 " + path);
                }
            }
            finally
            {
                if (!open)
                    PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
