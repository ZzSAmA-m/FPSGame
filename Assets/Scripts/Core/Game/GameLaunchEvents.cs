#if UNITY_EDITOR
using Core;

namespace Core.Game
{
    internal enum LaunchRole { Client, Server }

    internal readonly struct GameLaunchState
    {
        public bool ChoosingMode { get; }
        public string Error { get; }

        public GameLaunchState(bool choosingMode, string error)
        {
            ChoosingMode = choosingMode;
            Error = error;
        }
    }

    internal static class GameLaunchEvents
    {
        public static readonly int LaunchRequested = RuntimeID.ToRuntimeID(nameof(GameLaunchEvents) + "." + nameof(LaunchRequested));
        public static readonly int ReadRequested = RuntimeID.ToRuntimeID(nameof(GameLaunchEvents) + "." + nameof(ReadRequested));
        public static readonly int StateChanged = RuntimeID.ToRuntimeID(nameof(GameLaunchEvents) + "." + nameof(StateChanged));
    }
}
#endif
