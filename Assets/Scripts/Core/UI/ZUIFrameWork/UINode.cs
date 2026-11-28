using System;
using System.Collections.Generic;
using Core.Event;
using UnityEngine;

namespace ZUI
{
    [DisallowMultipleComponent]
    public abstract class UINode : MonoBehaviour
    {
        private readonly List<UINode> _children = new();
        private UIEventBindings _uiEvents;
        private bool _initialized;
        private bool _wasVisible;
        private bool _applyingVisibility;
        private bool _requestedVisible;

        internal UIModule Owner { get; set; }
        internal Type RegisteredType { get; set; }
        internal CanvasGroup PopupSlot { get; set; }
        internal bool IsModal { get; set; }
        internal GameObject LastSelection { get; set; }
        internal Transform DisplayRoot => PopupSlot != null ? PopupSlot.transform : transform;

        /// <summary>获取控件树中的父节点。</summary>
        public UINode Parent { get; private set; }
        /// <summary>获取直接子节点。</summary>
        public IReadOnlyList<UINode> Children => _children;
        /// <summary>获取当前对象自身的激活状态。</summary>
        public bool VisibleSelf => gameObject.activeSelf;
        /// <summary>获取节点在层级中是否已启用。</summary>
        public bool IsVisibleInHierarchy => isActiveAndEnabled;
        /// <summary>获取最近的父级 Canvas，包含自身。</summary>
        public Canvas Canvas => GetComponentInParent<Canvas>(true);

        /// <summary>节点树建立后执行一次。</summary>
        protected virtual void OnCreate() { }
        /// <summary>节点实际启用或停用时执行。</summary>
        protected virtual void OnSetVisible(bool visible) { }
        /// <summary>节点显示或收到刷新请求时执行。</summary>
        protected virtual void OnRefresh() { }

        /// <summary>在 OnCreate 中声明无参事件，节点可见期间接收通知。</summary>
        protected void ListenUI(int id, Action listener)
        {
            (_uiEvents ??= new UIEventBindings()).Add(id, listener, _wasVisible,
                () => EventCenter.AddListener(id, listener, this),
                () => EventCenter.RemoveListener(id, listener));
        }

        /// <summary>在 OnCreate 中声明带数据的事件，节点可见期间接收通知。</summary>
        protected void ListenUI<T>(int id, Action<T> listener)
        {
            (_uiEvents ??= new UIEventBindings()).Add(id, listener, _wasVisible,
                () => EventCenter.AddListener(id, listener, this),
                () => EventCenter.RemoveListener(id, listener));
        }

        /// <summary>显示或隐藏节点，根窗口同时更新层级和弹窗栈。</summary>
        public void SetVisible(bool visible)
        {
            if (Owner != null)
                Owner.SetRootVisible(this, visible);
            else
                ApplyVisibility(visible);
        }

        internal void ApplyVisibility(bool visible)
        {
            _requestedVisible = visible;
            if (_applyingVisibility)
                return;

            // Unity 完成本次 SetActive 后，再处理显隐回调里的反向请求。
            _applyingVisibility = true;
            try
            {
                while (VisibleSelf != _requestedVisible)
                    gameObject.SetActive(_requestedVisible);
            }
            finally
            {
                _applyingVisibility = false;
            }
        }

        /// <summary>刷新当前节点及其子树中已启用的节点。</summary>
        public void Refresh()
        {
            if (!_initialized || !gameObject.activeInHierarchy)
                return;

            if (enabled)
                OnRefresh();

            foreach (var child in _children)
                child.Refresh();
        }

        internal void InitializeTree()
        {
            var nodes = GetComponentsInChildren<UINode>(true);
            foreach (var node in nodes)
            {
                if (node == this)
                    continue;

                node.Parent = node.transform.parent.GetComponentInParent<UINode>(true);
                node.Parent._children.Add(node);
            }

            foreach (var node in nodes)
                node.OnCreate();

            // 整棵树创建完成后才派发显隐回调。
            foreach (var node in nodes)
                node._initialized = true;

            foreach (var node in nodes)
                node.NotifyVisibility(node.IsVisibleInHierarchy);
        }

        private void OnEnable() => NotifyVisibility(true);
        private void OnDisable() => NotifyVisibility(false);
        private void OnDestroy()
        {
            _uiEvents?.SetVisible(false);
            _uiEvents = null;
            Owner?.OnRootDestroyed(this);
        }

        private void NotifyVisibility(bool visible)
        {
            if (!_initialized || _wasVisible == visible)
                return;
            _wasVisible = visible;
            _uiEvents?.SetVisible(visible);
            OnSetVisible(visible);
            if (visible && _wasVisible)
                OnRefresh();
        }
    }
}
