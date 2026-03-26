using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockParty.Core.Models.Block;
using BlockParty.Core.Systems.Focus;
using BlockParty.Infrastructure.Events;
using BlockParty.Configuration;

namespace BlockParty.Core.Views.UI
{
    /// <summary>
    /// 焦点队列UI
    /// 显示当前活跃方块的焦点顺序
    /// 焦点方块高亮，非焦点方块半透明
    /// </summary>
    public class FocusQueueUI : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _itemSize = 40f;
        [SerializeField] private float _spacing = 5f;

        private readonly List<GameObject> _queueItems = new();
        private FocusManager _focusManager;

        private RectTransform _container;

        public void Initialize(FocusManager focusManager)
        {
            _focusManager = focusManager;

            // 创建容器
            _container = gameObject.GetComponent<RectTransform>();
            if (_container == null)
            {
                _container = gameObject.AddComponent<RectTransform>();
            }

            _container.anchorMin = new Vector2(1, 0.3f);
            _container.anchorMax = new Vector2(1, 0.7f);
            _container.pivot = new Vector2(1, 0.5f);
            _container.anchoredPosition = new Vector2(-6, 0);
            _container.sizeDelta = new Vector2(_itemSize + 16, 0);

            // 监听焦点变化
            _focusManager.OnFocusChanged += OnFocusChanged;
        }

        private void Update()
        {
            if (_focusManager == null) return;
            RefreshQueue();
        }

        /// <summary>
        /// 刷新队列显示
        /// </summary>
        private void RefreshQueue()
        {
            var queue = _focusManager.FocusQueue;

            // 调整item数量
            while (_queueItems.Count < queue.Count)
            {
                CreateQueueItem(_queueItems.Count);
            }
            while (_queueItems.Count > queue.Count)
            {
                var last = _queueItems[_queueItems.Count - 1];
                _queueItems.RemoveAt(_queueItems.Count - 1);
                Destroy(last);
            }

            // 更新每个item
            for (int i = 0; i < queue.Count; i++)
            {
                UpdateQueueItem(i, queue[i]);
            }
        }

        /// <summary>
        /// 创建队列项
        /// </summary>
        private void CreateQueueItem(int index)
        {
            var itemObj = new GameObject($"FocusItem_{index}");
            itemObj.transform.SetParent(_container, false);

            var rect = itemObj.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1);
            rect.anchorMax = new Vector2(0.5f, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(_itemSize, _itemSize);

            var image = itemObj.AddComponent<Image>();
            image.color = Color.white;

            // 形状标签
            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(itemObj.transform, false);
            var labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = labelObj.AddComponent<Text>();
            text.font = FontLoader.Bold;
            text.fontSize = FontLoader.GetFontSize(FontUsage.Body);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.black;
            text.fontStyle = FontStyle.Bold;

            _queueItems.Add(itemObj);
        }

        /// <summary>
        /// 更新队列项
        /// </summary>
        private void UpdateQueueItem(int index, BlockInstance block)
        {
            var itemObj = _queueItems[index];
            var rect = itemObj.GetComponent<RectTransform>();
            var image = itemObj.GetComponent<Image>();
            var text = itemObj.GetComponentInChildren<Text>();

            // 位置
            float yOffset = -index * (_itemSize + _spacing);
            rect.anchoredPosition = new Vector2(0, yOffset);

            // 颜色
            var color = block.Color;
            bool isFocused = block == _focusManager.CurrentFocus;

            if (isFocused)
            {
                // 焦点项：全彩 + 金色边框效果
                image.color = color;
            }
            else
            {
                // 非焦点项：半透明
                color.a = 0.4f;
                image.color = color;
            }

            // 标签
            if (text != null)
            {
                text.text = block.ShapeId;
                text.color = isFocused ? Color.white : new Color(1, 1, 1, 0.6f);
            }
        }

        private void OnFocusChanged(BlockInstance oldFocus, BlockInstance newFocus)
        {
            RefreshQueue();
        }

        private void OnDestroy()
        {
            if (_focusManager != null)
            {
                _focusManager.OnFocusChanged -= OnFocusChanged;
            }
        }
    }
}
