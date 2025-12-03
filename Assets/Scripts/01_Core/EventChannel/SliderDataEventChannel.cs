using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Slider 数据记录事件通道：用于 Slider_Controller 广播数据变化，DataLogger 订阅并记录
/// </summary>
[CreateAssetMenu(menuName = "Events/Slider Data Event Channel", fileName = "SliderDataEventChannel")]
public class SliderDataEventChannel : ScriptableObject
{
    /// <summary>
    /// Slider 数据记录结构
    /// </summary>
    public struct SliderDataPayload
    {
        public int frameNumber;
        public float sliderValue;
        public string sliderType;
        public string inputMode;
        public int handlerIndex;
        public float optimalValue;
        public float rangeValue;
        public bool isInRange;
    }

    /// <summary>
    /// Slider 数据变化事件
    /// </summary>
    public UnityAction<SliderDataPayload> OnSliderDataChanged;

    /// <summary>
    /// 广播 Slider 数据变化
    /// </summary>
    public void BroadcastSliderData(SliderDataPayload payload)
    {
        OnSliderDataChanged?.Invoke(payload);
    }

    /// <summary>
    /// 便捷方法：广播 Slider 数据变化（使用独立参数）
    /// </summary>
    public void BroadcastSliderData(
        int frameNumber,
        float sliderValue,
        string sliderType,
        string inputMode,
        int handlerIndex,
        float optimalValue,
        float rangeValue,
        bool isInRange)
    {
        SliderDataPayload payload = new SliderDataPayload
        {
            frameNumber = frameNumber,
            sliderValue = sliderValue,
            sliderType = sliderType,
            inputMode = inputMode,
            handlerIndex = handlerIndex,
            optimalValue = optimalValue,
            rangeValue = rangeValue,
            isInRange = isInRange
        };

        OnSliderDataChanged?.Invoke(payload);
    }
}
