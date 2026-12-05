using UnityEngine;
namespace Audio
{
    public interface IAudioResourceProvider
    {
        public AudioClip RequestClip(in string name);
    }

}
