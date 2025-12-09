using UnityEngine;
using System.Collections; // ��Ҫ�����ʹ��Э�� (IEnumerator)
using System.Collections.Generic;

public class StatefulRendererToggler : MonoBehaviour
{
    private List<Renderer> allRenderers;
    private bool isInitialized = false; // ����һ����־λ����ֹ�ظ���ʼ��

    void Awake()
    {
        // ��Awake�У�����ֻ��ʼ���б������������
        allRenderers = new List<Renderer>();
    }

    void OnEnable()
    {
        // 订阅 DynamicBindingManager 的绑定状态变化事件
        DynamicBindingManager.OnBindingStateChanged += HandleModeChange;
    }

    void OnDisable()
    {
        // 取消订阅
        DynamicBindingManager.OnBindingStateChanged -= HandleModeChange;
    }

    // Start�������������������ǵ��ӳٳ�ʼ��Э��
    IEnumerator Start()
    {
        // --- �����޸����ȴ�һ֡ ---
        // �����ͣ��Э�̵�ִ�У�ֱ����һ֡��Update֮ǰ��
        // ��ʱ�����������ű���Awake()��Start()��������ִ����ϡ�
        yield return null;

        // --- ���ڣ����ǿ��԰�ȫ���Ѽ�������Ⱦ���� ---
        // ����б��Է���һ�������ڱ༭���У�
        allRenderers.Clear();
        // �Ѽ������弰�����������壨���������Ѿ����ڵ�Բ�����ϵ�������Ⱦ��
        allRenderers.AddRange(GetComponentsInChildren<Renderer>(true));

        // ���Ϊ�ѳ�ʼ��
        isInitialized = true;

        // 初始状态：默认禁用（没有绑定）
        HandleModeChange(false);
    }

    /// <summary>
    /// ����InteractionStateManager���յ��¼�ʱ���˷��������á�
    /// </summary>
    private void HandleModeChange(bool isModeActive)
    {
        // �����û��ʼ����ɣ���ִ���κβ���
        if (!isInitialized || allRenderers == null) return;

        // 检查当前模式，如果是 DynamicBindingInput 模式且当前对象是 Tripwire，则不显示
        bool isTripwire = gameObject.name.Contains("Tripwire");
        if (isTripwire &&
            GameManager.Instance != null &&
            GameManager.Instance.GetCurrentMode() == SliderParameterConfig.InteractionMode.DynamicBindingInput)
        {
            Debug.Log("[StatefulRendererToggler] DynamicBindingInput mode detected on Tripwire, keeping renderers disabled");
            isModeActive = false; // 强制禁用 Tripwire
        }

        foreach (var renderer in allRenderers)
        {
            if (renderer != null)
            {
                renderer.enabled = isModeActive;
            }
        }
    }
}