using System;
using Core.Event;
using GamePlay.Events;
using UnityEngine;

namespace GamePlay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHUD : MonoBehaviour
    {
        private bool _visible;
        private bool _subscribed;
        private string _text;
        private GUIStyle _style;

        internal void SetVisible(bool visible)
        {
            _visible = visible;
            UpdateSubscription(visible && isActiveAndEnabled);
        }

        private void OnEnable() => UpdateSubscription(_visible);
        private void OnDisable() => UpdateSubscription(false);

        private void UpdateSubscription(bool shouldSubscribe)
        {
            if (shouldSubscribe == _subscribed)
                return;

            if (shouldSubscribe)
            {
                _subscribed = EventCenter.AddListener<CombatHudState>(CombatHudEvent.StateChanged, Render, this);
                if (_subscribed && EventCenter.IsRegistered(CombatHudEvent.ReadRequested))
                    EventCenter.Publish<Action<CombatHudState>>(CombatHudEvent.ReadRequested, Render);
            }
            else
            {
                EventCenter.RemoveListener<CombatHudState>(CombatHudEvent.StateChanged, Render);
                _subscribed = false;
                _text = null;
            }
        }

        private void Render(CombatHudState state) => _text = $"[{state.Armor}]\n{state.Rounds}/{state.ReserveRounds}";

        private void OnGUI()
        {
            if (_text == null)
                return;

            _style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                alignment = TextAnchor.LowerLeft,
                wordWrap = false,
                richText = false,
                normal = { textColor = Color.white }
            };

            const float margin = 16f;
            float height = _style.lineHeight * 2f + _style.padding.vertical;
            // 左下角最底下一行留给 Canvas 上的血量。
            float healthRowHeight = Screen.height * 0.05f;
            var area = new Rect(margin, Screen.height - healthRowHeight - margin - height, Screen.width - margin * 2f, height);
            Color previousColor = GUI.color;
            GUI.color = Color.black;
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), _text, _style);
            GUI.color = Color.white;
            GUI.Label(area, _text, _style);
            GUI.color = previousColor;
        }
    }
}
