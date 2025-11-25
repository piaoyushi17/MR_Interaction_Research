using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(menuName = "Events/slider与light之间的通信")]
public class Slider_Light_Channel : ScriptableObject
{
    public enum LightParameterType
    {
        /// <summary>
        /// 光强度
        /// </summary>
        Intensity,
        /// <summary>
        /// 光范围
        /// </summary>
        Range,
        /// <summary>
        /// 光的软硬
        /// </summary>
        SpotAngle,
        /// <summary>
        /// 阴影的强度（深浅）
        /// </summary>
        ShadowStrength
    }

    /// <summary>
    /// light接收通知
    /// </summary>
    public UnityAction<LightParameterType, float> OnChannelMessageReceived;

    /// <summary>
    /// slider发送通知
    /// </summary>
    public void SendChannelMessage(LightParameterType type, float value)
    {
        OnChannelMessageReceived?.Invoke(type, value);
    }
}
