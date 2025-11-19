using UnityEngine;
using System.Collections; // 需要这个来使用协程 (IEnumerator)
using System.Collections.Generic;

public class StatefulRendererToggler : MonoBehaviour
{
    private List<Renderer> allRenderers;
    private bool isInitialized = false; // 添加一个标志位，防止重复初始化

    void Awake()
    {
        // 在Awake中，我们只初始化列表，但不填充它
        allRenderers = new List<Renderer>();
    }

    void OnEnable()
    {
        // 订阅事件
        InteractionStateManager.OnAdjustmentModeChanged += HandleModeChange;

        // 如果已经初始化过了，立即用当前状态更新一次
        // 这通常发生在物体被禁用后又重新启用的情况
        if (isInitialized && InteractionStateManager.Instance != null)
        {
            HandleModeChange(InteractionStateManager.Instance.IsAdjustmentModeActive);
        }
    }

    void OnDisable()
    {
        // 取消订阅
        InteractionStateManager.OnAdjustmentModeChanged -= HandleModeChange;
    }

    // Start方法现在用来启动我们的延迟初始化协程
    IEnumerator Start()
    {
        // --- 核心修复：等待一帧 ---
        // 这会暂停此协程的执行，直到下一帧的Update之前。
        // 此时，所有其他脚本的Awake()和Start()方法都已执行完毕。
        yield return null;

        // --- 现在，我们可以安全地搜集所有渲染器了 ---
        // 清空列表以防万一（例如在编辑器中）
        allRenderers.Clear();
        // 搜集此物体及其所有子物体（包括现在已经存在的圆环）上的所有渲染器
        allRenderers.AddRange(GetComponentsInChildren<Renderer>(true));

        // 标记为已初始化
        isInitialized = true;

        // 最后，应用一次初始状态
        if (InteractionStateManager.Instance != null)
        {
            HandleModeChange(InteractionStateManager.Instance.IsAdjustmentModeActive);
        }
        else
        {
            // 如果状态管理器不存在，默认隐藏
            HandleModeChange(false);
        }
    }

    /// <summary>
    /// 当从InteractionStateManager接收到事件时，此方法被调用。
    /// </summary>
    private void HandleModeChange(bool isModeActive)
    {
        // 如果还没初始化完成，则不执行任何操作
        if (!isInitialized || allRenderers == null) return;

        foreach (var renderer in allRenderers)
        {
            if (renderer != null)
            {
                renderer.enabled = isModeActive;
            }
        }
    }
}