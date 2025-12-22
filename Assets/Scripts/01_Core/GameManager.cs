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
    [Tooltip("当前在模式序列中的索引")]
    private int currentModeIndex = 0;

    [SerializeField]
    [Tooltip("训练模式的数量（从配置中自动检测）")]
    private int trainingModeCount = 0;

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
    /// 设置配置文件并重新初始化当前模式
    /// </summary>
    /// <param name="config">配置文件</param>
    /// <param name="trainingCount">训练模式数量（默认0表示无训练模式）</param>
    public void SetParameterConfig(SliderParameterConfig config, int trainingCount = 0)
    {
        parameterConfig = config;
        trainingModeCount = trainingCount;

        Debug.LogWarning($"[GameManager] Parameter config updated (trainingModeCount={trainingModeCount})");

        // 重新从配置中初始化当前模式
        InitializeModeFromSequence();
    }

    /// <summary>
    /// 判断当前是否处于训练模式阶段
    /// </summary>
    public bool IsInTrainingPhase()
    {
        return currentModeIndex < trainingModeCount;
    }

    /// <summary>
    /// 获取训练模式的数量
    /// </summary>
    public int GetTrainingModeCount()
    {
        return trainingModeCount;
    }

    /// <summary>
    /// 切换到下一个模式（根据配置文件中的模式顺序）
    /// </summary>
    /// <returns>切换是否成功（如果已经是最后一个模式则返回false）</returns>
    public bool SwitchToNextMode()
    {
        if (parameterConfig == null || parameterConfig.modeConfigs == null || parameterConfig.modeConfigs.Count == 0)
        {
            Debug.LogError("[GameManager] Cannot switch mode: parameter config is empty!");
            return false;
        }

        // 记录切换前的阶段
        bool wasInTrainingPhase = IsInTrainingPhase();
        int previousModeIndex = currentModeIndex;

        // 移动到下一个索引
        currentModeIndex++;

        // 如果超出范围，循环回到第一个模式
        if (currentModeIndex >= parameterConfig.modeConfigs.Count)
        {
            Debug.Log("[GameManager] Reached end of mode sequence, cycling back to first mode");
            currentModeIndex = 0;
        }

        // 检测是否从训练阶段切换到正式阶段
        bool isNowInTrainingPhase = IsInTrainingPhase();
        bool transitionedToFormalPhase = wasInTrainingPhase && !isNowInTrainingPhase;

        // 更新当前模式（从配置文件中读取）
        SliderParameterConfig.InteractionMode previousMode = currentMode;
        currentMode = parameterConfig.modeConfigs[currentModeIndex].mode;

        Debug.Log($"[GameManager] Mode switched: {previousMode} -> {currentMode} (index: {currentModeIndex}/{parameterConfig.modeConfigs.Count})");

        // 如果从训练阶段切换到正式阶段，重置动态绑定
        if (transitionedToFormalPhase)
        {
            Debug.LogWarning($"[GameManager] ========== TRANSITION: Training Phase -> Formal Phase ==========");
            Debug.LogWarning($"[GameManager] Resetting dynamic binding for formal phase start");

            // 查找 DynamicBindingManager 并重置绑定
            DynamicBindingManager bindingManager = FindObjectOfType<DynamicBindingManager>();
            if (bindingManager != null)
            {
                bindingManager.ResetBinding();
                Debug.LogWarning("[GameManager] Dynamic binding reset completed");
            }
            else
            {
                Debug.LogWarning("[GameManager] DynamicBindingManager not found, cannot reset binding");
            }
        }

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
    /// 获取模式序列的总长度（从配置文件中读取）
    /// </summary>
    public int GetModeSequenceLength()
    {
        return parameterConfig != null && parameterConfig.modeConfigs != null ? parameterConfig.modeConfigs.Count : 0;
    }

    /// <summary>
    /// 获取配置文件中的模式序列
    /// </summary>
    public SliderParameterConfig.InteractionMode[] GetModeSequence()
    {
        if (parameterConfig == null || parameterConfig.modeConfigs == null || parameterConfig.modeConfigs.Count == 0)
        {
            return new SliderParameterConfig.InteractionMode[0];
        }

        SliderParameterConfig.InteractionMode[] sequence = new SliderParameterConfig.InteractionMode[parameterConfig.modeConfigs.Count];
        for (int i = 0; i < parameterConfig.modeConfigs.Count; i++)
        {
            sequence[i] = parameterConfig.modeConfigs[i].mode;
        }
        return sequence;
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
    /// 根据配置文件中的模式序列初始化当前模式
    /// </summary>
    private void InitializeModeFromSequence()
    {
        if (parameterConfig == null || parameterConfig.modeConfigs == null || parameterConfig.modeConfigs.Count == 0)
        {
            Debug.LogWarning("[GameManager] Parameter config is empty! Using default mode: GestureInput");
            currentMode = SliderParameterConfig.InteractionMode.GestureInput;
            currentModeIndex = 0;
            return;
        }

        currentModeIndex = 0;
        currentMode = parameterConfig.modeConfigs[currentModeIndex].mode;
        Debug.LogWarning($"[GameManager] ========== MODE INITIALIZED ==========");
        Debug.LogWarning($"[GameManager] Current Mode: {currentMode}");
        Debug.LogWarning($"[GameManager] Mode Index: {currentModeIndex} of {parameterConfig.modeConfigs.Count}");
        Debug.LogWarning($"[GameManager] =========================================");
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}
