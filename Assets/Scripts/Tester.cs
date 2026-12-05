using UnityEngine;


public class Tester : MonoBehaviour
{
    void Start()
    {
        GameModule.UI.Show<HUDUI>();
        GameModule.UI.Show<CrossHairUI>();
    }
}
