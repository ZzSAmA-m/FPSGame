using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Audio
{
    internal static class AudioMixerChannelUsage
    {
        internal sealed class Entry
        {
            internal AudioPlayer Player { get; }
            internal string Location { get; }
            internal string ChannelName { get; }

            internal Entry(AudioPlayer player, string location, string channelName)
            {
                Player = player;
                Location = location;
                ChannelName = channelName;
            }
        }

        internal static Dictionary<AudioMixerGroup, List<Entry>> Collect(AudioMixer mixer, AudioMixerGroup defaultGroup)
        {
            var entries = new Dictionary<AudioMixerGroup, List<Entry>>();
            if (mixer == null)
                return entries;

            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene))
                    continue;

                var location = string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
                foreach (var root in scene.GetRootGameObjects())
                    CollectRoot(root, location, mixer, defaultGroup, entries);
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    continue;

                var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (root != null)
                    CollectRoot(root, path, mixer, defaultGroup, entries);
            }

            return entries;
        }

        private static void CollectRoot(GameObject root, string location, AudioMixer mixer, AudioMixerGroup defaultGroup,
            Dictionary<AudioMixerGroup, List<Entry>> entries)
        {
            foreach (var player in root.GetComponentsInChildren<AudioPlayer>(true))
            {
                using var data = new SerializedObject(player);
                var ids = data.FindProperty(AudioPlayerEditor.ChannelIdsProperty);
                var names = data.FindProperty(AudioPlayerEditor.ChannelNamesProperty);
                var mixers = data.FindProperty(AudioPlayerEditor.MixersProperty);
                var groups = data.FindProperty(AudioPlayerEditor.MixerGroupsProperty);
                var useChannelNames = names.arraySize > 0;
                var channelCount = useChannelNames ? names.arraySize : ids.arraySize;
                var generatedIds = new HashSet<int>();
                string playerLocation = null;

                for (var i = 0; i < channelCount; i++)
                {
                    int id;
                    string channelName;
                    if (useChannelNames)
                    {
                        channelName = names.GetArrayElementAtIndex(i).stringValue;
                        if (string.IsNullOrEmpty(channelName) || !AudioChannelType.Channels.TryGetValue(channelName, out id))
                            continue;
                    }
                    else
                    {
                        id = ids.GetArrayElementAtIndex(i).intValue;
                        channelName = AudioPlayerEditor.FindChannelName(id) ?? $"ID {id}";
                    }

                    if (!generatedIds.Add(id))
                        continue;

                    var group = defaultGroup;
                    if (i < mixers.arraySize && i < groups.arraySize)
                    {
                        var assignedMixer = mixers.GetArrayElementAtIndex(i).objectReferenceValue as AudioMixer;
                        var assignedGroup = groups.GetArrayElementAtIndex(i).objectReferenceValue as AudioMixerGroup;
                        if (assignedMixer != null && assignedGroup != null && assignedGroup.audioMixer == assignedMixer)
                            group = assignedGroup;
                    }

                    if (group == null || group.audioMixer != mixer)
                        continue;

                    if (!entries.TryGetValue(group, out var channels))
                    {
                        channels = new List<Entry>();
                        entries.Add(group, channels);
                    }

                    playerLocation ??= $"{location}  /  {GetHierarchyPath(player.transform)}";
                    channels.Add(new Entry(player, playerLocation, channelName));
                }
            }
        }

        private static string GetHierarchyPath(Transform transform)
        {
            var path = transform.name;
            for (var parent = transform.parent; parent != null; parent = parent.parent)
                path = $"{parent.name}/{path}";

            return path;
        }
    }
}
