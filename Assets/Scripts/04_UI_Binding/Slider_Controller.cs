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




    private void SendSliderValueChanged(float value)
    {
        sliderLightChannel.SendChannelMessage(parameterType, value);
        UpdateLabelColor(value);

        // 记录数据到 CSV
        LogSliderData(value);

        // 播放音效
        PlayTikSound(value);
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

        SliderParameterConfig.ParameterSettings settings = config.GetParameterSettings(currentMode, handlerIndex, parameterType);
        if (settings != null)
        {
            optimalValue = settings.optimalValue;
            rangeValue = settings.rangeValue;
            Debug.Log($"[Slider_Controller] Loaded config for {gameObject.name}: Type={parameterType}, Mode={currentMode}, Handler={handlerIndex}, Optimal={optimalValue}, Range={rangeValue}");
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
}
