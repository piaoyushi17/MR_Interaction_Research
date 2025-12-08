using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Tracker 数据事件通道：
/// ObjectTrackerManager 持续广播 tracker 的旋转数据
/// </summary>
[CreateAssetMenu(menuName = "Events/Tracker Data Event Channel")]
public class TrackerDataEventChannel : ScriptableObject
{
    /// <summary>
    /// Tracker 旋转数据更新事件
    /// int: tracker 索引 (0, 1, 2...)
    /// Quaternion: tracker 当前旋转
    /// </summary>
    public UnityAction<int, Quaternion> OnTrackerRotationUpdated;

    /// <summary>
    /// 广播 tracker 旋转数据
    /// </summary>
    public void BroadcastTrackerRotation(int trackerIndex, Quaternion rotation)
    {
        OnTrackerRotationUpdated?.Invoke(trackerIndex, rotation);
    }
}
