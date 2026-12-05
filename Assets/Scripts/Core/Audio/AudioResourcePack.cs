using System.Collections.Generic;
using UnityEngine;
namespace Audio{
    [CreateAssetMenu(menuName ="ZAudio/AudioResourcePack")]
    public sealed class AudioResourcePack:ScriptableObject
    {
        public IReadOnlyList<AudioClip> Clips=>_clips;
        [SerializeField]List<AudioClip> _clips;
    }
}