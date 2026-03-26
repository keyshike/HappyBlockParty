using UnityEngine;
using System.Collections.Generic;
using BlockParty.Infrastructure.Events;

namespace BlockParty.Core.Views.Effects
{
    /// <summary>
    /// 粒子特效管理器
    /// 管理消行闪光、硬降拖尾、礼物触发等粒子特效
    /// </summary>
    public class ParticleEffectManager : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private int _gridWidth = 10;

        [Header("Line Clear Effect")]
        [SerializeField] private Color _clearParticleColor = new Color(1f, 1f, 1f, 1f);
        [SerializeField] private int _clearParticleCount = 30;
        [SerializeField] private float _clearParticleSpeed = 8f;
        [SerializeField] private float _clearParticleLifetime = 0.6f;

        [Header("Hard Drop Effect")]
        [SerializeField] private Color _dropTrailColor = new Color(0.3f, 0.8f, 1f, 0.9f);
        [SerializeField] private int _dropTrailCountPerCell = 4;
        [SerializeField] private float _dropTrailLifetime = 0.5f;

        [Header("Gift Effect")]
        [SerializeField] private Color _guardianGiftColor = new Color(0.2f, 0.6f, 1f, 1f);
        [SerializeField] private Color _troublemakerGiftColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private int _giftParticleCount = 50;
        [SerializeField] private float _giftParticleLifetime = 1.2f;

        private EventDispatcher _events;
        private Transform _effectContainer;
        private readonly List<ParticleSystem> _activeParticles = new();

        // 粒子纹理
        private Texture2D _particleTexture;
        private Material _particleMaterial;

        private int _currentViewY;

        public void Initialize(float cellSize, int gridWidth)
        {
            _cellSize = cellSize;
            _gridWidth = gridWidth;
            _events = EventDispatcher.Instance;

            // 创建容器
            var containerObj = new GameObject("ParticleEffects");
            containerObj.transform.SetParent(transform);
            _effectContainer = containerObj.transform;

            // 创建粒子纹理和材质
            CreateParticleMaterial();

            // 订阅事件
            SubscribeEvents();

            Debug.Log("[ParticleEffectManager] Initialized");
        }

        private void CreateParticleMaterial()
        {
            // 创建圆形粒子纹理
            int size = 32;
            _particleTexture = new Texture2D(size, size);
            var colors = new Color[size * size];
            float center = size / 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha; // 更柔和的边缘
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _particleTexture.SetPixels(colors);
            _particleTexture.Apply();

            // 创建材质
            var shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            
            _particleMaterial = new Material(shader);
            _particleMaterial.mainTexture = _particleTexture;
            _particleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _particleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        }

        private void SubscribeEvents()
        {
            _events.Subscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Subscribe<BlockMovedEventData>(GameEventType.BlockHardDropped, OnBlockHardDropped);
            _events.Subscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Subscribe<EffectActivatedEventData>(GameEventType.EffectActivated, OnEffectActivated);
        }

        private void UnsubscribeEvents()
        {
            _events.Unsubscribe<RowsClearedEventData>(GameEventType.RowsCleared, OnRowsCleared);
            _events.Unsubscribe<BlockMovedEventData>(GameEventType.BlockHardDropped, OnBlockHardDropped);
            _events.Unsubscribe<GiftReceivedEventData>(GameEventType.GiftReceived, OnGiftReceived);
            _events.Unsubscribe<EffectActivatedEventData>(GameEventType.EffectActivated, OnEffectActivated);
        }

        /// <summary>
        /// 设置视图偏移
        /// </summary>
        public void SetViewOffset(int viewY)
        {
            _currentViewY = viewY;
        }

        #region Event Handlers

        private void OnRowsCleared(RowsClearedEventData data)
        {
            foreach (int row in data.ClearedRows)
            {
                PlayLineClearEffect(row);
            }
        }

