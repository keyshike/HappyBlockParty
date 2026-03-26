using UnityEngine;

namespace BlockParty.Core.Views
{
    /// <summary>
    /// 深空星云风格背景设置
    /// 创建全屏背景 Quad 并应用 CyberpunkBackground Shader
    /// </summary>
    public class CyberpunkBackgroundSetup : MonoBehaviour
    {
        [Header("Base Colors")]
        [SerializeField] private Color _topColor = new Color(0.08f, 0.04f, 0.18f, 1f);
        [SerializeField] private Color _midColor = new Color(0.04f, 0.06f, 0.15f, 1f);
        [SerializeField] private Color _bottomColor = new Color(0.02f, 0.03f, 0.08f, 1f);

        [Header("Nebula")]
        [SerializeField] private Color _nebulaColor1 = new Color(0.15f, 0.08f, 0.25f, 1f);
        [SerializeField] private Color _nebulaColor2 = new Color(0.05f, 0.12f, 0.22f, 1f);
        [SerializeField] private float _nebulaIntensity = 0.4f;
        [SerializeField] private float _nebulaScale = 2f;
        [SerializeField] private float _nebulaSpeed = 0.02f;

        [Header("Grid")]
        [SerializeField] private Color _gridColor = new Color(0.2f, 0.6f, 0.8f, 0f); // 默认关闭
        [SerializeField] private float _gridSize = 1f;
        [SerializeField] private float _gridThickness = 0.015f;
        [SerializeField] private float _gridFadeStart = 0.2f;
        [SerializeField] private float _gridFadeEnd = 0.8f;

        [Header("Stars")]
        [SerializeField] private float _starDensity = 150f;
        [SerializeField] private float _starBrightness = 1f;
        [SerializeField] private float _starTwinkleSpeed = 2f;

        [Header("Vignette")]
        [SerializeField] private float _vignetteIntensity = 0.4f;
        [SerializeField] private float _vignetteSmooth = 0.8f;

        private GameObject _backgroundQuad;
        private Material _backgroundMaterial;

        // Shader property IDs
        private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
        private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
        private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
        private static readonly int NebulaColor1Id = Shader.PropertyToID("_NebulaColor1");
        private static readonly int NebulaColor2Id = Shader.PropertyToID("_NebulaColor2");
        private static readonly int NebulaIntensityId = Shader.PropertyToID("_NebulaIntensity");
        private static readonly int NebulaScaleId = Shader.PropertyToID("_NebulaScale");
        private static readonly int NebulaSpeedId = Shader.PropertyToID("_NebulaSpeed");
        private static readonly int GridColorId = Shader.PropertyToID("_GridColor");
        private static readonly int GridSizeId = Shader.PropertyToID("_GridSize");
        private static readonly int GridThicknessId = Shader.PropertyToID("_GridThickness");
        private static readonly int GridFadeStartId = Shader.PropertyToID("_GridFadeStart");
        private static readonly int GridFadeEndId = Shader.PropertyToID("_GridFadeEnd");
        private static readonly int StarDensityId = Shader.PropertyToID("_StarDensity");
        private static readonly int StarBrightnessId = Shader.PropertyToID("_StarBrightness");
        private static readonly int StarTwinkleSpeedId = Shader.PropertyToID("_StarTwinkleSpeed");
        private static readonly int VignetteIntensityId = Shader.PropertyToID("_VignetteIntensity");
        private static readonly int VignetteSmoothId = Shader.PropertyToID("_VignetteSmooth");

        /// <summary>
        /// 初始化背景
        /// </summary>
        public void Initialize()
        {
            CreateBackground();
        }

        /// <summary>
        /// 使用指定相机初始化背景
        /// </summary>
        public void Initialize(Camera targetCamera)
        {
            CreateBackground(targetCamera);
        }

