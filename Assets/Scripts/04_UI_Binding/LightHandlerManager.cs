using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理所有 Light Handler 的吸附行为，并在第一个 handler 吸附时实例化 Slider_Panel
/// </summary>
public class LightHandlerManager : MonoBehaviour
{
    [Header("Handler References")]
    [Tooltip("所有需要管理的 Light Handler")]
    public List<LightHandlerSnapToAnchor> lightHandlers = new();

    [Header("Slider Panel Settings")]
    [Tooltip("Slider_Panel 的 Prefab")]
    public GameObject sliderPanelPrefab;

    [Tooltip("Slider_Panel 相对于第一个吸附的 handler 的位置偏移")]
    public Vector3 sliderPanelOffset = new(0, 0.2f, 0);

    [Tooltip("是否使用世界坐标偏移（false 则使用局部坐标）")]
    public bool useWorldSpaceOffset = true;

    // 已经吸附的 handler 集合
    private readonly HashSet<LightHandlerSnapToAnchor> snappedHandlers = new();

    // 实例化的 Slider_Panel
    private GameObject sliderPanelInstance;

    // 当前应该创建的 handler 索引（0, 1, 2）
    private int currentHandlerIndex = 0;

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
    /// 检查是否可以创建下一个 handler
    /// </summary>
    public bool CanCreateNextHandler()
    {
        // 如果已经创建了3个，不能再创建
        if (currentHandlerIndex >= 3)
        {
            return false;
        }

        // 检查已注册的 handler 是否都已吸附
        // 只有当已创建的所有 handler 都吸附后，才能创建下一个
        int registeredCount = lightHandlers.Count;
        int snappedCount = snappedHandlers.Count;

        bool canCreate = registeredCount == snappedCount;

        if (!canCreate)
        {
            Debug.LogWarning($"[LightHandlerManager] Cannot create next handler! Registered: {registeredCount}, Snapped: {snappedCount}");
        }

        return canCreate;
    }

    /// <summary>
    /// 获取当前应该创建的 handler 索引和对应的 anchor tag
    /// </summary>
    public (int index, string anchorTag) GetNextHandlerInfo()
    {
        if (currentHandlerIndex >= 3)
        {
            Debug.LogWarning("[LightHandlerManager] All 3 handlers already created!");
            return (-1, null);
        }

        string anchorTag = $"LightAnchor_{currentHandlerIndex}";
        return (currentHandlerIndex, anchorTag);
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
        }
    }

    /// <summary>
    /// 当某个 handler 吸附完成时调用
    /// </summary>
    private void OnHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        // 添加到已吸附集合
        snappedHandlers.Add(handler);

        Debug.Log($"[LightHandlerManager] Handler {handler.name} snapped. Total: {snappedHandlers.Count}");

        // 销毁之前的 panel（如果存在）
        if (sliderPanelInstance != null)
        {
            Debug.Log("[LightHandlerManager] Destroying previous panel");
            Destroy(sliderPanelInstance);
            sliderPanelInstance = null;
        }

        // 创建新的 Slider_Panel
        if (sliderPanelPrefab != null)
        {
            CreateSliderPanel(handler);
        }

        // 增加索引，准备创建下一个 handler
        currentHandlerIndex++;
        Debug.Log($"[LightHandlerManager] Next handler index: {currentHandlerIndex}");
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

        }
        else
        {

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
        currentHandlerIndex = 0;

        if (sliderPanelInstance != null)
        {
            Destroy(sliderPanelInstance);
            sliderPanelInstance = null;
        }

        Debug.Log("[LightHandlerManager] All handlers reset. Index back to 0.");
    }
}
