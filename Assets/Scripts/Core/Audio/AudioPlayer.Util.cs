using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public sealed partial class AudioPlayer : MonoBehaviour,IAudioPlayer
    {
        void Init()
        {
            ClearAudioSources();
            ResolveInjectedChannelIds();
            GenerateChannels(_injectedChannelIds);
        }

        private void ResolveInjectedChannelIds()
        {
            _injectedChannelIds ??= new List<int>();
            if (_injectedChannelNames == null || _injectedChannelNames.Count == 0)
                return;

            _injectedChannelIds.Clear();
            foreach (var name in _injectedChannelNames)
            {
                if (!string.IsNullOrEmpty(name) && AudioChannelType.Channels.TryGetValue(name, out var id))
                    _injectedChannelIds.Add(id);
                else
                    Debug.LogWarning($"AudioPlayer 找不到通道 {name}。", this);
            }
        }

        void GenerateChannels(IEnumerable<int> channels)
        {
            foreach (var id in channels)
            {
                if (_channels.ContainsKey(id))
                    continue;

                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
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
