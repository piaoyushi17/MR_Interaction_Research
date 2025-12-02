using UnityEngine;

public class Write_Data : MonoBehaviour
{
    public void OnButtonClick()
    {
        Debug.Log("Write_Data Button Clicked!");

        // 停止记录并保存数据到 CSV 文件
        DataLogger.Instance.StopRecordingAndSave();
    }
}
