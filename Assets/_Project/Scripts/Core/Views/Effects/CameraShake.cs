using UnityEngine;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.Effects
{
    /// <summary>
    /// 摄像机震动效果
    /// 消行、硬降、高等级礼物时触发不同强度的震动
    /// </summary>
    public class CameraShake : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _hardDropIntensity = 0.08f;
        [SerializeField] private float _hardDropDuration = 0.12f;
        [SerializeField] private float _lineClearIntensity = 0.15f;
        [SerializeField] private float _lineClearDuration = 0.2f;
        [SerializeField] private float _giftIntensity = 0.25f;
        [SerializeField] private float _giftDuration = 0.3f;

        private Camera _camera;
        private Vector3 _originalPosition;
        private float _shakeTimer;
        private float _shakeDuration;
        private float _shakeIntensity;
        private EventDispatcher _events;

        public void Initialize(Camera cam)
        {
            _camera = cam;
            _originalPosition = cam.transform.localPosition;
            _events = EventDispatcher.Instance;

            _events.Subscribe<BlockMovedEventData>(GameEventType.BlockHardDropped, OnHardDrop);
            _events.Subscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Subscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
        }

        private void OnHardDrop(BlockMovedEventData data)
        {
            int distance = data.OldPosition.y - data.NewPosition.y;
            float intensity = _hardDropIntensity * Mathf.Clamp(distance / 10f, 0.5f, 2f);
            Shake(intensity, _hardDropDuration);
        }

        private void OnRowsCleared(RowsClearedEventData data)
        {
            float intensity = _lineClearIntensity * Mathf.Clamp(data.ClearedRows.Length, 1, 4);
            float duration = _lineClearDuration * (1f + data.ClearedRows.Length * 0.15f);
            Shake(intensity, duration);
        }

        private void OnGiftReceived(GiftReceivedEventData data)
        {
            if (data.GiftLevel >= 4)
            {
                float intensity = _giftIntensity * (0.5f + data.GiftLevel * 0.15f);
                Shake(intensity, _giftDuration);
            }
        }

        /// <summary>
        /// 触发震动（取最大值，不叠加）
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            if (intensity > _shakeIntensity || _shakeTimer <= 0)
            {
                _shakeIntensity = intensity;
                _shakeDuration = duration;
                _shakeTimer = duration;
            }
        }

        private void Update()
        {
            if (_camera == null) return;

            if (_shakeTimer > 0)
            {
                _shakeTimer -= Time.deltaTime;
                float progress = 1f - (_shakeTimer / _shakeDuration);
                float decay = 1f - progress; // 线性衰减

                float offsetX = (Mathf.PerlinNoise(_shakeTimer * 25f, 0f) - 0.5f) * 2f * _shakeIntensity * decay;
                float offsetY = (Mathf.PerlinNoise(0f, _shakeTimer * 25f) - 0.5f) * 2f * _shakeIntensity * decay;

                _camera.transform.localPosition = _originalPosition + new Vector3(offsetX, offsetY, 0);

                if (_shakeTimer <= 0)
                {
                    _camera.transform.localPosition = _originalPosition;
                    _shakeIntensity = 0;
                }
            }
        }

        /// <summary>
        /// 更新基准位置（视口跟随时调用）
        /// </summary>
        public void UpdateBasePosition(Vector3 newBasePosition)
        {
            _originalPosition = newBasePosition;
        }

        private void OnDisable()
        {
            if (_events != null)
            {
                _events.Unsubscribe<BlockMovedEventData>(GameEventType.BlockHardDropped, OnHardDrop);
                _events.Unsubscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
                _events.Unsubscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            }
        }

        private void OnDestroy()
        {
            if (_camera != null)
                _camera.transform.localPosition = _originalPosition;
        }
    }
}
