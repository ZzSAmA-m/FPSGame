using UnityEngine;
namespace Audio{
    public interface IAudioChannel
    {
        public void Play(AudioClip clip,bool spatialize);
        public void PlayOneShot(AudioClip clip,bool spatialize);

        public void Stop();
    }
}
