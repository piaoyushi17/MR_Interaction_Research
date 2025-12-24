using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 动态绑定管理器：管理 tracker 与 slider 的绑定关系
/// </summary>
public class DynamicBindingManager : MonoBehaviour
{
    /// <summary>
    /// 绑定状态变化事件（静态，用于其他组件监听）
    /// bool: 是否激活绑定
    /// </summary>
    public static event System.Action<bool> OnBindingStateChanged;

    [Header("Event Channels")]
    [Tooltip("绑定请求事件通道")]
    [SerializeField] private SliderBindingRequestEventChannel bindingRequestChannel;

    [Tooltip("Tracker 数据事件通道")]
    [SerializeField] private TrackerDataEventChannel trackerDataChannel;

    [Header("Binding Configuration")]
    [Tooltip("绑定时控制哪个类型的 Slider")]
    [SerializeField] private Slider_Light_Channel.LightParameterType targetSliderType
        = Slider_Light_Channel.LightParameterType.Intensity;

    [Header("Tracker Mounting Configuration")]
    [Tooltip("勾选此项表示 tracker 固定在水杯顶面中心（Z轴向上），不勾选表示固定在侧面（传统方式）")]
    [SerializeField] private bool mountedOnTop = false;

    [Header("Rotation Mapping")]
    [Tooltip("完整旋转角度（例如 720° = 2圈 = slider 从 0 到 1）")]
    [SerializeField] private float fullRotationDegrees = 720f;

    [Header("Panel Follow Settings")]
    [Tooltip("Grab Handler 相对于 Tracker 的高度偏移（正值向上，负值向下）")]
    [SerializeField] private float grabHandlerHeightOffset = 0.05f;

    [Tooltip("防抖动：位置变化阈值（米）。小于此值的抖动会被忽略")]
    [Range(0f, 0.1f)]
    [SerializeField] private float positionChangeThreshold = 0.01f;

    [Header("Slider Container Layout")]
    [Tooltip("建立动态绑定后，两个 Slider_Container 之间的间距（米）。0 表示保持原始布局")]
    [SerializeField] private float containerSpacing = 0.1f;

    [Tooltip("位置跟随平滑速度（0 = 无平滑，值越大越快）")]
    [Range(0f, 20f)]
    [SerializeField] private float positionSmoothSpeed = 5f;

    [Header("Rotation Follow Settings")]
    [Tooltip("防抖动：旋转角度变化阈值（度）。小于此值的角度变化会被忽略")]
    [Range(0f, 30f)]
    [SerializeField] private float rotationChangeThreshold = 10f;

    [Tooltip("旋转跟随平滑速度（0 = 无平滑，值越大越快）")]
    [Range(0f, 20f)]
    [SerializeField] private float rotationSmoothSpeed = 5f;

    [Tooltip("只在水平面旋转（忽略 Y 轴差异）")]
    [SerializeField] private bool horizontalRotationOnly = true;

    // === 绑定状态 ===
    private bool isBindingActive = false;
    private int boundTrackerIndex = -1;
    private GameObject boundSliderPanel;
    private Transform boundGrabHandler;         // Canvas_grab_handler 的 Transform（需要设置位置和旋转的对象）
    private UnityEngine.UI.Slider boundSlider;  // 当前绑定的主 slider（用于其他模式）
    private UnityEngine.UI.Slider slider0;      // Panel 中的第 0 个 slider
    private UnityEngine.UI.Slider slider1;      // Panel 中的第 1 个 slider
    private Transform boundTrackerTransform;
    private Camera mainCamera;
    private UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable boundGrabInteractable;  // 用于在建立绑定后禁用抓取

    // === 旋转计算变量 ===
    private bool isFirstFrame = true;
    private float previousYAngle = 0f;
    private float totalYRotation = 0f;

    // === 防抖动变量 ===
    private Vector3 lastValidTargetPosition;  // 上一次有效的目标位置
    private bool hasValidTargetPosition = false;  // 是否已有有效目标位置

    private Quaternion lastValidTargetRotation;  // 上一次有效的目标旋转
    private bool hasValidTargetRotation = false;  // 是否已有有效目标旋转

    // === Slider 切换相关（状态机模式）===
    private GameObject sliderBg0;  // 左倾选择的 slider
    private GameObject sliderBg1;  // 右倾选择的 slider

    // 状态机
    private enum TiltState
    {
        Adjusting,  // 调节模式：水平旋转调节当前激活的slider
        Selecting   // 选择模式：倾斜选择要调节哪个slider
    }
    private TiltState currentTiltState = TiltState.Adjusting;

    [Header("Tilt Selection Settings")]
    [Tooltip("调节安全区：只有倾斜角度小于此值时才允许调节 slider（度）")]
    [SerializeField] private float adjustmentSafeZone = 2f;
    [Tooltip("进入选择模式的倾斜角度阈值（度）")]
    [SerializeField] private float tiltThreshold = 15f;
    [Tooltip("回到调节模式的回正角度阈值（度）")]
    [SerializeField] private float returnThreshold = 5f;
    [Tooltip("倾斜方向判断的死区（避免中心抖动）")]
    [SerializeField] private float directionDeadzone = 0.2f;
    [Tooltip("回正后的冷却时长（秒）。在冷却期间，不能再次进入选择模式，也不能调节数值")]
    [SerializeField] private float returnCooldownDuration = 0.3f;

