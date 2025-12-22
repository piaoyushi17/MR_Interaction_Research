using UnityEngine;
using UnityEngine.UI; // ������õ��Ǳ�׼UI Text
using TMPro; // ������õ���TextMeshPro����ȡ������ע��

public class InGameLogger : MonoBehaviour
{
    // ��Inspector�а����UI Text����ϵ�����
    // public Text logText;
    public TextMeshProUGUI logText; // �����TextMeshPro���������д�����������

    private string _logContent = "";
    private const int MaxLogLines = 50; // �����ʾ����־����
    private System.Collections.Generic.Queue<string> _logQueue = new System.Collections.Generic.Queue<string>();

    void OnEnable()
    {
        // ע����־��Ϣ�����¼�
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        // ȡ��ע�ᣬ��ֹ�ڴ�й©
        Application.logMessageReceived -= HandleLog;
    }

    private void HandleLog(string logString, string stackTrace, LogType type)
    {
        // 根据日志类型添加颜色
        switch (type)
        {
            case LogType.Error:
            case LogType.Exception:
                // 显示错误信息和堆栈跟踪的第一行
                string firstStackLine = "";
                if (!string.IsNullOrEmpty(stackTrace))
                {
                    string[] lines = stackTrace.Split('\n');
                    if (lines.Length > 0)
                    {
                        firstStackLine = $"\n  → {lines[0].Trim()}";
                    }
                }
                logString = $"<color=red>{logString}{firstStackLine}</color>";
                break;
            case LogType.Warning:
                logString = $"<color=yellow>{logString}</color>";
                break;
            default:
                logString = $"<color=white>{logString}</color>";
                break;
        }

        // ������־�������
        _logQueue.Enqueue(logString);

        // �����־�����������ޣ����Ƴ��������־
        while (_logQueue.Count > MaxLogLines)
        {
            _logQueue.Dequeue();
        }

        // ������ʾ���ı�
        // ʹ��StringBuilder�Ի�ø��õ�����
        var builder = new System.Text.StringBuilder();
        foreach (string line in _logQueue)
        {
            builder.AppendLine(line);
        }
        _logContent = builder.ToString();

        // �����̸߳���UI
        if (logText != null)
        {
            logText.text = _logContent;
        }
    }
}