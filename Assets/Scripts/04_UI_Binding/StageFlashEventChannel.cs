using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 舞台闪光事件通道：用于Slider_Controller广播颜色变化，StageFlasher订阅并响应
/// </summary>
[CreateAssetMenu(menuName = "Events/Stage Flash Event Channel", fileName = "StageFlashEventChannel")]
public class StageFlashEventChannel : ScriptableObject
{
    /// <summary>
    /// 闪光颜色类型
    /// </summary>
    public enum FlashColorType
    {
        /// <summary>
        /// 正确（绿色）
        /// </summary>
        Correct,
        /// <summary>
        /// 错误（红色）
        /// </summary>
        Fault
    }

    /// <summary>
    /// 颜色变化事件
    /// </summary>
    public UnityAction<FlashColorType> OnFlashColorChanged;

    /// <summary>
    /// 广播颜色变化（由Slider_Controller调用）
    /// </summary>
    public void BroadcastFlashColor(FlashColorType colorType)
    {
        OnFlashColorChanged?.Invoke(colorType);
        Debug.Log($"[StageFlashEventChannel] Broadcast flash color: {colorType}");
    }
}
