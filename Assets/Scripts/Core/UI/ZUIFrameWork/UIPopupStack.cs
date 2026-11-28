using System.Collections.Generic;

namespace ZUI
{
    internal sealed class UIPopupStack
    {
        private readonly List<UINode> _windows = new();

        internal IReadOnlyList<UINode> Windows => _windows;
        internal UINode Top => _windows.Count == 0 ? null : _windows[^1];

        internal void SetVisible(UINode window, bool visible)
        {
            _windows.Remove(window);
            if (visible)
                _windows.Add(window);
        }

        internal void Clear() => _windows.Clear();
    }
}
