using Core;

namespace GamePlay.Events
{
    /// <summary>本机血量视图与本地玩家之间的事件约定。</summary>
    public static class HealthHudEvent
    {
        /// <summary>携带 Action&lt;HealthHudState&gt;，同步回复发起读取的视图。</summary>
        public static readonly int ReadRequested = RuntimeID.ToRuntimeID("HealthHudEvent.ReadRequested");

        /// <summary>本地玩家血量变化时发送 HealthHudState。</summary>
        public static readonly int StateChanged = RuntimeID.ToRuntimeID("HealthHudEvent.StateChanged");
    }

    /// <summary>血量控件需要的当前值和上限。</summary>
    public readonly struct HealthHudState
    {
        public int Health { get; }
        public int MaxHealth { get; }

        public HealthHudState(int health, int maxHealth)
        {
            Health = health;
            MaxHealth = maxHealth;
        }
    }
}
