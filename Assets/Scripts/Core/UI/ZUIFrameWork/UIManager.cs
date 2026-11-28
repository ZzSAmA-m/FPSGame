using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZUI
{
    public sealed class UIManager : MonoBehaviour
    {
        private static UIManager _instance;
        private static readonly UIType[] LayerOrder = (UIType[])Enum.GetValues(typeof(UIType));
        private readonly Dictionary<UIType, CanvasGroup> _layers = new();
        private readonly List<Selectable> _selectables = new();
        private RectTransform _modalMask;
        private RectTransform _loadingMask;
        private UINode _focusScope;
        private UINode _nextFocusScope;
        private GameObject _baseSelection;
        private bool _focusPending;

        /// <summary>获取场景中管理 UI 层级的组件。</summary>
        public static UIManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindAnyObjectByType<UIManager>();
                return _instance;
            }
        }

        /// <summary>获取场景中承载六个显示层的 UIRoot。</summary>
        public Transform UIRootNode { get; private set; }
        internal event Action Disposed;

        private void Awake() => CreateLayers();

        private void CreateLayers()
        {
            if (_layers.Count > 0)
                return;
            UIRootNode = GameObject.Find("UIRoot")?.transform;
            if (UIRootNode == null)
                return;

            foreach (var type in LayerOrder)
                _layers.Add(type, CreateContainer(type.ToString(), UIRootNode).gameObject.AddComponent<CanvasGroup>());

            SetInput(_layers[UIType.Tip], false);
            _modalMask = CreateMask("ModalMask", _layers[UIType.Popup].transform);
            _loadingMask = CreateMask("LoadingMask", _layers[UIType.Loading].transform);
        }

        internal Transform GetLayerRoot(UIType type)
        {
            if (_layers.Count == 0)
                CreateLayers();
            return _layers.TryGetValue(type, out var layer) ? layer.transform : null;
        }

        internal static RectTransform CreateContainer(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform CreateMask(string name, Transform layer)
        {
            var rect = CreateContainer(name, layer);
            rect.gameObject.AddComponent<Image>().color = Color.clear;
            rect.gameObject.SetActive(false);
            return rect;
        }

        internal void UpdateInteraction(IReadOnlyList<UINode> popups)
        {
            if (_modalMask == null || _loadingMask == null)
                return;

            UINode modal = null;
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var popup = popups[i];
                SetInput(popup.PopupSlot, modal == null);
                if (modal == null && popup.IsModal)
                    modal = popup;
            }

            _modalMask.gameObject.SetActive(modal != null);
            if (modal != null)
            {
                int index = modal.DisplayRoot.GetSiblingIndex();
                if (_modalMask.GetSiblingIndex() < index)
                    index--;
                _modalMask.SetSiblingIndex(index);
            }

            var loading = FindTopLoading();
            _loadingMask.gameObject.SetActive(loading != null);
            foreach (var type in LayerOrder)
            {
                bool allowInput = type == UIType.Loading || (loading == null && type != UIType.Tip &&
                    (modal == null || type == UIType.Popup));
                SetInput(_layers[type], allowInput);
            }

            _nextFocusScope = loading != null ? loading : modal;
            UpdateFocus();
        }

        private UINode FindTopLoading()
        {
            var layer = _loadingMask.parent;
            for (int i = layer.childCount - 1; i >= 0; i--)
            {
                var child = layer.GetChild(i);
                if (child.gameObject.activeInHierarchy && child.TryGetComponent<UINode>(out var window))
                    return window;
            }
            return null;
        }

        private static void SetInput(CanvasGroup group, bool enabled)
        {
            if (group.interactable == enabled)
                return;
            group.interactable = enabled;
            group.blocksRaycasts = enabled;
        }

        private void UpdateFocus()
        {
            var events = EventSystem.current;
            if (events == null)
                return;

            // 选中回调可能又打开了窗口，等 EventSystem 结束本次选中再切换。
            _focusPending = events.alreadySelecting;
            if (_focusPending)
                return;

            var selected = events.currentSelectedGameObject;
            bool scopeChanged = !ReferenceEquals(_focusScope, _nextFocusScope);
            if (!scopeChanged && (selected == null || CanSelect(selected)))
                return;

            if (scopeChanged)
            {
                if (_focusScope != null)
                    _focusScope.LastSelection = selected;
                else
                    _baseSelection = selected;
                _focusScope = _nextFocusScope;
            }

            var previous = _focusScope != null ? _focusScope.LastSelection : _baseSelection;
            events.SetSelectedGameObject(CanSelect(previous) ? previous : FindFirstSelection());
        }

        private static bool CanSelect(GameObject target) =>
            target != null && target.TryGetComponent<Selectable>(out var control) &&
            control.isActiveAndEnabled && control.IsInteractable();

        private GameObject FindFirstSelection()
        {
            for (int i = LayerOrder.Length - 1; i >= 0; i--)
            {
                var layer = _layers[LayerOrder[i]];
                if (!layer.interactable)
                    continue;
                for (int j = layer.transform.childCount - 1; j >= 0; j--)
                {
                    layer.transform.GetChild(j).GetComponentsInChildren(false, _selectables);
                    foreach (var control in _selectables)
                        if (control.isActiveAndEnabled && control.IsInteractable())
                            return control.gameObject;
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            // 显式导航也可能指向被模态框盖住的按钮。
            var events = EventSystem.current;
            if (_focusPending || (_focusScope != null && events != null &&
                events.currentSelectedGameObject != null && !CanSelect(events.currentSelectedGameObject)))
                UpdateFocus();
        }

        private void OnDestroy()
        {
            Disposed?.Invoke();
            foreach (var layer in _layers.Values)
                if (layer != null)
                    Destroy(layer.gameObject);
            if (_instance == this)
                _instance = null;
        }
    }
}
