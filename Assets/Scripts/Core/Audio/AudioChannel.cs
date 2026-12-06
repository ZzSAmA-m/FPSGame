using System.Runtime.CompilerServices;
using UnityEngine;
namespace Audio
{
    public sealed class AudioChannel : IAudioChannel
    {
        public AudioSource Source{get;}
        public bool Playing =>Source.isPlaying;

        public AudioChannel(AudioSource source)
        {
            Source=source;
        }

        public void Play(AudioClip clip,bool spatialize)
        {
            Source.clip=clip;
            FitSpatialize(spatialize);
            Source.PlayScheduled(AudioSettings.dspTime);
        }

        public void Stop()
        {
            Source.Stop();
        }

        public void PlayOneShot(AudioClip clip, bool spatialize)
        {
            FitSpatialize(spatialize);
            Source.PlayOneShot(clip);
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void FitSpatialize(bool spatialize)
        {
            Source.spatialize=spatialize;
            Source.spatialBlend=spatialize?1:0;
        }

    }

}
