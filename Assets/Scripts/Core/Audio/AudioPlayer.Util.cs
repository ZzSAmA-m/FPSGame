using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public sealed partial class AudioPlayer : MonoBehaviour,IAudioPlayer
    {
        void Init()
        {
            ClearAudioSources();
            GenerateChannels();
        }

        private void GenerateChannels()
        {
            _injectedChannelIds ??= new List<int>();
            var useChannelNames = _injectedChannelNames is { Count: > 0 };
            if (useChannelNames)
                _injectedChannelIds.Clear();

            var manager = AudioManager.Instance;
            var defaultMixerGroup = manager != null ? manager.DefaultMixerGroup : null;
            var channelCount = useChannelNames ? _injectedChannelNames.Count : _injectedChannelIds.Count;
            for (var index = 0; index < channelCount; index++)
            {
                int id;
                if (useChannelNames)
                {
                    var name = _injectedChannelNames[index];
                    if (string.IsNullOrEmpty(name) || !AudioChannelType.Channels.TryGetValue(name, out id))
                    {
                        Debug.LogWarning($"AudioPlayer 找不到通道 {name}。", this);
                        continue;
                    }

                    _injectedChannelIds.Add(id);
                }
                else
                {
                    id = _injectedChannelIds[index];
                }

                if (_channels.ContainsKey(id))
                    continue;

                // 用序列化条目的下标取 Mixer，跳过失效通道时仍能保持对应关系。
                var outputMixerGroup = defaultMixerGroup;
                if (_injectedMixers != null && index < _injectedMixers.Count &&
                    _injectedMixerGroups != null && index < _injectedMixerGroups.Count)
                {
                    var mixer = _injectedMixers[index];
                    var group = _injectedMixerGroups[index];
                    if (mixer != null && group != null && group.audioMixer == mixer)
                        outputMixerGroup = group;
                }

                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = outputMixerGroup;
                _channels.Add(id, new AudioChannel(source));
            }
        }

        void ClearAudioSources()
        {
            foreach (var channel in _channels.Values)
                Destroy(channel.Source);

            _channels.Clear();
        }
    }
}
