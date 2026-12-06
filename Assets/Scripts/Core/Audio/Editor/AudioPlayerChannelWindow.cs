using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Audio
{
    internal sealed class AudioPlayerChannelWindow : EditorWindow
    {
        private const float MixerColumnWidth = 130;

        private static readonly ILookup<string, KeyValuePair<string, int>> ChannelsByGroup =
            AudioChannelType.Channels.ToLookup(channel => channel.Key.Substring(0, channel.Key.IndexOf('.')));

        [Serializable]
        private sealed class ChannelSelection
        {
            public string Name;
            public AudioMixerGroup MixerGroup;

            public AudioMixerGroup GetOutputMixerGroup(AudioMixerGroup defaultMixerGroup) =>
                MixerGroup != null ? MixerGroup : defaultMixerGroup;
        }

        [SerializeField] private AudioPlayer _player;
        [SerializeField] private List<ChannelSelection> _selection = new();
        [SerializeField] private List<string> _collapsedGroups = new();
        private Vector2 _scrollPosition;

        internal static void Open(AudioPlayer player)
        {
            var window = GetWindow<AudioPlayerChannelWindow>(true, "Edit Channels");
            window.minSize = new Vector2(420, 200);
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

            var manager = AudioManager.Instance;
            var mainMixer = manager != null ? manager.MainMixer : null;
            var defaultMixerGroup = manager != null ? manager.DefaultMixerGroup : null;
            var mixerGroups = mainMixer != null
                ? mainMixer.FindMatchingGroups(string.Empty)
                : Array.Empty<AudioMixerGroup>();

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(_player.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Mixer Group", EditorStyles.miniLabel, GUILayout.Width(MixerColumnWidth));
            }

            if (mainMixer == null)
                EditorGUILayout.HelpBox("Assign Main Mixer on the scene's AudioManager to choose output groups.", MessageType.Info);
            else if (defaultMixerGroup == null)
                EditorGUILayout.HelpBox("Main Mixer needs a Default group for channels without a selected group.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(_scrollPosition))
                {
                    _scrollPosition = scroll.scrollPosition;
                    foreach (var group in ChannelsByGroup)
                        DrawGroup(group, mixerGroups, defaultMixerGroup);
                }

                if (GUILayout.Button("Generate"))
                {
                    ApplySelection(defaultMixerGroup);
                    Close();
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawGroup(IGrouping<string, KeyValuePair<string, int>> group, AudioMixerGroup[] mixerGroups,
            AudioMixerGroup defaultMixerGroup)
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
                DrawChannel(channel, channel.Key.Substring(group.Key.Length + 1), mixerGroups, defaultMixerGroup);
        }

        private void DrawChannel(KeyValuePair<string, int> channel, string memberName, AudioMixerGroup[] mixerGroups,
            AudioMixerGroup defaultMixerGroup)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(16);
                var selection = _selection.Find(item => item.Name == channel.Key);
                var isSelected = EditorGUILayout.ToggleLeft(memberName, selection != null);
                if (isSelected && selection == null)
                {
                    selection = new ChannelSelection { Name = channel.Key };
                    _selection.Add(selection);
                }
                else if (!isSelected && selection != null)
                {
                    _selection.Remove(selection);
                    selection = null;
                }

                EditorGUILayout.LabelField(channel.Value.ToString(), GUILayout.Width(90));
                DrawMixerDropdown(selection, mixerGroups, defaultMixerGroup);
            }
        }

        private void DrawMixerDropdown(ChannelSelection selection, AudioMixerGroup[] mixerGroups,
            AudioMixerGroup defaultMixerGroup)
        {
            var selectedGroup = selection != null ? selection.GetOutputMixerGroup(defaultMixerGroup) : defaultMixerGroup;
            using (new EditorGUI.DisabledScope(selection == null || mixerGroups.Length == 0))
            {
                var label = new GUIContent(selectedGroup != null ? selectedGroup.name : "—", "Output Mixer Group");
                var rect = EditorGUILayout.GetControlRect(false, GUILayout.Width(MixerColumnWidth));
                if (!EditorGUI.DropdownButton(rect, label, FocusType.Keyboard))
                    return;

                var menu = new GenericMenu();
                foreach (var mixerGroup in mixerGroups)
                {
                    menu.AddItem(new GUIContent(mixerGroup.name), mixerGroup == selectedGroup, () =>
                    {
                        selection.MixerGroup = mixerGroup;
                        Repaint();
                    });
                }

                menu.DropDown(rect);
            }
        }

        private void LoadSelection()
        {
            _selection.Clear();
            using var data = new SerializedObject(_player);
            var ids = data.FindProperty(AudioPlayerEditor.ChannelIdsProperty);
            var names = data.FindProperty(AudioPlayerEditor.ChannelNamesProperty);
            var mixerGroups = data.FindProperty(AudioPlayerEditor.MixerGroupsProperty);

            var useChannelNames = names.arraySize > 0;
            var channelCount = useChannelNames ? names.arraySize : ids.arraySize;
            for (var i = 0; i < channelCount; i++)
            {
                var name = useChannelNames
                    ? names.GetArrayElementAtIndex(i).stringValue
                    : AudioPlayerEditor.FindChannelName(ids.GetArrayElementAtIndex(i).intValue);
                if (string.IsNullOrEmpty(name) || _selection.Exists(item => item.Name == name))
                    continue;

                var mixerGroup = i < mixerGroups.arraySize
                    ? mixerGroups.GetArrayElementAtIndex(i).objectReferenceValue as AudioMixerGroup
                    : null;
                _selection.Add(new ChannelSelection { Name = name, MixerGroup = mixerGroup });
            }
        }

        private void ApplySelection(AudioMixerGroup defaultMixerGroup)
        {
            using var data = new SerializedObject(_player);
            var ids = data.FindProperty(AudioPlayerEditor.ChannelIdsProperty);
            var names = data.FindProperty(AudioPlayerEditor.ChannelNamesProperty);
            var mixers = data.FindProperty(AudioPlayerEditor.MixersProperty);
            var mixerGroups = data.FindProperty(AudioPlayerEditor.MixerGroupsProperty);

            var selected = AudioChannelType.Channels
                .Select(channel => (Channel: channel, Selection: _selection.Find(item => item.Name == channel.Key)))
                .Where(item => item.Selection != null)
                .ToArray();
            ids.arraySize = selected.Length;
            names.arraySize = selected.Length;
            mixers.arraySize = selected.Length;
            mixerGroups.arraySize = selected.Length;
            for (var i = 0; i < selected.Length; i++)
            {
                var (channel, selection) = selected[i];
                var mixerGroup = selection.GetOutputMixerGroup(defaultMixerGroup);
                ids.GetArrayElementAtIndex(i).intValue = channel.Value;
                names.GetArrayElementAtIndex(i).stringValue = channel.Key;
                mixers.GetArrayElementAtIndex(i).objectReferenceValue = mixerGroup != null ? mixerGroup.audioMixer : null;
                mixerGroups.GetArrayElementAtIndex(i).objectReferenceValue = mixerGroup;
            }

            data.ApplyModifiedProperties();
        }
    }
}
