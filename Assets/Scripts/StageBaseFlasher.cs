using System.Collections;
using UnityEngine;

/// <summary>
/// 控制stage_base定期闪烁绿色
/// </summary>
[RequireComponent(typeof(Renderer))]
public class StageBaseFlasher : MonoBehaviour
{
    [Header("Flash Settings")]
    [Tooltip("闪烁间隔（秒）")]
    [SerializeField] private float flashInterval = 3f;

    [Tooltip("渐变恢复时间（秒）")]
    [SerializeField] private float fadeDuration = 0.5f;

    [Tooltip("正确颜色（绿色）")]
    [SerializeField] private Color correctColor = Color.green;

    [Tooltip("错误颜色（红色）")]
    [SerializeField] private Color faultColor = Color.red;

    [Tooltip("发光强度")]
    [SerializeField] private float emissionIntensity = 2f;

    // 当前是否闪烁正确颜色
    private bool _isCorrectColor = true;

    private Renderer _renderer;
    private Material _material;

    // 保存原始颜色
    private Color _originalColor;
    private Color _originalEmissionColor;
    private bool _hasEmission;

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

        Debug.Log($"[StageBaseFlasher] Initialized. Original color: {_originalColor}, Has emission: {_hasEmission}");

        // 开始闪烁循环
        StartCoroutine(FlashRoutine());
    }

    /// <summary>
    /// 闪烁循环协程
    /// </summary>
    private IEnumerator FlashRoutine()
    {
        while (true)
        {
            // 等待指定间隔
            yield return new WaitForSeconds(flashInterval);

            // 执行一次闪烁
            yield return StartCoroutine(FlashOnce());
        }
    }

    /// <summary>
    /// 执行一次闪烁效果
    /// </summary>
    private IEnumerator FlashOnce()
    {
        // 选择当前要闪烁的颜色
        Color currentFlashColor = _isCorrectColor ? correctColor : faultColor;
        string colorName = _isCorrectColor ? "green (correct)" : "red (fault)";

        Debug.Log($"[StageBaseFlasher] Flash started with {colorName} color");

        // 瞬间变成当前颜色
        _material.color = currentFlashColor;

        if (_hasEmission)
        {
            // 启用Emission并设置为当前颜色
            _material.EnableKeyword("_EMISSION");
            Color emissionColor = currentFlashColor * emissionIntensity;
            _material.SetColor("_EmissionColor", emissionColor);
            DynamicGI.SetEmissive(_renderer, emissionColor);
        }

        // 渐变恢复
        float elapsedTime = 0f;
        Color startColor = currentFlashColor;
        Color startEmission = _hasEmission ? currentFlashColor * emissionIntensity : Color.black;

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

        // 切换到下一个颜色
        _isCorrectColor = !_isCorrectColor;

        Debug.Log("[StageBaseFlasher] Flash completed, restored to original state");
    }

    private void OnDestroy()
    {
        // 清理材质实例
        if (_material != null)
        {
            Destroy(_material);
        }
    }
}