        private void OnBlockHardDropped(BlockMovedEventData data)
        {
            // 硬降特效 - 使用默认青色
            PlayHardDropEffect(data.OldPosition, data.NewPosition, _dropTrailColor);
        }

        private void OnGiftReceived(GiftReceivedEventData data)
        {
            bool isGuardian = data.Faction == "Guardian";
            Color color = isGuardian ? _guardianGiftColor : _troublemakerGiftColor;
            
            // 礼物等级越高，粒子越多
            int count = _giftParticleCount + data.GiftLevel * 20;
            
            PlayGiftEffect(color, count);
        }

        private void OnEffectActivated(EffectActivatedEventData data)
        {
            bool isGuardian = data.Faction == "Guardian";
            Color color = isGuardian ? _guardianGiftColor : _troublemakerGiftColor;
            
            PlayEffectActivatedEffect(color);
        }

        #endregion

        #region Effect Methods

        /// <summary>
        /// 播放消行闪光特效
        /// </summary>
        public void PlayLineClearEffect(int worldRow)
        {
            int localRow = worldRow - _currentViewY;
            float y = localRow * _cellSize;

            // 在整行位置播放粒子
            for (int x = 0; x < _gridWidth; x++)
            {
                Vector3 pos = new Vector3(x * _cellSize, y, 0);
                SpawnLineClearParticles(pos);
            }
        }

        private void SpawnLineClearParticles(Vector3 position)
        {
            var ps = CreateParticleSystem("LineClear");
            ps.transform.position = position;

            var main = ps.main;
            main.startColor = _clearParticleColor;
            main.startSpeed = _clearParticleSpeed;
            main.startLifetime = _clearParticleLifetime;
            main.startSize = 0.15f;
            main.maxParticles = _clearParticleCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, _clearParticleCount / _gridWidth) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = gradient;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

