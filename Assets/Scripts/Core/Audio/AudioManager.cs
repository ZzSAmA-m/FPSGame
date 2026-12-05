using System.Collections.Generic;
using UnityEngine;
namespace Audio
{
    public sealed class AudioManager : MonoBehaviour,IAudioManager
    {
        private HashSet<IAudioPlayer> registPlayers=new();
    }
}
