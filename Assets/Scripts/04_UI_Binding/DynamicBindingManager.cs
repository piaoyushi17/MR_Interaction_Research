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

    [Header("Rotation Mapping")]
    [Tooltip("完整旋转角度（例如 720° = 2圈 = slider 从 0 到 1）")]
    [SerializeField] private float fullRotationDegrees = 720f;

    [Header("Panel Follow Settings")]
    [Tooltip("Panel 相对于 Tracker 的位置偏移（本地坐标）")]
    [SerializeField] private Vector3 panelPositionOffset = new Vector3(0f, 0.3f, 0f);

    [Tooltip("位置跟随平滑速度（0 = 无平滑，值越大越快）")]
    [Range(0f, 20f)]
    [SerializeField] private float positionSmoothSpeed = 10f;

    [Tooltip("旋转跟随平滑速度（0 = 无平滑，值越大越快）")]
    [Range(0f, 20f)]
    [SerializeField] private float rotationSmoothSpeed = 10f;

    [Tooltip("只在水平面旋转（忽略 Y 轴差异）")]
    [SerializeField] private bool horizontalRotationOnly = true;

    // === 绑定状态 ===
    private bool isBindingActive = false;
    private int boundTrackerIndex = -1;
    private GameObject boundSliderPanel;
    private UnityEngine.UI.Slider boundSlider;
    private Transform boundTrackerTransform;
    private Camera mainCamera;

    // === 旋转计算变量 ===
    private bool isFirstFrame = true;
    private float previousYAngle = 0f;
    private float totalYRotation = 0f;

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
        // 查找目标类型的 slider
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

        // 保存绑定状态
        boundTrackerIndex = trackerIndex;
        boundSliderPanel = sliderPanel;
        boundSlider = targetSlider;
        boundTrackerTransform = trackerTransform;
        isBindingActive = true;

        // 重置旋转计算，从当前 slider 值开始
        isFirstFrame = true;
        totalYRotation = boundSlider.value * fullRotationDegrees;

        Debug.Log($"[DynamicBindingManager] Binding established: Tracker {trackerIndex} → {targetSliderType} slider (current value: {boundSlider.value:F2})");

        // 广播绑定状态变化事件
        OnBindingStateChanged?.Invoke(true);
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

        // 清除绑定状态
        isBindingActive = false;
        boundTrackerIndex = -1;
        boundSliderPanel = null;
        boundSlider = null;
        boundTrackerTransform = null;
        isFirstFrame = true;
        totalYRotation = 0f;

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
        float currentYAngle = rotation.eulerAngles.y;

        if (isFirstFrame)
        {
            previousYAngle = currentYAngle;
            isFirstFrame = false;
            return;
        }

        // 计算角度变化
        float deltaAngle = Mathf.DeltaAngle(previousYAngle, currentYAngle);
        totalYRotation += deltaAngle;
        previousYAngle = currentYAngle;

        // 限制旋转范围
        totalYRotation = Mathf.Clamp(totalYRotation, 0f, fullRotationDegrees);

        // 转换为 0-1 的进度值
        float normalizedValue = totalYRotation / fullRotationDegrees;

        // 设置 slider 值（这会触发 Slider_Controller 的所有副作用）
        boundSlider.value = normalizedValue;
    }

    /// <summary>
    /// 在 LateUpdate 中更新 panel 位置和旋转
    /// </summary>
    private void LateUpdate()
    {
        if (!isBindingActive || boundTrackerTransform == null || boundSliderPanel == null)
            return;

        UpdatePanelPosition();
        UpdatePanelRotation();
    }

    /// <summary>
    /// 更新 panel 位置：跟随 tracker + 偏移
    /// </summary>
    private void UpdatePanelPosition()
    {
        // 计算目标位置：tracker 位置 + 世界空间偏移（不受 tracker 旋转影响）
        Vector3 targetPosition = boundTrackerTransform.position + panelPositionOffset;

        // 应用平滑
        if (positionSmoothSpeed > 0f)
        {
            boundSliderPanel.transform.position = Vector3.Lerp(
                boundSliderPanel.transform.position,
                targetPosition,
                Time.deltaTime * positionSmoothSpeed
            );
        }
        else
        {
            boundSliderPanel.transform.position = targetPosition;
        }
    }

    /// <summary>
    /// 更新 panel 旋转：面向摄像机
    /// </summary>
    private void UpdatePanelRotation()
    {
        if (mainCamera == null)
            return;

        // 计算朝向摄像机的方向
        Vector3 directionToCamera = mainCamera.transform.position - boundSliderPanel.transform.position;

        // 只在水平面旋转
        if (horizontalRotationOnly)
        {
            directionToCamera.y = 0f;
        }

        if (directionToCamera.sqrMagnitude < 0.001f)
            return;

        // 计算目标旋转
        Quaternion targetRotation = Quaternion.LookRotation(directionToCamera);
        // UI 面板通常需要旋转 180° 才是正面朝向
        targetRotation *= Quaternion.Euler(0f, 180f, 0f);

        // 应用平滑
        if (rotationSmoothSpeed > 0f)
        {
            boundSliderPanel.transform.rotation = Quaternion.Slerp(
                boundSliderPanel.transform.rotation,
                targetRotation,
                Time.deltaTime * rotationSmoothSpeed
            );
        }
        else
        {
            boundSliderPanel.transform.rotation = targetRotation;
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
}
