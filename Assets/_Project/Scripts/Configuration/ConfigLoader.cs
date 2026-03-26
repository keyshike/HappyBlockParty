using UnityEngine;

namespace BlockParty.Configuration
{
    /// <summary>
    /// 配置加载器
    /// 负责从Resources加载配置文件
    /// </summary>
    public static class ConfigLoader
    {
        private const string CONFIG_PATH = "Configs/GameConfig";
        private static GameConfig _cachedConfig;

        /// <summary>
        /// 加载游戏配置
        /// </summary>
        public static GameConfig LoadGameConfig(bool forceReload = false)
        {
            if (_cachedConfig != null && !forceReload)
            {
                return _cachedConfig;
            }

            var textAsset = Resources.Load<TextAsset>(CONFIG_PATH);
            if (textAsset == null)
            {
                Debug.LogWarning($"[ConfigLoader] Config file not found at Resources/{CONFIG_PATH}, using default config.");
                _cachedConfig = GameConfig.GetDefault();
                return _cachedConfig;
            }

            _cachedConfig = GameConfig.LoadFromJson(textAsset.text);
            Debug.Log("[ConfigLoader] Game config loaded successfully.");
            return _cachedConfig;
        }

        /// <summary>
        /// 获取缓存的配置（如果未加载则先加载）
        /// </summary>
        public static GameConfig Config => _cachedConfig ?? LoadGameConfig();

        /// <summary>
        /// 清除缓存
        /// </summary>
        public static void ClearCache()
        {
            _cachedConfig = null;
        }

        /// <summary>
        /// 从JSON字符串加载配置（用于热更新）
        /// </summary>
        public static void LoadFromRemoteJson(string json)
        {
            _cachedConfig = GameConfig.LoadFromJson(json);
            Debug.Log("[ConfigLoader] Config updated from remote JSON.");
        }
    }
}
