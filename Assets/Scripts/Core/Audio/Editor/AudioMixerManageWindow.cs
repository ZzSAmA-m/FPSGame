using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace Audio
{
    internal sealed class AudioMixerManageWindow : EditorWindow
    {
        private const string WindowTitle = "MixerManager";

        [SerializeField] private AudioMixer _mixer;
        private AudioMixerGroup[] _groups = Array.Empty<AudioMixerGroup>();
        private Dictionary<AudioMixerGroup, List<AudioMixerChannelUsage.Entry>> _usage = new();
        private readonly HashSet<AudioMixerGroup> _expandedUsage = new();
        private AudioMixerManager _mixerManager;
        private SnapshotVolumeEditor _snapshot;
        private Vector2 _scroll;
        private string _error;

        [MenuItem("工具/FPSGAME/" + WindowTitle)]
        [MenuItem("Tools/FPSGame/" + WindowTitle)]
        private static void Open()
        {
            var window = GetWindow<AudioMixerManageWindow>(WindowTitle);
            window.minSize = new Vector2(440f, 260f);
        }

        private void OnEnable()
        {
            titleContent = new GUIContent(WindowTitle);
            var manager = AudioManager.Instance;
            if (_mixer == null)
                _mixer = manager != null ? manager.MainMixer : null;

            Refresh();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Undo.undoRedoPerformed += Repaint;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Undo.undoRedoPerformed -= Repaint;
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state is PlayModeStateChange.EnteredEditMode or PlayModeStateChange.EnteredPlayMode)
            {
                Refresh();
                Repaint();
            }
        }

        private void Refresh()
        {
            var manager = AudioManager.Instance;
            var defaultGroup = manager != null ? manager.DefaultMixerGroup : null;
            _groups = _mixer != null ? _mixer.FindMatchingGroups(string.Empty) : Array.Empty<AudioMixerGroup>();
            _mixerManager = _mixer != null ? new AudioMixerManager(_mixer) : null;
            _snapshot = _groups.Length > 0 ? SnapshotVolumeEditor.Create(_mixer, _groups[0]) : null;
            _usage = _mixer != null ? AudioMixerChannelUsage.Collect(_mixer, defaultGroup) : new();
            _error = null;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var mixer = (AudioMixer)EditorGUILayout.ObjectField("Mixer", _mixer, typeof(AudioMixer), false);
                if (mixer != _mixer)
                {
                    _mixer = mixer;
                    _expandedUsage.Clear();
                    Refresh();
                }

                if (GUILayout.Button("刷新通道", GUILayout.Width(90f)))
                    Refresh();
            }

            if (_mixer == null)
            {
                EditorGUILayout.HelpBox("请选择一个 Mixer，或在场景的 AudioManager 上指定 Main Mixer。", MessageType.Info);
                return;
            }

            bool playing = EditorApplication.isPlaying;
            if (playing)
            {
                EditorGUILayout.LabelField("播放模式音量", EditorStyles.miniLabel);
            }
            else if (_snapshot != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("初始快照音量", EditorStyles.miniLabel);
                    using (new EditorGUI.DisabledScope(!_snapshot.IsDirty))
                    {
                        if (GUILayout.Button("保存默认音量", GUILayout.Width(110f)))
                            _snapshot.Save();
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox("无法读取此 Mixer 的初始快照。", MessageType.Warning);
            }

            if (_error != null)
                EditorGUILayout.HelpBox(_error, MessageType.Warning);

            using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = scroll.scrollPosition;
            foreach (var group in _groups)
            {
                if (group == null)
                    continue;

                DrawVolume(group, playing);
                DrawUsage(group);
                EditorGUILayout.Space();
            }
        }

        private void DrawVolume(AudioMixerGroup group, bool playing)
        {
            var parameter = AudioMixerManager.VolumeParameter(group.name);
            var exposed = _mixer.GetFloat(parameter, out var decibels);
            if (!exposed)
            {
                EditorGUILayout.LabelField(group.name, $"未暴露 {parameter}");
                return;
            }

            if (!playing && _snapshot != null)
                decibels = _snapshot.GetVolume(group);

            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(!playing && _snapshot == null))
            {
                EditorGUI.BeginChangeCheck();
                var volume = EditorGUILayout.Slider(group.name, AudioMixerManager.ToLinearVolume(decibels), 0f, 1f);
                EditorGUILayout.LabelField($"{decibels:0.0} dB", GUILayout.Width(70f));
                if (!EditorGUI.EndChangeCheck())
                    return;

                _error = null;
                if (playing)
                {
                    if (!_mixerManager.SetVol(group.name, volume))
                        _error = $"当前无法修改 {parameter}。";
                }
                else
                {
                    _snapshot.SetVolume(group, AudioMixerManager.ToDecibels(volume));
                }
            }
        }

        private void DrawUsage(AudioMixerGroup group)
        {
            _usage.TryGetValue(group, out var entries);
            var expanded = EditorGUILayout.Foldout(_expandedUsage.Contains(group), $"直接路由的通道 ({entries?.Count ?? 0})", true);
            if (!expanded)
            {
                _expandedUsage.Remove(group);
                return;
            }

            _expandedUsage.Add(group);
            if (entries == null)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                foreach (var entry in entries)
                {
                    var label = new GUIContent($"{entry.ChannelName}  ·  {entry.Location}", entry.Location);
                    if (entry.Player != null && GUILayout.Button(label, EditorStyles.linkLabel))
                    {
                        Selection.activeObject = entry.Player.gameObject;
                        EditorGUIUtility.PingObject(entry.Player.gameObject);
                    }
                }
            }
        }

        // Unity 的编辑器使用快照的音量接口。AudioMixer.SetFloat 只覆盖当前运行值。
        private sealed class SnapshotVolumeEditor
        {
            private readonly AudioMixer _mixer;
            private readonly AudioMixerSnapshot _snapshot;
            private readonly MethodInfo _getVolume;
            private readonly MethodInfo _setVolume;

            private SnapshotVolumeEditor(AudioMixer mixer, AudioMixerSnapshot snapshot, MethodInfo getVolume, MethodInfo setVolume)
            {
                _mixer = mixer;
                _snapshot = snapshot;
                _getVolume = getVolume;
                _setVolume = setVolume;
            }

            internal static SnapshotVolumeEditor Create(AudioMixer mixer, AudioMixerGroup group)
            {
                var snapshot = mixer.GetType().GetProperty("startSnapshot")?.GetValue(mixer) as AudioMixerSnapshot;
                var getVolume = group.GetType().GetMethod("GetValueForVolume");
                var setVolume = group.GetType().GetMethod("SetValueForVolume");
                return snapshot != null && getVolume != null && setVolume != null
                    ? new SnapshotVolumeEditor(mixer, snapshot, getVolume, setVolume)
                    : null;
            }

            internal bool IsDirty => EditorUtility.IsDirty(_snapshot);

            internal float GetVolume(AudioMixerGroup group) =>
                (float)_getVolume.Invoke(group, new object[] { _mixer, _snapshot });

            internal void SetVolume(AudioMixerGroup group, float decibels)
            {
                Undo.RecordObject(_snapshot, "Change Mixer Group Volume");
                _setVolume.Invoke(group, new object[] { _mixer, _snapshot, decibels });
                EditorUtility.SetDirty(_snapshot);
            }

            internal void Save() => AssetDatabase.SaveAssetIfDirty(_snapshot);
        }
    }
}
