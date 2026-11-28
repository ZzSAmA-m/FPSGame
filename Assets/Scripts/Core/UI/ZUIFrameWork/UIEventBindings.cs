using System;
using System.Collections.Generic;

namespace ZUI
{
    internal sealed class UIEventBindings
    {
        private readonly Dictionary<(int, Delegate), Binding> _bindings = new();

        internal void Add(int id, Delegate listener, bool visible, Func<bool> subscribe, Action unsubscribe)
        {
            var binding = new Binding(subscribe, unsubscribe);
            if (_bindings.TryAdd((id, listener), binding))
                binding.SetVisible(visible);
        }

        internal void SetVisible(bool visible)
        {
            foreach (var binding in _bindings.Values)
                binding.SetVisible(visible);
        }

        private sealed class Binding
        {
            private readonly Func<bool> _subscribe;
            private readonly Action _unsubscribe;
            private bool _subscribed;

            internal Binding(Func<bool> subscribe, Action unsubscribe)
            {
                _subscribe = subscribe;
                _unsubscribe = unsubscribe;
            }

            internal void SetVisible(bool visible)
            {
                if (_subscribed == visible)
                    return;

                if (visible)
                    _subscribed = _subscribe();
                else
                {
                    _unsubscribe();
                    _subscribed = false;
                }
            }
        }
    }
}
