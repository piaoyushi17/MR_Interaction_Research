using UnityEngine;

public class Write_Data : MonoBehaviour
{
    public void OnButtonClick()
    {
        Debug.Log("Write_Data Button Clicked!");

        // 查找 LightHandlerManager
        LightHandlerManager manager = FindFirstObjectByType<LightHandlerManager>();
        if (manager == null)
        {
            Debug.LogError("[Write_Data] LightHandlerManager not found! Cannot save data. Please check scene setup.");
            return;
        }

        // 验证当前 panel 的 slider 值是否都大于 0.1
        if (!manager.AreAllSlidersAboveMinimum(0.1f))
        {
            Debug.LogWarning("[Write_Data] Cannot save data: One or more slider values are below 0.1. Please adjust the sliders first.");
            return;
        }

        // 检查当前是否已经创建了3个面板（即已经吸附了3个handler）
        int snappedCount = manager.GetSnappedHandlerCount();

        if (snappedCount < 3)
        {
            Debug.LogWarning($"[Write_Data] Cannot save data yet! Only {snappedCount}/3 panels created. Please complete all 3 panels first.");
            return;
        }

        // 所有验证通过后，播放写入数据音效
        AudioManager.Instance.PlayWriteData();

        // 只有在第三个面板时才允许保存数据
        Debug.Log("[Write_Data] All 3 panels completed. Saving data...");
        manager.DestroyCurrentPanelAndSaveData();

        // 保存数据后，切换到下一个模式
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        Debug.Log($"[Write_Data] Current mode before switch: {currentMode}");

        // 按照配置的顺序切换到下一个模式
        bool switchSuccess = GameManager.Instance.SwitchToNextMode();
        if (switchSuccess)
        {
            Debug.Log($"[Write_Data] Mode switched to: {GameManager.Instance.GetCurrentMode()} (index: {GameManager.Instance.GetCurrentModeIndex()}/{GameManager.Instance.GetModeSequenceLength()})");
        }
        else
        {
            Debug.LogError("[Write_Data] Failed to switch mode!");
        }

        // 如果场景中有 Mode_Title，刷新显示
        Mode_Title modeTitle = FindFirstObjectByType<Mode_Title>();
        if (modeTitle != null)
        {
            modeTitle.RefreshModeDisplay();
        }

        // 重置所有 handler 状态，准备下一轮创建
        // 注意：ResetAllHandlers 会检查 panel 是否存在，因为已经销毁了，不会重复广播事件
        manager.ResetAllHandlers();
        Debug.Log("[Write_Data] All handlers reset. Ready for next round.");
    }
}
