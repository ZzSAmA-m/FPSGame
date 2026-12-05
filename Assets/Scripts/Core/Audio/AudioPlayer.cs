using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Audio
{
    public sealed partial class AudioPlayer : MonoBehaviour,IAudioPlayer
    {
        private Dictionary<int,AudioChannel> _channels=new();
        public HashSet<int> Channels=>_channels.Keys.ToHashSet();
        [SerializeField] private List<int> _injectedChannelIds = new();
        // RuntimeID 的值只在当前运行域有效，序列化的名称用于重新解析。
        [SerializeField, HideInInspector] private List<string> _injectedChannelNames = new();
        void Awake()
        {
            Init();
        }




    }
}
