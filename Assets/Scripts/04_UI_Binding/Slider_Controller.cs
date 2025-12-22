using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Slider))]
public class Slider_Controller : MonoBehaviour
{
    private Slider _slider;

    private Slider_Light_Channel _sliderLightChannel;
    public Slider_Light_Channel sliderLightChannel
    {
        get => _sliderLightChannel;
        set
        {
            _sliderLightChannel = value;
            Debug.Log($"[Slider_Controller] Channel set for {gameObject.name}");
        }
    }

    // 参数类型（通过LightHandlerManager动态设置）
    public Slider_Light_Channel.LightParameterType parameterType;

    // Handler 序号（通过LightHandlerManager动态设置）
    public int handlerIndex = -1;

    // 配置文件和模式（通过LightHandlerManager动态注入，不需要在Inspector中配置）
    private SliderParameterConfig config;
    private SliderParameterConfig.InteractionMode currentMode = SliderParameterConfig.InteractionMode.Training;

    // 参数值（从config加载，不需要手动配置）
    private float optimalValue = 0.5f;
    private float rangeValue = 0.1f;

    [Header("Label Reference")]
    [SerializeField] private TextMeshProUGUI targetLabel;

    [Header("Validation Colors")]
    [Tooltip("是否启用 label 颜色变化（关闭则保持初始颜色）")]
    [SerializeField] private bool enableLabelColorChange = true;
    [SerializeField] private Color initialColor = Color.white;
    [SerializeField] private Color inRangeColor = Color.green;
    [SerializeField] private Color outOfRangeColor = Color.red;

    [Header("Event Channels")]
    [SerializeField] private StageFlashEventChannel stageFlashEventChannel;
    [SerializeField] private SliderDataEventChannel sliderDataEventChannel;

    [Header("Audio")]
    [SerializeField] [Range(0f, 0.1f)] private float soundThreshold = 0.01f; // slider变化多少才播放音效
    [SerializeField] [Range(0f, 0.5f)] private float minTimeBetweenSounds = 0.1f; // 两次音效之间的最小时间间隔（秒）
    private float lastSoundValue = -1f; // 上次播放音效时的slider值
    private float lastSoundTime = -1f; // 上次播放音效的时间

    // 标记是否已经第一次进入有效范围
    private bool hasEnteredRangeOnce = false;

    // 记录上一次的label颜色状态（用于检测颜色变化）
    private enum LabelColorState { Initial, InRange, OutOfRange }
    private LabelColorState _lastColorState = LabelColorState.Initial;

    [Header("Slider Background Control")]
    [Tooltip("在 GestureInput 和 ControllerInput 模式下，根据用户调节的 slider 自动切换 sliderBg 的显示")]
    [SerializeField] private bool enableSliderBgSwitching = true;

    // SliderBg 引用（运行时自动查找）
    private GameObject sliderBg0;
    private GameObject sliderBg1;
    private bool hasFoundSliderBgs = false;




    private void SendSliderValueChanged(float value)
    {
        sliderLightChannel.SendChannelMessage(parameterType, value);
        UpdateLabelColor(value);

        // 记录数据到 CSV
        LogSliderData(value);

        // 播放音效
        PlayTikSound(value);

        // 在 GestureInput 和 ControllerInput 模式下，切换 sliderBg 显示
        SwitchSliderBgIfNeeded();
    }

    private void PlayTikSound(float currentValue)
    {
        float currentTime = Time.time;

        // 检查两个条件：
        // 1. 数值变化是否超过阈值
        // 2. 时间间隔是否足够（防止快速拖动时音效太刺耳）
        bool valueChanged = (lastSoundValue < 0f || Mathf.Abs(currentValue - lastSoundValue) >= soundThreshold);
        bool enoughTimePassed = (lastSoundTime < 0f || (currentTime - lastSoundTime) >= minTimeBetweenSounds);

        if (valueChanged && enoughTimePassed)
        {
            AudioManager.Instance.PlaySliderTik();
            lastSoundValue = currentValue;
            lastSoundTime = currentTime;
        }
    }

    private void LogSliderData(float value)
    {
        // 计算是否在有效范围内
        float lowerBound = Mathf.Clamp01(optimalValue - rangeValue);
        float upperBound = Mathf.Clamp01(optimalValue + rangeValue);
        bool isInRange = value >= lowerBound && value <= upperBound;

        // 获取当前输入模式
        string inputMode = GameManager.Instance.GetCurrentMode().ToString();

        // 通过事件通道广播数据变化
        if (sliderDataEventChannel != null)
        {
            sliderDataEventChannel.BroadcastSliderData(
                frameNumber: Time.frameCount,
                sliderValue: value,
                sliderType: parameterType.ToString(),
                inputMode: inputMode,
                handlerIndex: handlerIndex,
                optimalValue: optimalValue,
                rangeValue: rangeValue,
                isInRange: isInRange
            );
        }
    }

