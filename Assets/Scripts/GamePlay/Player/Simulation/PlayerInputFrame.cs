using UnityEngine;

namespace GamePlay.Player.Simulation
{
    /// <summary>
    /// 本地预测、网络传输和服务端模拟共用的一拍输入。
    /// </summary>
    public struct PlayerInputFrame
    {
        public uint tick;
        // 采样输入时最近实际呈现的公共服务器 Tick；缺少时钟基准时为 NaN。
        public double viewServerTick;
        public uint viewFromTick;
        public uint viewToTick;
        public Vector2 move;
        // 客户端按灵敏度换算后的角度增量（度）；X 增加 yaw，Y 减少 pitch。
        public Vector2 look;
        public bool jump;
        public bool fire; // 本拍开火意图；是否真正发射由两端各自的枪械状态机判断。
        public bool reload; // R 按下沿，仅在消费本拍时尝试一次。
        public bool lightAttackPressed;
        public bool heavyAttackPressed;
        public bool key1;
        public bool key2;
        public bool key3;

        internal readonly PlayerInputFrame WithoutActions() => new()
        {
            tick = tick,
            viewServerTick = viewServerTick,
            viewFromTick = viewFromTick,
            viewToTick = viewToTick
        };
    }
}
