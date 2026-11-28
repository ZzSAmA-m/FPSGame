using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZUI.Editor
{
    public sealed class UIScriptGeneratorSettings : ScriptableObject
    {
        [Serializable]
        public sealed class Rule
        {
            public string prefix;
            public string typeName;
        }

        public List<Rule> rules = new();

        internal static UIScriptGeneratorSettings Load()
        {
            var path = AssetDatabase.GUIDToAssetPath("b965c58e3a4a4541adc9010670c5d99a");
            return AssetDatabase.LoadAssetAtPath<UIScriptGeneratorSettings>(path);
        }

        internal static string TypeName(Type type) => $"{type.FullName}, {type.Assembly.GetName().Name}";

        internal static bool IsBindingType(Type type) => type != null && type.IsVisible && !type.IsGenericType &&
            (type == typeof(GameObject) || typeof(Component).IsAssignableFrom(type));
    }

    [CustomPropertyDrawer(typeof(UIScriptGeneratorSettings.Rule))]
    internal sealed class UIBindingRuleDrawer : PropertyDrawer
    {
        private static Type[] _types;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var prefix = property.FindPropertyRelative("prefix");
            var typeName = property.FindPropertyRelative("typeName");
            var left = new Rect(position.x, position.y, position.width * 0.32f, position.height);
            var right = Rect.MinMaxRect(left.xMax + 4, position.y, position.xMax, position.yMax);
            EditorGUI.PropertyField(left, prefix, GUIContent.none);
            var type = Type.GetType(typeName.stringValue, false);
            string caption = type?.FullName ?? (string.IsNullOrEmpty(typeName.stringValue) ? "选择类型" : typeName.stringValue);
            if (EditorGUI.DropdownButton(right, new GUIContent(caption), FocusType.Keyboard))
            {
                _types ??= TypeCache.GetTypesDerivedFrom<Component>().Append(typeof(GameObject))
                    .Where(UIScriptGeneratorSettings.IsBindingType).OrderBy(t => t.FullName, StringComparer.Ordinal).ToArray();
                var asset = property.serializedObject.targetObject;
                var path = typeName.propertyPath;
                var menu = new GenericMenu();
                foreach (var option in _types)
                {
                    var name = UIScriptGeneratorSettings.TypeName(option);
                    menu.AddItem(new GUIContent(option.FullName.Replace('.', '/')), type == option, () =>
                    {
                        using var serialized = new SerializedObject(asset);
                        serialized.FindProperty(path).stringValue = name;
                        serialized.ApplyModifiedProperties();
                    });
                }
                menu.DropDown(right);
            }
            EditorGUI.EndProperty();
        }
    }
}
