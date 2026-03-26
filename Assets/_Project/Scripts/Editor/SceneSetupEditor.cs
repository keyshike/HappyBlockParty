using UnityEngine;
using UnityEditor;
using BlockParty.Configuration;

namespace BlockParty.Editor
{
    /// <summary>
    /// 场景搭建编辑器工具
    /// 提供一键创建游戏场景结构的功能
    /// </summary>
    public class SceneSetupEditor : EditorWindow
    {
        [MenuItem("BlockParty/Scene Setup Tool")]
        public static void ShowWindow()
        {
            GetWindow<SceneSetupEditor>("Scene Setup");
        }

        private void OnGUI()
        {
            GUILayout.Label("Block Party Scene Setup", EditorStyles.boldLabel);
            GUILayout.Space(10);

            if (GUILayout.Button("Create Game Scene Structure", GUILayout.Height(40)))
            {
                CreateGameSceneStructure();
            }

            GUILayout.Space(5);

            if (GUILayout.Button("Create Main Menu Scene Structure", GUILayout.Height(30)))
            {
                CreateMainMenuSceneStructure();
            }

            GUILayout.Space(20);
            GUILayout.Label("Individual Components", EditorStyles.boldLabel);

            if (GUILayout.Button("Create Grid Container"))
            {
                CreateGridContainer();
            }

            if (GUILayout.Button("Create Camera"))
            {
                CreateGameCamera();
            }

            if (GUILayout.Button("Create Canvas (UI)"))
            {
                CreateUICanvas();
            }

            if (GUILayout.Button("Create Game Manager"))
            {
                CreateGameManager();
            }
        }

        /// <summary>
        /// 创建完整的游戏场景结构
        /// </summary>
        [MenuItem("BlockParty/Create Game Scene Structure")]
        public static void CreateGameSceneStructure()
        {
            // 创建根节点
            var gameRoot = CreateOrGetGameObject("--- GAME ---", null);
            
            // 游戏管理器
            var managers = CreateOrGetGameObject("Managers", gameRoot.transform);
            CreateGameManager(managers.transform);
            
            // 游戏世界
            var world = CreateOrGetGameObject("World", gameRoot.transform);
            CreateGameCamera(world.transform);
            CreateGridContainer(world.transform);
            var blocksContainer = CreateOrGetGameObject("Blocks", world.transform);
            var effectsContainer = CreateOrGetGameObject("Effects", world.transform);
            
            // UI
            var uiRoot = CreateOrGetGameObject("--- UI ---", null);
            CreateUICanvas(uiRoot.transform);

            Debug.Log("[SceneSetup] Game scene structure created successfully!");
            
            // 选中根节点
            Selection.activeGameObject = gameRoot;
        }

        /// <summary>
        /// 创建主菜单场景结构
        /// </summary>
        public static void CreateMainMenuSceneStructure()
        {
            var menuRoot = CreateOrGetGameObject("--- MAIN MENU ---", null);
            
            // 摄像机
            var cameraObj = CreateOrGetGameObject("Main Camera", menuRoot.transform);
            var camera = cameraObj.GetComponent<Camera>();
            if (camera == null)
            {
                camera = cameraObj.AddComponent<Camera>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.backgroundColor = new Color(0.1f, 0.1f, 0.2f);
            cameraObj.tag = "MainCamera";
            
            // UI Canvas
            var uiRoot = CreateOrGetGameObject("--- UI ---", null);
            var canvas = CreateUICanvas(uiRoot.transform);
            
            // 创建菜单UI结构
            var menuPanel = CreateOrGetGameObject("MenuPanel", canvas.transform);
            var logoObj = CreateOrGetGameObject("Logo", menuPanel.transform);
            var startButton = CreateOrGetGameObject("StartButton", menuPanel.transform);
            var settingsButton = CreateOrGetGameObject("SettingsButton", menuPanel.transform);
            var leaderboardButton = CreateOrGetGameObject("LeaderboardButton", menuPanel.transform);

            Debug.Log("[SceneSetup] Main menu scene structure created successfully!");
            
            Selection.activeGameObject = menuRoot;
        }

        /// <summary>
        /// 创建游戏摄像机
        /// </summary>
        public static GameObject CreateGameCamera(Transform parent = null)
        {
            var cameraObj = CreateOrGetGameObject("Main Camera", parent);
            
            var camera = cameraObj.GetComponent<Camera>();
            if (camera == null)
            {
                camera = cameraObj.AddComponent<Camera>();
            }
            
            // 配置摄像机
            camera.orthographic = true;
            camera.orthographicSize = 10; // 根据可视行数调整
            camera.backgroundColor = new Color(0.05f, 0.05f, 0.1f); // 深色背景
            camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObj.transform.position = new Vector3(5, 15, -10);
            cameraObj.tag = "MainCamera";

            Debug.Log("[SceneSetup] Game camera created.");
            return cameraObj;
        }

        /// <summary>
        /// 创建网格容器
        /// </summary>
        public static GameObject CreateGridContainer(Transform parent = null)
        {
            var gridContainer = CreateOrGetGameObject("GridContainer", parent);
            gridContainer.transform.position = Vector3.zero;
            
            // 创建网格背景
            var gridBackground = CreateOrGetGameObject("GridBackground", gridContainer.transform);
            var spriteRenderer = gridBackground.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gridBackground.AddComponent<SpriteRenderer>();
            }
            spriteRenderer.color = new Color(0.1f, 0.1f, 0.15f, 0.5f);
            spriteRenderer.sortingOrder = -10;
            
            // 网格线容器
            var gridLines = CreateOrGetGameObject("GridLines", gridContainer.transform);

            Debug.Log("[SceneSetup] Grid container created.");
            return gridContainer;
        }