            ps.Play();
            _activeParticles.Add(ps);
            Destroy(ps.gameObject, _clearParticleLifetime + 0.5f);
        }

        /// <summary>
        /// 播放硬降拖尾特效
        /// 沿下落路径生成垂直光柱 + 着陆冲击波
        /// </summary>
        public void PlayHardDropEffect(Vector2Int fromPos, Vector2Int toPos, Color blockColor)
        {
            int fromLocalY = fromPos.y - _currentViewY;
            int toLocalY = toPos.y - _currentViewY;
            int dropDistance = fromPos.y - toPos.y;
            
            if (dropDistance <= 0) return;

            float startY = fromLocalY * _cellSize;
            float endY = toLocalY * _cellSize;
            float centerX = toPos.x * _cellSize;

            Color trailColor = new Color(
                (blockColor.r + _dropTrailColor.r) * 0.5f,
                (blockColor.g + _dropTrailColor.g) * 0.5f,
                (blockColor.b + _dropTrailColor.b) * 0.5f,
                _dropTrailColor.a
            );

            // === 1. 垂直光柱（沿下落路径） ===
            var trailPs = CreateParticleSystem("HardDropTrail");
            trailPs.transform.position = new Vector3(centerX, (startY + endY) * 0.5f, 0);

            var trailMain = trailPs.main;
            trailMain.startColor = trailColor;
            trailMain.startSpeed = 0f; // 静止
            trailMain.startLifetime = _dropTrailLifetime;
            trailMain.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            int trailCount = Mathf.Max(8, dropDistance * _dropTrailCountPerCell);
            trailMain.maxParticles = trailCount;
            trailMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var trailEmission = trailPs.emission;
            trailEmission.rateOverTime = 0;
            trailEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, trailCount) });

            // 形状：垂直的长条
            var trailShape = trailPs.shape;
            trailShape.shapeType = ParticleSystemShapeType.Box;
            trailShape.scale = new Vector3(0.3f, Mathf.Abs(startY - endY), 0.1f);

            // 淡出
            var trailColor2 = trailPs.colorOverLifetime;
            trailColor2.enabled = true;
            var trailGradient = new Gradient();
            trailGradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            trailColor2.color = trailGradient;

            // 缩小
            var trailSize = trailPs.sizeOverLifetime;
            trailSize.enabled = true;
            trailSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.5f, 0.6f), new Keyframe(1f, 0f)));

            trailPs.Play();
            _activeParticles.Add(trailPs);
            Destroy(trailPs.gameObject, _dropTrailLifetime + 0.3f);

            // === 2. 着陆冲击波 ===
            var impactPs = CreateParticleSystem("HardDropImpact");
            impactPs.transform.position = new Vector3(centerX, endY, 0);

            var impactMain = impactPs.main;
            impactMain.startColor = trailColor;
            impactMain.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            impactMain.startLifetime = 0.4f;
            impactMain.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            int impactCount = Mathf.Clamp(dropDistance * 3, 10, 40);
            impactMain.maxParticles = impactCount;
            impactMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var impactEmission = impactPs.emission;
            impactEmission.rateOverTime = 0;
            impactEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, impactCount) });

            // 向两侧扩散
            var impactShape = impactPs.shape;
            impactShape.shapeType = ParticleSystemShapeType.Cone;
            impactShape.angle = 80f;
            impactShape.radius = 0.3f;
            impactShape.rotation = new Vector3(-90f, 0, 0); // 向上喷

            // 重力让粒子落下
            impactMain.gravityModifier = 1.5f;

            var impactColor2 = impactPs.colorOverLifetime;
            impactColor2.enabled = true;
            var impactGradient = new Gradient();
            impactGradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(trailColor, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            impactColor2.color = impactGradient;

            impactPs.Play();
            _activeParticles.Add(impactPs);
            Destroy(impactPs.gameObject, 1f);
        }

        /// <summary>
        /// 播放礼物特效
        /// </summary>
        public void PlayGiftEffect(Color color, int particleCount = -1)
        {
            if (particleCount < 0) particleCount = _giftParticleCount;

            // 在屏幕中央上方播放
            Vector3 pos = new Vector3(_gridWidth * _cellSize * 0.5f, 15f * _cellSize, 0);

            var ps = CreateParticleSystem("GiftEffect");
            ps.transform.position = pos;

            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startLifetime = _giftParticleLifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.maxParticles = particleCount;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.5f;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, particleCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 45f;
            shape.radius = 1f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 0.7f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = gradient;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.5f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f)));

            ps.Play();
            _activeParticles.Add(ps);
            Destroy(ps.gameObject, _giftParticleLifetime + 0.5f);
        }

        /// <summary>
        /// 播放效果激活特效
        /// </summary>
        public void PlayEffectActivatedEffect(Color color)
        {
            // 在屏幕边缘闪烁
            Vector3 pos = new Vector3(_gridWidth * _cellSize * 0.5f, 10f * _cellSize, 0);

            var ps = CreateParticleSystem("EffectActivated");
            ps.transform.position = pos;

            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startLifetime = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            main.maxParticles = 30;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 5f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = gradient;

            ps.Play();
            _activeParticles.Add(ps);
            Destroy(ps.gameObject, 1.5f);
        }

        #endregion

        private ParticleSystem CreateParticleSystem(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_effectContainer);

            var ps = go.AddComponent<ParticleSystem>();
            
            // 设置渲染器
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = _particleMaterial;
            renderer.sortingOrder = 100;

            // 停止自动播放
            var main = ps.main;
            main.playOnAwake = false;

            return ps;
        }

        private void Update()
        {
            // 清理已完成的粒子系统
            _activeParticles.RemoveAll(ps => ps == null || !ps.IsAlive());
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            
            if (_particleTexture != null)
                Destroy(_particleTexture);
            if (_particleMaterial != null)
                Destroy(_particleMaterial);

            foreach (var ps in _activeParticles)
            {
                if (ps != null)
                    Destroy(ps.gameObject);
            }
            _activeParticles.Clear();
        }
    }
}
