using UnityEngine;
namespace Audio
{
    public interface IAudioResourceProvider
    {
        public AudioClip RequestClip(ref string name);
    }

}
