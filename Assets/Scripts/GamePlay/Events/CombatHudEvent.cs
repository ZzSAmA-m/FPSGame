using Core;

namespace GamePlay.Events
{
    /// <summary>本机护甲与弹药视图的事件约定。</summary>
    public static class CombatHudEvent
    {
        /// <summary>携带 Action&lt;CombatHudState&gt;，同步回复发起读取的视图。</summary>
        public static readonly int ReadRequested = RuntimeID.ToRuntimeID("CombatHudEvent.ReadRequested");

        /// <summary>本地玩家的护甲或弹药变化时发送 CombatHudState。</summary>
        public static readonly int StateChanged = RuntimeID.ToRuntimeID("CombatHudEvent.StateChanged");
    }

    public readonly struct CombatHudState
    {
        public int Armor { get; }
        public int Rounds { get; }
        public int ReserveRounds { get; }

        public CombatHudState(int armor, int rounds, int reserveRounds)
        {
            Armor = armor;
            Rounds = rounds;
            ReserveRounds = reserveRounds;
        }
    }
}
