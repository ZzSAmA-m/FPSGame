using Sirenix.OdinInspector;
using UnityEngine;

public class AudioPlayTest : MonoBehaviour
{
    AudioSource  _source;
    [SerializeField]AudioClip _clip;
    void Awake()
    {
        _source=GetComponent<AudioSource>();
    }
    [Button]
    void Play()
    {
        _source.Play();
    }
}
