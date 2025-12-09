using UnityEngine;

public class TripwireManager : MonoBehaviour
{
    [Header("Anchors")]
    [Tooltip("Ҫ���ӵ�Ŀ��׷���������� (0 = ��һ��, 1 = �ڶ���, etc.)")]
    public int targetTrackerIndex = 0;
    [Tooltip("�յ�ê�� (���磬Canvas���½ǵĿ�����)")]
    public Transform endAnchor;

    [Header("Event Channels")]
    [Tooltip("绑定请求事件通道")]
    public SliderBindingRequestEventChannel bindingRequestChannel;

    [Header("Double-Tap Interaction")]
    [Tooltip("˫���Թر�ģʽ��ʱ����ֵ���룩")]
    public float doubleTapTimeThreshold = 0.5f; // ��������������

    // --- ����������˫������˽�б��� ---
    private float _firstTapTime = -1f; // -1 ��ʾû�еȴ��еĵ�һ�ε��
    public const string HandInteractorTag = "HandInteractor"; // ����ʶ���ֵı�ǩ

    private Transform startAnchor;
    private Vector3 initialScale;

    void Start()
    {
        initialScale = transform.localScale;
        if (endAnchor == null)
        {
            Debug.LogError("Tripwire 'endAnchor' has not been assigned in the Inspector!", this);
            this.enabled = false;
        }
    }

    private void OnEnable()
    {
        ObjectTrackerManager.OnTrackerObjectInstantiated += HandleTrackerInstantiation;
    }

    private void OnDisable()
    {
        ObjectTrackerManager.OnTrackerObjectInstantiated -= HandleTrackerInstantiation;
    }

    private void HandleTrackerInstantiation(int index, GameObject trackerObject)
    {
        if (index == targetTrackerIndex)
        {
            Transform anchor = trackerObject.transform.Find("TrackerAnchor");
            if (anchor != null)
            {
                startAnchor = anchor;
            }
            else
            {
                Debug.LogWarning($"Could not find 'TrackerAnchor' on '{trackerObject.name}'. Using root as anchor.", trackerObject);
                startAnchor = trackerObject.transform;
            }
        }
    }

    void LateUpdate()
    {
        if (startAnchor == null || endAnchor == null) return;

        Vector3 startPos = startAnchor.position;
        Vector3 endPos = endAnchor.position;
        Vector3 direction = endPos - startPos;
        float distance = direction.magnitude;

        transform.position = (startPos + endPos) / 2f;
        transform.up = direction;
        transform.localScale = new Vector3(initialScale.x, distance / 2f, initialScale.z);
    }

    // --- ��������ײ����߼� ---
    private void OnTriggerEnter(Collider other)
    {
        // 检查当前模式，如果是 DynamicBindingInput 模式，不处理解绑逻辑
        if (GameManager.Instance != null &&
            GameManager.Instance.GetCurrentMode() == SliderParameterConfig.InteractionMode.DynamicBindingInput)
        {
            // DynamicBindingInput 模式下禁用双击解绑功能
            // TODO: 未来可以在这里实现替代的解绑方式
            return;
        }

        // 1. �����ײ�������Ƿ������ǵ��ֲ�������
        if (other.CompareTag(HandInteractorTag))
        {
            // 2. ������Ƿ��ǹ涨ʱ���ڵĵڶ��ε��
            if (Time.time < _firstTapTime + doubleTapTimeThreshold)
            {
                Debug.Log("[TripwireManager] Double-tap detected! Broadcasting unbinding request.");

                // 广播解绑请求
                if (bindingRequestChannel != null)
                {
                    bindingRequestChannel.BroadcastUnbindingRequest();
                }
                else
                {
                    Debug.LogWarning("[TripwireManager] Binding request channel not assigned!");
                }

                // ���ü�ʱ������ֹ��������
                _firstTapTime = -1f;
            }
            else
            {
                // 3. ������ǣ���ô����ǵ�һ�ε�������Ǽ�¼�µ�ǰʱ��
                Debug.Log("[TripwireManager] First tap detected on tripwire.");
                _firstTapTime = Time.time;
            }
        }
    }
}