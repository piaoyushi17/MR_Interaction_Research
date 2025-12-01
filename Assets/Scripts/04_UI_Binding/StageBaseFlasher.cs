using System.Collections;
using UnityEngine;

/// <summary>
/// 控制stage_base定期闪烁绿色
/// </summary>
[RequireComponent(typeof(Renderer))]
public class StageBaseFlasher : MonoBehaviour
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

    [Tooltip("发光强度")]
    [SerializeField] private float emissionIntensity = 2f;

    private Renderer _renderer;
    private Material _material;

    // 保存原始颜色
    private Color _originalColor;
    private Color _originalEmissionColor;
    private bool _hasEmission;

    // 当前正在执行的闪烁协程
    private Coroutine _currentFlashCoroutine;

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();

        // 创建材质实例（避免影响其他使用相同材质的对象）
        _material = _renderer.material;
    }

    private void Start()
    {
        // 保存原始颜色
        _originalColor = _material.color;

        // 检查材质是否有Emission
        _hasEmission = _material.HasProperty("_EmissionColor");
        if (_hasEmission)
        {
            _originalEmissionColor = _material.GetColor("_EmissionColor");
        }

        // 订阅事件通道
        if (eventChannel != null)
        {
            eventChannel.OnFlashColorChanged += OnFlashColorReceived;
            Debug.Log($"[StageBaseFlasher] Subscribed to event channel");
        }
        else
        {
            Debug.LogWarning($"[StageBaseFlasher] No event channel assigned!");
        }

        Debug.Log($"[StageBaseFlasher] Initialized. Original color: {_originalColor}, Has emission: {_hasEmission}");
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
            Debug.Log($"[StageBaseFlasher] Interrupted previous flash");
        }

        // 开始新的闪烁
        _currentFlashCoroutine = StartCoroutine(FlashOnce(flashColor, colorName));
    }

    /// <summary>
    /// 执行一次闪烁效果
    /// </summary>
    private IEnumerator FlashOnce(Color flashColor, string colorName)
    {
        Debug.Log($"[StageBaseFlasher] Flash started with {colorName} color");

        // 瞬间变成指定颜色
        _material.color = flashColor;

        if (_hasEmission)
        {
            // 启用Emission并设置为指定颜色
            _material.EnableKeyword("_EMISSION");
            Color emissionColor = flashColor * emissionIntensity;
            _material.SetColor("_EmissionColor", emissionColor);
            DynamicGI.SetEmissive(_renderer, emissionColor);
        }

        // 渐变恢复
        float elapsedTime = 0f;
        Color startColor = flashColor;
        Color startEmission = _hasEmission ? flashColor * emissionIntensity : Color.black;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / fadeDuration;

            // 平滑插值
            _material.color = Color.Lerp(startColor, _originalColor, t);

            if (_hasEmission)
            {
                Color currentEmission = Color.Lerp(startEmission, _originalEmissionColor, t);
                _material.SetColor("_EmissionColor", currentEmission);
                DynamicGI.SetEmissive(_renderer, currentEmission);
            }

            yield return null;
        }

        // 确保完全恢复到原始状态
        _material.color = _originalColor;
        if (_hasEmission)
        {
            _material.SetColor("_EmissionColor", _originalEmissionColor);
            DynamicGI.SetEmissive(_renderer, _originalEmissionColor);
        }

        // 清除协程引用
        _currentFlashCoroutine = null;

        Debug.Log("[StageBaseFlasher] Flash completed, restored to original state");
    }

    private void OnDestroy()
    {
        // 取消订阅事件通道
        if (eventChannel != null)
        {
            eventChannel.OnFlashColorChanged -= OnFlashColorReceived;
            Debug.Log($"[StageBaseFlasher] Unsubscribed from event channel");
        }

        // 清理材质实例
        if (_material != null)
        {
            Destroy(_material);
        }
    }
}
