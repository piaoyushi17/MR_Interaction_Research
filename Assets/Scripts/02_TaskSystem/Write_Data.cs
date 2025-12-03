using UnityEngine;

public class Write_Data : MonoBehaviour
{
    public void OnButtonClick()
    {
        Debug.Log("Write_Data Button Clicked!");

        // 查找 LightHandlerManager 并销毁panel同时保存数据
        LightHandlerManager manager = FindFirstObjectByType<LightHandlerManager>();
        if (manager != null)
        {
            manager.DestroyCurrentPanelAndSaveData();
        }
        else
        {
            Debug.LogWarning("[Write_Data] LightHandlerManager not found!");
            // 即使找不到manager，也尝试保存数据
            DataLogger.Instance.StopRecordingAndSave();
        }
    }
}
