using UnityEngine;

public class Write_Data : MonoBehaviour
{
    public void OnButtonClick()
    {
        Debug.Log("Write_Data Button Clicked!");

        // 通过单例创建 CSV 文件
        DataLogger.Instance.CreateCSV("a");
    }
}
