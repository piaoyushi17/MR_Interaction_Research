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
        public string absoluteTimestamp;  // 绝对时间戳（格式：yyyy-MM-dd HH:mm:ss.fff）
        public float panelDuration;       // panel 存在的时长（秒）
        public int frameNumber;
        public float sliderValue;
        public string sliderType;
        public string lastSliderType;     // 上次调节的slider类型
        public bool isSwitchEvent;        // 是否为slider切换事件
        public float timeSinceLastSwitch; // 距离上次切换的时间（秒）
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
    private string currentSecondSliderType = ""; // 第二个 slider 的类型（用于文件命名）
    private DateTime recordingStartTime;

    // Slider 切换追踪
    private string lastAdjustedSliderType = "";  // 上次调节的slider类型
    private DateTime lastSwitchTime;             // 上次切换的时间

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        // 预先初始化时间缓存，避免第一次记录时卡顿
        InitializeTimeCache();
    }

    /// <summary>
    /// 预先初始化时间缓存（在 Awake 中调用，避免运行时卡顿）
    /// </summary>
    private void InitializeTimeCache()
    {
        if (!_timeCacheInitialized)
        {
            _baseDateTime = DateTime.Now;  // 只在启动时调用一次 DateTime.Now
            _baseRealtimeSinceStartup = Time.realtimeSinceStartup;
            _timeCacheInitialized = true;
        }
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
    private void OnPanelCreatedHandler(int handlerIndex, string mode, string secondSliderType)
    {
        // 直接开始记录（现在很快，因为使用了时间缓存）
        StartRecording(handlerIndex, mode, secondSliderType);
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
    /// <param name="secondSliderType">第二个 Slider 的参数类型（用于文件命名）</param>
    private void StartRecording(int handlerIndex, string mode, string secondSliderType)
    {
        // 检查当前是否处于训练阶段，如果是则不记录数据
        if (GameManager.Instance != null && GameManager.Instance.IsInTrainingPhase())
        {
            Debug.LogWarning($"[DataLogger] In training phase - data recording SKIPPED for HandlerIndex={handlerIndex}, Mode={mode}");
            isRecording = false;
            return;
        }

        // 清空之前的缓存
        dataCache.Clear();

        isRecording = true;
        currentHandlerIndex = handlerIndex;
        currentMode = mode;
        currentSecondSliderType = secondSliderType;

        // 使用缓存机制获取当前时间（避免 DateTime.Now 在 Android 上很慢）
        recordingStartTime = GetCachedDateTime();

        // 重置 slider 切换追踪状态
        lastAdjustedSliderType = "";
        lastSwitchTime = recordingStartTime;

        Debug.Log($"[DataLogger] Started recording: HandlerIndex={handlerIndex}, Mode={mode}, SecondSliderType={secondSliderType}");
    }

    // 缓存的基准时间（游戏启动时的时间）
    private static DateTime _baseDateTime;
    private static float _baseRealtimeSinceStartup;
    private static bool _timeCacheInitialized = false;

    /// <summary>
    /// 获取当前时间（使用缓存机制避免 DateTime.Now 在 Android 上的性能问题）
    /// </summary>
    private DateTime GetCachedDateTime()
    {
        // 如果时间缓存未初始化（理论上不应该发生，因为 Awake 已经初始化了）
        if (!_timeCacheInitialized)
        {
            InitializeTimeCache();
        }

        // 使用基准时间 + Unity 的相对时间来计算当前时间
        // 这样避免了频繁调用 DateTime.Now（在 Android 上很慢，可能需要 250ms+）
        float elapsedTime = Time.realtimeSinceStartup - _baseRealtimeSinceStartup;
        return _baseDateTime.AddSeconds(elapsedTime);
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

        // 获取当前时间和 panel 存在时长
        DateTime currentTime = GetCachedDateTime();
        float panelDuration = (float)(currentTime - recordingStartTime).TotalSeconds;

        // 检测 slider 切换事件
        bool isSwitchEvent = false;
        float timeSinceLastSwitch = 0f;
        string previousSliderType = lastAdjustedSliderType;  // 保存切换前的slider类型

        // 如果 lastAdjustedSliderType 为空，说明这是第一条数据
        if (string.IsNullOrEmpty(lastAdjustedSliderType))
        {
            // 第一条数据不算切换事件
            isSwitchEvent = false;
            timeSinceLastSwitch = 0f;
            previousSliderType = "None";
            lastAdjustedSliderType = sliderType;
            lastSwitchTime = currentTime;
        }
        // 如果当前 slider 类型与上次不同，说明发生了切换
        else if (lastAdjustedSliderType != sliderType)
        {
            isSwitchEvent = true;
            timeSinceLastSwitch = (float)(currentTime - lastSwitchTime).TotalSeconds;

            Debug.Log($"[DataLogger] Slider switch detected: {previousSliderType} -> {sliderType}, time since last switch: {timeSinceLastSwitch:F3}s");

            // 更新切换追踪状态（在日志输出之后）
            lastAdjustedSliderType = sliderType;
            lastSwitchTime = currentTime;
        }
        // 如果是同一个 slider，计算距离上次切换的时间
        else
        {
            isSwitchEvent = false;
            timeSinceLastSwitch = (float)(currentTime - lastSwitchTime).TotalSeconds;
        }

        // 创建数据条目并添加到缓存
        SliderDataEntry entry = new SliderDataEntry
        {
            absoluteTimestamp = currentTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            panelDuration = panelDuration,
            frameNumber = frameNumber,
            sliderValue = sliderValue,
            sliderType = sliderType,
            lastSliderType = previousSliderType,
            isSwitchEvent = isSwitchEvent,
            timeSinceLastSwitch = timeSinceLastSwitch,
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
            Debug.LogWarning("[DataLogger] No recording in progress.");
            return;
        }

        try
        {
            // 生成文件名：格式为 MM_dd_HHmmss_C{x}_T{y}_{handlerIndex}
            string timestamp = recordingStartTime.ToString("MM_dd_HHmmss");

            // 将模式映射为 C1/C2/C3
            string modeCode = GetModeCode(currentMode);

            // 将第二个 slider 类型映射为 T1/T2/T3
            string taskCode = GetTaskCode(currentSecondSliderType);

            string fileName = $"{timestamp}_{modeCode}_{taskCode}_{currentHandlerIndex}";

            // 在 PICO 4 上，这个路径会指向：
            // /storage/emulated/0/Android/data/<你的包名>/files/
            string folderPath = Application.persistentDataPath;
            string filePath = Path.Combine(folderPath, fileName + ".csv");

            Debug.Log($"[DataLogger] Attempting to save CSV file: {filePath}");
            Debug.Log($"[DataLogger] Total data entries before final snapshot: {dataCache.Count}");

            // 在写入CSV之前，添加最终状态快照（如果有数据的话）
            if (dataCache.Count > 0)
            {
                // 获取当前时间和最终的 panel 持续时长
                DateTime finalTime = GetCachedDateTime();
                float finalPanelDuration = (float)(finalTime - recordingStartTime).TotalSeconds;

                // 获取最后一次记录的数据作为参考
                SliderDataEntry lastEntry = dataCache[dataCache.Count - 1];

                // 创建最终状态快照
                SliderDataEntry finalSnapshot = new SliderDataEntry
                {
                    absoluteTimestamp = finalTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    panelDuration = finalPanelDuration,
                    frameNumber = Time.frameCount,  // 当前帧号
                    sliderValue = lastEntry.sliderValue,  // 沿用最后的slider值
                    sliderType = lastEntry.sliderType,    // 沿用最后的slider类型
                    lastSliderType = lastEntry.sliderType, // 没有切换
                    isSwitchEvent = false,  // 标记为非切换事件
                    timeSinceLastSwitch = (float)(finalTime - lastSwitchTime).TotalSeconds,
                    inputMode = currentMode,
                    handlerIndex = currentHandlerIndex,
                    optimalValue = lastEntry.optimalValue,
                    rangeValue = lastEntry.rangeValue,
                    isInRange = lastEntry.isInRange
                };

                dataCache.Add(finalSnapshot);

                Debug.Log($"[DataLogger] Added final state snapshot: PanelDuration={finalPanelDuration:F3}s, Total entries now: {dataCache.Count}");
            }

            // 创建文件并写入数据
            using (StreamWriter writer = new StreamWriter(filePath, false))
            {
                // 写入 CSV 表头
                writer.WriteLine("AbsoluteTimestamp,PanelDuration,FrameNumber,SliderValue,SliderType,LastSliderType,IsSwitchEvent,TimeSinceLastSwitch,InputMode,HandlerIndex,OptimalValue,RangeValue,IsInRange");

                // 写入所有缓存的数据
                foreach (var entry in dataCache)
                {
                    string line = $"{entry.absoluteTimestamp},{entry.panelDuration:F3},{entry.frameNumber},{entry.sliderValue:F4},{entry.sliderType},{entry.lastSliderType},{entry.isSwitchEvent},{entry.timeSinceLastSwitch:F3},{entry.inputMode},{entry.handlerIndex},{entry.optimalValue:F4},{entry.rangeValue:F4},{entry.isInRange}";
                    writer.WriteLine(line);
                }
            }

            Debug.Log($"[DataLogger] CSV file saved successfully: {filePath}");

            // 重置记录状态
            isRecording = false;
            dataCache.Clear();

            // 重置 slider 切换追踪状态
            lastAdjustedSliderType = "";
        }
        catch (Exception e)
        {
            Debug.LogError($"[DataLogger] Error saving CSV file: {e.Message}");
        }
    }

    /// <summary>
    /// 将交互模式映射为文件名代码
    /// </summary>
    /// <param name="mode">交互模式字符串</param>
    /// <returns>C1/C2/C3 代码</returns>
    private string GetModeCode(string mode)
    {
        return mode switch
        {
            "GestureInput" => "C1",
            "ControllerInput" => "C2",
            "DynamicBindingInput" => "C3",
            _ => "C0" // 未知模式，使用 C0
        };
    }

    /// <summary>
    /// 将第二个 slider 类型映射为任务代码
    /// </summary>
    /// <param name="sliderType">Slider 参数类型字符串</param>
    /// <returns>T1/T2/T3 代码</returns>
    private string GetTaskCode(string sliderType)
    {
        return sliderType switch
        {
            "OutterAngle" => "T1",
            "InnerAngle" => "T2",
            "ShadowStrength" => "T3",
            _ => "T0" // 未知类型，使用 T0
        };
    }

}
