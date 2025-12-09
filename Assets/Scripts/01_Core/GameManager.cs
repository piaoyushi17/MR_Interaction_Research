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

    [Header("Mode Sequence Configuration")]
    [SerializeField]
    [Tooltip("模式切换顺序（在编辑器中配置）")]
    private SliderParameterConfig.InteractionMode[] modeSequence = new SliderParameterConfig.InteractionMode[]
    {
        SliderParameterConfig.InteractionMode.GestureInput,
        SliderParameterConfig.InteractionMode.ControllerInput,
        SliderParameterConfig.InteractionMode.DynamicBindingInput
    };

    [SerializeField]
    [Tooltip("当前在模式序列中的索引")]
    private int currentModeIndex = 0;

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

    /// <summary>
    /// 切换到下一个模式（根据配置的模式顺序）
    /// </summary>
    /// <returns>切换是否成功（如果已经是最后一个模式则返回false）</returns>
    public bool SwitchToNextMode()
    {
        if (modeSequence == null || modeSequence.Length == 0)
        {
            Debug.LogError("[GameManager] Cannot switch mode: mode sequence is empty!");
            return false;
        }

        // 移动到下一个索引
        currentModeIndex++;

        // 如果超出范围，循环回到第一个模式
        if (currentModeIndex >= modeSequence.Length)
        {
            Debug.Log("[GameManager] Reached end of mode sequence, cycling back to first mode");
            currentModeIndex = 0;
        }

        // 更新当前模式
        SliderParameterConfig.InteractionMode previousMode = currentMode;
        currentMode = modeSequence[currentModeIndex];

        Debug.Log($"[GameManager] Mode switched: {previousMode} -> {currentMode} (index: {currentModeIndex}/{modeSequence.Length})");
        return true;
    }

    /// <summary>
    /// 获取当前模式在序列中的索引
    /// </summary>
    public int GetCurrentModeIndex()
    {
        return currentModeIndex;
    }

    /// <summary>
    /// 获取模式序列的总长度
    /// </summary>
    public int GetModeSequenceLength()
    {
        return modeSequence != null ? modeSequence.Length : 0;
    }

    private void Awake()
    {
        // 确保只有一个实例
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // 根据模式序列初始化当前模式
            InitializeModeFromSequence();

            Debug.Log($"[GameManager] Initialized with mode: {currentMode}, mode index: {currentModeIndex}");
        }
        else if (_instance != this)
        {
            Debug.LogWarning("[GameManager] Duplicate instance detected, destroying this one");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 根据模式序列初始化当前模式
    /// </summary>
    private void InitializeModeFromSequence()
    {
        if (modeSequence == null || modeSequence.Length == 0)
        {
            Debug.LogWarning("[GameManager] Mode sequence is empty! Using default mode: GestureInput");
            currentMode = SliderParameterConfig.InteractionMode.GestureInput;
            currentModeIndex = 0;
            return;
        }

        currentModeIndex = 0;
        currentMode = modeSequence[currentModeIndex];
        Debug.Log($"[GameManager] Mode initialized from sequence: {currentMode}");
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}