        private void CreateBackground(Camera cam = null)
        {
            if (cam == null)
                cam = Camera.main;

            if (cam == null)
            {
                Debug.LogWarning("[CyberpunkBackground] No camera found");
                return;
            }

            // Load shader
            var shader = Shader.Find("BlockParty/CyberpunkBackground");
            if (shader == null)
            {
                Debug.LogError("[CyberpunkBackground] Shader not found: BlockParty/CyberpunkBackground");
                return;
            }

            // Create material
            _backgroundMaterial = new Material(shader);
            UpdateMaterialProperties();

            // Create background quad
            _backgroundQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _backgroundQuad.name = "DeepSpaceBackground";
            _backgroundQuad.transform.SetParent(transform);

            // Remove collider
            var collider = _backgroundQuad.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            // Position behind everything visible
            float depth = cam.farClipPlane - 1f;
            
            if (cam.orthographic)
            {
                float height = cam.orthographicSize * 2f;
                float width = height * cam.aspect;
                
                _backgroundQuad.transform.position = cam.transform.position + cam.transform.forward * depth;
                _backgroundQuad.transform.rotation = cam.transform.rotation;
                _backgroundQuad.transform.localScale = new Vector3(width * 1.5f, height * 1.5f, 1f);
            }
            else
            {
                float height = 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                float width = height * cam.aspect;
                
                _backgroundQuad.transform.position = cam.transform.position + cam.transform.forward * depth;
                _backgroundQuad.transform.rotation = cam.transform.rotation;
                _backgroundQuad.transform.localScale = new Vector3(width * 1.2f, height * 1.2f, 1f);
            }

            // Apply material
            var renderer = _backgroundQuad.GetComponent<MeshRenderer>();
            renderer.material = _backgroundMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            
            Debug.Log("[CyberpunkBackground] Deep space background initialized");
        }

        private void UpdateMaterialProperties()
        {
            if (_backgroundMaterial == null) return;

            _backgroundMaterial.SetColor(TopColorId, _topColor);
            _backgroundMaterial.SetColor(MidColorId, _midColor);
            _backgroundMaterial.SetColor(BottomColorId, _bottomColor);
            _backgroundMaterial.SetColor(NebulaColor1Id, _nebulaColor1);
            _backgroundMaterial.SetColor(NebulaColor2Id, _nebulaColor2);
            _backgroundMaterial.SetFloat(NebulaIntensityId, _nebulaIntensity);
            _backgroundMaterial.SetFloat(NebulaScaleId, _nebulaScale);
            _backgroundMaterial.SetFloat(NebulaSpeedId, _nebulaSpeed);
            _backgroundMaterial.SetColor(GridColorId, _gridColor);
            _backgroundMaterial.SetFloat(GridSizeId, _gridSize);
            _backgroundMaterial.SetFloat(GridThicknessId, _gridThickness);
            _backgroundMaterial.SetFloat(GridFadeStartId, _gridFadeStart);
            _backgroundMaterial.SetFloat(GridFadeEndId, _gridFadeEnd);
            _backgroundMaterial.SetFloat(StarDensityId, _starDensity);
            _backgroundMaterial.SetFloat(StarBrightnessId, _starBrightness);
            _backgroundMaterial.SetFloat(StarTwinkleSpeedId, _starTwinkleSpeed);
            _backgroundMaterial.SetFloat(VignetteIntensityId, _vignetteIntensity);
            _backgroundMaterial.SetFloat(VignetteSmoothId, _vignetteSmooth);
        }

        /// <summary>
        /// 设置星云强度（运行时调整）
        /// </summary>
        public void SetNebulaIntensity(float intensity)
        {
            _nebulaIntensity = intensity;
            if (_backgroundMaterial != null)
                _backgroundMaterial.SetFloat(NebulaIntensityId, intensity);
        }

        /// <summary>
        /// 设置星星亮度
        /// </summary>
        public void SetStarBrightness(float brightness)
        {
            _starBrightness = brightness;
            if (_backgroundMaterial != null)
                _backgroundMaterial.SetFloat(StarBrightnessId, brightness);
        }

        /// <summary>
        /// 设置网格可见度
        /// </summary>
        public void SetGridVisibility(float alpha)
        {
            _gridColor.a = alpha;
            if (_backgroundMaterial != null)
                _backgroundMaterial.SetColor(GridColorId, _gridColor);
        }

        private void OnDestroy()
        {
            if (_backgroundMaterial != null)
                Destroy(_backgroundMaterial);
            if (_backgroundQuad != null)
                Destroy(_backgroundQuad);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            UpdateMaterialProperties();
        }
#endif
    }
}
