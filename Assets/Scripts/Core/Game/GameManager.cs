using System;
using System.Net;
using System.Net.Sockets;
using Cysharp.Threading.Tasks;
using Network.Common;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using Core.Event;
#endif

namespace Core.Game
{
    public enum GamePhase
    {
        ChoosingMode,
        LoadingMenu,
        Menu,
        Connecting,
        LoadingGame,
        Playing,
        Server
    }

    internal enum ClientConnectResult
    {
        Connected,
        Failed,
        Cancelled
    }

    internal enum MenuEntry
    {
        Launch,
        ConnectionLost
    }

    /// <summary>管理进程角色和场景流程。网络连接的建立与断开由 NetworkBootstrap 负责。</summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class GameManager : MonoBehaviour
    {
        private const string MenuScene = "Assets/Scenes/Menu.unity";
        private const string DefaultGameScene = "Assets/Scenes/SampleScene.unity";

        [SerializeField] private NetworkBootstrap _network;
        private string _gameScene;
        private bool _quitting;
        private bool _connectionCancelled;
        private GamePhase _phase;

        public static GameManager Instance { get; private set; }
        public GamePhase Phase
        {
            get => _phase;
            private set
            {
                if (_phase == value)
                    return;
                _phase = value;
                PhaseChanged?.Invoke(value);
#if UNITY_EDITOR
                if (EventCenter.IsRegistered(GameLaunchEvents.StateChanged))
                    EventCenter.Publish(GameLaunchEvents.StateChanged, LaunchState);
#endif
            }
        }
        public ushort ServerPort => _network.Port;
        public string LaunchError { get; private set; }
        internal event Action<GamePhase> PhaseChanged;
        internal event Action<MenuEntry> MenuEntered;

        private void Awake()
        {
            // 两个场景都可以直接 Play。先于子节点的 Awake 排除重复服务，避免注册第二个 Mirror 或 EventSystem。
            if (Instance != null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            string entry = gameObject.scene.path;
            _gameScene = entry == MenuScene ? DefaultGameScene : entry;
            Scene services = SceneManager.CreateScene("GameServices");
            SceneManager.MoveGameObjectToScene(gameObject, services);
            GameModule.Scenes.RegisterPersistent(services);
#if UNITY_EDITOR
            EventCenter.AddListener<LaunchRole>(GameLaunchEvents.LaunchRequested, OnLaunchRequested, this);
            EventCenter.AddListener<Action<GameLaunchState>>(GameLaunchEvents.ReadRequested, ReadLaunchState, this);
#endif
        }

        private void Start()
        {
            _network.ClientStopped += OnClientStopped;
#if UNITY_EDITOR
            gameObject.AddComponent<GameBootstrap>();
#elif UNITY_SERVER
            LaunchServer();
#else
            LaunchClient();
#endif
        }

        public void LaunchClient() => LaunchAsync(false).Forget();
        public void LaunchServer() => LaunchAsync(true).Forget();

        private async UniTask LaunchAsync(bool server)
        {
            if (Phase != GamePhase.ChoosingMode || _network.IsRunning)
                return;

            LaunchError = null;
            try
            {
                if (server)
                {
                    Phase = GamePhase.LoadingGame;
                    if (GameModule.Scenes.ActiveScene.path != _gameScene)
                        await GameModule.Scenes.SwitchAsync(_gameScene);
                    _network.StartServer();
                    Phase = GamePhase.Server;
                }
                else
                {
                    await LoadMenuAsync();
                    MenuEntered?.Invoke(MenuEntry.Launch);
                }
            }
            catch (SocketException exception) when (server && exception.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                LaunchError = $"UDP 端口 {ServerPort} 已被占用。关闭占用该端口的程序后，再点「服务器」重试。";
                Phase = GamePhase.ChoosingMode;
                Debug.LogWarning(LaunchError, this);
            }
            catch (Exception exception)
            {
                Phase = GamePhase.ChoosingMode;
                Debug.LogException(exception, this);
            }
        }

        private async UniTask LoadMenuAsync()
        {
            Phase = GamePhase.LoadingMenu;
            await GameModule.Scenes.SwitchAsync(MenuScene);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Phase = GamePhase.Menu;
        }

        internal async UniTask<ClientConnectResult> ConnectAsync(IPEndPoint endpoint)
        {
            if (Phase != GamePhase.Menu || _network.IsRunning)
                return ClientConnectResult.Failed;

            _connectionCancelled = false;
            Phase = GamePhase.Connecting;
            try
            {
                if (await _network.ConnectAsync(endpoint) && !_connectionCancelled)
                {
                    Phase = GamePhase.LoadingGame;
                    await GameModule.Scenes.SwitchAsync(_gameScene);
                    if (_network.EnterClientScene())
                    {
                        Phase = GamePhase.Playing;
                        return ClientConnectResult.Connected;
                    }
                }
            }
            catch (OperationCanceledException) when (_quitting || this == null)
            {
                return ClientConnectResult.Cancelled;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (_quitting || this == null)
                return ClientConnectResult.Cancelled;

            _network.StopClient();
            if (GameModule.Scenes.ActiveScene.path != MenuScene)
                await LoadMenuAsync();
            else
                Phase = GamePhase.Menu;
            return _connectionCancelled ? ClientConnectResult.Cancelled : ClientConnectResult.Failed;
        }

        internal void CancelConnection()
        {
            if (Phase != GamePhase.Connecting || _connectionCancelled)
                return;

            _connectionCancelled = true;
            _network.StopClient();
        }

        private void OnClientStopped()
        {
            if (!_quitting && Phase == GamePhase.Playing)
                ReturnToMenuAsync().Forget();
        }

        private async UniTask ReturnToMenuAsync()
        {
            // Mirror 在停止回调返回后才会清理本地玩家、相机和场景网络对象。
            await UniTask.NextFrame(destroyCancellationToken);
            await LoadMenuAsync();
            MenuEntered?.Invoke(MenuEntry.ConnectionLost);
        }

#if UNITY_EDITOR
        private GameLaunchState LaunchState => new(Phase == GamePhase.ChoosingMode, LaunchError);

        private void ReadLaunchState(Action<GameLaunchState> reply) => reply(LaunchState);

        private void OnLaunchRequested(LaunchRole role) => LaunchAsync(role == LaunchRole.Server).Forget();
#endif

        private void OnApplicationQuit() => _quitting = true;

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            _network.ClientStopped -= OnClientStopped;
#if UNITY_EDITOR
            EventCenter.RemoveListener<LaunchRole>(GameLaunchEvents.LaunchRequested, OnLaunchRequested);
            EventCenter.RemoveListener<Action<GameLaunchState>>(GameLaunchEvents.ReadRequested, ReadLaunchState);
#endif
            Instance = null;
        }
    }
}

