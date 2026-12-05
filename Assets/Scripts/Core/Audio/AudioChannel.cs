using UnityEngine;
namespace Audio
{
    public sealed class AudioChannel : IAudioChannel
    {
        public enum State
        {
            Waiting,
            Playing
        }
        public State PlayState=>_state;
        public AudioSource Source{get;}
        private State _state=State.Waiting;


        public AudioChannel(AudioSource source)
        {
            Source=source;
        }

        public void Play(AudioClip clip)
        {
            
        }

        public void Stop(AudioClip clip)
        {
            
        }
    }

}
