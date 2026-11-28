using System;
using System.Collections.Generic;
using Core.ZLog;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ZUI
{
    public sealed partial class UIModule
    {
        private readonly IUIResourceLoader _loader = new UIResourceLoader();
        private readonly Dictionary<Type, UINode> _roots = new();
        private readonly UIPopupStack _popups = new();
        private UIManager _manager;

        /// <summary>获取最上方的可见弹窗，空栈返回 null。</summary>
        public UINode TopPopup => _popups.Top;

        /// <summary>创建或复用窗口并移到同层最前，创建失败时返回 null。</summary>
        public T Show<T>() where T : UINode
        {
            if (TryGet<T>(out var root))
                SetRootVisible(root, true);
            else
                CreateRoot<T>();

            // 显示回调可能关闭或重建了同类型窗口。
            TryGet<T>(out root);
            return root;
        }

        /// <summary>隐藏窗口并保留实例，弹窗同时出栈。</summary>
        public void Hide<T>() where T : UINode
        {
            if (TryGet<T>(out var root))
                SetRootVisible(root, false);
        }

        /// <summary>移除并销毁窗口，下次显示时重新创建。</summary>
        public void Kill<T>() where T : UINode
        {
            if (TryGet<T>(out var root))
                DestroyRoot(root);
        }

        /// <summary>隐藏栈顶弹窗，成功时返回 true。</summary>
        public bool TryCloseTopPopup()
        {
            var top = TopPopup;
            if (top == null)
                return false;
            SetRootVisible(top, false);
            return true;
        }

        /// <summary>尝试获取已创建的窗口，包含已隐藏的实例。</summary>
        public bool TryGet<T>(out T window) where T : UINode
        {
            if (_roots.TryGetValue(typeof(T), out var instance) && instance != null)
            {
                window = (T)instance;
                return true;
            }
            window = null;
            return false;
        }

        /// <summary>查询窗口自身是否处于激活状态。</summary>
        public bool IsVisible<T>() where T : UINode => TryGet<T>(out var root) && root.VisibleSelf;

        /// <summary>刷新指定窗口及其已启用的子节点。</summary>
        public void Refresh<T>() where T : UINode
        {
            if (TryGet<T>(out var root))
                root.Refresh();
        }

        private void CreateRoot<T>() where T : UINode
        {
            var definition = UINodeAttribute.For<T>.Value;
            var prefab = _loader.GetUIInstance<T>();
            if (prefab == null || !prefab.TryGetComponent<T>(out var template))
            {
                ZLog.LogError<UIModule>($"无法加载 {typeof(T).Name}，请检查 UINode 特性、资源路径和预制体根组件。");
                return;
            }

            var manager = UIManager.Instance;
            var layer = manager != null ? manager.GetLayerRoot(definition.Type) : null;
            if (layer == null)
            {
                ZLog.LogError<UIModule>($"无法找到 {definition.Type} 层，请检查场景中的 UIManager 和 UIRoot。");
                return;
            }

            if (_manager == null)
            {
                _manager = manager;
                _manager.Disposed += OnManagerDisposed;
            }

            // 独立容器接管弹窗的交互，预制体原有 CanvasGroup 仍由窗口自己控制。
            CanvasGroup slot = null;
            if (definition.Type == UIType.Popup)
                slot = UIManager.CreateContainer(typeof(T).Name + "Slot", layer).gameObject.AddComponent<CanvasGroup>();

            T root = null;
            try
            {
                root = Object.Instantiate(template, slot != null ? slot.transform : layer, false);
                root.Owner = this;
                root.RegisteredType = typeof(T);
                root.PopupSlot = slot;
                root.IsModal = definition.IsModal;
                _roots.Add(typeof(T), root);
                SetRootVisible(root, true, initialize: true);
            }
            catch
            {
                if (root != null && root.Owner == this)
                    DestroyRoot(root);
                else if (root == null && slot != null)
                    Object.Destroy(slot.gameObject);
                throw;
            }
        }

        internal void SetRootVisible(UINode root, bool visible, bool initialize = false)
        {
            if (visible)
                root.DisplayRoot.SetAsLastSibling();
            if (root.PopupSlot != null)
                _popups.SetVisible(root, visible);

            root.ApplyVisibility(visible);
            if (initialize)
                root.InitializeTree();
            UpdateInteraction();
        }

        private void DestroyRoot(UINode root)
        {
            Unregister(root);
            try
            {
                root.ApplyVisibility(false);
            }
            finally
            {
                Object.Destroy(root.DisplayRoot.gameObject);
                UpdateInteraction();
            }
        }

        internal void OnRootDestroyed(UINode root)
        {
            Unregister(root);
            if (root.PopupSlot != null)
                Object.Destroy(root.PopupSlot.gameObject);
            if (root.gameObject.scene.isLoaded)
                UpdateInteraction();
        }

        private void Unregister(UINode root)
        {
            root.Owner = null;
            _roots.Remove(root.RegisteredType);
            _popups.SetVisible(root, false);
        }

        private void UpdateInteraction()
        {
            if (_manager != null)
                _manager.UpdateInteraction(_popups.Windows);
        }

        private void OnManagerDisposed()
        {
            foreach (var root in _roots.Values)
                if (root != null)
                    root.Owner = null;

            _roots.Clear();
            _popups.Clear();
            _manager = null;
        }
    }
}
