using UnityEngine;
using UnityEngine.UI; // 如果你用的是标准UI Text
using TMPro; // 如果你用的是TextMeshPro，请取消这行注释

public class InGameLogger : MonoBehaviour
{
    // 在Inspector中把你的UI Text组件拖到这里
    // public Text logText;
    public TextMeshProUGUI logText; // 如果用TextMeshPro，请用这行代替上面那行

    private string _logContent = "";
    private const int MaxLogLines = 25; // 最多显示的日志行数
    private System.Collections.Generic.Queue<string> _logQueue = new System.Collections.Generic.Queue<string>();

    void OnEnable()
    {
        // 注册日志消息接收事件
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        // 取消注册，防止内存泄漏
        Application.logMessageReceived -= HandleLog;
    }

    private void HandleLog(string logString, string stackTrace, LogType type)
    {
        // 根据日志类型添加颜色
        switch (type)
        {
            case LogType.Error:
            case LogType.Exception:
                logString = $"<color=red>{logString}</color>";
                break;
            case LogType.Warning:
                logString = $"<color=yellow>{logString}</color>";
                break;
            default:
                logString = $"<color=white>{logString}</color>";
                break;
        }

        // 将新日志加入队列
        _logQueue.Enqueue(logString);

        // 如果日志数量超过上限，则移除最早的日志
        while (_logQueue.Count > MaxLogLines)
        {
            _logQueue.Dequeue();
        }

        // 更新显示的文本
        // 使用StringBuilder以获得更好的性能
        var builder = new System.Text.StringBuilder();
        foreach (string line in _logQueue)
        {
            builder.AppendLine(line);
        }
        _logContent = builder.ToString();

        // 在主线程更新UI
        if (logText != null)
        {
            logText.text = _logContent;
        }
    }
}