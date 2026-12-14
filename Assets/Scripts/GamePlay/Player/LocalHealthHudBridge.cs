using System;
using Core.Event;
using GamePlay.Events;
using GamePlay.HoldSystem;

namespace GamePlay.Player
{
    /// <summary>管理本地 HUD 的显隐，并将玩家数值和弹药转换成只读视图快照。</summary>
    internal sealed class LocalHealthHudBridge
    {
        private static LocalHealthHudBridge _active;
        private readonly PlayerStatsController _stats;
        private readonly PlayerHolder _holder;
        private readonly PlayerHUD _combatView;
        private Magazine _magazine;

        private LocalHealthHudBridge(PlayerStatsController stats)
        {
            _stats = stats;
            _holder = stats.GetComponent<PlayerHolder>();
            _combatView = stats.GetComponent<PlayerHUD>();
        }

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
            EventCenter.AddListener<Action<CombatHudState>>(CombatHudEvent.ReadRequested, bridge.OnCombatReadRequested, stats);
            if (bridge._holder != null)
            {
                bridge._holder.OnWeaponChanged += bridge.OnWeaponChanged;
                bridge.ObserveCurrentMagazine();
            }

            if (GameModule.UI.IsVisible<HUDUI>())
                GameModule.UI.Refresh<HUDUI>();
            else
                GameModule.UI.Show<HUDUI>();
            GameModule.UI.Show<CrossHairUI>();
            if (bridge._combatView != null)
                bridge._combatView.SetVisible(true);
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
            EventCenter.RemoveListener<Action<CombatHudState>>(CombatHudEvent.ReadRequested, OnCombatReadRequested);
            if (_holder != null)
                _holder.OnWeaponChanged -= OnWeaponChanged;
            SetMagazine(null);
            if (_combatView != null)
                _combatView.SetVisible(false);
            GameModule.UI.Hide<HUDUI>();
            GameModule.UI.Hide<CrossHairUI>();
        }

        private void OnReadRequested(Action<HealthHudState> reply)
        {
            if (_active == this && _stats.TryGetState(out var state))
                reply(new HealthHudState(state.Health, state.MaxHealth));
        }

        private void OnStatsChanged(PlayerStatsChange change)
        {
            if (_active != this)
                return;

            var before = change.Before;
            var after = change.After;
            if ((before.Health != after.Health || before.MaxHealth != after.MaxHealth) &&
                EventCenter.IsRegistered(HealthHudEvent.StateChanged))
                EventCenter.Publish(HealthHudEvent.StateChanged, new HealthHudState(after.Health, after.MaxHealth));

            if (before.Revision == 0 || before.Armor != after.Armor)
                PublishCombatState();
        }

        private void OnCombatReadRequested(Action<CombatHudState> reply)
        {
            if (_active == this && TryReadCombatState(out var state))
                reply(state);
        }

        private bool TryReadCombatState(out CombatHudState state)
        {
            state = default;
            if (!_stats.TryGetState(out var stats))
                return false;

            state = new CombatHudState(stats.Armor, _magazine?.Rounds ?? 0, _magazine?.ReserveRounds ?? 0);
            return true;
        }

        private void PublishCombatState()
        {
            if (_active == this && EventCenter.IsRegistered(CombatHudEvent.StateChanged) &&
                TryReadCombatState(out var state))
                EventCenter.Publish(CombatHudEvent.StateChanged, state);
        }

        private void OnWeaponChanged()
        {
            ObserveCurrentMagazine();
            PublishCombatState();
        }

        private void ObserveCurrentMagazine() => SetMagazine((_holder.CurrentWeapon as Gun)?.Magazine);

        private void SetMagazine(Magazine magazine)
        {
            if (ReferenceEquals(_magazine, magazine))
                return;
            if (_magazine != null)
            {
                _magazine.OnConsumeRound -= OnRoundConsumed;
                _magazine.OnReloadSuccessed -= PublishCombatState;
            }
            _magazine = magazine;
            if (_magazine != null)
            {
                _magazine.OnConsumeRound += OnRoundConsumed;
                _magazine.OnReloadSuccessed += PublishCombatState;
            }
        }

        private void OnRoundConsumed(int _) => PublishCombatState();
    }
}
