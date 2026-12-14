using System;
using Core.Event;
using UI.Menu;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class SettingsUI
{
    protected override void OnCreate()
    {
        btn_close.onClick.AddListener(RequestClose);
        slider_sfx.onValueChanged.AddListener(value => EventCenter.Publish(MenuEvents.SfxVolumeRequested, value));
        slider_music.onValueChanged.AddListener(value => EventCenter.Publish(MenuEvents.MusicVolumeRequested, value));
        ListenUI<MenuAudioState>(MenuEvents.AudioStateChanged, Render);
    }

    protected override void OnRefresh() =>
        EventCenter.Publish<Action<MenuAudioState>>(MenuEvents.AudioStateReadRequested, Render);

    private void Render(MenuAudioState state)
    {
        slider_sfx.SetValueWithoutNotify(state.SfxVolume);
        slider_music.SetValueWithoutNotify(state.MusicVolume);
        txt_sfx.text = Percent(state.SfxVolume);
        txt_music.text = Percent(state.MusicVolume);
    }

    private static void RequestClose() => EventCenter.Publish(MenuEvents.ClosePanelRequested, MenuPanel.Settings);
    private static string Percent(float value) => $"{Mathf.RoundToInt(value * 100)}%";

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && GameModule.UI.TopPopup == this)
            RequestClose();
    }
}
