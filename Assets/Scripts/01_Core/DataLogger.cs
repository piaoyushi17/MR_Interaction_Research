using UnityEngine;
using System.IO;
using System;
using System.Collections.Generic;

public class DataLogger : MonoBehaviour
{
    [Header("Event Channels")]
    [SerializeField] private PanelLifecycleEventChannel panelLifecycleEventChannel;
    [SerializeField] private SliderDataEventChannel sliderDataEventChannel;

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

    // 数据缓存结构
    private class SliderDataEntry
    {
        public int frameNumber;
        public float sliderValue;
        public string sliderType;
        public string inputMode;
        public int handlerIndex;
        public float optimalValue;
        public float rangeValue;
        public bool isInRange;
    }

    // 内存中的数据缓存
    private List<SliderDataEntry> dataCache = new List<SliderDataEntry>();

    // 当前记录状态
    private bool isRecording = false;
    private int currentHandlerIndex = -1;
    private string currentMode = "";
    private DateTime recordingStartTime;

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

    private void OnEnable()
    {
        // 订阅 Panel 生命周期事件
        if (panelLifecycleEventChannel != null)
        {
            panelLifecycleEventChannel.OnPanelCreated += OnPanelCreatedHandler;
            panelLifecycleEventChannel.OnPanelDestroyed += OnPanelDestroyedHandler;
        }

        // 订阅 Slider 数据变化事件
        if (sliderDataEventChannel != null)
        {
            sliderDataEventChannel.OnSliderDataChanged += OnSliderDataChangedHandler;
        }
    }

    private void OnDisable()
    {
        // 取消订阅 Panel 生命周期事件
        if (panelLifecycleEventChannel != null)
        {
            panelLifecycleEventChannel.OnPanelCreated -= OnPanelCreatedHandler;
            panelLifecycleEventChannel.OnPanelDestroyed -= OnPanelDestroyedHandler;
        }

        // 取消订阅 Slider 数据变化事件
        if (sliderDataEventChannel != null)
        {
            sliderDataEventChannel.OnSliderDataChanged -= OnSliderDataChangedHandler;
        }
    }

    // ========== 事件处理方法 ==========

    /// <summary>
    /// Panel 创建事件处理
    /// </summary>
    private void OnPanelCreatedHandler(int handlerIndex, string mode)
    {
        StartRecording(handlerIndex, mode);
    }

    /// <summary>
    /// Panel 销毁事件处理
    /// </summary>
    private void OnPanelDestroyedHandler()
    {
        StopRecordingAndSave();
    }

    /// <summary>
    /// Slider 数据变化事件处理
    /// </summary>
    private void OnSliderDataChangedHandler(SliderDataEventChannel.SliderDataPayload payload)
    {
        LogSliderData(
            payload.frameNumber,
            payload.sliderValue,
            payload.sliderType,
            payload.inputMode,
            payload.handlerIndex,
            payload.optimalValue,
            payload.rangeValue,
            payload.isInRange
        );
    }

    // ========== 内部记录方法 ==========

    /// <summary>
    /// 开始记录会话数据（内部方法，通过事件触发）
    /// </summary>
    /// <param name="handlerIndex">Handler 序号</param>
    /// <param name="mode">当前输入模式</param>
    private void StartRecording(int handlerIndex, string mode)
    {
        // 清空之前的缓存
        dataCache.Clear();

        isRecording = true;
        currentHandlerIndex = handlerIndex;
        currentMode = mode;
        recordingStartTime = DateTime.Now;

        Debug.Log($"Started recording: HandlerIndex={handlerIndex}, Mode={mode}");
    }

    /// <summary>
    /// 记录 Slider 数据到内存缓存（内部方法，通过事件触发）
    /// </summary>
    private void LogSliderData(
        int frameNumber,
        float sliderValue,
        string sliderType,
        string inputMode,
        int handlerIndex,
        float optimalValue,
        float rangeValue,
        bool isInRange)
    {
        // 只有在记录状态下才缓存数据
        if (!isRecording)
        {
            return;
        }

        // 创建数据条目并添加到缓存
        SliderDataEntry entry = new SliderDataEntry
        {
            frameNumber = frameNumber,
            sliderValue = sliderValue,
            sliderType = sliderType,
            inputMode = inputMode,
            handlerIndex = handlerIndex,
            optimalValue = optimalValue,
            rangeValue = rangeValue,
            isInRange = isInRange
        };

        dataCache.Add(entry);
    }

    /// <summary>
    /// 停止记录并保存数据到 CSV 文件（内部方法，通过事件触发）
    /// 文件名格式：MM_dd_HHmmss_mode_x.csv
    /// </summary>
    private void StopRecordingAndSave()
    {
        if (!isRecording)
        {
            Debug.LogWarning("No recording in progress.");
            return;
        }

        try
        {
            // 生成文件名：格式为 MM_dd_HHmmss_mode_x
            string timestamp = recordingStartTime.ToString("MM_dd_HHmmss");
            string fileName = $"{timestamp}_{currentMode}_{currentHandlerIndex}";

            // 在 PICO 4 上，这个路径会指向：
            // /storage/emulated/0/Android/data/<你的包名>/files/
            string folderPath = Application.persistentDataPath;
            string filePath = Path.Combine(folderPath, fileName + ".csv");

            Debug.Log($"Attempting to save CSV file: {filePath}");
            Debug.Log($"Total data entries: {dataCache.Count}");

            // 创建文件并写入数据
            using (StreamWriter writer = new StreamWriter(filePath, false))
            {
                // 写入 CSV 表头
                writer.WriteLine("FrameNumber,SliderValue,SliderType,InputMode,HandlerIndex,OptimalValue,RangeValue,IsInRange");

                // 写入所有缓存的数据
                foreach (var entry in dataCache)
                {
                    string line = $"{entry.frameNumber},{entry.sliderValue:F4},{entry.sliderType},{entry.inputMode},{entry.handlerIndex},{entry.optimalValue:F4},{entry.rangeValue:F4},{entry.isInRange}";
                    writer.WriteLine(line);
                }
            }

            Debug.Log($"CSV file saved successfully: {filePath}");

            // 重置记录状态
            isRecording = false;
            dataCache.Clear();
        }
        catch (Exception e)
        {
            Debug.LogError($"Error saving CSV file: {e.Message}");
        }
    }

}
