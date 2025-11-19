using UnityEngine;

public class TripwireManager : MonoBehaviour
{
    [Header("Anchors")]
    [Tooltip("要连接的目标追踪器的索引 (0 = 第一个, 1 = 第二个, etc.)")]
    public int targetTrackerIndex = 0;
    [Tooltip("终点锚点 (例如，Canvas左下角的空物体)")]
    public Transform endAnchor;

    [Header("Double-Tap Interaction")]
    [Tooltip("双击以关闭模式的时间阈值（秒）")]
    public float doubleTapTimeThreshold = 0.5f; // 半秒内连续两次

    // --- 新增：用于双击检测的私有变量 ---
    private float _firstTapTime = -1f; // -1 表示没有等待中的第一次点击
    public const string HandInteractorTag = "HandInteractor"; // 用于识别手的标签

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

    // --- 新增：碰撞检测逻辑 ---
    private void OnTriggerEnter(Collider other)
    {
        // 1. 检查碰撞的物体是否是我们的手部交互物
        if (other.CompareTag(HandInteractorTag))
        {
            // 2. 检查这是否是规定时间内的第二次点击
            if (Time.time < _firstTapTime + doubleTapTimeThreshold)
            {
                Debug.Log("Double-tap detected on tripwire! Deactivating adjustment mode.");

                // 成功双击！调用状态管理器来关闭模式
                InteractionStateManager.Instance.DeactivateAdjustmentMode();

                // 重置计时器，防止连续触发
                _firstTapTime = -1f;
            }
            else
            {
                // 3. 如果不是，那么这就是第一次点击，我们记录下当前时间
                Debug.Log("First tap detected on tripwire.");
                _firstTapTime = Time.time;
            }
        }
    }
}