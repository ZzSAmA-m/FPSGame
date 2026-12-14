using Core.Event;
using Core.Game;
using UnityEngine;

namespace UI.Menu
{
    /// <summary>客户端菜单的窗口导航。由常驻 GameRoot 负责生命周期。</summary>
    [RequireComponent(typeof(GameManager))]
    public sealed class MenuFlow : MonoBehaviour
    {
        private GameManager _game;
        private MenuModel _model;

        private void Awake() => _game = GetComponent<GameManager>();

        private void OnEnable()
        {
            _game.MenuEntered += OnMenuEntered;
            _game.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            _game.MenuEntered -= OnMenuEntered;
            _game.PhaseChanged -= OnPhaseChanged;
            if (_model == null)
                return;

            EventCenter.RemoveListener<MenuPanel>(MenuEvents.OpenPanelRequested, OpenPanel);
            EventCenter.RemoveListener<MenuPanel>(MenuEvents.ClosePanelRequested, ClosePanel);
            _model.Dispose();
            _model = null;
            CloseMenu();
        }

        private void OnMenuEntered(MenuEntry entry)
        {
            if (_model == null)
            {
                _model = new MenuModel(_game);
                EventCenter.AddListener<MenuPanel>(MenuEvents.OpenPanelRequested, OpenPanel, this);
                EventCenter.AddListener<MenuPanel>(MenuEvents.ClosePanelRequested, ClosePanel, this);
            }

            GameModule.UI.Show<MainMenuUI>();
            if (entry == MenuEntry.ConnectionLost)
            {
                _model.SetConnectionMessage("与服务器的连接已断开");
                GameModule.UI.Show<StartGameUI>();
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Playing)
                CloseMenu();
        }

        private void OpenPanel(MenuPanel panel)
        {
            if (_game.Phase is not (GamePhase.Menu or GamePhase.Connecting))
                return;

            if (panel == MenuPanel.Settings)
            {
                GameModule.UI.Show<SettingsUI>();
                return;
            }

            _model.SetConnectionMessage(null);
            GameModule.UI.Show<StartGameUI>();
        }

        private void ClosePanel(MenuPanel panel)
        {
            if (panel == MenuPanel.Settings)
            {
                GameModule.UI.Hide<SettingsUI>();
                return;
            }

            if (_game.Phase is not (GamePhase.Menu or GamePhase.Connecting))
                return;

            _game.CancelConnection();
            GameModule.UI.Hide<StartGameUI>();
        }

        private static void CloseMenu()
        {
            GameModule.UI.Kill<StartGameUI>();
            GameModule.UI.Kill<SettingsUI>();
            GameModule.UI.Kill<MainMenuUI>();
        }
    }
}
