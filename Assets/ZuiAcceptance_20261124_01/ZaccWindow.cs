using System;
using UnityEngine;
using UnityEngine.UI;
using ZUI;

public abstract class ZaccWindow : UINode
{
    public static Action<ZaccWindow> Creating;
    public static Action<ZaccWindow, bool> Visibility;
    public Button First, Second;
    public int Clicks, Creates, Shows, Hides, Refreshes;
    protected abstract float PositionX { get; }
    protected override void OnCreate()
    {
        Creates++;
        First = MakeButton("First", 0.65f);
        Second = MakeButton("Second", 0.29f);
        Creating?.Invoke(this);
    }
    Button MakeButton(string label, float y)
    {
        var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = gameObject.layer;
        var r = (RectTransform)go.transform;
        r.SetParent(transform, false);
        r.anchorMin = r.anchorMax = new Vector2(PositionX, y);
        r.sizeDelta = new Vector2(44, 25);
        var button = go.GetComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(() => Clicks++);
        return button;
    }
    protected override void OnSetVisible(bool visible)
    {
        if (visible) Shows++; else Hides++;
        Visibility?.Invoke(this, visible);
    }
    protected override void OnRefresh() => Refreshes++;
}
