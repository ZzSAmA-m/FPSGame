using UnityEditor;
using UnityEngine;

namespace Audio
{
    [CustomEditor(typeof(AudioPlayer))]
    internal sealed class AudioPlayerEditor : Editor
    {
        internal const string ChannelIdsProperty = "_injectedChannelIds";
        internal const string ChannelNamesProperty = "_injectedChannelNames";
        internal const string MixersProperty = "_injectedMixers";
        internal const string MixerGroupsProperty = "_injectedMixerGroups";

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

            var manager = AudioManager.Instance;
            var defaultMixerGroup = manager != null ? manager.DefaultMixerGroup : null;
            DrawChannels(
                serializedObject.FindProperty(ChannelIdsProperty),
                serializedObject.FindProperty(ChannelNamesProperty),
                serializedObject.FindProperty(MixerGroupsProperty),
                defaultMixerGroup != null ? defaultMixerGroup.name : "—");
        }

        private static void DrawChannels(SerializedProperty ids, SerializedProperty names, SerializedProperty mixerGroups,
            string defaultMixerGroupName)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Injected Channels", EditorStyles.boldLabel);

            if (names.arraySize > 0)
            {
                for (var i = 0; i < names.arraySize; i++)
                {
                    var name = names.GetArrayElementAtIndex(i).stringValue;
                    var mixerGroupName = GetMixerGroupName(mixerGroups, i, defaultMixerGroupName);
                    if (AudioChannelType.Channels.TryGetValue(name, out var id))
                        DrawChannel(name, id.ToString(), mixerGroupName);
                    else
                        DrawChannel($"{name} (Missing)", i < ids.arraySize ? IdAt(ids, i).ToString() : "—", mixerGroupName);
                }

                return;
            }

            if (ids.arraySize == 0)
                EditorGUILayout.LabelField("No channels selected.", EditorStyles.miniLabel);

            for (var i = 0; i < ids.arraySize; i++)
            {
                var id = IdAt(ids, i);
                DrawChannel(FindChannelName(id) ?? "Unknown Channel", id.ToString(),
                    GetMixerGroupName(mixerGroups, i, defaultMixerGroupName));
            }
        }

        private static void DrawChannel(string name, string id, string mixerGroup)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(name);
                EditorGUILayout.LabelField(id, GUILayout.Width(90));
                EditorGUILayout.LabelField(new GUIContent(mixerGroup, "Output Mixer Group"), GUILayout.Width(90));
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

        private static string GetMixerGroupName(SerializedProperty mixerGroups, int index, string defaultMixerGroupName)
        {
            var group = index < mixerGroups.arraySize ? mixerGroups.GetArrayElementAtIndex(index).objectReferenceValue : null;
            return group != null ? group.name : defaultMixerGroupName;
        }
    }
}
