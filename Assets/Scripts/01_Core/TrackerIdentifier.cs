using UnityEngine;

/// <summary>
/// Tracker 标识组件：存储 tracker 的索引信息
/// ObjectTrackerManager 在实例化 tracker 时会添加此组件
/// </summary>
public class TrackerIdentifier : MonoBehaviour
{
    [Tooltip("Tracker 索引 (0, 1, 2...)")]
    public int trackerIndex = -1;

    /// <summary>
    /// 设置 tracker 索引
    /// </summary>
    public void SetTrackerIndex(int index)
    {
        trackerIndex = index;
    }

    /// <summary>
    /// 获取 tracker 索引
    /// </summary>
    public int GetTrackerIndex()
    {
        return trackerIndex;
    }
}
