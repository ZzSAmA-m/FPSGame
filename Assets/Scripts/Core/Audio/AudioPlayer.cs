using System.Collections.Generic;
using System.Linq;
using Core.ZLog;
using UnityEngine;
using UnityEngine.Audio;

namespace Audio
{
    public sealed partial class AudioPlayer : MonoBehaviour,IAudioPlayer
    {
        private Dictionary<int,AudioChannel> _channels=new();
        public HashSet<int> Channels=>_channels.Keys.ToHashSet();
        [SerializeField] private List<int> _injectedChannelIds = new();
        // RuntimeID 的值只在当前运行域有效，序列化的名称用于重新解析。
        [SerializeField, HideInInspector] private List<string> _injectedChannelNames = new();
        [SerializeField, HideInInspector] private List<AudioMixer> _injectedMixers = new();
        [SerializeField, HideInInspector] private List<AudioMixerGroup> _injectedMixerGroups = new();

        void Awake()
        {
            Init();
        }

        public void Play(int id,AudioClip clip,bool spatialize=true)
        {
            if(_channels.TryGetValue(id,out var channel))
            {
                channel.Play(clip,spatialize);
            }
            else
            {
                ZLog.LogError<AudioPlayer>("无此channel id: "+id);
            }
        }
        public void PlayOneShot(int id,AudioClip clip,bool spatialize = true)
        {
            if(_channels.TryGetValue(id,out var channel))
            {
                channel.PlayOneShot(clip,spatialize);
            }
            else
            {
                ZLog.LogError<AudioPlayer>("无此channel id: "+id);
            }
        }

    }
}
