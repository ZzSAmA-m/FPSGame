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
            Source.spatialize=spatialize;
            Source.spatialBlend=spatialize?1:0;
            Source.PlayScheduled(AudioSettings.dspTime);
        }

        public void Stop()
        {
            Source.Stop();
        }
    }

}
