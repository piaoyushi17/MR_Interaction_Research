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

    // 已经吸附的 handler 集合
    private readonly HashSet<LightHandlerSnapToAnchor> snappedHandlers = new();

    // 实例化的 Slider_Panel
    private GameObject sliderPanelInstance;

    // 当前应该创建的 handler 索引（0, 1, 2）
    private int currentHandlerIndex = 0;

    private void Start()
    {
        // 初始化按钮可见性：创建按钮显示，保存按钮隐藏
        UpdateButtonVisibility();
    }

    private void OnEnable()
    {
        // 订阅所有 handler 的吸附完成事件
        foreach (var handler in lightHandlers)
        {
            if (handler != null)
            {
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
            handler.OnSnapCompleted += OnHandlerSnapped;
        }
    }

    /// <summary>
    /// 当某个 handler 吸附完成时调用
    /// </summary>
    private void OnHandlerSnapped(LightHandlerSnapToAnchor handler)
    {
        // 添加到已吸附集合
        snappedHandlers.Add(handler);

        Debug.Log($"[LightHandlerManager] Handler {handler.name} snapped. Total: {snappedHandlers.Count}");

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
    /// 在第一个 handler 附近创建 Slider_Panel
    /// </summary>
    private void CreateSliderPanel(LightHandlerSnapToAnchor firstHandler)
    {
        Transform spawnAnchor = firstHandler.transform.Find("Panel_Spawn_Anchor");

        spawnAnchor.GetPositionAndRotation(out Vector3 spawnPosition, out Quaternion spawnRotation);

        // 实例化 Slider_Panel
        sliderPanelInstance = Instantiate(sliderPanelPrefab, spawnPosition, spawnRotation);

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
            panelLifecycleEventChannel.BroadcastPanelCreated(currentHandlerIndex, currentMode);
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

        // 从GameManager获取当前模式和配置文件
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();
        SliderParameterConfig config = GameManager.Instance.GetParameterConfig();

        if (config == null)
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config found, using default configuration");
            return;
        }

        // 获取当前模式的配置
        SliderParameterConfig.ModeConfig modeConfig = config.GetModeConfig(currentMode);
        if (modeConfig == null)
        {
            Debug.LogWarning($"[LightHandlerManager] No config found for mode {currentMode}");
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
            // 使用反射设置config字段（因为它是private）
            var configField = typeof(Slider_Controller).GetField("config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (configField != null)
            {
                configField.SetValue(sliderController, config);
            }

            // 设置当前模式
            var modeField = typeof(Slider_Controller).GetField("currentMode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (modeField != null)
            {
                modeField.SetValue(sliderController, currentMode);
            }

            // 设置舞台闪光事件通道
            var stageFlashEventChannelField = typeof(Slider_Controller).GetField("stageFlashEventChannel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (stageFlashEventChannelField != null && stageFlashEventChannel != null)
            {
                stageFlashEventChannelField.SetValue(sliderController, stageFlashEventChannel);
                Debug.Log($"[LightHandlerManager] Injected stage flash event channel to slider");
            }

            // 设置数据记录事件通道
            var sliderDataEventChannelField = typeof(Slider_Controller).GetField("sliderDataEventChannel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (sliderDataEventChannelField != null && sliderDataEventChannel != null)
            {
                sliderDataEventChannelField.SetValue(sliderController, sliderDataEventChannel);
                Debug.Log($"[LightHandlerManager] Injected slider data event channel to slider");
            }

            // 加载配置参数
            sliderController.LoadParametersFromConfig();
            Debug.Log($"[LightHandlerManager] Configured slider for {parameterType} in mode {currentMode}");
        }
        else
        {
            Debug.LogWarning("[LightHandlerManager] No parameter config assigned in GameManager");
        }

        // 查找同级的label1对象
        Transform label1 = sliderController.transform.parent?.Find("label1");
        if (label1 != null)
        {
            // 尝试获取Text或TextMeshPro组件
            var text = label1.GetComponent<UnityEngine.UI.Text>();
            if (text != null)
            {
                text.text = GetLabelText(labelKey);
                Debug.Log($"[LightHandlerManager] Set label text to: {text.text}");
            }
            else
            {
                var tmpText = label1.GetComponent<TMPro.TextMeshProUGUI>();
                if (tmpText != null)
                {
                    tmpText.text = GetLabelText(labelKey);
                    Debug.Log($"[LightHandlerManager] Set TMP label text to: {tmpText.text}");
                }
                else
                {
                    Debug.LogWarning($"[LightHandlerManager] No Text or TMP component found on label1");
                }
            }
        }
        else
        {
            Debug.LogWarning($"[LightHandlerManager] label1 not found as sibling of {sliderController.gameObject.name}");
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
        }
        else
        {
            Debug.LogWarning("[LightHandlerManager] Light_Controller not found for this handler!");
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
}
