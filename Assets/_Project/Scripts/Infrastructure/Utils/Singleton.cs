using UnityEngine;

namespace BlockParty.Infrastructure.Utils
{
    /// <summary>
    /// MonoBehaviour单例基类
    /// 用于需要挂载到GameObject的管理器类
    /// </summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static readonly object _lock = new object();
        private static bool _applicationIsQuitting = false;

        public static T Instance
        {
            get
            {
                if (_applicationIsQuitting)
                {
                    Debug.LogWarning($"[MonoSingleton] Instance '{typeof(T)}' already destroyed on application quit.");
                    return null;
                }

                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = FindObjectOfType<T>();

                        if (_instance == null)
                        {
                            var singletonObject = new GameObject();
                            _instance = singletonObject.AddComponent<T>();
                            singletonObject.name = $"[{typeof(T).Name}]";
                            DontDestroyOnLoad(singletonObject);
                        }
                    }
                    return _instance;
                }
            }
        }

        /// <summary>
        /// 检查实例是否存在（不自动创建）
        /// </summary>
        public static bool HasInstance => _instance != null;

        protected virtual void Awake()
        {
            if (_instance == null)
            {
                _instance = this as T;
                DontDestroyOnLoad(gameObject);
                OnSingletonInit();
            }
            else if (_instance != this)
            {
                Debug.LogWarning($"[MonoSingleton] Duplicate instance of {typeof(T).Name} detected. Destroying...");
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 单例初始化时调用（子类可重写）
        /// </summary>
        protected virtual void OnSingletonInit() { }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        protected virtual void OnApplicationQuit()
        {
            _applicationIsQuitting = true;
        }
    }

    /// <summary>
    /// 普通单例基类
    /// 用于不需要MonoBehaviour的纯逻辑类
    /// </summary>
    public abstract class Singleton<T> where T : class, new()
    {
        private static T _instance;
        private static readonly object _lock = new object();

        public static T Instance
        {
            get
            {
                lock (_lock)
                {
                    return _instance ??= new T();
                }
            }
        }

        /// <summary>
        /// 检查实例是否存在
        /// </summary>
        public static bool HasInstance => _instance != null;

        /// <summary>
        /// 销毁单例实例
        /// </summary>
        public static void DestroyInstance()
        {
            lock (_lock)
            {
                if (_instance is System.IDisposable disposable)
                {
                    disposable.Dispose();
                }
                _instance = null;
            }
        }

        protected Singleton() { }
    }
}
