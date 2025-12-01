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

    // 配置文件和模式（通过LightHandlerManager动态注入，不需要在Inspector中配置）
    private SliderParameterConfig config;
    private SliderParameterConfig.InteractionMode currentMode = SliderParameterConfig.InteractionMode.Training;

    // 参数值（从config加载，不需要手动配置）
    private float optimalValue = 0.5f;
    private float rangeValue = 0.1f;

    [Header("Label Reference")]
    [SerializeField] private TextMeshProUGUI targetLabel;

    [Header("Validation Colors")]
    [SerializeField] private Color initialColor = Color.white;
    [SerializeField] private Color inRangeColor = Color.green;
    [SerializeField] private Color outOfRangeColor = Color.red;

    // 标记是否已经第一次进入有效范围
    private bool hasEnteredRangeOnce = false;




    private void SendSliderValueChanged(float value)
    {
        sliderLightChannel.SendChannelMessage(parameterType, value);
        UpdateLabelColor(value);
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

        // 根据是否已经进入过范围来决定颜色
        if (!hasEnteredRangeOnce)
        {
            // 还没进入过范围，保持初始白色
            targetLabel.color = initialColor;
        }
        else
        {
            // 已经进入过范围，开始使用红绿逻辑
            targetLabel.color = isInRange ? inRangeColor : outOfRangeColor;
        }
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

        SliderParameterConfig.ParameterSettings settings = config.GetParameterSettings(currentMode, parameterType);
        if (settings != null)
        {
            optimalValue = settings.optimalValue;
            rangeValue = settings.rangeValue;
            Debug.Log($"[Slider_Controller] Loaded config for {gameObject.name}: Type={parameterType}, Mode={currentMode}, Optimal={optimalValue}, Range={rangeValue}");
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

    private void OnDestroy()
    {
        if (_slider != null)
        {
            _slider.onValueChanged.RemoveListener(SendSliderValueChanged);
        }
    }
}
