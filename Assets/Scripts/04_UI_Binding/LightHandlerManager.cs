using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理所有 Light Handler 的吸附行为，并在第一个 handler 吸附时实例化 Slider_Panel
/// </summary>
public class LightHandlerManager : MonoBehaviour
{
    [Header("Handler References")]
    [Tooltip("所有需要管理的 Light Handler")]
    public List<LightHandlerSnapToAnchor> lightHandlers = new();

    [Header("Slider Panel Settings")]
    [Tooltip("Slider_Panel 的 Prefab")]
    public GameObject sliderPanelPrefab;

    [Header("Event Channels")]
    [Tooltip("舞台闪光事件通道")]
    public StageFlashEventChannel stageFlashEventChannel;

    [Tooltip("Panel 生命周期事件通道")]
    public PanelLifecycleEventChannel panelLifecycleEventChannel;

    [Tooltip("Slider 数据记录事件通道")]
    public SliderDataEventChannel sliderDataEventChannel;

    [Header("Button References")]
    [Tooltip("创建 Light Handler 的按钮")]
    public GameObject lightHandlerCreateButton;

    [Tooltip("Write Data 按钮")]
    public GameObject writeDataButton;

    [Header("Dynamic Binding References")]
    [Tooltip("动态绑定管理器引用")]
    public DynamicBindingManager dynamicBindingManager;

    [Tooltip("Slider 绑定请求事件通道")]
    public SliderBindingRequestEventChannel bindingRequestChannel;

    [Tooltip("Panel 相对于 Tracker 的位置偏移（用于 DynamicBindingInput 模式）")]
    public Vector3 trackerPanelOffset = new Vector3(0f, 0.3f, 0f);

    // 已经吸附的 handler 集合
    private readonly HashSet<LightHandlerSnapToAnchor> snappedHandlers = new();

    // 实例化的 Slider_Panel
    private GameObject sliderPanelInstance;

    // 当前应该创建的 handler 索引（0, 1, 2）
    private int currentHandlerIndex = 0;

    // 缓存 anchor 引用（避免 SetActive(false) 后无法通过 tag 查找）
    private GameObject[] cachedAnchors = new GameObject[3];

    private void Start()
    {
        // 预先初始化所有单例管理器，避免运行时懒加载导致卡顿
        InitializeManagers();

        // 初始化按钮可见性：创建按钮显示，保存按钮隐藏
        UpdateButtonVisibility();

        // 缓存并隐藏所有 light anchors
        CacheAndHideAllAnchors();
    }

    /// <summary>
    /// 预先初始化所有单例管理器，避免运行时懒加载导致卡顿
    /// </summary>
    private void InitializeManagers()
    {
        // 强制初始化 DataLogger（触发单例创建和时间缓存初始化）
        var dataLogger = DataLogger.Instance;
        Debug.Log("[LightHandlerManager] DataLogger pre-initialized");

        // 强制初始化 AudioManager
        var audioManager = AudioManager.Instance;
        Debug.Log("[LightHandlerManager] AudioManager pre-initialized");

        // 强制初始化 GameManager
        var gameManager = GameManager.Instance;
        Debug.Log("[LightHandlerManager] GameManager pre-initialized");
    }

    /// <summary>
    /// 初始化时缓存并隐藏所有 light anchors
    /// </summary>
    private void CacheAndHideAllAnchors()
    {
        for (int i = 0; i < 3; i++)
        {
            string anchorTag = $"LightAnchor_{i}";
            GameObject anchor = GameObject.FindGameObjectWithTag(anchorTag);
            if (anchor != null)
            {
                cachedAnchors[i] = anchor;
                anchor.SetActive(false);
                Debug.Log($"[LightHandlerManager] Cached and hidden anchor: {anchor.name}");
            }
            else
            {
                Debug.LogWarning($"[LightHandlerManager] Anchor with tag {anchorTag} not found!");
            }
        }
    }

    /// <summary>
    /// 获取指定索引的 anchor（即使它被隐藏了）
    /// </summary>
    public GameObject GetAnchorByIndex(int index)
    {
        if (index >= 0 && index < cachedAnchors.Length)
        {
            return cachedAnchors[index];
        }
        return null;
    }

