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

        // 检查当前是否已经创建了3个面板（即已经吸附了3个handler）
        int snappedCount = manager.GetSnappedHandlerCount();

        if (snappedCount < 3)
        {
            Debug.LogWarning($"[Write_Data] Cannot save data yet! Only {snappedCount}/3 panels created. Please complete all 3 panels first.");
            return;
        }

        // 只有在第三个面板时才允许保存数据
        Debug.Log("[Write_Data] All 3 panels completed. Saving data...");
        manager.DestroyCurrentPanelAndSaveData();
    }
}
