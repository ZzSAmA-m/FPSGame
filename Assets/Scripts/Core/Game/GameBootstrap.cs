#if UNITY_EDITOR
using System;
using Core.Event;
using UnityEngine;

namespace Core.Game
{
    /// <summary>编辑器调试入口。由 GameManager 动态挂载，场景资源无需引用编辑器专用组件。</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        private GUIStyle _button;
        private GUIStyle _title;
        private GUIStyle _error;
        private GameLaunchState _state;

        private void OnEnable()
        {
            EventCenter.AddListener<GameLaunchState>(GameLaunchEvents.StateChanged, Render, this);
            EventCenter.Publish<Action<GameLaunchState>>(GameLaunchEvents.ReadRequested, Render);
        }

        private void OnDisable() => EventCenter.RemoveListener<GameLaunchState>(GameLaunchEvents.StateChanged, Render);

        private void Render(GameLaunchState state) => _state = state;

        private void OnGUI()
        {
            if (!_state.ChoosingMode)
                return;

            _button ??= new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
            _title ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold
            };
            _error ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperCenter,
                fontSize = 15,
                wordWrap = true,
                normal = { textColor = new Color(1f, 0.73f, 0.59f) }
            };

            Color previous = GUI.color;
            GUI.color = new Color(0.045f, 0.073f, 0.105f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            float width = Mathf.Min(180f, centerX - 16f);
            GUI.Label(new Rect(0, centerY - 72, Screen.width, 46), "选择启动模式", _title);
            if (GUI.Button(new Rect(centerX - width - 6, centerY, width, 52), "客户端", _button))
                EventCenter.Publish(GameLaunchEvents.LaunchRequested, LaunchRole.Client);
            if (GUI.Button(new Rect(centerX + 6, centerY, width, 52), "服务器", _button))
                EventCenter.Publish(GameLaunchEvents.LaunchRequested, LaunchRole.Server);
            if (!string.IsNullOrEmpty(_state.Error))
            {
                float errorWidth = Mathf.Min(440f, Screen.width - 32f);
                GUI.Label(new Rect(centerX - errorWidth * 0.5f, centerY + 64, errorWidth, 62), _state.Error, _error);
            }
            GUI.color = previous;
        }
    }
}
#endif
