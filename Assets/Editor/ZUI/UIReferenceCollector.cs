using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CSharp;
using UnityEditor;
using UnityEngine;
using Binding = ZUI.UIScriptGenerator.Binding;
using Object = UnityEngine.Object;

namespace ZUI.Editor
{
    internal static class UIReferenceCollector
    {
        private static readonly CSharpCodeProvider CSharp = new();

        internal static bool IsIdentifier(string name) => !string.IsNullOrEmpty(name) &&
            name[0] != '@' && CSharp.IsValidIdentifier(name);

        internal static string SourceTypeName(Type type) =>
            CSharp.GetTypeOutput(new CodeTypeReference(type, CodeTypeReferenceOptions.GlobalReference));

        internal static void Collect(UIScriptGenerator generator)
        {
            var bindings = Scan(generator);
            if (!string.IsNullOrEmpty(generator.reviewId) && MatchesReview(bindings, generator))
                return;
            Undo.RecordObject(generator, "收集 UI 引用");
            generator.bindings = bindings;
            generator.reviewId = Guid.NewGuid().ToString("N");
            EditorUtility.SetDirty(generator);
            if (PrefabUtility.IsPartOfPrefabInstance(generator))
                PrefabUtility.RecordPrefabInstancePropertyModifications(generator);
        }

        internal static void CheckReview(UIScriptGenerator generator)
        {
            if (string.IsNullOrEmpty(generator.reviewId))
                throw new InvalidOperationException("请先收集引用并核对清单。");
            var current = Scan(generator);
            var invalid = current.FirstOrDefault(row => !string.IsNullOrEmpty(row.error));
            if (invalid != null)
                throw new InvalidOperationException($"{invalid.path} — {invalid.error}。请修正后重新收集。");
            if (!MatchesReview(current, generator))
                throw new InvalidOperationException("控件、路径或命名规则已变化，请重新收集引用并核对清单。");
        }

        private static bool MatchesReview(List<Binding> rows, UIScriptGenerator generator) =>
            rows.Count == generator.bindings.Count && rows.Zip(generator.bindings, SameBinding).All(equal => equal);

        private static bool SameBinding(Binding a, Binding b) => b != null && a.fieldName == b.fieldName &&
            a.typeName == b.typeName && a.path == b.path && a.target == b.target && (a.error ?? "") == (b.error ?? "");

        private static List<Binding> Scan(UIScriptGenerator generator)
        {
            var settings = UIScriptGeneratorSettings.Load();
            if (settings == null)
                throw new InvalidOperationException("缺少项目共用的 UIScriptGeneratorSettings 规则资产。");
            var rules = new List<(string prefix, Type type)>();
            var prefixes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rule in settings.rules)
            {
                if (string.IsNullOrWhiteSpace(rule?.prefix) || !prefixes.Add(rule.prefix))
                    throw new InvalidOperationException($"规则前缀为空或重复（{rule?.prefix}），请检查项目规则。");
                var type = string.IsNullOrEmpty(rule.typeName) ? null : Type.GetType(rule.typeName, false);
                if (!UIScriptGeneratorSettings.IsBindingType(type))
                    throw new InvalidOperationException($"项目规则 {rule.prefix} 需要有效的组件类型或 GameObject。");
                rules.Add((rule.prefix, type));
            }
            rules.Sort((a, b) => b.prefix.Length.CompareTo(a.prefix.Length));

            var result = new List<Binding>();
            VisitChildren(generator.transform, "");
            result.Sort((a, b) => string.CompareOrdinal(a.fieldName, b.fieldName));
            foreach (var group in result.GroupBy(row => row.fieldName).Where(group => group.Count() > 1))
                foreach (var row in group)
                    row.error = ("字段名重复 " + row.error).TrimEnd();
            return result;

            void VisitChildren(Transform parent, string parentPath)
            {
                foreach (Transform child in parent)
                {
                    string name = child.name;
                    string path = parentPath.Length == 0 ? name : parentPath + "/" + name;
                    if (child.TryGetComponent<UINode>(out var node))
                    {
                        // 子节点自行管理它下面的控件。
                        string field = name.StartsWith("node_", StringComparison.Ordinal) ? name : "node_" + name;
                        Add(field, path, typeof(UINode), node, null);
                        continue;
                    }
                    foreach (var (prefix, type) in rules)
                    {
                        if (!name.StartsWith(prefix, StringComparison.Ordinal))
                            continue;
                        if (type == typeof(GameObject))
                            Add(name, path, type, child.gameObject, null);
                        else
                        {
                            var matches = child.GetComponents(type);
                            string error = matches.Length == 0 ? $"缺少 {type.Name}" :
                                matches.Length > 1 ? $"同一物体有多个 {type.Name}" : null;
                            Add(name, path, type, matches.Length == 1 ? matches[0] : null, error);
                        }
                        break;
                    }
                    VisitChildren(child, path);
                }
            }

            void Add(string field, string path, Type type, Object target, string error)
            {
                result.Add(new Binding
                {
                    fieldName = field, typeName = UIScriptGeneratorSettings.TypeName(type), path = path, target = target,
                    error = IsIdentifier(field) ? error : "字段名不是有效的 C# 标识符"
                });
            }
        }
    }
}
