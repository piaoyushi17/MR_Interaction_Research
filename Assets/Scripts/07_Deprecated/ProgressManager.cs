using UnityEngine;
using System; // 需要这个来使用 Action

public class ProgressManager : MonoBehaviour
{
    // 单例模式，方便全局访问
    public static ProgressManager Instance { get; private set; }

    // 全局进度值，范围 0.0 to 1.0
    private float _currentProgress;
    public float CurrentProgress
    {
        get { return _currentProgress; }
    }

    // 当进度值变化时触发的事件
    public static event Action<float> OnProgressChanged;

    void Awake()
    {
        // 实现单例模式
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // 可选：如果需要在切换场景时保留，请取消注释
        }
    }

    /// <summary>
    /// 设置新的进度值。这个方法会处理数值范围和精度，并触发更新事件。
    /// </summary>
    /// <param name="newProgress">新的进度值</param>
    public void SetProgress(float newProgress)
    {
        // 1. 将值限制在 0-1 之间
        float clampedProgress = Mathf.Clamp01(newProgress);

        // 2. 将值精确到小数点后3位
        float roundedProgress = Mathf.Round(clampedProgress * 1000f) / 1000f;

        // 3. 只有当值真正发生变化时才更新和触发事件
        if (Mathf.Abs(_currentProgress - roundedProgress) > 0.0001f)
        {
            _currentProgress = roundedProgress;
            Debug.Log("Progress updated: " + _currentProgress); // 用于调试，可以取消注释查看

            // 4. 触发事件，通知所有监听者
            OnProgressChanged?.Invoke(_currentProgress);
        }
    }
}