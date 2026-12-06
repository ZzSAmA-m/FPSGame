using Audio;
using Cysharp.Threading.Tasks;
using UnityEngine;


public class Tester : MonoBehaviour
{
    private AudioPlayer player;
    void Start()
    {
        GameModule.UI.Show<HUDUI>();
        GameModule.UI.Show<CrossHairUI>();
        player=GetComponent<AudioPlayer>();
        // AudioTestmd().Forget();
    }

    async UniTask AudioTestmd()
    {
        for(int i = 0; i < 10; ++i)
        {
            player.Play(AudioChannelType.Player.DEFAULT,GameModule.AudioResourceManager.RequestClip("AK47.ak47_01"),true);
            await UniTask.WaitForSeconds(0.4f);
        }
    }
}
