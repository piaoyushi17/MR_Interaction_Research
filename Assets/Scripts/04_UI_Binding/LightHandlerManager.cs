using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理所有 Light Handler 的吸附行为，并在第一个 handler 吸附时实例化 Slider_Panel
/// </summary>
public class LightHandlerManager : MonoBehaviour
{
    [Header("Handler References")]
    [Tooltip("所有需要管理的 Light Handler")]
    public List<LightHandlerSnapToAnchor> lightHandlers = new List<LightHandlerSnapToAnchor>();

    [Header("Slider Panel Settings")]
    [Tooltip("Slider_Panel 的 Prefab")]
    public GameObject sliderPanelPrefab;

    [Tooltip("Slider_Panel 相对于第一个吸附的 handler 的位置偏移")]
    public Vector3 sliderPanelOffset = new Vector3(0, 0.2f, 0);

    [Tooltip("是否使用世界坐标偏移（false 则使用局部坐标）")]
    public bool useWorldSpaceOffset = true;

    // 已经吸附的 handler 集合
    private HashSet<LightHandlerSnapToAnchor> snappedHandlers = new HashSet<LightHandlerSnapToAnchor>();

    // 实例化的 Slider_Panel
    private GameObject sliderPanelInstance;

    private void OnEnable()
    {
        // 订阅所有 handler 的吸附完成事件
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
                handler.OnSnapCompleted += OnHandlerSnapped;
            }
        }
    }

    private void OnDisable()
    {
        // 取消订阅所有 handler 的事件
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
                handler.OnSnapCompleted -= OnHandlerSnapped;
            }
        }
    }

    /// <summary>
    /// 动态注册一个新的 Light Handler（用于运行时创建的 handler）
    /// </summary>
    public void RegisterHandler(LightHandlerSnapToAnchor handler)
    {
        if (handler != null && !lightHandlers.Contains(handler))
        {
            lightHandlers.Add(handler);
            handler.OnSnapCompleted += OnHandlerSnapped;
            Debug.Log($"Handler {handler.name} 已动态注册到 LightHandlerManager");
        }
    }

    /// <summary>
    /// 当某个 handler 吸附完成时调用
    /// </summary>
    private void OnHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        // 添加到已吸附集合
        snappedHandlers.Add(handler);

        Debug.Log($"Handler {handler.name} 已吸附，当前总数：{snappedHandlers.Count}");

        // 如果是第一个吸附的 handler，实例化 Slider_Panel
        if (snappedHandlers.Count == 1 && sliderPanelPrefab != null)
        {
            CreateSliderPanel(handler);
        }
    }

    /// <summary>
    /// 在第一个 handler 附近创建 Slider_Panel
    /// </summary>
    private void CreateSliderPanel(LightHandlerSnapToAnchor firstHandler)
    {
        // 递归查找 Panel_Spawn_Anchor（支持子物体的子物体）
        Transform spawnAnchor = FindChildRecursive(firstHandler.transform, "Panel_Spawn_Anchor");

        Vector3 spawnPosition;
        Quaternion spawnRotation;

        if (spawnAnchor != null)
        {
            // 使用 Panel_Spawn_Anchor 的位置和旋转
            spawnAnchor.GetPositionAndRotation(out spawnPosition, out spawnRotation);

            // Debug info
            Debug.Log($"[LightHandlerManager] Found Panel_Spawn_Anchor");
            Debug.Log($"[LightHandlerManager] Handler pos: {firstHandler.transform.position}");
            Debug.Log($"[LightHandlerManager] Anchor pos: {spawnPosition}");
            Debug.Log($"[LightHandlerManager] Distance: {Vector3.Distance(firstHandler.transform.position, spawnPosition)}");
        }
        else
        {
            Debug.LogWarning($"[LightHandlerManager] Panel_Spawn_Anchor not found in {firstHandler.name}, using offset fallback");

            if (useWorldSpaceOffset)
            {
                spawnPosition = firstHandler.transform.position + sliderPanelOffset;
            }
            else
            {
                spawnPosition = firstHandler.transform.position + firstHandler.transform.TransformDirection(sliderPanelOffset);
            }
            spawnRotation = Quaternion.identity;
        }

        // 实例化 Slider_Panel
        sliderPanelInstance = Instantiate(sliderPanelPrefab, spawnPosition, spawnRotation);

        Debug.Log($"[LightHandlerManager] Slider_Panel created at: {spawnPosition}");
    }

    /// <summary>
    /// 递归查找子物体
    /// </summary>
    private Transform FindChildRecursive(Transform parent, string childName)
    {
        // 先查找直接子物体
        Transform child = parent.Find(childName);
        if (child != null)
            return child;

        // 递归查找所有子物体
        foreach (Transform t in parent)
        {
            child = FindChildRecursive(t, childName);
            if (child != null)
                return child;
        }

        return null;
    }

    /// <summary>
    /// 获取已吸附的 handler 数量
    /// </summary>
    public int GetSnappedHandlerCount()
    {
        return snappedHandlers.Count;
    }

    /// <summary>
    /// 检查某个 handler 是否已吸附
    /// </summary>
    public bool IsHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        return snappedHandlers.Contains(handler);
    }

    /// <summary>
    /// 重置所有状态（可用于重新开始流程）
    /// </summary>
    public void ResetAllHandlers()
    {
        snappedHandlers.Clear();

        if (sliderPanelInstance != null)
        {
            Destroy(sliderPanelInstance);
            sliderPanelInstance = null;
        }

        Debug.Log("所有 Handler 状态已重置");
    }
}
