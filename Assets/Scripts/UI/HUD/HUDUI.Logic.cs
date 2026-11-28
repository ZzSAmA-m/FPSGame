using System;
using Core.Event;
using GamePlay.Events;

public partial class HUDUI
{
    protected override void OnCreate() => ListenUI<HealthHudState>(HealthHudEvent.StateChanged, Render);

    protected override void OnRefresh()
    {
        txt_health.text = "-- / --";
        if (EventCenter.IsRegistered(HealthHudEvent.ReadRequested))
            EventCenter.Publish<Action<HealthHudState>>(HealthHudEvent.ReadRequested, Render);
    }

    private void Render(HealthHudState state) => txt_health.text = $"{state.Health} / {state.MaxHealth}";
}