        /// <summary>
        /// 创建UI Canvas
        /// </summary>
        public static GameObject CreateUICanvas(Transform parent = null)
        {
            var canvasObj = CreateOrGetGameObject("Canvas", parent);
            
            var canvas = canvasObj.GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = canvasObj.AddComponent<Canvas>();
            }
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            // Canvas Scaler
            var scaler = canvasObj.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            }
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Graphic Raycaster
            if (canvasObj.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            // 创建UI结构
            var hudPanel = CreateOrGetGameObject("HUD", canvasObj.transform);
            CreateOrGetGameObject("ScoreText", hudPanel.transform);
            CreateOrGetGameObject("HeightMeter", hudPanel.transform);
            CreateOrGetGameObject("FocusQueue", hudPanel.transform);
            
            var interactionPanel = CreateOrGetGameObject("InteractionPanel", canvasObj.transform);
            CreateOrGetGameObject("FactionDisplay", interactionPanel.transform);
            CreateOrGetGameObject("MessageScroll", interactionPanel.transform);
            CreateOrGetGameObject("EffectStatus", interactionPanel.transform);
            
            var pauseMenu = CreateOrGetGameObject("PauseMenu", canvasObj.transform);
            pauseMenu.SetActive(false);
            
            var gameOverPanel = CreateOrGetGameObject("GameOverPanel", canvasObj.transform);
            gameOverPanel.SetActive(false);

            Debug.Log("[SceneSetup] UI Canvas created.");
            return canvasObj;
        }

        /// <summary>
        /// 创建游戏管理器
        /// </summary>
        public static GameObject CreateGameManager(Transform parent = null)
        {
            var managerObj = CreateOrGetGameObject("GameManager", parent);
            
            // 这里可以添加GameManager组件
            // 由于GameManager脚本还未创建，先创建空对象占位
            
            // 创建子管理器占位
            CreateOrGetGameObject("AudioManager", managerObj.transform);
            CreateOrGetGameObject("InputManager", managerObj.transform);
            CreateOrGetGameObject("InteractionManager", managerObj.transform);

            Debug.Log("[SceneSetup] Game manager created.");
            return managerObj;
        }

        /// <summary>
        /// 创建或获取已存在的GameObject
        /// </summary>
        private static GameObject CreateOrGetGameObject(string name, Transform parent)
        {
            Transform existing = null;
            
            if (parent != null)
            {
                existing = parent.Find(name);
            }
            else
            {
                var obj = GameObject.Find(name);
                if (obj != null && obj.transform.parent == null)
                {
                    existing = obj.transform;
                }
            }

            if (existing != null)
            {
                return existing.gameObject;
            }

            var newObj = new GameObject(name);
            if (parent != null)
            {
                newObj.transform.SetParent(parent);
            }
            newObj.transform.localPosition = Vector3.zero;
            newObj.transform.localRotation = Quaternion.identity;
            newObj.transform.localScale = Vector3.one;

            Undo.RegisterCreatedObjectUndo(newObj, $"Create {name}");
            
            return newObj;
        }
    }
}
