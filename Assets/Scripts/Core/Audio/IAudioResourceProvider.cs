using UnityEngine;
namespace Audio
{
    public interface IAudioResourceProvider
    {
        public bool TryRequestClip(string name, out AudioClip clip);
        public AudioClip RequestClip(in string name);
    }

}
