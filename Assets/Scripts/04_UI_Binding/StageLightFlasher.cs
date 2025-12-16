using System.Collections;
using UnityEngine;

/// <summary>
/// 控制 Spot Light 定期闪烁绿色/红色（替代 StageBaseFlasher 的材质闪光方案）
/// </summary>
[RequireComponent(typeof(Light))]
public class StageLightFlasher : MonoBehaviour
{
    [Header("Event Channel")]
    [Tooltip("舞台闪光事件通道")]
    [SerializeField] private StageFlashEventChannel eventChannel;

    [Header("Flash Settings")]
    [Tooltip("渐变恢复时间（秒）")]
    [SerializeField] private float fadeDuration = 0.5f;

    [Tooltip("正确颜色（绿色）")]
    [SerializeField] private Color correctColor = Color.green;

    [Tooltip("错误颜色（红色）")]
    [SerializeField] private Color faultColor = Color.red;

    [Header("Intensity Settings")]
    [Tooltip("闪光时的光照强度（直接设置，不受原始强度影响）")]
    [SerializeField] private float flashIntensity = 5f;

    [Tooltip("是否在闪光时修改光照范围")]
    [SerializeField] private bool modifyRangeOnFlash = false;

    [Tooltip("闪光时的光照范围（直接设置，不受原始范围影响）")]
    [SerializeField] private float flashRange = 10f;

    private Light _spotLight;

    // 保存原始属性
    private Color _originalColor;
    private float _originalIntensity;
    private float _originalRange;

    // 当前正在执行的闪烁协程
    private Coroutine _currentFlashCoroutine;

    private void Awake()
    {
        _spotLight = GetComponent<Light>();

        // 确保是聚光灯类型
        if (_spotLight.type != LightType.Spot)
        {
            Debug.LogWarning($"[StageLightFlasher] Light on {gameObject.name} is not a Spot Light! Type: {_spotLight.type}");
        }
    }

    private void Start()
    {
        // 保存原始属性
        _originalColor = _spotLight.color;
        _originalIntensity = _spotLight.intensity;
        _originalRange = _spotLight.range;

        // 订阅事件通道
        if (eventChannel != null)
        {
            eventChannel.OnFlashColorChanged += OnFlashColorReceived;
            Debug.Log($"[StageLightFlasher] Subscribed to event channel. Original - Color: {_originalColor}, Intensity: {_originalIntensity}, Range: {_originalRange}");
        }
        else
        {
            Debug.LogWarning($"[StageLightFlasher] No event channel assigned!");
        }
    }

    /// <summary>
    /// 接收闪光颜色事件
    /// </summary>
    private void OnFlashColorReceived(StageFlashEventChannel.FlashColorType colorType)
    {
        switch (colorType)
        {
            case StageFlashEventChannel.FlashColorType.Correct:
                TriggerCorrectFlash();
                break;
            case StageFlashEventChannel.FlashColorType.Fault:
                TriggerFaultFlash();
                break;
        }
    }

    /// <summary>
    /// 触发正确颜色（绿色）闪烁
    /// </summary>
    public void TriggerCorrectFlash()
    {
        TriggerFlash(correctColor, "correct (green)");
    }

    /// <summary>
    /// 触发错误颜色（红色）闪烁
    /// </summary>
    public void TriggerFaultFlash()
    {
        TriggerFlash(faultColor, "fault (red)");
    }

    /// <summary>
    /// 触发闪烁（可以打断之前的闪烁）
    /// </summary>
    private void TriggerFlash(Color flashColor, string colorName)
    {
        // 如果有正在执行的闪烁，先停止它
        if (_currentFlashCoroutine != null)
        {
            StopCoroutine(_currentFlashCoroutine);
            Debug.Log($"[StageLightFlasher] Interrupted previous flash");
        }

        // 开始新的闪烁
        _currentFlashCoroutine = StartCoroutine(FlashOnce(flashColor, colorName));
    }

    /// <summary>
    /// 执行一次闪烁效果
    /// </summary>
    private IEnumerator FlashOnce(Color flashColor, string colorName)
    {
        Debug.Log($"[StageLightFlasher] Flash started with {colorName} color (Intensity: {flashIntensity})");

        // 瞬间变成指定颜色和强度
        _spotLight.color = flashColor;
        _spotLight.intensity = flashIntensity;
        if (modifyRangeOnFlash)
        {
            _spotLight.range = flashRange;
        }

        // 渐变恢复
        float elapsedTime = 0f;
        Color startColor = flashColor;
        float startIntensity = flashIntensity;
        float startRange = modifyRangeOnFlash ? flashRange : _originalRange;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / fadeDuration;

            // 平滑插值
            _spotLight.color = Color.Lerp(startColor, _originalColor, t);
            _spotLight.intensity = Mathf.Lerp(startIntensity, _originalIntensity, t);
            if (modifyRangeOnFlash)
            {
                _spotLight.range = Mathf.Lerp(startRange, _originalRange, t);
            }

            yield return null;
        }

        // 确保完全恢复到原始状态（intensity 回到 0）
        _spotLight.color = _originalColor;
        _spotLight.intensity = _originalIntensity;
        if (modifyRangeOnFlash)
        {
            _spotLight.range = _originalRange;
        }

        // 清除协程引用
        _currentFlashCoroutine = null;

        Debug.Log("[StageLightFlasher] Flash completed, restored to original state (Intensity: 0)");
    }

    private void OnDestroy()
    {
        // 取消订阅事件通道
        if (eventChannel != null)
        {
            eventChannel.OnFlashColorChanged -= OnFlashColorReceived;
            Debug.Log($"[StageLightFlasher] Unsubscribed from event channel");
        }
    }

    /// <summary>
    /// 更新原始颜色（用于运行时调整光照后保存新的原始状态）
    /// </summary>
    public void UpdateOriginalColor(Color newColor)
    {
        _originalColor = newColor;
    }

    /// <summary>
    /// 更新原始强度（用于运行时调整光照后保存新的原始状态）
    /// </summary>
    public void UpdateOriginalIntensity(float newIntensity)
    {
        _originalIntensity = newIntensity;
    }

    /// <summary>
    /// 更新原始范围（用于运行时调整光照后保存新的原始状态）
    /// </summary>
    public void UpdateOriginalRange(float newRange)
    {
        _originalRange = newRange;
    }
}