    private void UpdateLabelColor(float value)
    {
        if (targetLabel == null) return;

        float lowerBound = Mathf.Clamp01(optimalValue - rangeValue);
        float upperBound = Mathf.Clamp01(optimalValue + rangeValue);

        bool isInRange = value >= lowerBound && value <= upperBound;

        // 如果第一次进入有效范围，标记已进入
        if (isInRange && !hasEnteredRangeOnce)
        {
            hasEnteredRangeOnce = true;
            Debug.Log($"[Slider_Controller] {gameObject.name} entered valid range for the first time");
        }

        // 确定新的颜色状态
        LabelColorState newColorState;
        if (!hasEnteredRangeOnce)
        {
            newColorState = LabelColorState.Initial;
        }
        else
        {
            if (isInRange)
            {
                newColorState = LabelColorState.InRange;
            }
            else
            {
                newColorState = LabelColorState.OutOfRange;
            }
        }

        // 只有启用了颜色变化时才修改 label 颜色
        if (enableLabelColorChange)
        {
            // 根据状态设置颜色
            if (newColorState == LabelColorState.Initial)
            {
                targetLabel.color = initialColor;
            }
            else if (newColorState == LabelColorState.InRange)
            {
                targetLabel.color = inRangeColor;
            }
            else if (newColorState == LabelColorState.OutOfRange)
            {
                targetLabel.color = outOfRangeColor;
            }
        }
        else
        {
            // 如果禁用了颜色变化，始终保持初始颜色
            targetLabel.color = initialColor;
        }

        // 检测颜色状态变化，广播闪光事件（不管是否启用颜色变化，闪光事件都应该触发）
        if (newColorState != _lastColorState && stageFlashEventChannel != null)
        {
            if (newColorState == LabelColorState.InRange)
            {
                // 变为绿色，广播绿色闪光事件
                stageFlashEventChannel.BroadcastFlashColor(StageFlashEventChannel.FlashColorType.Correct);
                Debug.Log($"[Slider_Controller] {gameObject.name} broadcast correct (green) flash event");
            }
            else if (newColorState == LabelColorState.OutOfRange)
            {
                // 变为红色，广播红色闪光事件
                stageFlashEventChannel.BroadcastFlashColor(StageFlashEventChannel.FlashColorType.Fault);
                Debug.Log($"[Slider_Controller] {gameObject.name} broadcast fault (red) flash event");
            }
        }

        // 更新状态
        _lastColorState = newColorState;
    }



    private void Awake()
    {
        _slider = GetComponent<Slider>();
        if (_slider != null)
        {
            _slider.onValueChanged.AddListener(SendSliderValueChanged);
        }
    }

    private void Start()
    {
        // 从配置文件加载参数
        LoadParametersFromConfig();

        // 设置初始白色
        if (targetLabel != null)
        {
            targetLabel.color = initialColor;
            Debug.Log($"[Slider_Controller] {gameObject.name} label initialized to white color");
        }
    }

    /// <summary>
    /// 从配置文件加载当前模式下的参数
    /// </summary>
    public void LoadParametersFromConfig()
    {
        if (config == null)
        {
            Debug.LogWarning($"[Slider_Controller] No config assigned for {gameObject.name}, using default values");
            return;
        }

        if (handlerIndex < 0)
        {
            Debug.LogWarning($"[Slider_Controller] Handler index not set for {gameObject.name}, using default values");
            return;
        }

        // 获取当前模式索引（用于正确区分训练/正式阶段）
        int currentModeIndex = GameManager.Instance != null ? GameManager.Instance.GetCurrentModeIndex() : -1;

        SliderParameterConfig.ParameterSettings settings = null;

        // 优先使用 modeIndex 查找（避免训练/正式模式冲突）
        if (currentModeIndex >= 0)
        {
            settings = config.GetParameterSettingsByIndex(currentModeIndex, handlerIndex, parameterType);
        }
        // 降级方案：使用 mode 名称查找（兼容旧代码）
        else
        {
            Debug.LogWarning($"[Slider_Controller] Cannot get modeIndex, falling back to mode-based lookup");
            settings = config.GetParameterSettings(currentMode, handlerIndex, parameterType);
        }

        if (settings != null)
        {
            optimalValue = settings.optimalValue;
            rangeValue = settings.rangeValue;

            // 显示当前是训练阶段还是正式阶段
            bool isTraining = GameManager.Instance != null && GameManager.Instance.IsInTrainingPhase();
            int totalModes = GameManager.Instance != null ? GameManager.Instance.GetModeSequenceLength() : 0;
            string phaseInfo = isTraining ? "[TRAINING PHASE]" : "[FORMAL PHASE]";

            Debug.Log($"[Slider_Controller] {phaseInfo} Loaded config for {gameObject.name}: Type={parameterType}, Mode={currentMode}, Handler={handlerIndex}, ModeIndex={currentModeIndex}/{totalModes}, Optimal={optimalValue}, Range={rangeValue}");
        }
    }

