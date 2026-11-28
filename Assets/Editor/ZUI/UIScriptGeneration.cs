using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZUI.Editor
{
    internal static class UIScriptGeneration
    {
        private const string ResourceFolder = "/Resources/UI/Prefabs/";

        internal static string PrefabPath(UIScriptGenerator generator)
        {
            var stage = PrefabStageUtility.GetPrefabStage(generator.gameObject);
            if (stage != null && stage.prefabContentsRoot == generator.gameObject)
                return stage.assetPath;
            string path = AssetDatabase.GetAssetPath(generator);
            return path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) &&
                AssetDatabase.LoadAssetAtPath<GameObject>(path) == generator.gameObject ? path : "";
        }

        internal static string ResourceKey(string path)
        {
            int index = path.LastIndexOf(ResourceFolder, StringComparison.Ordinal);
            return index < 0 ? "" : Path.ChangeExtension(path.Substring(index + ResourceFolder.Length), null);
        }

        internal static string ClassName(UIScriptGenerator generator, string prefabPath)
        {
            if (!string.IsNullOrWhiteSpace(generator.className))
                return generator.className.Trim();
            string name = string.IsNullOrEmpty(prefabPath) ? generator.name : Path.GetFileNameWithoutExtension(prefabPath);
            return name.EndsWith("UI", StringComparison.Ordinal) ? name : name + "UI";
        }

        internal static string ScriptPath(UIScriptGenerator generator, string className)
        {
            if (!UIReferenceCollector.IsIdentifier(className))
                throw new InvalidOperationException($"无效的 C# 类名 {className}。");
            if (string.IsNullOrWhiteSpace(generator.outputDirectory))
                throw new InvalidOperationException("请选择 Assets 下的运行时脚本目录。");
            string assets = Application.dataPath.Replace('\\', '/');
            string folder = Path.GetFullPath(generator.outputDirectory).Replace('\\', '/').TrimEnd('/');
            bool inside = folder == assets || folder.StartsWith(assets + "/", StringComparison.OrdinalIgnoreCase);
            if (!inside)
                throw new InvalidOperationException("脚本输出目录需要位于项目的 Assets 下。");
            string relative = "Assets" + folder.Substring(assets.Length);
            if (relative.Split('/').Contains("Editor", StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException("请选择可编译进 Player 的目录，Editor 目录中的脚本无法挂载。");
            return relative + "/" + className + ".cs";
        }

        internal static void Generate(UIScriptGenerator generator)
        {
            string prefabPath = PrefabPath(generator);
            if (string.IsNullOrEmpty(prefabPath))
                throw new InvalidOperationException("请在 Project 中选择预制体根节点，或在预制体模式中生成。");
            string guid = AssetDatabase.AssetPathToGUID(prefabPath);
            string className = ClassName(generator, prefabPath);
            string scriptPath = ScriptPath(generator, className);
            UIReferenceCollector.CheckReview(generator);
            string source = Render(generator, prefabPath, guid);
            string previous = AssetDatabase.GUIDToAssetPath(generator.generatedScriptGuid ?? "");
            if (string.IsNullOrEmpty(previous))
                previous = UIBindingQueue.instance.Find(guid)?.scriptPath;
            if (!string.IsNullOrEmpty(previous) && !File.Exists(previous))
                previous = null;
            string owned = previous ?? scriptPath;
            CheckOwnership(generator, guid, className, scriptPath, owned);
            CheckAssembly(generator, scriptPath, allowEmptyAssembly: true);
            SaveAuthoringPrefab(generator, prefabPath);
            EnsureFolder(Path.GetDirectoryName(scriptPath).Replace('\\', '/'));
            bool moved = previous != null && previous != scriptPath;
            if (moved)
            {
                string error = AssetDatabase.MoveAsset(previous, scriptPath);
                if (!string.IsNullOrEmpty(error))
                    throw new IOException(error);
            }
            bool changed = !SourceMatches(scriptPath, source);
            try
            {
                if (changed)
                    WriteSource(scriptPath, source);
            }
            catch
            {
                if (moved)
                    AssetDatabase.MoveAsset(scriptPath, previous);
                throw;
            }
            UIBindingQueue.instance.Put(guid, scriptPath, generator.reviewId);
            if (changed || moved)
                AssetDatabase.ImportAsset(scriptPath, ImportAssetOptions.ForceUpdate);
            if (!changed)
                UIBindingQueue.Schedule();
        }

        internal static string Render(UIScriptGenerator generator, string prefabPath, string guid)
        {
            string key = ResourceKey(prefabPath);
            if (string.IsNullOrEmpty(key))
                throw new InvalidOperationException("窗口预制体需要保存在 Resources/UI/Prefabs/ 下，Show<T>() 将从这里加载。");
            string className = ClassName(generator, prefabPath);
            var fields = new StringBuilder();
            foreach (var row in generator.bindings)
            {
                if (row.fieldName == className)
                    throw new InvalidOperationException($"{row.path} 的字段名与窗口类名相同。");
                var type = Type.GetType(row.typeName, true);
                fields.Append("    [global::UnityEngine.SerializeField] private ")
                    .Append(UIReferenceCollector.SourceTypeName(type)).Append(' ').Append(row.fieldName).Append(";\n");
            }
            string path = AssetDatabase.GUIDToAssetPath("9ae3f0704f5a4a9b8d38bbac8f135c63");
            var template = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
            if (template == null)
                throw new InvalidOperationException("找不到 UINode.cs.txt 代码模板。");
            string literal = "\"" + key.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n") + "\"";
            return OwnershipHeader(guid) + "\n" + template.text.Replace("\r\n", "\n")
                .Replace("{{CLASS_NAME}}", className).Replace("{{UI_TYPE}}", generator.windowType.ToString())
                .Replace("{{IS_MODAL}}", generator.windowType == UIType.Popup && generator.isModal ? "true" : "false")
                .Replace("{{FIELDS}}", fields.ToString()).Replace("{{RESOURCE_PATH}}", literal);
        }

        private static string OwnershipHeader(string guid) => $"// <auto-generated> ZUI prefab {guid} </auto-generated>";

        internal static bool IsOwned(string path, string guid) => !string.IsNullOrEmpty(path) && File.Exists(path) &&
            File.ReadLines(path).FirstOrDefault() == OwnershipHeader(guid);

        internal static bool SourceMatches(string path, string source) =>
            File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == source;

        private static void CheckOwnership(UIScriptGenerator generator, string guid, string className, string path, string previous)
        {
            foreach (var candidate in new[] { path, previous }.Distinct())
                if (File.Exists(candidate) && !IsOwned(candidate, guid))
                    throw new InvalidOperationException($"脚本文件属于其他窗口或手写代码：{candidate}");
            if (generator.TryGetComponent<UINode>(out var root))
            {
                string rootPath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(root));
                if (!IsOwned(rootPath, guid))
                    throw new InvalidOperationException($"根节点已有 {root.GetType().Name}：{rootPath}");
            }
            var ownedType = AssetDatabase.LoadAssetAtPath<MonoScript>(previous)?.GetClass();
            var conflict = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(className, false))
                .FirstOrDefault(t => t != null && t != ownedType);
            if (conflict != null)
            {
                string location = AssetDatabase.FindAssets(className + " t:MonoScript").Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => AssetDatabase.LoadAssetAtPath<MonoScript>(p)?.GetClass() == conflict);
                throw new InvalidOperationException($"类名 {className} 已存在：{location ?? conflict.Assembly.GetName().Name}");
            }
            var other = UIBindingQueue.instance.ConflictingJob(guid, className);
            if (other != null)
                throw new InvalidOperationException($"另一个预制体正在生成同名类：{other.scriptPath}");
        }

        internal static void CheckAssembly(UIScriptGenerator generator, string path, bool allowEmptyAssembly = false)
        {
            string name = AssemblyName(path);
            var assembly = CompilationPipeline.GetAssemblies(AssembliesType.Player).FirstOrDefault(a => a.name == name);
            if (assembly == null)
            {
                // 新 asmdef 在加入第一个脚本前可能还没有编译记录，回填时再校验。
                if (allowEmptyAssembly && !string.IsNullOrEmpty(CompilationPipeline.GetAssemblyDefinitionFilePathFromScriptPath(path)) &&
                    !CompilationPipeline.GetAssemblies(AssembliesType.Editor).Any(a => a.name == name))
                    return;
                throw new InvalidOperationException($"该目录不属于当前 Player 的运行时程序集：{path}");
            }
            var available = assembly.allReferences.Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.Ordinal);
            available.Add(name);
            var required = generator.bindings.Select(b => Type.GetType(b.typeName, true)).Append(typeof(UINode));
            foreach (var type in required)
                if (!available.Contains(type.Assembly.GetName().Name))
                    throw new InvalidOperationException($"{name} 需要引用 {type.Assembly.GetName().Name} 才能使用 {type.Name}。");
        }

        internal static string AssemblyName(string path) =>
            Path.GetFileNameWithoutExtension(CompilationPipeline.GetAssemblyNameFromScriptPath(path));

        internal static void SaveAuthoringPrefab(UIScriptGenerator generator, string path)
        {
            var stage = PrefabStageUtility.GetPrefabStage(generator.gameObject);
            bool saved;
            if (stage != null)
            {
                PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path, out saved);
                if (saved)
                    stage.ClearDirtiness();
            }
            else
                PrefabUtility.SavePrefabAsset(generator.gameObject, out saved);
            if (!saved)
                throw new IOException("无法保存预制体 " + path);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, Path.GetFileName(folder))))
                throw new IOException("无法创建目录 " + folder);
        }

        private static void WriteSource(string path, string source)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + "~";
            try
            {
                File.WriteAllText(temporary, source, new UTF8Encoding(false));
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
    }
}
