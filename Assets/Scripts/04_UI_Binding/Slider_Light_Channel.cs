using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(menuName = "Events/slider与light之间的通信")]
public class Slider_Light_Channel : ScriptableObject
{
    public enum LightParameterType
    {
        Intensity,
        Range,
        SpotAngle,
        Color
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
