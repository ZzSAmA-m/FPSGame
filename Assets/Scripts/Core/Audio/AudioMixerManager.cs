using UnityEngine;
using UnityEngine.Audio;

namespace Audio
{
    public enum MixerVolumeGroup
    {
        Master,
        SFX,
        Weapon,
        FootStep,
        Music,
        UI,
        Default
    }

    public static class SFX
    {
        public const MixerVolumeGroup Weapon = MixerVolumeGroup.Weapon;
        public const MixerVolumeGroup FootStep = MixerVolumeGroup.FootStep;
    }

    public sealed class AudioMixerManager
    {
        private const float MinimumDecibels = -80f;
        private const float MinimumVolume = 0.0001f;

        internal AudioMixer Mixer { get; }

        public AudioMixerManager(AudioMixer mixer)
        {
            Mixer = mixer;
        }

        /// <summary>用 0 到 1 的线性振幅设置分组音量。在 Start 或之后调用。</summary>
        public bool SetVol(MixerVolumeGroup group, float volume) => SetVol(group.ToString(), volume);

        public bool SetVol(string groupName, float volume)
        {
            return Mixer != null && !string.IsNullOrEmpty(groupName) && float.IsFinite(volume)
                && Mixer.SetFloat(VolumeParameter(groupName), ToDecibels(volume));
        }

        public bool TryGetVol(MixerVolumeGroup group, out float volume)
        {
            if (Mixer != null && Mixer.GetFloat(VolumeParameter(group.ToString()), out var decibels))
            {
                volume = ToLinearVolume(decibels);
                return true;
            }

            volume = 0f;
            return false;
        }

        public static string VolumeParameter(string groupName) => groupName + "Volume";

        public static float ToDecibels(float volume) =>
            20f * Mathf.Log10(Mathf.Max(MinimumVolume, Mathf.Clamp01(volume)));

        public static float ToLinearVolume(float decibels) =>
            decibels <= MinimumDecibels ? 0f : Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
    }
}