    private void OnEnable()
    {
        // 订阅所有 handler 的吸附完成事件
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
                // 先取消订阅（如果之前订阅过），防止重复订阅
                handler.OnSnapCompleted -= OnHandlerSnapped;
                // 然后订阅
                handler.OnSnapCompleted += OnHandlerSnapped;
            }
        }
    }

    private void OnDisable()
    {
        // 取消订阅所有 handler 的事件
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
                handler.OnSnapCompleted -= OnHandlerSnapped;
            }
        }

        // 如果还有panel存在，广播销毁事件以保存数据
        if (sliderPanelInstance != null && panelLifecycleEventChannel != null)
        {
            Debug.Log("[LightHandlerManager] OnDisable: Broadcasting panel destroyed event");
            panelLifecycleEventChannel.BroadcastPanelDestroyed();
        }
    }

    /// <summary>
    /// 销毁当前panel并广播销毁事件（在点击create button时调用）
    /// </summary>
    public void DestroyCurrentPanelAndSaveData()
    {
        if (sliderPanelInstance != null)
        {
            Debug.Log("[LightHandlerManager] Destroying current panel and broadcasting destroy event");

            // 广播 panel 销毁事件
            if (panelLifecycleEventChannel != null)
            {
                panelLifecycleEventChannel.BroadcastPanelDestroyed();
            }

            Destroy(sliderPanelInstance);
            sliderPanelInstance = null;
        }
    }

    /// <summary>
    /// 检查是否可以创建下一个 handler
    /// </summary>
    public bool CanCreateNextHandler()
    {
        // 如果已经创建了3个，不能再创建
        if (currentHandlerIndex >= 3)
        {
            return false;
        }

        // 检查已注册的 handler 是否都已吸附
        // 只有当已创建的所有 handler 都吸附后，才能创建下一个
        int registeredCount = lightHandlers.Count;
        int snappedCount = snappedHandlers.Count;

        bool canCreate = registeredCount == snappedCount;

        if (!canCreate)
        {
            Debug.LogWarning($"[LightHandlerManager] Cannot create next handler! Registered: {registeredCount}, Snapped: {snappedCount}");
        }

        return canCreate;
    }

    /// <summary>
    /// 获取当前应该创建的 handler 索引和对应的 anchor tag
    /// </summary>
    public (int index, string anchorTag) GetNextHandlerInfo()
    {
        if (currentHandlerIndex >= 3)
        {
            Debug.LogWarning("[LightHandlerManager] All 3 handlers already created!");
            return (-1, null);
        }

        string anchorTag = $"LightAnchor_{currentHandlerIndex}";
        return (currentHandlerIndex, anchorTag);
    }

    /// <summary>
    /// 动态注册一个新的 Light Handler（用于运行时创建的 handler）
    /// </summary>
    public void RegisterHandler(LightHandlerSnapToAnchor handler)
    {
        if (handler != null && !lightHandlers.Contains(handler))
        {
            lightHandlers.Add(handler);

            // 先取消订阅（如果之前订阅过），防止重复订阅
            handler.OnSnapCompleted -= OnHandlerSnapped;
            // 然后订阅
            handler.OnSnapCompleted += OnHandlerSnapped;

            Debug.Log($"[LightHandlerManager] Registered handler: {handler.name}");
        }
    }

    /// <summary>
    /// 当某个 handler 吸附完成时调用
    /// </summary>
    private void OnHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        // 防护：如果这个handler已经在集合中，说明已经处理过了（防止重复实例化panel）
        if (snappedHandlers.Contains(handler))
        {
            Debug.LogWarning($"[LightHandlerManager] Handler {handler.name} already snapped, ignoring duplicate event");
            return;
        }

        // 添加到已吸附集合
        snappedHandlers.Add(handler);

        Debug.Log($"[LightHandlerManager] Handler {handler.name} snapped. Total: {snappedHandlers.Count}");

        // 播放吸附音效
        PlaySnapSound();

        // 创建新的 Slider_Panel
        if (sliderPanelPrefab != null)
        {
            CreateSliderPanel(handler);
        }

        // 增加索引，准备创建下一个 handler
        currentHandlerIndex++;
        Debug.Log($"[LightHandlerManager] Next handler index: {currentHandlerIndex}");

        // 检查是否已经创建了3个面板，如果是则切换按钮可见性
        if (snappedHandlers.Count >= 3)
        {
            UpdateButtonVisibility();
        }
    }

    /// <summary>
    /// 播放吸附音效
    /// </summary>
    private void PlaySnapSound()
    {
        Debug.Log($"[LightHandlerManager] PlaySnapSound called at frame {Time.frameCount}");
        AudioManager.Instance.PlayHandlerSnap();
    }

    /// <summary>
    /// 在第一个 handler 附近创建 Slider_Panel
    /// </summary>
    private void CreateSliderPanel(LightHandlerSnapToAnchor firstHandler)
    {
        Vector3 spawnPosition;
        Quaternion spawnRotation;

        // 检查是否为 DynamicBindingInput 模式且已建立绑定
        bool shouldSpawnOnTracker = ShouldSpawnOnTracker();

        if (shouldSpawnOnTracker)
        {
            // 从 tracker 位置创建 panel
            Transform trackerTransform = GetBoundTrackerTransform();
            if (trackerTransform != null)
            {
                spawnPosition = trackerTransform.position + trackerPanelOffset;
                spawnRotation = Quaternion.identity; // 后续会调整朝向相机
                Debug.Log("[LightHandlerManager] Spawning panel on tracker (DynamicBindingInput mode with active binding)");
            }
            else
            {
                // 降级：从 anchor 创建
                Debug.LogWarning("[LightHandlerManager] Tracker not found, falling back to anchor spawn");
                Transform spawnAnchor = firstHandler.transform.Find("Panel_Spawn_Anchor");
                spawnAnchor.GetPositionAndRotation(out spawnPosition, out spawnRotation);
            }
        }
        else
        {
            // 默认行为：从 anchor 创建
            Transform spawnAnchor = firstHandler.transform.Find("Panel_Spawn_Anchor");
            spawnAnchor.GetPositionAndRotation(out spawnPosition, out spawnRotation);
            Debug.Log("[LightHandlerManager] Spawning panel on anchor (default behavior)");
        }

        // 实例化 Slider_Panel
        sliderPanelInstance = Instantiate(sliderPanelPrefab, spawnPosition, spawnRotation);

        // 根据当前模式配置 grab handler 和 slider 的交互状态
        ConfigureInteractionByMode(sliderPanelInstance);

        // 让 panel 朝向相机
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            Vector3 directionToCamera = mainCamera.transform.position - sliderPanelInstance.transform.position;
            directionToCamera.y = 0; // 忽略Y轴，只在水平面旋转

            if (directionToCamera != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(directionToCamera);
                // UI面板通常需要旋转180度才是正面朝向
                sliderPanelInstance.transform.rotation = lookRotation * Quaternion.Euler(0, 180, 0);
                Debug.Log("[LightHandlerManager] Panel rotated to face camera");
            }
        }
        else
        {
            Debug.LogWarning("[LightHandlerManager] Main camera not found, panel keeps original rotation");
        }

        // 旋转完成后，更新所有 GrabHandlerFeedback 组件的初始 transform
        GrabHandlerFeedback[] grabHandlers = sliderPanelInstance.GetComponentsInChildren<GrabHandlerFeedback>();
        foreach (var grabHandler in grabHandlers)
        {
            grabHandler.UpdateInitialTransform();
        }
        Debug.Log($"[LightHandlerManager] Updated initial transform for {grabHandlers.Length} GrabHandlerFeedback components");

        // 为这个handler创建独立的通道，实现slider和light的一对一绑定
        BindSliderToLight(sliderPanelInstance, firstHandler);

        // 广播 panel 创建事件，DataLogger 会订阅并开始记录
        if (panelLifecycleEventChannel != null)
        {
            string currentMode = GameManager.Instance.GetCurrentMode().ToString();

            // 获取第二个 slider 的类型（用于文件命名）
            string secondSliderType = GetSecondSliderType(currentHandlerIndex);

            panelLifecycleEventChannel.BroadcastPanelCreated(currentHandlerIndex, currentMode, secondSliderType);
        }

        // 在 DynamicBindingInput 模式下，如果已有活跃绑定，自动将新 panel 绑定到 tracker
        if (shouldSpawnOnTracker && bindingRequestChannel != null)
        {
            int trackerIndex = dynamicBindingManager.GetBoundTrackerIndex();
            if (trackerIndex >= 0)
            {
                // 找到 panel 上对应 intensity 的 grab handler（用于日志和一致性）
                GameObject grabHandler = FindGrabHandlerForIntensity(sliderPanelInstance);

                Debug.Log($"[LightHandlerManager] Auto-binding new panel to Tracker {trackerIndex} (DynamicBindingInput mode)");
                bindingRequestChannel.BroadcastBindingRequest(grabHandler, sliderPanelInstance, trackerIndex);
            }
        }
    }

    /// <summary>
    /// 根据handler索引和配置文件配置slider的参数类型和label文字
    /// </summary>
    private void ConfigureSliderParameters(Slider_Controller[] sliderControllers, int handlerIndex)
    {
        if (sliderControllers.Length < 2)
        {
            Debug.LogWarning($"[LightHandlerManager] Expected at least 2 sliders, found {sliderControllers.Length}");
            return;
        }

        // 从GameManager获取当前模式、配置文件和模式索引
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        SliderParameterConfig config = GameManager.Instance.GetParameterConfig();
        int currentModeIndex = GameManager.Instance.GetCurrentModeIndex();

        if (config == null)
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config found, using default configuration");
            return;
        }

        // 使用 modeIndex 获取配置（避免训练/正式模式冲突）
        SliderParameterConfig.ModeConfig modeConfig = config.GetModeConfigByIndex(currentModeIndex);
        if (modeConfig == null)
        {
            Debug.LogWarning($"[LightHandlerManager] No config found at modeIndex {currentModeIndex}");
            return;
        }

        // 确保handler索引在范围内
        if (handlerIndex < 0 || handlerIndex >= modeConfig.parameterGroups.Count)
        {
            Debug.LogWarning($"[LightHandlerManager] Handler index {handlerIndex} out of range for parameter groups");
            return;
        }

        // 获取对应的参数组
        SliderParameterConfig.ParameterGroup paramGroup = modeConfig.parameterGroups[handlerIndex];

        if (paramGroup.parameters.Count < 2)
        {
            Debug.LogWarning($"[LightHandlerManager] Parameter group {handlerIndex} has less than 2 parameters");
            return;
        }

        // 配置第一个slider
        SliderParameterConfig.ParameterSettings param1 = paramGroup.parameters[0];
        ConfigureSlider(sliderControllers[0], param1.parameterType, GetLabelKey(param1.parameterType), handlerIndex);

        // 配置第二个slider
        SliderParameterConfig.ParameterSettings param2 = paramGroup.parameters[1];
        ConfigureSlider(sliderControllers[1], param2.parameterType, GetLabelKey(param2.parameterType), handlerIndex);

        Debug.Log($"[LightHandlerManager] Handler {handlerIndex}: Configured sliders for {param1.parameterType} and {param2.parameterType}");
    }

    /// <summary>
    /// 获取第二个 slider 的参数类型（用于文件命名）
    /// </summary>
    /// <param name="handlerIndex">Handler 序号</param>
    /// <returns>第二个 slider 的参数类型字符串</returns>
    private string GetSecondSliderType(int handlerIndex)
    {
        // 从 GameManager 获取当前模式索引和配置文件
        int currentModeIndex = GameManager.Instance.GetCurrentModeIndex();
        SliderParameterConfig config = GameManager.Instance.GetParameterConfig();

        if (config == null)
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config found, returning 'Unknown'");
            return "Unknown";
        }

        // 使用 modeIndex 获取配置（避免训练/正式模式冲突）
        SliderParameterConfig.ModeConfig modeConfig = config.GetModeConfigByIndex(currentModeIndex);
        if (modeConfig == null)
        {
            Debug.LogWarning($"[LightHandlerManager] No config found at modeIndex {currentModeIndex}");
            return "Unknown";
        }

        // 确保 handler 索引在范围内
        if (handlerIndex < 0 || handlerIndex >= modeConfig.parameterGroups.Count)
        {
            Debug.LogWarning($"[LightHandlerManager] Handler index {handlerIndex} out of range");
            return "Unknown";
        }

        // 获取对应的参数组
        SliderParameterConfig.ParameterGroup paramGroup = modeConfig.parameterGroups[handlerIndex];

        if (paramGroup.parameters.Count < 2)
        {
            Debug.LogWarning($"[LightHandlerManager] Parameter group {handlerIndex} has less than 2 parameters");
            return "Unknown";
        }

        // 返回第二个参数的类型（索引 1）
        SliderParameterConfig.ParameterSettings param2 = paramGroup.parameters[1];
        return param2.parameterType.ToString();
    }

    /// <summary>
    /// 根据参数类型获取对应的label key
    /// </summary>
    private string GetLabelKey(Slider_Light_Channel.LightParameterType parameterType)
    {
        return parameterType switch
        {
            Slider_Light_Channel.LightParameterType.Intensity => "Intensity",
            Slider_Light_Channel.LightParameterType.OutterAngle => "OutterAngle",
            Slider_Light_Channel.LightParameterType.InnerAngle => "InnerAngle",
            Slider_Light_Channel.LightParameterType.ShadowStrength => "ShadowStrength",
            _ => parameterType.ToString()
        };
    }

    /// <summary>
    /// 配置单个slider的参数类型、label文字和配置参数
    /// </summary>
    private void ConfigureSlider(Slider_Controller sliderController, Slider_Light_Channel.LightParameterType parameterType, string labelKey, int handlerIndex)
    {
        // 设置参数类型
        sliderController.parameterType = parameterType;

        // 设置 handler 序号
        sliderController.handlerIndex = handlerIndex;

        // 从GameManager获取当前模式和配置文件
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        SliderParameterConfig config = GameManager.Instance.GetParameterConfig();

        if (config != null)
        {
            // 使用公共方法初始化 Slider（不再使用反射！）
            sliderController.Initialize(
                paramConfig: config,
                mode: currentMode,
                stageFlashChannel: stageFlashEventChannel,
                sliderDataChannel: sliderDataEventChannel
            );

            Debug.Log($"[LightHandlerManager] Configured slider for {parameterType} in mode {currentMode}");
        }
        else
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config assigned in GameManager");
        }

        // 查找同级的label对象
        Transform label = sliderController.transform.parent?.Find("label");
        if (label != null)
        {
            // 尝试获取Text或TextMeshPro组件
            var text = label.GetComponent<UnityEngine.UI.Text>();
            if (text != null)
            {
                text.text = GetLabelText(labelKey);
                Debug.Log($"[LightHandlerManager] Set label text to: {text.text}");
            }
            else
            {
                var tmpText = label.GetComponent<TMPro.TextMeshProUGUI>();
                if (tmpText != null)
                {
                    tmpText.text = GetLabelText(labelKey);
                    Debug.Log($"[LightHandlerManager] Set TMP label text to: {tmpText.text}");
                }
                else
                {
                    Debug.LogWarning($"[LightHandlerManager] No Text or TMP component found on label");
                }
            }
        }
        else
        {
            Debug.LogWarning($"[LightHandlerManager] label not found as sibling of {sliderController.gameObject.name}");
        }
    }

    /// <summary>
    /// 根据参数类型返回对应的中文label文字
    /// </summary>
    private string GetLabelText(string labelKey)
    {
        return labelKey switch
        {
            "Intensity" => "光强",
            "OutterAngle" => "灯光外径",
            "InnerAngle" => "灯光内径",
            "ShadowStrength" => "阴影强度",
            _ => labelKey
        };
    }

    /// <summary>
    /// 绑定panel上的slider到对应的light
    /// </summary>
    private void BindSliderToLight(GameObject panel, LightHandlerSnapToAnchor handler)
    {
        // 运行时创建一个新的通道实例
        Slider_Light_Channel newChannel = ScriptableObject.CreateInstance<Slider_Light_Channel>();

        // 找到panel上所有的Slider_Controller，设置它们的通道
        Slider_Controller[] sliderControllers = panel.GetComponentsInChildren<Slider_Controller>();

        // 根据当前handler索引设置不同的参数类型
        ConfigureSliderParameters(sliderControllers, currentHandlerIndex);

        foreach (var sliderController in sliderControllers)
        {
            sliderController.sliderLightChannel = newChannel;
        }

        Debug.Log($"[LightHandlerManager] Found {sliderControllers.Length} sliders on panel");

        // 找到对应的light（在anchor上或handler上）
        Light_Controller lightController = null;

        // 先在anchor上找
        if (handler.anchorTransform != null)
        {
            lightController = handler.anchorTransform.GetComponentInChildren<Light_Controller>();
        }

        // 如果anchor上没有，在handler上找
        if (lightController == null)
        {
            lightController = handler.GetComponentInChildren<Light_Controller>();
        }

        if (lightController != null)
        {
            // 设置light的通道
            lightController.sliderLightChannel = newChannel;
            Debug.Log($"[LightHandlerManager] Bound sliders to light: {lightController.gameObject.name}");

            // 设置灯光的初始参数（使用配置文件中的后2个参数）
            SetLightInitialParameters(lightController, currentHandlerIndex);
        }
        else
        {
            Debug.LogWarning("[LightHandlerManager] Light_Controller not found for this handler!");
        }
    }

    /// <summary>
    /// 根据配置文件设置灯光的初始参数（使用参数组中的后2个参数）
    /// </summary>
    private void SetLightInitialParameters(Light_Controller lightController, int handlerIndex)
    {
        if (lightController == null)
        {
            Debug.LogWarning("[LightHandlerManager] Light_Controller is null, cannot set initial parameters");
            return;
        }

        // 从GameManager获取当前模式、配置文件和模式索引
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        SliderParameterConfig config = GameManager.Instance.GetParameterConfig();
        int currentModeIndex = GameManager.Instance.GetCurrentModeIndex();

        if (config == null)
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config found, skipping initial parameter setup");
            return;
        }

        // 使用 modeIndex 获取配置（避免训练/正式模式冲突）
        SliderParameterConfig.ModeConfig modeConfig = config.GetModeConfigByIndex(currentModeIndex);
        if (modeConfig == null)
        {
            Debug.LogWarning($"[LightHandlerManager] No config found at modeIndex {currentModeIndex}");
            return;
        }

        // 确保handler索引在范围内
        if (handlerIndex < 0 || handlerIndex >= modeConfig.parameterGroups.Count)
        {
            Debug.LogWarning($"[LightHandlerManager] Handler index {handlerIndex} out of range for parameter groups");
            return;
        }

        // 获取对应的参数组
        SliderParameterConfig.ParameterGroup paramGroup = modeConfig.parameterGroups[handlerIndex];

        if (paramGroup.parameters.Count < 4)
        {
            Debug.LogWarning($"[LightHandlerManager] Parameter group {handlerIndex} has less than 4 parameters, skipping initial parameter setup");
            return;
        }

        // 获取灯光组件
        Light light = lightController.GetComponentInChildren<Light>();
        if (light == null)
        {
            Debug.LogWarning("[LightHandlerManager] Light component not found, cannot set initial parameters");
            return;
        }

        // 读取后2个参数（索引2和3）并设置灯光初始值
        SliderParameterConfig.ParameterSettings param3 = paramGroup.parameters[2];
        SliderParameterConfig.ParameterSettings param4 = paramGroup.parameters[3];

        // 应用第3个参数
        ApplyLightParameter(light, param3.parameterType, param3.optimalValue);

        // 应用第4个参数
        ApplyLightParameter(light, param4.parameterType, param4.optimalValue);

        Debug.Log($"[LightHandlerManager] Handler {handlerIndex}: Set initial light parameters - {param3.parameterType}={param3.optimalValue}, {param4.parameterType}={param4.optimalValue}");
    }

    /// <summary>
    /// 应用单个灯光参数（与 Light_Controller 中的逻辑保持一致）
    /// </summary>
    private void ApplyLightParameter(Light light, Slider_Light_Channel.LightParameterType parameterType, float value)
    {
        switch (parameterType)
        {
            case Slider_Light_Channel.LightParameterType.Intensity:
                // Intensity 范围: 0 到 0.15
                light.intensity = value * 0.15f;
                break;
            case Slider_Light_Channel.LightParameterType.OutterAngle:
                // OutterAngle 范围: 0 到 140
                light.spotAngle = value * 140f;
                break;
            case Slider_Light_Channel.LightParameterType.InnerAngle:
                // InnerAngle 范围: 0 到 100
                light.innerSpotAngle = value * 100f;
                break;
            case Slider_Light_Channel.LightParameterType.ShadowStrength:
                // ShadowStrength 范围: 0 到 1
                light.shadowStrength = value;
                break;
        }
    }

    /// <summary>
    /// 获取已吸附的 handler 数量
    /// </summary>
    public int GetSnappedHandlerCount()
    {
        return snappedHandlers.Count;
    }

    /// <summary>
    /// 验证当前 panel 中所有 slider 的值是否都大于指定的最小值
    /// </summary>
    /// <param name="minValue">最小值阈值（默认 0.1）</param>
    /// <returns>如果所有 slider 都大于最小值返回 true，否则返回 false</returns>
    public bool AreAllSlidersAboveMinimum(float minValue = 0.1f)
    {
        // 如果当前没有 panel，说明是第一次创建，不需要验证，返回 true
        if (sliderPanelInstance == null)
        {
            Debug.Log("[LightHandlerManager] No active panel (first creation), skipping validation");
            return true;
        }

        // 获取 panel 上的所有 Slider 组件
        UnityEngine.UI.Slider[] sliders = sliderPanelInstance.GetComponentsInChildren<UnityEngine.UI.Slider>();

        if (sliders.Length == 0)
        {
            Debug.LogWarning("[LightHandlerManager] No sliders found in current panel");
            return true; // 没有 slider 就不需要验证，返回 true
        }

        // 检查每个 slider 的值
        for (int i = 0; i < sliders.Length; i++)
        {
            float sliderValue = sliders[i].value;
            if (sliderValue <= minValue)
            {
                Debug.LogWarning($"[LightHandlerManager] Slider {i} value ({sliderValue:F3}) is not above minimum ({minValue:F3})");
                return false;
            }
        }

        Debug.Log($"[LightHandlerManager] All {sliders.Length} sliders are above minimum value ({minValue:F3})");
        return true;
    }

    /// <summary>
    /// 检查某个 handler 是否已吸附
    /// </summary>
    public bool IsHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        return snappedHandlers.Contains(handler);
    }

    /// <summary>
    /// 重置所有状态（可用于重新开始流程）
    /// </summary>
    public void ResetAllHandlers()
    {
        // 销毁所有已注册的 handler 物体
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
                Debug.Log($"[LightHandlerManager] Destroying handler: {handler.gameObject.name}");
                Destroy(handler.gameObject);
            }
        }

        // 清空集合
        lightHandlers.Clear();
        snappedHandlers.Clear();
        currentHandlerIndex = 0;

        if (sliderPanelInstance != null)
        {
            Debug.Log("[LightHandlerManager] ResetAllHandlers: Broadcasting panel destroyed event");

            // 广播 panel 销毁事件
            if (panelLifecycleEventChannel != null)
            {
                panelLifecycleEventChannel.BroadcastPanelDestroyed();
            }

            Destroy(sliderPanelInstance);
            sliderPanelInstance = null;
        }

        // 恢复按钮初始状态
        UpdateButtonVisibility();

        // 重新隐藏所有 anchors
        for (int i = 0; i < cachedAnchors.Length; i++)
        {
            if (cachedAnchors[i] != null)
            {
                cachedAnchors[i].SetActive(false);
            }
        }

        Debug.Log("[LightHandlerManager] All handlers reset. Index back to 0.");
    }

    /// <summary>
    /// 更新按钮可见性：
    /// - snappedHandlers < 3: 显示创建按钮，隐藏保存按钮
    /// - snappedHandlers >= 3: 隐藏创建按钮，显示保存按钮
    /// </summary>
    private void UpdateButtonVisibility()
    {
        bool allPanelsCreated = snappedHandlers.Count >= 3;

        if (lightHandlerCreateButton != null)
        {
            lightHandlerCreateButton.SetActive(!allPanelsCreated);
        }

        if (writeDataButton != null)
        {
            writeDataButton.SetActive(allPanelsCreated);
        }

        Debug.Log($"[LightHandlerManager] Button visibility updated: CreateButton={!allPanelsCreated}, WriteButton={allPanelsCreated}");
    }

    /// <summary>
    /// 查找 panel 上对应 intensity 参数的 grab handler
    /// </summary>
    private GameObject FindGrabHandlerForIntensity(GameObject panel)
    {
        if (panel == null)
            return null;

        // 获取 DynamicBindingManager 的目标 slider 类型（通常是 Intensity）
        // 由于我们无法直接访问 DynamicBindingManager 的私有字段，这里直接查找 intensity slider

        Slider_Controller[] sliders = panel.GetComponentsInChildren<Slider_Controller>();
        Slider_Controller intensitySlider = null;

        // 查找 intensity 类型的 slider
        foreach (var slider in sliders)
        {
            if (slider.parameterType == Slider_Light_Channel.LightParameterType.Intensity)
            {
                intensitySlider = slider;
                break;
            }
        }

        // 如果找到了 intensity slider，尝试在同一层级或父级找到对应的 grab handler
        if (intensitySlider != null)
        {
            // 先在 slider 的父对象上查找
            Transform parent = intensitySlider.transform.parent;
            if (parent != null)
            {
                GrabHandlerFeedback grabHandler = parent.GetComponentInChildren<GrabHandlerFeedback>();
                if (grabHandler != null)
                {
                    Debug.Log($"[LightHandlerManager] Found GrabHandler for intensity slider: {grabHandler.gameObject.name}");
                    return grabHandler.gameObject;
                }
            }
        }

        // 降级方案：返回 panel 上的第一个 GrabHandlerFeedback
        GrabHandlerFeedback[] allGrabHandlers = panel.GetComponentsInChildren<GrabHandlerFeedback>();
        if (allGrabHandlers.Length > 0)
        {
            Debug.Log($"[LightHandlerManager] Using first GrabHandler: {allGrabHandlers[0].gameObject.name}");
            return allGrabHandlers[0].gameObject;
        }

        Debug.LogWarning("[LightHandlerManager] No GrabHandler found on panel");
        return null;
    }

    /// <summary>
    /// 判断是否应该在 tracker 上创建 panel（DynamicBindingInput 模式且已建立绑定）
    /// </summary>
    private bool ShouldSpawnOnTracker()
    {
        // 检查是否为 DynamicBindingInput 模式
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        if (currentMode != SliderParameterConfig.InteractionMode.DynamicBindingInput)
        {
            return false;
        }

        // 检查 DynamicBindingManager 是否存在并且已激活绑定
        if (dynamicBindingManager == null)
        {
            Debug.LogWarning("[LightHandlerManager] DynamicBindingManager reference is null");
            return false;
        }

        bool isBindingActive = dynamicBindingManager.IsBindingActive();
        Debug.Log($"[LightHandlerManager] ShouldSpawnOnTracker: Mode={currentMode}, BindingActive={isBindingActive}");
        return isBindingActive;
    }

    /// <summary>
    /// 获取当前绑定的 tracker Transform
    /// </summary>
    private Transform GetBoundTrackerTransform()
    {
        if (dynamicBindingManager == null)
        {
            return null;
        }

        int trackerIndex = dynamicBindingManager.GetBoundTrackerIndex();
        if (trackerIndex < 0)
        {
            Debug.LogWarning("[LightHandlerManager] No tracker bound (index < 0)");
            return null;
        }

        // 查找对应的 tracker Transform
        TrackerIdentifier[] identifiers = FindObjectsOfType<TrackerIdentifier>();
        foreach (var identifier in identifiers)
        {
            if (identifier.GetTrackerIndex() == trackerIndex)
            {
                Debug.Log($"[LightHandlerManager] Found tracker {trackerIndex} at position {identifier.transform.position}");
                return identifier.transform;
            }
        }

        Debug.LogWarning($"[LightHandlerManager] Tracker {trackerIndex} not found in scene");
        return null;
    }

    /// <summary>
    /// 根据当前模式配置 grab handler 和 slider 的交互状态
    /// </summary>
    private void ConfigureInteractionByMode(GameObject panelInstance)
    {
        if (panelInstance == null)
        {
            Debug.LogWarning("[LightHandlerManager] Panel instance is null, cannot configure interactions");
            return;
        }

        // 获取当前模式
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();

        // 在 DynamicBindingInput 模式下：启用 grab handler，禁用 slider 手势交互
        // 在其他模式下：禁用 grab handler，启用 slider 手势交互
        bool isDynamicBindingMode = (currentMode == SliderParameterConfig.InteractionMode.DynamicBindingInput);

        // 配置 grab handler
        ConfigureGrabHandler(panelInstance, isDynamicBindingMode);

        // 配置 slider 交互状态
        ConfigureSliderInteraction(panelInstance, !isDynamicBindingMode);

        Debug.Log($"[LightHandlerManager] Configured panel interactions for mode: {currentMode} (GrabHandler: {isDynamicBindingMode}, SliderInteraction: {!isDynamicBindingMode})");
    }

    /// <summary>
    /// 配置 grab handler 的组件启用状态
    /// </summary>
    private void ConfigureGrabHandler(GameObject panelInstance, bool shouldEnable)
    {
        // 查找 Canvas_grab_handler 对象
        Transform canvasGrabHandler = FindCanvasGrabHandler(panelInstance.transform);
        if (canvasGrabHandler == null)
        {
            Debug.LogWarning("[LightHandlerManager] Canvas_grab_handler not found in panel");
            return;
        }

        // 获取 MeshRenderer 组件 - 在所有模式下都禁用（不显示 mesh）
        MeshRenderer meshRenderer = canvasGrabHandler.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }

        // 获取 XRGrabInteractable 组件 - 根据模式控制
        UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable =
            canvasGrabHandler.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.enabled = shouldEnable;
        }

        Debug.Log($"[LightHandlerManager] Canvas_grab_handler: MeshRenderer=disabled (always), XRGrabInteractable={(shouldEnable ? "enabled" : "disabled")}");
    }

    /// <summary>
    /// 配置 slider 的交互状态
    /// </summary>
    private void ConfigureSliderInteraction(GameObject panelInstance, bool shouldBeInteractable)
    {
        // 获取 panel 上所有的 Slider 组件
        UnityEngine.UI.Slider[] sliders = panelInstance.GetComponentsInChildren<UnityEngine.UI.Slider>();

        if (sliders.Length == 0)
        {
            Debug.LogWarning("[LightHandlerManager] No sliders found in panel");
            return;
        }

        // 设置每个 slider 的 interactable 属性
        foreach (var slider in sliders)
        {
            slider.interactable = shouldBeInteractable;
        }

        Debug.Log($"[LightHandlerManager] Configured {sliders.Length} sliders: interactable = {shouldBeInteractable}");
    }

    /// <summary>
    /// 递归查找 Canvas_grab_handler 对象
    /// </summary>
    private Transform FindCanvasGrabHandler(Transform parent)
    {
        // 检查当前对象
        if (parent.name == "Canvas_grab_handler")
        {
            return parent;
        }

        // 递归查找子对象
        foreach (Transform child in parent)
        {
            Transform result = FindCanvasGrabHandler(child);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }
}
