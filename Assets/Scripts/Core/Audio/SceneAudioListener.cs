using UnityEngine;
using UnityEngine.SceneManagement;

namespace Audio
{
    /// <summary>叠加加载时新旧相机会短暂共存，只有活动场景的相机收听声音。</summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class SceneAudioListener : MonoBehaviour
    {
        private AudioListener _listener;

        private void OnEnable()
        {
            _listener = GetComponent<AudioListener>();
            _listener.enabled = gameObject.scene == SceneManager.GetActiveScene();
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnSceneChanged(Scene previous, Scene current) =>
            _listener.enabled = gameObject.scene == current;

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            _listener.enabled = false;
        }
    }
}
