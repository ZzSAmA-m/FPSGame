using System;
using Core.Event;
using GamePlay.Events;

namespace GamePlay.Player
{
    /// <summary>将当前本地玩家的数值转换成血量 HUD 事件。</summary>
    internal sealed class LocalHealthHudBridge
    {
        private static LocalHealthHudBridge _active;
        private readonly PlayerStatsController _stats;

        private LocalHealthHudBridge(PlayerStatsController stats) => _stats = stats;

        internal static LocalHealthHudBridge Bind(PlayerStatsController stats)
        {
            if (_active != null && ReferenceEquals(_active._stats, stats))
                return _active;

            _active?.Stop();
            var bridge = new LocalHealthHudBridge(stats);
            _active = bridge;
            stats.OnStatsChanged += bridge.OnStatsChanged;
            stats.Stopped += bridge.Stop;
            EventCenter.AddListener<Action<HealthHudState>>(HealthHudEvent.ReadRequested, bridge.OnReadRequested, stats);

            if (GameModule.UI.IsVisible<HUDUI>())
                GameModule.UI.Refresh<HUDUI>();
            else
                GameModule.UI.Show<HUDUI>();
            return bridge;
        }

        internal void Stop()
        {
            if (_active != this)
                return;

            _active = null;
            _stats.OnStatsChanged -= OnStatsChanged;
            _stats.Stopped -= Stop;
            EventCenter.RemoveListener<Action<HealthHudState>>(HealthHudEvent.ReadRequested, OnReadRequested);
            GameModule.UI.Hide<HUDUI>();
        }

        private void OnReadRequested(Action<HealthHudState> reply)
        {
            if (_active == this && _stats.TryGetState(out var state))
                reply(new HealthHudState(state.Health, state.MaxHealth));
        }

        private void OnStatsChanged(PlayerStatsChange change)
        {
            var after = change.After;
            if (_active != this || (change.Before.Health == after.Health && change.Before.MaxHealth == after.MaxHealth))
                return;

            if (EventCenter.IsRegistered(HealthHudEvent.StateChanged))
                EventCenter.Publish(HealthHudEvent.StateChanged, new HealthHudState(after.Health, after.MaxHealth));
        }
    }
}
