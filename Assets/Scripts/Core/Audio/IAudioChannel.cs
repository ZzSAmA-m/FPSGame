using UnityEngine;
namespace Audio{
    public interface IAudioChannel
    {
        public void Play(AudioClip clip);
        public void Stop(AudioClip clip);
    }
}
