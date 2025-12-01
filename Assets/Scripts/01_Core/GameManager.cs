using UnityEngine;

/// <summary>
/// 游戏管理器单例：管理全局游戏状态
/// </summary>
public class GameManager : MonoBehaviour
{
    private static GameManager _instance;

    /// <summary>
    /// 单例实例
    /// </summary>
    public static GameManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<GameManager>();

                if (_instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    _instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                    Debug.Log("[GameManager] Instance created automatically");
                }
            }
            return _instance;
        }
    }

    [Header("Game State")]
    [SerializeField]
    [Tooltip("当前游戏模式")]
    private SliderParameterConfig.InteractionMode currentMode = SliderParameterConfig.InteractionMode.GestureInput;

    [Header("Configuration")]
    [SerializeField]
    [Tooltip("Slider参数配置文件")]
    private SliderParameterConfig parameterConfig;

    /// <summary>
    /// 获取当前游戏模式
    /// </summary>
    public SliderParameterConfig.InteractionMode GetCurrentMode()
    {
        return currentMode;
    }

    /// <summary>
    /// 设置当前游戏模式
    /// </summary>
    public void SetCurrentMode(SliderParameterConfig.InteractionMode newMode)
    {
        currentMode = newMode;
        Debug.Log($"[GameManager] Game mode changed to: {currentMode}");
    }

    /// <summary>
    /// 获取配置文件
    /// </summary>
    public SliderParameterConfig GetParameterConfig()
    {
        return parameterConfig;
    }

    /// <summary>
    /// 设置配置文件
    /// </summary>
    public void SetParameterConfig(SliderParameterConfig config)
    {
        parameterConfig = config;
        Debug.Log("[GameManager] Parameter config updated");
    }

    private void Awake()
    {
        // 确保只有一个实例
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log($"[GameManager] Initialized with mode: {currentMode}");
        }
        else if (_instance != this)
        {
            Debug.LogWarning("[GameManager] Duplicate instance detected, destroying this one");
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}
