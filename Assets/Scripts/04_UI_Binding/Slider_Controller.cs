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

    public Slider_Light_Channel.LightParameterType parameterType;

    [Header("Configuration")]
    [SerializeField] private SliderParameterConfig config;
    [SerializeField] private SliderParameterConfig.InteractionMode currentMode = SliderParameterConfig.InteractionMode.Training;

    [Header("Value Range Validation")]
    [SerializeField, Range(0f, 1f)] private float optimalValue = 0.5f;
    [SerializeField, Range(0f, 1f)] private float rangeValue = 0.1f;

    [Header("Label Reference")]
    [SerializeField] private TextMeshProUGUI targetLabel;

    [Header("Validation Colors")]
    [SerializeField] private Color inRangeColor = Color.green;
    [SerializeField] private Color outOfRangeColor = Color.red;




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
        targetLabel.color = isInRange ? inRangeColor : outOfRangeColor;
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

        // 初始化时更新一次label颜色
        if (_slider != null)
        {
            UpdateLabelColor(_slider.value);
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

            // 重新更新label颜色
            if (_slider != null)
            {
                UpdateLabelColor(_slider.value);
            }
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