    // === 防抖优化变量 ===
    private int lockedSliderIndex = -1;  // 记录首次选择的 slider 索引（-1 表示未锁定，0 表示左，1 表示右）
    private float cooldownEndTime = 0f;  // 冷却结束时间（使用 Time.time）
    private bool isInCooldown => Time.time < cooldownEndTime;  // 是否在冷却期

    [Header("Debug Visualization")]
    [Tooltip("是否显示 tracker 的 XYZ 轴线（用于调试）")]
    [SerializeField] private bool showDebugAxes = true;
    [Tooltip("调试轴线的长度")]
    [SerializeField] private float debugAxisLength = 0.2f;
    [Tooltip("调试轴线的宽度")]
    [SerializeField] private float debugAxisWidth = 0.005f;

    // LineRenderer 用于绘制轴线
    private LineRenderer xAxisLine;
    private LineRenderer yAxisLine;
    private LineRenderer zAxisLine;
    private GameObject debugAxesContainer;

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Main camera not found!");
        }
    }

    private void OnEnable()
    {
        // 订阅绑定请求事件
        if (bindingRequestChannel != null)
        {
            bindingRequestChannel.OnBindingRequested += OnBindingRequested;
            bindingRequestChannel.OnUnbindingRequested += OnUnbindingRequested;
        }

        // 订阅 tracker 数据事件
        if (trackerDataChannel != null)
        {
            trackerDataChannel.OnTrackerRotationUpdated += OnTrackerRotationReceived;
        }

        // 订阅 tracker 实例化事件，用于调试可视化
        if (showDebugAxes)
        {
            ObjectTrackerManager.OnTrackerObjectInstantiated += OnTrackerInstantiatedForDebug;
        }
    }

    private void OnDisable()
    {
        if (bindingRequestChannel != null)
        {
            bindingRequestChannel.OnBindingRequested -= OnBindingRequested;
            bindingRequestChannel.OnUnbindingRequested -= OnUnbindingRequested;
        }

        if (trackerDataChannel != null)
        {
            trackerDataChannel.OnTrackerRotationUpdated -= OnTrackerRotationReceived;
        }

        // 取消订阅 tracker 实例化事件
        ObjectTrackerManager.OnTrackerObjectInstantiated -= OnTrackerInstantiatedForDebug;

        // 清理调试轴线
        CleanupDebugAxes();
    }

    /// <summary>
    /// 处理绑定请求
    /// </summary>
    private void OnBindingRequested(GameObject grabHandler, GameObject sliderPanel, int trackerIndex)
    {
        // 如果已经有绑定，先解绑
        if (isBindingActive)
        {
            Debug.LogWarning("[DynamicBindingManager] Already bound, unbinding previous binding");
            Unbind();
        }

        // 建立新的绑定
        BindTrackerToSlider(grabHandler, sliderPanel, trackerIndex);
    }

    /// <summary>
    /// 处理解绑请求
    /// </summary>
    private void OnUnbindingRequested()
    {
        Unbind();
    }

    /// <summary>
    /// 建立 tracker 到 slider 的绑定
    /// </summary>
    private void BindTrackerToSlider(GameObject grabHandler, GameObject sliderPanel, int trackerIndex)
    {
        // 查找目标类型的 slider（用于非 DynamicBindingInput 模式）
        Slider_Controller[] sliders = sliderPanel.GetComponentsInChildren<Slider_Controller>();
        UnityEngine.UI.Slider targetSlider = null;

        foreach (var sliderController in sliders)
        {
            if (sliderController.parameterType == targetSliderType)
            {
                targetSlider = sliderController.GetComponent<UnityEngine.UI.Slider>();
                if (targetSlider != null)
                    break;
            }
        }

        if (targetSlider == null)
        {
            Debug.LogError($"[DynamicBindingManager] Failed to bind: {targetSliderType} slider not found in panel");
            return;
        }

        // 查找对应的 tracker Transform
        Transform trackerTransform = FindTrackerByIndex(trackerIndex);
        if (trackerTransform == null)
        {
            Debug.LogError($"[DynamicBindingManager] Failed to bind: Tracker {trackerIndex} not found");
            return;
        }

        // 查找 Canvas_grab_handler（应该是 sliderPanel 的第一个子对象）
        Transform grabHandlerTransform = sliderPanel.transform.Find("Canvas_grab_handler");
        if (grabHandlerTransform == null)
        {
            Debug.LogError("[DynamicBindingManager] Failed to bind: Canvas_grab_handler not found in panel");
            return;
        }

        // 查找并禁用 XRGrabInteractable 组件
        UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable grabInteractable =
            grabHandlerTransform.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
            Debug.Log("[DynamicBindingManager] Disabled XRGrabInteractable on Canvas_grab_handler");
        }
        else
        {
            Debug.LogWarning("[DynamicBindingManager] XRGrabInteractable not found on Canvas_grab_handler");
        }

        // 保存绑定状态
        boundTrackerIndex = trackerIndex;
        boundSliderPanel = sliderPanel;
        boundGrabHandler = grabHandlerTransform;
        boundSlider = targetSlider;
        boundTrackerTransform = trackerTransform;
        boundGrabInteractable = grabInteractable;  // 保存引用以便后续重新启用
        isBindingActive = true;

        // 重置旋转计算，从当前 slider 值开始
        isFirstFrame = true;
        totalYRotation = boundSlider.value * fullRotationDegrees;

        // 重置防抖动状态（每次绑定时重新开始）
        hasValidTargetPosition = false;
        hasValidTargetRotation = false;

        // 查找 slider_bg0、slider_bg1 以及对应的两个 slider 组件
        FindSliderBackgrounds(sliderPanel);

        // 调整两个 Slider_Container 的布局（从上下排列变成左右排列）
        // 注意：anchoredPosition 是相对于 anchor 的本地坐标，与 scale 无关，可以立即调整
        AdjustSliderContainerLayout(sliderPanel);

        // 如果启用了调试且轴线还未创建，现在创建
        if (showDebugAxes && debugAxesContainer == null)
        {
            CreateDebugAxes();
        }

        Debug.Log($"[DynamicBindingManager] Binding established: Tracker {trackerIndex} → {targetSliderType} slider (current value: {boundSlider.value:F2})");

        // 播放绑定音效
        PlayBindingSound();

        // 广播绑定状态变化事件
        OnBindingStateChanged?.Invoke(true);
    }

    /// <summary>
    /// 播放动态绑定音效
    /// </summary>
    private void PlayBindingSound()
    {
        AudioManager.Instance.PlayDynamicBinding();
    }

    /// <summary>
    /// 根据索引查找 tracker Transform
    /// </summary>
    private Transform FindTrackerByIndex(int trackerIndex)
    {
        // 查找所有带 TrackerIdentifier 组件的对象
        TrackerIdentifier[] identifiers = FindObjectsOfType<TrackerIdentifier>();
        foreach (var identifier in identifiers)
        {
            if (identifier.GetTrackerIndex() == trackerIndex)
            {
                return identifier.transform;
            }
        }
        return null;
    }

    /// <summary>
    /// 重置绑定（用于模式切换时强制解绑，例如从训练阶段切换到正式阶段）
    /// </summary>
    public void ResetBinding()
    {
        if (isBindingActive)
        {
            Debug.LogWarning("[DynamicBindingManager] Resetting binding for mode transition");
            Unbind();
        }
        else
        {
            Debug.Log("[DynamicBindingManager] No active binding to reset");
        }
    }

    /// <summary>
    /// 解除绑定
    /// </summary>
    private void Unbind()
    {
        if (!isBindingActive)
        {
            Debug.LogWarning("[DynamicBindingManager] No active binding to unbind");
            return;
        }

        Debug.Log($"[DynamicBindingManager] Unbinding: Tracker {boundTrackerIndex} from {targetSliderType} slider");

        // 重新启用 XRGrabInteractable 组件
        if (boundGrabInteractable != null)
        {
            boundGrabInteractable.enabled = true;
            Debug.Log("[DynamicBindingManager] Re-enabled XRGrabInteractable on Canvas_grab_handler");
        }

        // 清除绑定状态
        isBindingActive = false;
        boundTrackerIndex = -1;
        boundSliderPanel = null;
        boundGrabHandler = null;
        boundSlider = null;
        boundGrabInteractable = null;  // 清除引用
        // 注意：不清除 boundTrackerTransform，因为调试轴线还需要它
        isFirstFrame = true;
        totalYRotation = 0f;
        previousYAngle = 0f;

        // 重置防抖动状态
        hasValidTargetPosition = false;
        hasValidTargetRotation = false;

        // 重置状态机
        currentTiltState = TiltState.Adjusting;

        // 重置防抖优化状态
        lockedSliderIndex = -1;
        cooldownEndTime = 0f;

        // 清除 slider 引用
        sliderBg0 = null;
        sliderBg1 = null;
        slider0 = null;
        slider1 = null;

        // 广播绑定状态变化事件
        OnBindingStateChanged?.Invoke(false);
    }

    /// <summary>
    /// 接收 tracker 旋转数据
    /// </summary>
    private void OnTrackerRotationReceived(int trackerIndex, Quaternion rotation)
    {
        // 只处理已绑定的 tracker
        if (!isBindingActive || trackerIndex != boundTrackerIndex || boundSlider == null)
            return;

        ProcessRotation(rotation);
    }

    /// <summary>
    /// 处理旋转数据并更新 slider
    /// </summary>
    private void ProcessRotation(Quaternion rotation)
    {
        // 根据安装方式选择计算角度的方法
        float currentYAngle;
        if (mountedOnTop)
        {
            // 新方式：tracker 固定在顶面，计算 X 轴在水平面上的旋转量
            currentYAngle = CalculateHorizontalXAxisRotation(rotation);
        }
        else
        {
            // 传统方式：tracker 固定在侧面，使用 Y 轴旋转
            currentYAngle = rotation.eulerAngles.y;
        }

        if (isFirstFrame)
        {
            previousYAngle = currentYAngle;
            isFirstFrame = false;
            Debug.Log($"[DynamicBindingManager] First frame initialized. Mode: {(mountedOnTop ? "Top-mounted" : "Side-mounted")}, Initial angle: {currentYAngle:F2}°");
            return;
        }

        // 计算当前倾斜角度（用于判断是否允许调节）
        float currentTiltAngle = CalculateCurrentTiltAngle();

        // 根据 tracker 的倾斜处理状态机（只在 DynamicBindingInput 模式下）
        if (GameManager.Instance != null &&
            GameManager.Instance.GetCurrentMode() == SliderParameterConfig.InteractionMode.DynamicBindingInput)
        {
            HandleTiltStateMachine(rotation);
        }

        // 根据水平旋转调节 slider 值
        // 无论顶面还是侧面安装，都只有在 Adjusting 状态下才能调节
        // 【优化1】在冷却期间也不能调节数值
        // 【优化2】只有倾斜角度在安全区内（接近垂直）才允许调节，防止倾斜过程中的误触发
        bool isInSafeZone = currentTiltAngle < adjustmentSafeZone;
        if (currentTiltState == TiltState.Adjusting && !isInCooldown && isInSafeZone)
        {
            // 计算角度变化（用于调节 slider 值）
            float deltaYAngle = Mathf.DeltaAngle(previousYAngle, currentYAngle);

            // 过滤极小抖动
            if (Mathf.Abs(deltaYAngle) > 0.01f)
            {
                totalYRotation += deltaYAngle;

                // 限制旋转范围
                totalYRotation = Mathf.Clamp(totalYRotation, 0f, fullRotationDegrees);

                // 转换为 0-1 的进度值
                float normalizedValue = totalYRotation / fullRotationDegrees;

                // 根据当前模式和激活的 slider 设置值
                if (GameManager.Instance != null &&
                    GameManager.Instance.GetCurrentMode() == SliderParameterConfig.InteractionMode.DynamicBindingInput)
                {
                    // DynamicBindingInput 模式：根据激活的 slider_bg 决定调节哪个 slider
                    if (sliderBg0 != null && sliderBg0.activeSelf && slider0 != null)
                    {
                        slider0.value = normalizedValue;
                    }
                    else if (sliderBg1 != null && sliderBg1.activeSelf && slider1 != null)
                    {
                        slider1.value = normalizedValue;
                    }
                }
                else
                {
                    // 其他模式：使用 boundSlider
                    if (boundSlider != null)
                    {
                        boundSlider.value = normalizedValue;
                    }
                }
            }
        }
        else
        {
            // 以下情况阻止 slider 调节：
            // 1. Selecting 状态（用户正在倾斜选择 slider）
            // 2. 冷却期间（刚从 Selecting 返回）
            // 3. 倾斜角度超出安全区（用户正在倾斜，防止误触发）
        }

        previousYAngle = currentYAngle;
    }

    /// <summary>
    /// 在 LateUpdate 中更新 panel 位置和旋转
    /// </summary>
    private void LateUpdate()
    {
        // 更新调试轴线（无论是否建立绑定）
        if (showDebugAxes && boundTrackerTransform != null)
        {
            UpdateDebugAxes();
        }

        if (!isBindingActive || boundTrackerTransform == null || boundGrabHandler == null)
            return;

        UpdatePanelPosition();
        UpdatePanelRotation();
    }

    /// <summary>
    /// 更新 panel 位置：把 grab_handler 固定在 tracker 位置 + 高度偏移，带防抖动
    /// 注意：在 Selecting 状态（倾斜选择 slider）时不更新位置，避免干扰用户
    /// </summary>
    private void UpdatePanelPosition()
    {
        if (boundGrabHandler == null)
            return;

        // 关键检查：如果处于 Selecting 状态（用户正在倾斜选择 slider），不更新位置
        if (currentTiltState == TiltState.Selecting)
        {
            return;
        }

        // 1. 计算当前帧的目标位置（tracker 位置 + 高度偏移）
        Vector3 currentTargetPosition = boundTrackerTransform.position + Vector3.up * grabHandlerHeightOffset;

        // 2. 防抖动处理：检查位置变化是否超过阈值
        if (!hasValidTargetPosition)
        {
            // 首次绑定，直接使用当前目标位置
            lastValidTargetPosition = currentTargetPosition;
            hasValidTargetPosition = true;
        }
        else
        {
            // 计算与上次有效位置的距离
            float distance = Vector3.Distance(currentTargetPosition, lastValidTargetPosition);

            // 只有距离超过阈值，才更新有效目标位置
            if (distance > positionChangeThreshold)
            {
                lastValidTargetPosition = currentTargetPosition;
            }
            // 否则继续使用上一次的有效位置（忽略小抖动）
        }

        // 3. 平滑移动到有效目标位置
        if (positionSmoothSpeed > 0f)
        {
            boundGrabHandler.position = Vector3.Lerp(
                boundGrabHandler.position,
                lastValidTargetPosition,
                Time.deltaTime * positionSmoothSpeed
            );
        }
        else
        {
            // 无平滑，直接跳转
            boundGrabHandler.position = lastValidTargetPosition;
        }
    }

    /// <summary>
    /// 更新 panel 旋转：面向头显，带防抖动
    /// 注意：在 Selecting 状态（倾斜选择 slider）时不更新旋转，避免干扰用户
    /// </summary>
    private void UpdatePanelRotation()
    {
        if (boundGrabHandler == null || mainCamera == null)
            return;

        // 关键检查：如果处于 Selecting 状态（用户正在倾斜选择 slider），不更新旋转
        if (currentTiltState == TiltState.Selecting)
        {
            return;
        }

        // 1. 计算当前帧朝向头显的目标旋转
        Vector3 directionToCamera = mainCamera.transform.position - boundGrabHandler.position;

        // 只在水平面旋转
        if (horizontalRotationOnly)
        {
            directionToCamera.y = 0f;
        }

        if (directionToCamera.sqrMagnitude < 0.001f)
            return;

        // 计算目标旋转（面向摄像机）
        Quaternion currentTargetRotation = Quaternion.LookRotation(directionToCamera);
        // UI 面板通常需要旋转 180° 才是正面朝向
        currentTargetRotation *= Quaternion.Euler(0f, 180f, 0f);

        // 2. 防抖动处理：检查角度变化是否超过阈值
        if (!hasValidTargetRotation)
        {
            // 首次绑定，直接使用当前目标旋转
            lastValidTargetRotation = currentTargetRotation;
            hasValidTargetRotation = true;
        }
        else
        {
            // 计算与上次有效旋转的角度差
            float angleDifference = Quaternion.Angle(currentTargetRotation, lastValidTargetRotation);

            // 只有角度差超过阈值，才更新有效目标旋转
            if (angleDifference > rotationChangeThreshold)
            {
                lastValidTargetRotation = currentTargetRotation;
            }
            // 否则继续使用上一次的有效旋转（忽略小角度变化）
        }

        // 3. 平滑旋转到有效目标旋转
        if (rotationSmoothSpeed > 0f)
        {
            boundGrabHandler.rotation = Quaternion.Slerp(
                boundGrabHandler.rotation,
                lastValidTargetRotation,
                Time.deltaTime * rotationSmoothSpeed
            );
        }
        else
        {
            // 无平滑，直接跳转
            boundGrabHandler.rotation = lastValidTargetRotation;
        }
    }

    /// <summary>
    /// 运行时配置绑定参数
    /// </summary>
    public void ConfigureBinding(Slider_Light_Channel.LightParameterType sliderType, float rotationDegrees = 720f)
    {
        targetSliderType = sliderType;
        fullRotationDegrees = rotationDegrees;
        Debug.Log($"[DynamicBindingManager] Configuration updated: Target type={sliderType}, Rotation={rotationDegrees}°");
    }

    /// <summary>
    /// 获取当前绑定状态
    /// </summary>
    public bool IsBindingActive()
    {
        return isBindingActive;
    }

    /// <summary>
    /// 获取当前绑定的 tracker 索引
    /// </summary>
    public int GetBoundTrackerIndex()
    {
        return boundTrackerIndex;
    }

    /// <summary>
    /// 查找 panel 中的 Slider_Container_0、Slider_Container_1 下的 slider_bg 以及对应的 slider 组件
    /// </summary>
    private void FindSliderBackgrounds(GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Panel is null, cannot find slider backgrounds");
            return;
        }

        // 查找两个 slider container
        Transform container0 = FindChildByName(panel.transform, "Slider_Container_0")?.transform;
        Transform container1 = FindChildByName(panel.transform, "Slider_Container_1")?.transform;

        if (container0 == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Slider_Container_0 not found in panel");
        }
        else
        {
            // 在 Slider_Container_0 下查找 slider_bg
            Transform bg0Transform = container0.Find("slider_bg");
            if (bg0Transform != null)
            {
                sliderBg0 = bg0Transform.gameObject;
            }
            else
            {
                Debug.LogWarning("[DynamicBindingManager] slider_bg not found under Slider_Container_0");
            }

            // 在 Slider_Container_0 下查找 Slider 组件
            slider0 = container0.GetComponentInChildren<UnityEngine.UI.Slider>();
        }

        if (container1 == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Slider_Container_1 not found in panel");
        }
        else
        {
            // 在 Slider_Container_1 下查找 slider_bg
            Transform bg1Transform = container1.Find("slider_bg");
            if (bg1Transform != null)
            {
                sliderBg1 = bg1Transform.gameObject;
            }
            else
            {
                Debug.LogWarning("[DynamicBindingManager] slider_bg not found under Slider_Container_1");
            }

            // 在 Slider_Container_1 下查找 Slider 组件
            slider1 = container1.GetComponentInChildren<UnityEngine.UI.Slider>();
        }

        // 初始状态：默认启用 slider_bg0，处于 Adjusting 状态
        if (sliderBg0 != null) sliderBg0.SetActive(true);
        if (sliderBg1 != null) sliderBg1.SetActive(false);

        // 重置状态机
        currentTiltState = TiltState.Adjusting;

        // 初始化旋转累积值，从 slider0 的当前值开始
        if (slider0 != null)
        {
            totalYRotation = slider0.value * fullRotationDegrees;
        }
    }

    /// <summary>
    /// 递归查找指定名称的子对象
    /// </summary>
    private GameObject FindChildByName(Transform parent, string name)
    {
        if (parent.name == name)
        {
            return parent.gameObject;
        }

        foreach (Transform child in parent)
        {
            GameObject result = FindChildByName(child, name);
            if (result != null)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>
    /// 调整两个 Slider_Container 的布局，从上下排列变成左右排列
    /// 计算规则：container0的右边 与 container1的左边 之间的间距 = containerSpacing（世界空间）
    /// </summary>
    private void AdjustSliderContainerLayout(GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Panel is null, cannot adjust container layout");
            return;
        }

        // 如果间距为 0 或负数，保持原始布局
        if (containerSpacing <= 0f)
        {
            Debug.Log("[DynamicBindingManager] Container spacing is 0, keeping original layout");
            return;
        }

        // 查找两个 Slider_Container
        Transform container0 = FindChildByName(panel.transform, "Slider_Container_0")?.transform;
        Transform container1 = FindChildByName(panel.transform, "Slider_Container_1")?.transform;

        if (container0 == null || container1 == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Cannot find both Slider_Container_0 and Slider_Container_1");
            return;
        }

        // 获取 RectTransform
        RectTransform rect0 = container0 as RectTransform;
        RectTransform rect1 = container1 as RectTransform;

        if (rect0 == null || rect1 == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Slider_Container components are not RectTransforms");
            return;
        }

        // 查找 Canvas_grab_handler 和 Canvas，用于计算缩放因子
        Transform grabHandlerTransform = panel.transform.Find("Canvas_grab_handler");
        if (grabHandlerTransform == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Canvas_grab_handler not found, cannot calculate spacing");
            return;
        }

        // Canvas 应该是 Canvas_grab_handler 的第一个子对象
        RectTransform canvasRect = null;
        if (grabHandlerTransform.childCount > 0)
        {
            canvasRect = grabHandlerTransform.GetChild(0) as RectTransform;
        }

        if (canvasRect == null)
        {
            Debug.LogWarning("[DynamicBindingManager] Canvas RectTransform not found under Canvas_grab_handler");
            return;
        }

        // 计算世界空间到 Canvas 局部空间的缩放因子
        // 世界空间距离 = Canvas 局部空间距离 * grabHandler.localScale.x * canvas.localScale.x
        // 所以：Canvas 局部空间距离 = 世界空间距离 / (grabHandler.localScale.x * canvas.localScale.x)
        float totalScaleX = grabHandlerTransform.localScale.x * canvasRect.localScale.x;

        if (Mathf.Abs(totalScaleX) < 0.0001f)
        {
            Debug.LogWarning("[DynamicBindingManager] Total scale X is too small, cannot calculate spacing");
            return;
        }

        // 计算在 Canvas 局部空间中的间距（像素）
        float spacingInCanvasSpace = containerSpacing / totalScaleX;

        // 获取每个 container 的宽度（Canvas 局部空间）
        float containerWidth0 = rect0.rect.width;
        float containerWidth1 = rect1.rect.width;

        // 调整两个容器的位置：左右排列，中间有指定的间距
        // 目标：container0的右边 与 container1的左边 之间的间距 = spacingInCanvasSpace
        // container0 中心 X = -(spacingInCanvasSpace/2 + containerWidth0/2)
        // container1 中心 X = +(spacingInCanvasSpace/2 + containerWidth1/2)
        Vector2 pos0 = rect0.anchoredPosition;
        Vector2 pos1 = rect1.anchoredPosition;

        // 设置 X 坐标，Y 坐标保持为 0（居中）
        pos0.x = -(spacingInCanvasSpace / 2f + containerWidth0 / 2f);
        pos0.y = 0f;
        pos1.x = (spacingInCanvasSpace / 2f + containerWidth1 / 2f);
        pos1.y = 0f;

        rect0.anchoredPosition = pos0;
        rect1.anchoredPosition = pos1;

        Debug.Log($"[DynamicBindingManager] Adjusted Slider_Container layout:");
        Debug.Log($"  - World spacing: {containerSpacing}m, Canvas spacing: {spacingInCanvasSpace:F2} units");
        Debug.Log($"  - Container widths: 0={containerWidth0:F2}, 1={containerWidth1:F2}");
        Debug.Log($"  - Container positions: 0={pos0}, 1={pos1}");
    }

    /// <summary>
    /// 当 tracker 实例化时创建调试轴线
    /// </summary>
    private void OnTrackerInstantiatedForDebug(int index, GameObject trackerObject)
    {
        // 只为第一个 tracker 创建调试轴线
        if (index != 0 || trackerObject == null)
            return;

        // 保存 tracker transform 引用
        TrackerIdentifier identifier = trackerObject.GetComponent<TrackerIdentifier>();
        if (identifier != null)
        {
            boundTrackerTransform = identifier.transform;
            Debug.Log($"[DynamicBindingManager] Tracker {index} instantiated, creating debug axes");
            CreateDebugAxes();
        }
    }

    /// <summary>
    /// 创建调试轴线的 LineRenderer
    /// </summary>
    private void CreateDebugAxes()
    {
        if (boundTrackerTransform == null)
            return;

        // 创建容器对象
        debugAxesContainer = new GameObject("DebugAxes");
        debugAxesContainer.transform.SetParent(boundTrackerTransform);
        debugAxesContainer.transform.localPosition = Vector3.zero;
        debugAxesContainer.transform.localRotation = Quaternion.identity;

        // 创建 X 轴线（红色）
        xAxisLine = CreateAxisLine("XAxis", Color.red, debugAxesContainer.transform);

        // 创建 Y 轴线（绿色）
        yAxisLine = CreateAxisLine("YAxis", Color.green, debugAxesContainer.transform);

        // 创建 Z 轴线（蓝色）
        zAxisLine = CreateAxisLine("ZAxis", Color.blue, debugAxesContainer.transform);

        Debug.Log("[DynamicBindingManager] Debug axes created successfully");
    }

    /// <summary>
    /// 创建单个轴线的 LineRenderer
    /// </summary>
    private LineRenderer CreateAxisLine(string name, Color color, Transform parent)
    {
        GameObject lineObj = new GameObject(name);
        lineObj.transform.SetParent(parent);
        lineObj.transform.localPosition = Vector3.zero;

        LineRenderer line = lineObj.AddComponent<LineRenderer>();

        // 设置材质（使用 Unity 默认的 Sprites/Default 材质）
        line.material = new Material(Shader.Find("Sprites/Default"));

        // 设置颜色
        line.startColor = color;
        line.endColor = color;

        // 设置宽度
        line.startWidth = debugAxisWidth;
        line.endWidth = debugAxisWidth;

        // 设置位置数量
        line.positionCount = 2;

        // 其他设置
        line.useWorldSpace = true;

        return line;
    }

    /// <summary>
    /// 更新调试轴线的位置
    /// </summary>
    private void UpdateDebugAxes()
    {
        if (boundTrackerTransform == null || xAxisLine == null || yAxisLine == null || zAxisLine == null)
            return;

        Vector3 origin = boundTrackerTransform.position;

        // 更新 X 轴（红色）
        xAxisLine.SetPosition(0, origin);
        xAxisLine.SetPosition(1, origin + boundTrackerTransform.right * debugAxisLength);

        // 更新 Y 轴（绿色）
        yAxisLine.SetPosition(0, origin);
        yAxisLine.SetPosition(1, origin + boundTrackerTransform.up * debugAxisLength);

        // 更新 Z 轴（蓝色）
        zAxisLine.SetPosition(0, origin);
        zAxisLine.SetPosition(1, origin + boundTrackerTransform.forward * debugAxisLength);
    }

    /// <summary>
    /// 清理调试轴线
    /// </summary>
    private void CleanupDebugAxes()
    {
        if (debugAxesContainer != null)
        {
            Destroy(debugAxesContainer);
            debugAxesContainer = null;
        }

        xAxisLine = null;
        yAxisLine = null;
        zAxisLine = null;
    }

    /// <summary>
    /// 状态机：处理倾斜选择和回正调节
    /// 侧面安装模式：使用 Y 轴（up）判断倾斜
    /// 顶面安装模式：使用 Z 轴（forward）判断倾斜
    /// </summary>
    private void HandleTiltStateMachine(Quaternion rotation)
    {
        // 冷却期检测：如果在冷却期内，不进行任何状态机处理
        if (isInCooldown)
        {
            return;
        }

        // 如果没有找到两个 slider 对象或 tracker，不进行处理
        if (sliderBg0 == null || sliderBg1 == null || boundTrackerTransform == null || mainCamera == null)
        {
            return;
        }

        // 重要：使用 boundTrackerTransform.rotation 而不是传入的 rotation
        // 因为 boundTrackerTransform.rotation 已经包含了 ObjectTrackerManager 中设置的 rotation offset
        Quaternion actualRotation = boundTrackerTransform.rotation;

        // A. 使用摄像机的右方向作为参考（用户视角的右方向）
        // 这样无论用户用左手还是右手、站在哪个位置、看向哪里，左右判断都是一致的
        Vector3 referenceRight = mainCamera.transform.right;
        referenceRight.y = 0f; // 投影到水平面
        referenceRight.Normalize();

        // B. 根据安装模式选择不同的轴来计算倾斜
        Vector3 trackerAxis;
        if (mountedOnTop)
        {
            // 顶面安装：tracker prefab 的 Y 轴垂直向上（因为设置了 x=90 的 offset）
            trackerAxis = actualRotation * Vector3.up;
        }
        else
        {
            // 侧面安装：tracker 的 Y 轴指向水杯上方
            trackerAxis = actualRotation * Vector3.up;
        }

        // 计算倾斜角度（绝对值）
        float tiltAngle = Vector3.Angle(Vector3.up, trackerAxis);

        // C. 计算倾斜方向（把倾斜轴投影到水平面，再判断方向）
        Vector3 trackerAxisHorizontal = new Vector3(trackerAxis.x, 0f, trackerAxis.z);
        if (trackerAxisHorizontal.sqrMagnitude < 0.001f)
        {
            // 几乎垂直，没有明显的水平分量
            trackerAxisHorizontal = Vector3.zero;
        }
        else
        {
            trackerAxisHorizontal.Normalize();
        }

        // 点积判断方向：Dot > 0 为右倾，Dot < 0 为左倾
        float tiltDirection = Vector3.Dot(trackerAxisHorizontal, referenceRight);

        // --- 状态机逻辑 ---
        if (currentTiltState == TiltState.Adjusting)
        {
            // 调节模式：检测是否发生大幅度倾斜，进入选择模式
            if (tiltAngle > tiltThreshold)
            {
                currentTiltState = TiltState.Selecting;

                // 播放状态变化音效
                AudioManager.Instance.PlayTiltStateChange();

                // 判断选择哪个 slider，并锁定方向
                string directionDebug = tiltDirection < 0 ? "Left" : "Right";
                if (tiltDirection < 0)
                {
                    lockedSliderIndex = 0;  // 锁定为左倾
                    SelectSlider(0); // 向左倾斜
                }
                else
                {
                    lockedSliderIndex = 1;  // 锁定为右倾
                    SelectSlider(1); // 向右倾斜
                }

                Debug.Log($"[DynamicBindingManager] *** Entered Selecting state *** (tilt angle: {tiltAngle:F1}°, direction: {directionDebug}, locked slider: {lockedSliderIndex}) - Position & Rotation follow DISABLED");
            }
        }
        else if (currentTiltState == TiltState.Selecting)
        {
            // 选择模式：检测是否回正
            if (tiltAngle < returnThreshold)
            {
                currentTiltState = TiltState.Adjusting;

                // 播放状态变化音效
                AudioManager.Instance.PlayTiltStateChange();

                // 重置方向锁定
                lockedSliderIndex = -1;

                // 启动冷却计时器
                cooldownEndTime = Time.time + returnCooldownDuration;

                // 重要：重置 previousYAngle，防止倾斜时的旋转导致数值跳变
                // 根据安装模式使用不同的角度计算方法
                if (mountedOnTop)
                {
                    previousYAngle = CalculateHorizontalXAxisRotation(rotation);
                }
                else
                {
                    previousYAngle = rotation.eulerAngles.y;
                }

                Debug.Log($"[DynamicBindingManager] *** Returned to Adjusting state *** (Mode: {(mountedOnTop ? "Top" : "Side")}) - Position & Rotation follow ENABLED. Active slider: {(sliderBg0.activeSelf ? "bg0" : "bg1")}. Cooldown: {returnCooldownDuration}s");
            }
            else
            {
                // 持续更新选择方向（用户可能一直歪着杯子从左甩到右）
                // 【优化】只允许切换到首次锁定的方向，防止回正时抖动导致的闪动
                if (tiltDirection < -directionDeadzone && lockedSliderIndex == 0)
                {
                    SelectSlider(0); // 向左倾斜，且锁定方向为左
                }
                else if (tiltDirection > directionDeadzone && lockedSliderIndex == 1)
                {
                    SelectSlider(1); // 向右倾斜，且锁定方向为右
                }
                // 如果方向与锁定方向不一致，不进行切换，防止回正时的抖动
            }
        }

    }

    /// <summary>
    /// 选择并激活指定的 slider
    /// </summary>
    private void SelectSlider(int index)
    {
        bool isSlider0Active = sliderBg0.activeSelf;
        bool isSlider1Active = sliderBg1.activeSelf;

        // 如果已经是当前选中的，不重复切换
        if (index == 0 && isSlider0Active) return;
        if (index == 1 && isSlider1Active) return;

        // 切换激活状态
        sliderBg0.SetActive(index == 0);
        sliderBg1.SetActive(index == 1);

        // 播放选择 slider 音效
        AudioManager.Instance.PlaySliderSelect();

        // 重置旋转累积值，从新选中的 slider 当前值开始
        // 防止切换 slider 时数值跳变
        UnityEngine.UI.Slider activeSlider = (index == 0) ? slider0 : slider1;
        if (activeSlider != null)
        {
            totalYRotation = activeSlider.value * fullRotationDegrees;
            Debug.Log($"[DynamicBindingManager] Selected slider: {(index == 0 ? "slider0 (Left)" : "slider1 (Right)")}, current value: {activeSlider.value:F2}");
        }
        else
        {
            Debug.Log($"[DynamicBindingManager] Selected slider: {(index == 0 ? "bg0 (Left)" : "bg1 (Right)")}");
        }

        // TODO: 可选 - 添加震动反馈
        // 例如：InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, 0.1f, 0.1f);
    }

    /// <summary>
    /// 计算当前 tracker 的倾斜角度（相对于垂直方向）
    /// </summary>
    /// <returns>倾斜角度（度），0° 表示完全垂直，90° 表示完全水平</returns>
    private float CalculateCurrentTiltAngle()
    {
        if (boundTrackerTransform == null)
            return 0f;

        // 使用 boundTrackerTransform.rotation 而不是传入的 rotation
        // 因为 boundTrackerTransform.rotation 已经包含了 ObjectTrackerManager 中设置的 rotation offset
        Quaternion actualRotation = boundTrackerTransform.rotation;

        // 根据安装模式选择不同的轴来计算倾斜
        Vector3 trackerAxis;
        if (mountedOnTop)
        {
            // 顶面安装：tracker prefab 的 Y 轴垂直向上（因为设置了 x=90 的 offset）
            trackerAxis = actualRotation * Vector3.up;
        }
        else
        {
            // 侧面安装：tracker 的 Y 轴指向水杯上方
            trackerAxis = actualRotation * Vector3.up;
        }

        // 计算倾斜角度（绝对值）
        float tiltAngle = Vector3.Angle(Vector3.up, trackerAxis);
        return tiltAngle;
    }

    /// <summary>
    /// 计算 tracker 的 X 轴在水平面上的旋转角度（用于顶部安装模式）
    /// 当 tracker 固定在水杯顶面中心时，Z轴垂直向上，X和Y轴构成水平面
    /// 此函数计算 X 轴相对于世界坐标系 Z 轴正方向的旋转角度
    /// </summary>
    /// <param name="rotation">tracker 的旋转四元数</param>
    /// <returns>X 轴在水平面上的旋转角度，范围 [0, 360)</returns>
    private float CalculateHorizontalXAxisRotation(Quaternion rotation)
    {
        // 1. 获取 tracker 的局部 X 轴在世界坐标系中的方向
        Vector3 trackerXAxis = rotation * Vector3.right;

        // 2. 投影到水平面（Y=0平面）
        Vector3 horizontalProjection = new Vector3(trackerXAxis.x, 0f, trackerXAxis.z);

        // 3. 检查投影向量是否有效（避免 X 轴几乎垂直的情况）
        if (horizontalProjection.sqrMagnitude < 0.001f)
        {
            // X 轴几乎垂直，返回上一次的角度以保持稳定
            return previousYAngle;
        }

        // 4. 归一化投影向量
        horizontalProjection.Normalize();

        // 5. 计算相对于世界坐标系 Z 轴正方向（Vector3.forward）的角度
        // Atan2(x, z) 返回向量 (x, z) 相对于 (0, 1) 的角度（以弧度表示）
        float angle = Mathf.Atan2(horizontalProjection.x, horizontalProjection.z) * Mathf.Rad2Deg;

        // 6. 将角度范围转换为 [0, 360)
        if (angle < 0f)
        {
            angle += 360f;
        }

        return angle;
    }
}
