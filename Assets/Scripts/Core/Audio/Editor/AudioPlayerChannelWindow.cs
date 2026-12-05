using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Audio
{
    internal sealed class AudioPlayerChannelWindow : EditorWindow
    {
        private static readonly ILookup<string, KeyValuePair<string, int>> ChannelsByGroup =
            AudioChannelType.Channels.ToLookup(channel => channel.Key.Substring(0, channel.Key.IndexOf('.')));

        [SerializeField] private AudioPlayer _player;
        [SerializeField] private List<string> _selection = new();
        [SerializeField] private List<string> _collapsedGroups = new();
        private Vector2 _scrollPosition;

        internal static void Open(AudioPlayer player)
        {
            var window = GetWindow<AudioPlayerChannelWindow>(true, "Edit Channels");
            window.minSize = new Vector2(320, 200);
            if (window._player != player)
            {
                window._player = player;
                window.LoadSelection();
            }

            window.Focus();
        }

        private void OnGUI()
        {
            if (_player == null)
            {
                EditorGUILayout.HelpBox("Select an AudioPlayer and click EditChannels.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField(_player.name, EditorStyles.boldLabel);
            using (var scroll = new EditorGUILayout.ScrollViewScope(_scrollPosition))
            {
                _scrollPosition = scroll.scrollPosition;
                foreach (var group in ChannelsByGroup)
                    DrawGroup(group);
            }

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Generate"))
                {
                    ApplySelection();
                    Close();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawGroup(IGrouping<string, KeyValuePair<string, int>> group)
        {
            var wasExpanded = !_collapsedGroups.Contains(group.Key);
            var isExpanded = EditorGUILayout.Foldout(wasExpanded, group.Key, toggleOnLabelClick: true);
            if (isExpanded != wasExpanded)
            {
                if (isExpanded)
                    _collapsedGroups.Remove(group.Key);
                else
                    _collapsedGroups.Add(group.Key);
            }

            if (!isExpanded)
                return;

            foreach (var channel in group)
                DrawChannel(channel, channel.Key.Substring(group.Key.Length + 1));
        }

        private void DrawChannel(KeyValuePair<string, int> channel, string memberName)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(16);
                var wasSelected = _selection.Contains(channel.Key);
                var isSelected = EditorGUILayout.ToggleLeft(memberName, wasSelected);
                EditorGUILayout.LabelField(channel.Value.ToString(), GUILayout.Width(90));
                if (isSelected && !wasSelected)
                    _selection.Add(channel.Key);
                else if (!isSelected && wasSelected)
                    _selection.Remove(channel.Key);
            }
        }

        private void LoadSelection()
        {
            _selection.Clear();
            using var data = new SerializedObject(_player);
            var names = data.FindProperty(AudioPlayerEditor.ChannelNamesProperty);
            if (names.arraySize > 0)
            {
                for (var i = 0; i < names.arraySize; i++)
                    _selection.Add(names.GetArrayElementAtIndex(i).stringValue);

                return;
            }

            var ids = data.FindProperty(AudioPlayerEditor.ChannelIdsProperty);
            for (var i = 0; i < ids.arraySize; i++)
            {
                var name = AudioPlayerEditor.FindChannelName(ids.GetArrayElementAtIndex(i).intValue);
                if (name != null)
                    _selection.Add(name);
            }
        }

        private void ApplySelection()
        {
            using var data = new SerializedObject(_player);
            var ids = data.FindProperty(AudioPlayerEditor.ChannelIdsProperty);
            var names = data.FindProperty(AudioPlayerEditor.ChannelNamesProperty);

            var selected = AudioChannelType.Channels.Where(channel => _selection.Contains(channel.Key)).ToArray();
            ids.arraySize = selected.Length;
            names.arraySize = selected.Length;
            for (var i = 0; i < selected.Length; i++)
            {
                ids.GetArrayElementAtIndex(i).intValue = selected[i].Value;
                names.GetArrayElementAtIndex(i).stringValue = selected[i].Key;
            }

            data.ApplyModifiedProperties();
        }
    }
}
