using System;
using System.Globalization;
using Audio;
using Core.Event;
using Core.Game;
using Cysharp.Threading.Tasks;
using Network.Common;
using UnityEngine;

namespace UI.Menu
{
    /// <summary>保存客户端本次运行的连接表单和音频设置，将游戏结果转换成菜单状态。</summary>
    internal sealed class MenuModel : IDisposable
    {
        private readonly GameManager _game;
        private string _address = "127.0.0.1";
        private string _port;
        private ConnectionProgress _progress;
        private string _message;
        private float _sfxVolume = 1f;
        private float _musicVolume;
        private bool _disposed;

        private ConnectionFormState ConnectionState => new(_address, _port, _progress, _message);
        private MenuAudioState AudioState => new(_sfxVolume, _musicVolume);

        internal MenuModel(GameManager game)
        {
            _game = game;
            _port = game.ServerPort.ToString(CultureInfo.InvariantCulture);
            _game.PhaseChanged += OnPhaseChanged;
            EventCenter.AddListener(MenuEvents.ConnectRequested, OnConnectRequested, game);
            EventCenter.AddListener<string, string>(MenuEvents.ConnectionDraftChanged, ChangeConnectionDraft, game);
            EventCenter.AddListener<Action<ConnectionFormState>>(MenuEvents.ConnectionStateReadRequested, ReadConnectionState, game);
            EventCenter.AddListener<float>(MenuEvents.SfxVolumeRequested, SetSfxVolume, game);
            EventCenter.AddListener<float>(MenuEvents.MusicVolumeRequested, SetMusicVolume, game);
            EventCenter.AddListener<Action<MenuAudioState>>(MenuEvents.AudioStateReadRequested, ReadAudioState, game);
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _game.PhaseChanged -= OnPhaseChanged;
            EventCenter.RemoveListener(MenuEvents.ConnectRequested, OnConnectRequested);
            EventCenter.RemoveListener<string, string>(MenuEvents.ConnectionDraftChanged, ChangeConnectionDraft);
            EventCenter.RemoveListener<Action<ConnectionFormState>>(MenuEvents.ConnectionStateReadRequested, ReadConnectionState);
            EventCenter.RemoveListener<float>(MenuEvents.SfxVolumeRequested, SetSfxVolume);
            EventCenter.RemoveListener<float>(MenuEvents.MusicVolumeRequested, SetMusicVolume);
            EventCenter.RemoveListener<Action<MenuAudioState>>(MenuEvents.AudioStateReadRequested, ReadAudioState);
        }

        internal void SetConnectionMessage(string message)
        {
            if (_message == message)
                return;
            _message = message;
            PublishConnectionState();
        }

        private void ChangeConnectionDraft(string address, string port)
        {
            if (_progress != ConnectionProgress.Idle)
                return;

            _address = address;
            _port = port;
            _message = null;
            PublishConnectionState();
        }

        private void ReadConnectionState(Action<ConnectionFormState> reply) => reply(ConnectionState);

        private void OnPhaseChanged(GamePhase phase)
        {
            var progress = phase switch
            {
                GamePhase.Connecting => ConnectionProgress.Connecting,
                GamePhase.LoadingGame or GamePhase.LoadingMenu => ConnectionProgress.LoadingGame,
                _ => ConnectionProgress.Idle
            };
            if (_progress == progress)
                return;
            _progress = progress;
            PublishConnectionState();
        }

        private void OnConnectRequested() => ConnectAsync().Forget();

        private async UniTask ConnectAsync()
        {
            if (_game.Phase != GamePhase.Menu)
                return;
            if (!NetworkBootstrap.TryParseEndpoint(_address, _port, out var endpoint, out var error))
            {
                SetConnectionMessage(error);
                return;
            }

            SetConnectionMessage(null);
            var result = await _game.ConnectAsync(endpoint);
            if (!_disposed && result == ClientConnectResult.Failed)
                SetConnectionMessage("连接失败，请检查地址和端口后重试");
        }

        private void PublishConnectionState()
        {
            if (EventCenter.IsRegistered(MenuEvents.ConnectionStateChanged))
                EventCenter.Publish(MenuEvents.ConnectionStateChanged, ConnectionState);
        }

        private void ReadAudioState(Action<MenuAudioState> reply)
        {
            var audio = AudioManager.Instance;
            if (audio != null && audio.MixerManager.TryGetVol(MixerVolumeGroup.SFX, out float volume))
                _sfxVolume = volume;
            reply(AudioState);
        }

        private void SetSfxVolume(float value)
        {
            var audio = AudioManager.Instance;
            if (audio != null && audio.MixerManager.SetVol(MixerVolumeGroup.SFX, value))
                _sfxVolume = Mathf.Clamp01(value);
            PublishAudioState();
        }

        private void SetMusicVolume(float value)
        {
            // 占位设置只保存滑条数值，游戏尚未接入音乐。
            _musicVolume = Mathf.Clamp01(value);
            PublishAudioState();
        }

        private void PublishAudioState()
        {
            if (EventCenter.IsRegistered(MenuEvents.AudioStateChanged))
                EventCenter.Publish(MenuEvents.AudioStateChanged, AudioState);
        }
    }
}
