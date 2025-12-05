using UnityEngine;
using TMPro;

/// <summary>
/// 自动读取并显示 GameManager 的当前模式
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class Mode_Title : MonoBehaviour
{
    private TextMeshProUGUI _modeText;

    [Header("Display Settings")]
    [Tooltip("是否显示中文模式名称")]
    [SerializeField] private bool useChineseNames = false;

    void Start()
    {
        // 获取 TextMeshProUGUI 组件
        _modeText = GetComponent<TextMeshProUGUI>();

        if (_modeText == null)
        {
            Debug.LogError("[Mode_Title] TextMeshProUGUI component not found!");
            return;
        }

        // 读取并显示当前模式
        UpdateModeDisplay();
    }

    /// <summary>
    /// 更新模式显示
    /// </summary>
    private void UpdateModeDisplay()
    {
        SliderParameterConfig.InteractionMode currentMode = GameManager.Instance.GetCurrentMode();

        string displayText = useChineseNames ? GetChineseModeName(currentMode) : currentMode.ToString();

        _modeText.text = displayText;

        Debug.Log($"[Mode_Title] Displaying mode: {displayText}");
    }

    /// <summary>
    /// 获取模式的中文名称
    /// </summary>
    private string GetChineseModeName(SliderParameterConfig.InteractionMode mode)
    {
        return mode switch
        {
            SliderParameterConfig.InteractionMode.Training => "训练模式",
            SliderParameterConfig.InteractionMode.GestureInput => "手势输入",
            SliderParameterConfig.InteractionMode.ControllerInput => "控制器输入",
            SliderParameterConfig.InteractionMode.DynamicBindingInput => "动态绑定输入",
            _ => mode.ToString()
        };
    }

    /// <summary>
    /// 公开方法：手动刷新模式显示（可以在运行时调用）
    /// </summary>
    public void RefreshModeDisplay()
    {
        UpdateModeDisplay();
    }
}
