using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Slider 绑定请求事件通道：
/// GrabHandlerFeedback 在检测到与 tracker 碰撞且松手时广播绑定请求
/// </summary>
[CreateAssetMenu(menuName = "Events/Slider Binding Request Event Channel")]
public class SliderBindingRequestEventChannel : ScriptableObject
{
    /// <summary>
    /// 绑定请求事件
    /// GameObject: 被隐藏的 grab handler
    /// GameObject: 所属的 Slider_Panel
    /// int: 碰撞的 tracker 索引
    /// </summary>
    public UnityAction<GameObject, GameObject, int> OnBindingRequested;

    /// <summary>
    /// 解绑请求事件（例如双击绊线退出调整模式）
    /// </summary>
    public UnityAction OnUnbindingRequested;

    /// <summary>
    /// 广播绑定请求
    /// </summary>
    public void BroadcastBindingRequest(GameObject grabHandler, GameObject sliderPanel, int trackerIndex)
    {
        OnBindingRequested?.Invoke(grabHandler, sliderPanel, trackerIndex);
        Debug.Log($"[SliderBindingRequestEventChannel] Binding requested: Panel={sliderPanel.name}, Tracker={trackerIndex}");
    }

    /// <summary>
    /// 广播解绑请求
    /// </summary>
    public void BroadcastUnbindingRequest()
    {
        OnUnbindingRequested?.Invoke();
        Debug.Log($"[SliderBindingRequestEventChannel] Unbinding requested");
    }
}
