using UnityEngine;

/// <summary>
/// 音效管理器单例 - 统一管理所有游戏音效
/// </summary>
public class AudioManager : MonoBehaviour
{
    // 单例实例
    private static AudioManager _instance;
    public static AudioManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // 尝试在场景中查找
                _instance = FindObjectOfType<AudioManager>();

                // 如果场景中没有，创建一个新的
                if (_instance == null)
                {
                    GameObject audioManagerObj = new GameObject("AudioManager");
                    _instance = audioManagerObj.AddComponent<AudioManager>();
                    DontDestroyOnLoad(audioManagerObj);
                    Debug.Log("[AudioManager] Auto-created AudioManager instance");
                }
            }
            return _instance;
        }
    }

    [Header("UI Interaction Sounds")]
    [Tooltip("Slider 值变化时的音效")]
    [SerializeField] private AudioClip sliderTikSound;

    [Header("Handler & Binding Sounds")]
    [Tooltip("Light Handler 吸附到 Anchor 时的音效")]
    [SerializeField] private AudioClip handlerSnapSound;

    [Tooltip("建立动态绑定时的音效")]
    [SerializeField] private AudioClip dynamicBindingSound;

    [Header("Button Click Sounds")]
    [Tooltip("成功创建 Light Handler 时的音效")]
    [SerializeField] private AudioClip createHandlerSound;

    [Tooltip("点击 Write Data 按钮时的音效")]
    [SerializeField] private AudioClip writeDataSound;

    [Header("Tilt & Selection Sounds")]
    [Tooltip("倾斜状态变化音效（进入/退出选择模式）")]
    [SerializeField] private AudioClip tiltStateChangeSound;

    [Tooltip("选择 Slider 音效（左右倾斜选择时）")]
    [SerializeField] private AudioClip sliderSelectSound;

    [Header("Additional Sounds")]
    [Tooltip("通用确认音效")]
    [SerializeField] private AudioClip confirmSound;

    [Tooltip("通用错误音效")]
    [SerializeField] private AudioClip errorSound;

    [Tooltip("通用成功音效")]
    [SerializeField] private AudioClip successSound;

    // AudioSource 组件
    private AudioSource audioSource;

    private void Awake()
    {
        // 单例模式：确保只有一个实例
        if (_instance != null && _instance != this)
        {
            Debug.LogWarning("[AudioManager] Duplicate AudioManager detected, destroying this instance");
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        // 初始化 AudioSource
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        Debug.Log("[AudioManager] AudioManager initialized");
    }

    /// <summary>
    /// 播放 Slider 值变化音效
    /// </summary>
    public void PlaySliderTik()
    {
        PlaySound(sliderTikSound);
    }

    /// <summary>
    /// 播放 Handler 吸附音效
    /// </summary>
    public void PlayHandlerSnap()
    {
        PlaySound(handlerSnapSound);
    }

    /// <summary>
    /// 播放动态绑定音效
    /// </summary>
    public void PlayDynamicBinding()
    {
        PlaySound(dynamicBindingSound);
    }

    /// <summary>
    /// 播放创建 Handler 音效
    /// </summary>
    public void PlayCreateHandler()
    {
        PlaySound(createHandlerSound);
    }

    /// <summary>
    /// 播放写入数据音效
    /// </summary>
    public void PlayWriteData()
    {
        PlaySound(writeDataSound);
    }

    /// <summary>
    /// 播放确认音效
    /// </summary>
    public void PlayConfirm()
    {
        PlaySound(confirmSound);
    }

    /// <summary>
    /// 播放错误音效
    /// </summary>
    public void PlayError()
    {
        PlaySound(errorSound);
    }

    /// <summary>
    /// 播放成功音效
    /// </summary>
    public void PlaySuccess()
    {
        PlaySound(successSound);
    }

    /// <summary>
    /// 播放倾斜状态变化音效
    /// </summary>
    public void PlayTiltStateChange()
    {
        PlaySound(tiltStateChangeSound);
    }

    /// <summary>
    /// 播放选择 Slider 音效
    /// </summary>
    public void PlaySliderSelect()
    {
        PlaySound(sliderSelectSound);
    }

    /// <summary>
    /// 通用播放音效方法
    /// </summary>
    /// <param name="clip">要播放的音频片段</param>
    /// <param name="volumeScale">音量缩放（0-1），默认为1</param>
    public void PlaySound(AudioClip clip, float volumeScale = 1f)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, volumeScale);
        }
    }

    /// <summary>
    /// 设置全局音效音量
    /// </summary>
    public void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = Mathf.Clamp01(volume);
        }
    }

    /// <summary>
    /// 获取当前音量
    /// </summary>
    public float GetVolume()
    {
        return audioSource != null ? audioSource.volume : 1f;
    }

    /// <summary>
    /// 静音/取消静音
    /// </summary>
    public void SetMute(bool mute)
    {
        if (audioSource != null)
        {
            audioSource.mute = mute;
        }
    }
}
