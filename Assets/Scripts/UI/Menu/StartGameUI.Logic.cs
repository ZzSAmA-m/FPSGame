using System;
using Core.Event;
using UI.Menu;
using UnityEngine.InputSystem;

public partial class StartGameUI
{
    protected override void OnCreate()
    {
        input_ip.onValueChanged.AddListener(_ => PublishDraft());
        input_port.onValueChanged.AddListener(_ => PublishDraft());
        btn_connect.onClick.AddListener(() => EventCenter.Publish(MenuEvents.ConnectRequested));
        btn_close.onClick.AddListener(RequestClose);
        ListenUI<ConnectionFormState>(MenuEvents.ConnectionStateChanged, Render);
    }

    protected override void OnRefresh() =>
        EventCenter.Publish<Action<ConnectionFormState>>(MenuEvents.ConnectionStateReadRequested, Render);

    private void PublishDraft() => EventCenter.Publish(MenuEvents.ConnectionDraftChanged, input_ip.text, input_port.text);

    private void Render(ConnectionFormState state)
    {
        input_ip.SetTextWithoutNotify(state.Address);
        input_port.SetTextWithoutNotify(state.Port);
        bool editable = state.Progress == ConnectionProgress.Idle;
        input_ip.interactable = editable;
        input_port.interactable = editable;
        btn_connect.interactable = editable;
        btn_close.interactable = state.Progress != ConnectionProgress.LoadingGame;
        txt_connect.text = state.Progress switch
        {
            ConnectionProgress.Connecting => "连接中…",
            ConnectionProgress.LoadingGame => "加载中…",
            _ => "连接"
        };
        txt_status.text = state.Message ?? "";
    }

    private static void RequestClose() => EventCenter.Publish(MenuEvents.ClosePanelRequested, MenuPanel.Connection);

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && GameModule.UI.TopPopup == this)
            RequestClose();
    }
}
