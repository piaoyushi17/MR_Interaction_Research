using UnityEngine;

public class Write_Data : MonoBehaviour
{
    public void OnButtonClick()
    {
        Debug.Log("Write_Data Button Clicked!");

        // 查找 LightHandlerManager 并通过事件通道销毁panel并保存数据
        LightHandlerManager manager = FindFirstObjectByType<LightHandlerManager>();
        if (manager != null)
        {
            manager.DestroyCurrentPanelAndSaveData();
        }
        else
        {
            Debug.LogError("[Write_Data] LightHandlerManager not found! Cannot save data. Please check scene setup.");
        }
    }
}
