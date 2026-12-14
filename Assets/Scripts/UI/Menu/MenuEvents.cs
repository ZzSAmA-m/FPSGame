using Core;

namespace UI.Menu
{
    internal enum MenuPanel { Connection, Settings }
    internal enum ConnectionProgress { Idle, Connecting, LoadingGame }

    internal readonly struct ConnectionFormState
    {
        public string Address { get; }
        public string Port { get; }
        public ConnectionProgress Progress { get; }
        public string Message { get; }

        public ConnectionFormState(string address, string port, ConnectionProgress progress, string message)
        {
            Address = address;
            Port = port;
            Progress = progress;
            Message = message;
        }
    }

    internal readonly struct MenuAudioState
    {
        public float SfxVolume { get; }
        public float MusicVolume { get; }

        public MenuAudioState(float sfxVolume, float musicVolume)
        {
            SfxVolume = sfxVolume;
            MusicVolume = musicVolume;
        }
    }

    internal static class MenuEvents
    {
        public static readonly int OpenPanelRequested = Id(nameof(OpenPanelRequested));
        public static readonly int ClosePanelRequested = Id(nameof(ClosePanelRequested));
        public static readonly int ConnectRequested = Id(nameof(ConnectRequested));
        public static readonly int ConnectionDraftChanged = Id(nameof(ConnectionDraftChanged));
        public static readonly int ConnectionStateReadRequested = Id(nameof(ConnectionStateReadRequested));
        public static readonly int ConnectionStateChanged = Id(nameof(ConnectionStateChanged));
        public static readonly int SfxVolumeRequested = Id(nameof(SfxVolumeRequested));
        public static readonly int MusicVolumeRequested = Id(nameof(MusicVolumeRequested));
        public static readonly int AudioStateReadRequested = Id(nameof(AudioStateReadRequested));
        public static readonly int AudioStateChanged = Id(nameof(AudioStateChanged));

        private static int Id(string name) => RuntimeID.ToRuntimeID(nameof(MenuEvents) + "." + name);
    }
}
