using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Panel 生命周期事件通道：用于 LightHandlerManager 广播 panel 创建/销毁事件，DataLogger 订阅并响应
/// </summary>
[CreateAssetMenu(menuName = "Events/Panel Lifecycle Event Channel", fileName = "PanelLifecycleEventChannel")]
public class PanelLifecycleEventChannel : ScriptableObject
{
    /// <summary>
    /// Panel 创建事件 (handlerIndex, mode, secondSliderType)
    /// </summary>
    public UnityAction<int, string, string> OnPanelCreated;

    /// <summary>
    /// Panel 销毁事件
    /// </summary>
    public UnityAction OnPanelDestroyed;

    /// <summary>
    /// 广播 Panel 创建事件
    /// </summary>
    /// <param name="handlerIndex">Handler 序号</param>
    /// <param name="mode">当前交互模式</param>
    /// <param name="secondSliderType">第二个 Slider 的参数类型（用于文件命名）</param>
    public void BroadcastPanelCreated(int handlerIndex, string mode, string secondSliderType)
    {
        OnPanelCreated?.Invoke(handlerIndex, mode, secondSliderType);
        Debug.Log($"[PanelLifecycleEventChannel] Panel created: HandlerIndex={handlerIndex}, Mode={mode}, SecondSliderType={secondSliderType}");
    }

    /// <summary>
    /// 广播 Panel 销毁事件
    /// </summary>
    public void BroadcastPanelDestroyed()
    {
        OnPanelDestroyed?.Invoke();
        Debug.Log($"[PanelLifecycleEventChannel] Panel destroyed");
    }
}
