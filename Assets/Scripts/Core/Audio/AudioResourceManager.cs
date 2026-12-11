using System;
using System.Collections.Generic;
using System.Linq;
using Core.ZLog;
using UnityEngine;
namespace Audio
{
    public sealed class AudioResourceManager:IAudioResourceProvider
    {
        private const string LoadPath = "AudioPacks";
        private readonly Dictionary<string, AudioClip> _clips = new(StringComparer.Ordinal);

        public AudioResourceManager()
        {
            LoadAudioResData(Resources.LoadAll<AudioResourcePack>(LoadPath));
        }

        public bool TryRequestClip(string name, out AudioClip clip)
        {
            if (!string.IsNullOrEmpty(name) && _clips.TryGetValue(name, out clip) && clip != null)
                return true;

            clip = null;
            return false;
        }

        public AudioClip RequestClip(in string name)
        {
            if (TryRequestClip(name, out var clip))
                return clip;

            ZLog.LogError<AudioResourceManager>("找不到此clip, name = " + name);
            return null;
        }

        private void LoadAudioResData(IEnumerable<AudioResourcePack> packs)
        {
            var loadedPackCount = 0;
            foreach (var packGroup in packs.GroupBy(pack => pack.name, StringComparer.Ordinal))
            {
                var duplicatePackName = packGroup.Count() > 1;
                if (!duplicatePackName)
                    loadedPackCount++;

                foreach (var pack in packGroup)
                    ValidateAndIndexPack(pack, duplicatePackName);
            }

            var loadedKeys = _clips.Where(entry => entry.Value != null).Select(entry => entry.Key).ToArray();
            ZLog.Log<AudioResourceManager>($"已加载 {loadedPackCount} 个音频包, {loadedKeys.Length} 个Clip", frequency: LogFrequency.Low);
            ZLog.Log<AudioResourceManager>($"已加载的Clip:\n{string.Join("\n", loadedKeys)}", frequency: LogFrequency.Low);
        }

        private void ValidateAndIndexPack(AudioResourcePack pack, bool duplicatePackName)
        {
            var packLocation = pack.name;
#if UNITY_EDITOR
            var assetPath = UnityEditor.AssetDatabase.GetAssetPath(pack);
            if (!string.IsNullOrEmpty(assetPath))
                packLocation = assetPath;
#endif
            // 同名包只在本地索引中校验，避免其中任意一个包占用重名的命名空间。
            var index = duplicatePackName ? new Dictionary<string, AudioClip>(StringComparer.Ordinal) : _clips;
            if (duplicatePackName)
                Debug.LogWarning($"音频包 {packLocation} 的包名“{pack.name}”重复，已跳过。", pack);

            var clips = pack.Clips;
            if (clips == null)
                return;

            for (var i = 0; i < clips.Count; i++)
            {
                var clip = clips[i];
                if (clip == null)
                {
                    Debug.LogWarning($"音频包 {packLocation} 的第 {i + 1} 个 Clip 为空，已跳过。", pack);
                    continue;
                }

                var key = $"{pack.name}.{clip.name}";
                if (!index.TryAdd(key, clip))
                {
                    index[key] = null;
                    Debug.LogWarning($"音频包 {packLocation} 的第 {i + 1} 个 Clip 键“{key}”重复，该键不可用。", pack);
                }
            }
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/FPSGame/Validate Audio Packs")]
        private static void ValidateAudioPacks() => _ = new AudioResourceManager();
#endif
    }

}
