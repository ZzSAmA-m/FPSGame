using Core.ZLog;
using UnityEngine;
using ZUI;
[UINode(UIType.HUD,"CrossHair")]
public class CrossHairUI : UINode
{
    protected override void OnSetVisible(bool visible)
    {
        base.OnSetVisible(visible);
        ZLog.Log<CrossHairUI>("Crosshair Visible!",channel:LogChannel.UI);
    }
}
