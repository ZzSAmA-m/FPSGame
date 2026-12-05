using UnityEditor;
using UnityEngine;

namespace Audio
{
    [CustomEditor(typeof(AudioPlayer))]
    internal sealed class AudioPlayerEditor : Editor
    {
        internal const string ChannelIdsProperty = "_injectedChannelIds";
        internal const string ChannelNamesProperty = "_injectedChannelNames";

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

            DrawPropertiesExcluding(serializedObject, "m_Script", ChannelIdsProperty, ChannelNamesProperty);
            serializedObject.ApplyModifiedProperties();

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("EditChannels"))
                    AudioPlayerChannelWindow.Open((AudioPlayer)target);
            }

            DrawChannels(
                serializedObject.FindProperty(ChannelIdsProperty),
                serializedObject.FindProperty(ChannelNamesProperty));
        }

        private static void DrawChannels(SerializedProperty ids, SerializedProperty names)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Injected Channels", EditorStyles.boldLabel);

            if (names.arraySize > 0)
            {
                for (var i = 0; i < names.arraySize; i++)
                {
                    var name = names.GetArrayElementAtIndex(i).stringValue;
                    if (AudioChannelType.Channels.TryGetValue(name, out var id))
                        DrawChannel(name, id.ToString());
                    else
                        DrawChannel($"{name} (Missing)", i < ids.arraySize ? IdAt(ids, i).ToString() : "—");
                }

                return;
            }

            if (ids.arraySize == 0)
                EditorGUILayout.LabelField("No channels selected.", EditorStyles.miniLabel);

            for (var i = 0; i < ids.arraySize; i++)
            {
                var id = IdAt(ids, i);
                DrawChannel(FindChannelName(id) ?? "Unknown Channel", id.ToString());
            }
        }

        private static void DrawChannel(string name, string id)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(name);
                EditorGUILayout.LabelField(id, GUILayout.Width(90));
            }
        }

        internal static string FindChannelName(int id)
        {
            foreach (var channel in AudioChannelType.Channels)
            {
                if (channel.Value == id)
                    return channel.Key;
            }

            return null;
        }

        private static int IdAt(SerializedProperty ids, int index) => ids.GetArrayElementAtIndex(index).intValue;
    }
}
