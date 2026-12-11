using System;
using Core.Utility;
using UnityEngine;
using UnityEngine.Audio;
namespace Audio
{
    public sealed class AudioManager : Singleton<AudioManager>,IAudioManager
    {
        private const string DefaultGroupName = "Default";

        private AudioMixerManager _mixerManager;
        [SerializeField] private AudioMixer _mainMixer;

        public AudioMixer MainMixer => _mainMixer;
        public AudioMixerGroup DefaultMixerGroup => _mainMixer != null
            ? Array.Find(_mainMixer.FindMatchingGroups(DefaultGroupName), group => group.name == DefaultGroupName)
            : null;

        public AudioMixerManager MixerManager
        {
            get
            {
                if (_mixerManager == null || _mixerManager.Mixer != _mainMixer)
                    _mixerManager = new AudioMixerManager(_mainMixer);

                return _mixerManager;
            }
        }
    }
}
