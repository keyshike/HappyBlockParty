using UnityEngine;
using System.Collections;
using BlockParty.Core.Models.Block;

namespace BlockParty.Core.Animations
{
    /// <summary>
    /// 扔方块动画控制器
    /// 控制从玩家头像位置到棋盘目标位置的飞行动画
    /// </summary>
    public class ThrowAnimation
    {
        /// <summary>
        /// 扔方块动画参数
        /// </summary>
        public struct ThrowParams
        {
            public Vector3 StartPosition;    // 起始位置（玩家头像）
            public Vector3 EndPosition;      // 结束位置（棋盘目标）
            public float Duration;           // 飞行时间（秒）
            public System.Action<BlockInstance> OnComplete; // 完成回调
        }
        
        private readonly Transform _container;
        private readonly GameObject _blockPrefab;
        
        public ThrowAnimation(Transform container, GameObject blockPrefab)
        {
            _container = container;
            _blockPrefab = blockPrefab;
        }
        
        /// <summary>
        /// 播放扔方块动画
        /// </summary>
        public void Play(ThrowParams parms, BlockInstance blockTemplate)
        {
            if (_blockPrefab == null)
            {
                Debug.LogError("[ThrowAnimation] Block prefab not assigned!");
                parms.OnComplete?.Invoke(null);
                return;
            }
            
            // 创建飞行中的方块
            var flyingBlockObj = Object.Instantiate(_blockPrefab, parms.StartPosition, Quaternion.identity, _container);
            var flyingBlock = flyingBlockObj.AddComponent<FlyingBlockView>();
            flyingBlock.Initialize(blockTemplate);
            
            // 通过 FlyingBlockView 上的 MonoBehaviour 启动协程
            flyingBlock.StartCoroutine(FlyCoroutine(flyingBlockObj, parms, blockTemplate));
        }
        
        private IEnumerator FlyCoroutine(GameObject flyingBlockObj, ThrowParams parms, BlockInstance blockTemplate)
        {
            float elapsed = 0f;
            Vector3 start = parms.StartPosition;
            Vector3 end = parms.EndPosition;
            
            while (elapsed < parms.Duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / parms.Duration);
                
                // 线性插值 X/Z，抛物线 Y
                float x = Mathf.Lerp(start.x, end.x, t);
                float z = Mathf.Lerp(start.z, end.z, t);
                
                // 抛物线：在中点达到最高点
                float baseY = Mathf.Lerp(start.y, end.y, t);
                float arc = 2f * (1f - t) * t; // 0→1→0 的抛物线
                float y = baseY + arc * 3f; // 3 单位高度的弧线
                
                flyingBlockObj.transform.position = new Vector3(x, y, z);
                yield return null;
            }
            
            // 动画结束，销毁飞行方块，回调生成真实方块
            Object.Destroy(flyingBlockObj);
            parms.OnComplete?.Invoke(blockTemplate);
        }
        
        /// <summary>
        /// 预设：标准抛物线扔方块
        /// </summary>
        public static ThrowParams CreateParabolicThrow(Vector3 start, Vector3 end, float duration = 0.5f)
        {
            return new ThrowParams
            {
                StartPosition = start,
                EndPosition = end,
                Duration = duration
            };
        }
        
        /// <summary>
        /// 预设：直线快速扔方块
        /// </summary>
        public static ThrowParams CreateLinearThrow(Vector3 start, Vector3 end, float duration = 0.3f)
        {
            return new ThrowParams
            {
                StartPosition = start,
                EndPosition = end,
                Duration = duration
            };
        }
    }
    
    /// <summary>
    /// 飞行中方块视图（临时显示用）
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class FlyingBlockView : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private float _rotationSpeed = 720f; // 每秒旋转度数
        
        public void Initialize(BlockInstance template)
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
                _renderer = gameObject.AddComponent<SpriteRenderer>();
            
            // 设置颜色和精灵（简化处理）
            _renderer.color = template.Color;
            _renderer.sprite = CreateSimpleSprite();
        }
        
        private void Update()
        {
            // 旋转动画增加动感
            transform.Rotate(0, 0, _rotationSpeed * Time.deltaTime);
        }
        
        private Sprite CreateSimpleSprite()
        {
            var texture = new Texture2D(32, 32);
            var colors = new Color[32 * 32];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
        }
    }
}