    /// <summary>
    /// 切换模式并重新加载配置
    /// </summary>
    public void SetMode(SliderParameterConfig.InteractionMode newMode)
    {
        currentMode = newMode;
        Debug.Log($"[Slider_Controller] Mode changed to {newMode} for {gameObject.name}");
        LoadParametersFromConfig();
    }

    /// <summary>
    /// 初始化 Slider 配置和事件通道（用于运行时动态创建的 Slider）
    /// </summary>
    public void Initialize(
        SliderParameterConfig paramConfig,
        SliderParameterConfig.InteractionMode mode,
        StageFlashEventChannel stageFlashChannel,
        SliderDataEventChannel sliderDataChannel)
    {
        config = paramConfig;
        currentMode = mode;
        stageFlashEventChannel = stageFlashChannel;
        sliderDataEventChannel = sliderDataChannel;

        // 加载配置参数
        LoadParametersFromConfig();

        Debug.Log($"[Slider_Controller] Initialized {gameObject.name} with config and event channels");
    }

    private void OnDestroy()
    {
        if (_slider != null)
        {
            _slider.onValueChanged.RemoveListener(SendSliderValueChanged);
        }
    }

    /// <summary>
    /// 查找 slider panel 中的 slider_bg0 和 slider_bg1
    /// </summary>
    private void FindSliderBackgrounds()
    {
        if (hasFoundSliderBgs)
        {
            return;
        }

        // 向上查找，找到包含 "Slider_Container" 的父对象
        Transform currentParent = transform.parent;
        Transform panelRoot = null;

        // 最多向上查找 5 层
        for (int i = 0; i < 5; i++)
        {
            if (currentParent == null)
            {
                break;
            }

            // 查找是否有兄弟节点包含 "Slider_Container"
            if (currentParent.Find("Slider_Container_0") != null || currentParent.Find("Slider_Container_1") != null)
            {
                panelRoot = currentParent;
                break;
            }

            currentParent = currentParent.parent;
        }

        if (panelRoot == null)
        {
            Debug.LogWarning($"[Slider_Controller] Could not find panel root for {gameObject.name}");
            return;
        }

        // 查找 Slider_Container_0 和 Slider_Container_1
        Transform container0 = panelRoot.Find("Slider_Container_0");
        Transform container1 = panelRoot.Find("Slider_Container_1");

        if (container0 != null)
        {
            Transform bg0Transform = container0.Find("slider_bg");
            if (bg0Transform != null)
            {
                sliderBg0 = bg0Transform.gameObject;
            }
        }

        if (container1 != null)
        {
            Transform bg1Transform = container1.Find("slider_bg");
            if (bg1Transform != null)
            {
                sliderBg1 = bg1Transform.gameObject;
            }
        }

        hasFoundSliderBgs = true;

        Debug.Log($"[Slider_Controller] SliderBg references found for {gameObject.name}: sliderBg0={sliderBg0 != null}, sliderBg1={sliderBg1 != null}");
    }

    /// <summary>
    /// 在 GestureInput 和 ControllerInput 模式下，根据当前调节的 slider 切换 sliderBg 显示
    /// </summary>
    private void SwitchSliderBgIfNeeded()
    {
        // 如果未启用此功能，直接返回
        if (!enableSliderBgSwitching)
        {
            return;
        }

        // 检查当前模式
        if (GameManager.Instance == null)
        {
            return;
        }

        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();

        // 只在 GestureInput 和 ControllerInput 模式下切换
        if (currentMode != SliderParameterConfig.InteractionMode.GestureInput &&
            currentMode != SliderParameterConfig.InteractionMode.ControllerInput)
        {
            return;
        }

        // 延迟查找 sliderBg（第一次需要时才查找）
        if (!hasFoundSliderBgs)
        {
            FindSliderBackgrounds();
        }

        // 如果没有找到两个 sliderBg，不进行切换
        if (sliderBg0 == null || sliderBg1 == null)
        {
            return;
        }

        // 判断当前 slider 是哪一个（根据父对象名称）
        Transform parent = transform.parent;
        while (parent != null)
        {
            if (parent.name.Contains("Slider_Container_0"))
            {
                // 这是 slider0，激活 sliderBg0
                if (!sliderBg0.activeSelf)
                {
                    sliderBg0.SetActive(true);
                    sliderBg1.SetActive(false);
                    Debug.Log($"[Slider_Controller] Switched to sliderBg0 (Mode: {currentMode})");
                }
                return;
            }
            else if (parent.name.Contains("Slider_Container_1"))
            {
                // 这是 slider1，激活 sliderBg1
                if (!sliderBg1.activeSelf)
                {
                    sliderBg0.SetActive(false);
                    sliderBg1.SetActive(true);
                    Debug.Log($"[Slider_Controller] Switched to sliderBg1 (Mode: {currentMode})");
                }
                return;
            }

            parent = parent.parent;
        }

        Debug.LogWarning($"[Slider_Controller] Could not determine which slider container this slider belongs to: {gameObject.name}");
    }
}
