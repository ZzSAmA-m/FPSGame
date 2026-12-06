using System;
using Core.Utility;
using UnityEngine;
using UnityEngine.Audio;
namespace Audio
{
    public sealed class AudioManager : Singleton<AudioManager>,IAudioManager
    {
        private const string DefaultGroupName = "Default";

        private AudioMixerManager _mixerManager=new();
        [SerializeField]private AudioMixer _mainMixer;
        public AudioMixer MainMixer => _mainMixer;
        public AudioMixerGroup DefaultMixerGroup => _mainMixer != null
            ? Array.Find(_mainMixer.FindMatchingGroups(DefaultGroupName), group => group.name == DefaultGroupName)
            : null;

        public AudioManager()
        {
            
        }
    }
}
