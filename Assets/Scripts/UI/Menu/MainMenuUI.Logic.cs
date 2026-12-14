using Core.Event;
using UI.Menu;

public partial class MainMenuUI
{
    protected override void OnCreate()
    {
        btn_start.onClick.AddListener(() => EventCenter.Publish(MenuEvents.OpenPanelRequested, MenuPanel.Connection));
        btn_settings.onClick.AddListener(() => EventCenter.Publish(MenuEvents.OpenPanelRequested, MenuPanel.Settings));
    }
}
