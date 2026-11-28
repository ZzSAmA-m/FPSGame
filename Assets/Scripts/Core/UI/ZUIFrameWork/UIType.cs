namespace ZUI
{
    /// <summary>根窗口的显示层，按从底到顶排列。</summary>
    public enum UIType
    {
        Background, // 大厅、装备页共用的背景。
        HUD,        // 准星、血量、弹药和小地图。
        Page,       // 大厅、装备配置和结算页面。
        Popup,      // 可逐层关闭的设置窗口和确认框。
        Tip,        // 允许点击穿过的短暂提示。
        Loading     // 加载地图或进入对局时拦截下层输入。
    }
}
