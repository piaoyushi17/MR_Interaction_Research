using UnityEngine;
using System.IO;
using System;

public class DataLogger : MonoBehaviour
{
    private static DataLogger _instance;
    public static DataLogger Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("DataLogger");
                _instance = go.AddComponent<DataLogger>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 创建 CSV 文件
    /// </summary>
    /// <param name="fileName">文件名（不含扩展名）</param>
    public void CreateCSV(string fileName = "a")
    {
        try
        {
            // 在 PICO 4 上，这个路径会指向：
            // /storage/emulated/0/Android/data/<你的包名>/files/
            string folderPath = Application.persistentDataPath;
            string filePath = Path.Combine(folderPath, fileName + ".csv");

            Debug.Log($"Attempting to create CSV file: {filePath}");

            // 创建或覆盖文件
            using (StreamWriter writer = new StreamWriter(filePath, false))
            {
                // 写入 CSV 表头
                writer.WriteLine("Timestamp,Data1,Data2,Data3");

                // 写入示例数据行
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                writer.WriteLine($"{timestamp},SampleValue1,SampleValue2,SampleValue3");
            }

            Debug.Log($"CSV file created successfully: {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error creating CSV file: {e.Message}");
        }
    }

    /// <summary>
    /// 追加数据到现有 CSV 文件
    /// </summary>
    /// <param name="fileName">文件名（不含扩展名）</param>
    /// <param name="data">要追加的数据数组</param>
    public void AppendToCSV(string fileName, params string[] data)
    {
        try
        {
            string folderPath = Application.persistentDataPath;
            string filePath = Path.Combine(folderPath, fileName + ".csv");

            // 如果文件不存在，先创建它
            if (!File.Exists(filePath))
            {
                CreateCSV(fileName);
                return;
            }

            // 追加数据
            using (StreamWriter writer = new StreamWriter(filePath, true))
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                string line = timestamp + "," + string.Join(",", data);
                writer.WriteLine(line);
            }

            Debug.Log($"Data appended to CSV file: {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error appending data to CSV file: {e.Message}");
        }
    }
}
