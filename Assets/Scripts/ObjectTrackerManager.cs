// 你刚刚添加的 TrackerVisualConfig 类应该在这里
using System.Collections.Generic;
using Unity.XR.PXR;
using UnityEngine;

[System.Serializable]
public class TrackerVisualConfig
{
    [Tooltip("用于此追踪器的视觉模型预制体")]
    public GameObject prefab;
    [Tooltip("模型相对于追踪器的位置偏移")]
    public Vector3 positionOffset = Vector3.zero;
    [Tooltip("模型相对于追踪器的旋转偏移（欧拉角）")]
    public Vector3 rotationOffset = Vector3.zero;
}


// 主类开始
public class ObjectTrackerManager : MonoBehaviour
{

    // --- 新增：内部类，用于存储每个追踪器的状态 ---
    private class TrackedObjectState
    {
        public GameObject VisualObject { get; set; }
        public bool HasBeenFound { get; set; } // 标记这个追踪器是否至少被成功定位过一次
        public Vector3 InitialScale { get; set; } // 新增：用于存储预制体的原始缩放
    }

    [Header("Tracker Visuals Configuration")]
    [Tooltip("为每个追踪器配置视觉模型。列表中的第一个元素对应第一个连接的追踪器，第二个对应第二个，以此类推。")]
    public List<TrackerVisualConfig> trackerVisuals; // <--- 核心修改：使用配置列表

    public const string TrackerTag = "TrackerObject";

    // --- 新增：全局静态事件 ---
    // Action<int, GameObject> 表示这个事件会传递两个参数：追踪器的索引(int)和被实例化的物体(GameObject)
    public static event System.Action<int, GameObject> OnTrackerObjectInstantiated;

    private Transform objectTrackers;
    private bool updateOT = true;
    private List<long> trackerIds = new List<long>();

    // 用于存储已实例化的追踪器模型，方便管理
    private List<GameObject> instantiatedTrackerObjects = new List<GameObject>();

    // --- 修改：使用新的状态类列表 ---
    private List<TrackedObjectState> trackedObjects = new List<TrackedObjectState>();

    // --- 计算旋转的变量 ---
    private bool isFirstFrameForRotation = true;
    private float previousYAngle = 0f;
    private float totalYRotation = 0f;

    void Start()
    {
        objectTrackers = transform;
        int res = -1;
#if PICO_OPENXR_SDK
#else
        PXR_MotionTracking.RequestMotionTrackerCompleteAction += RequestMotionTrackerComplete;
        res = PXR_MotionTracking.CheckMotionTrackerNumber(MotionTrackerNum.TWO);
#endif
        if (res == 0)
        {
            objectTrackers.gameObject.SetActive(true);
        }
    }

    private void RequestMotionTrackerComplete(RequestMotionTrackerCompleteEventData obj)
    {
        trackerIds.Clear();
        foreach (var state in trackedObjects)
        {
            if (state.VisualObject != null) Destroy(state.VisualObject);
        }
        trackedObjects.Clear();

        for (int i = 0; i < (int)obj.trackerCount; i++)
        {
            trackerIds.Add(obj.trackerIds[i]);
        }

        for (int i = 0; i < trackerIds.Count; i++)
        {
            GameObject newInstance = null;
            if (i < trackerVisuals.Count && trackerVisuals[i].prefab != null)
            {
                var config = trackerVisuals[i];
                newInstance = Instantiate(config.prefab, objectTrackers);
                newInstance.tag = TrackerTag;
                Collider col = newInstance.GetComponent<Collider>();
                if (col != null) col.isTrigger = true;
            }
            else
            {
                newInstance = new GameObject($"Tracker_{i}_Placeholder");
                newInstance.transform.parent = objectTrackers;
            }

            // --- 核心修改：读取并存储原始缩放 ---
            Vector3 prefabScale = newInstance.transform.localScale; // 1. 读取
            newInstance.transform.localScale = Vector3.zero;      // 2. 隐藏

            // 3. 存储到新的状态对象中
            trackedObjects.Add(new TrackedObjectState
            {
                VisualObject = newInstance,
                HasBeenFound = false,
                InitialScale = prefabScale // 存储
            });

            OnTrackerObjectInstantiated?.Invoke(i, newInstance);
        }

        updateOT = true;
    }

    void Update()
    {
#if UNITY_ANDROID
        if (!updateOT || trackerIds.Count == 0) return;

        MotionTrackerLocation location = new MotionTrackerLocation();

        for (int i = 0; i < trackerIds.Count; i++)
        {
            if (i >= trackedObjects.Count) continue;

            var state = trackedObjects[i];
            bool isValidPose = false;
            int result = -1;
#if PICO_OPENXR_SDK
#else
            result = PXR_MotionTracking.GetMotionTrackerLocation(trackerIds[i], ref location, ref isValidPose);
#endif

            if (result == 0 && isValidPose)
            {
                var config = trackerVisuals[i];
                var child = state.VisualObject;

                if (child)
                {
                    Quaternion trackerRotation = location.pose.Orientation.ToQuat();
                    Quaternion offsetRotation = Quaternion.Euler(config.rotationOffset);
                    child.transform.localPosition = location.pose.Position.ToVector3() + (trackerRotation * config.positionOffset);
                    child.transform.localRotation = trackerRotation * offsetRotation;

                    if (!state.HasBeenFound)
                    {
                        // --- 核心修改：恢复预制体的原始缩放，而不是硬编码值 ---
                        child.transform.localScale = state.InitialScale;
                        state.HasBeenFound = true;
                    }
                    // --- 核心修改：删除了原来在这里的 child.transform.localScale = ... 那一行 ---

                    if (i == 0)
                    {
                        ProcessTrackerRotation(location.pose.Orientation.ToQuat());
                    }
                }
            }
        }
#endif
    }

    // ProcessTrackerRotation 方法保持不变
    private void ProcessTrackerRotation(Quaternion currentRotation)
    {
        if (InteractionStateManager.Instance == null || !InteractionStateManager.Instance.IsAdjustmentModeActive)
        {
            return;
        }
        float currentYAngle = currentRotation.eulerAngles.y;
        if (isFirstFrameForRotation)
        {
            previousYAngle = currentYAngle;
            isFirstFrameForRotation = false;
            return;
        }
        float deltaAngle = Mathf.DeltaAngle(previousYAngle, currentYAngle);
        totalYRotation += deltaAngle;
        previousYAngle = currentYAngle;
        totalYRotation = Mathf.Clamp(totalYRotation, 0f, 720f);
        float progress = totalYRotation / 720f;
        if (ProgressManager.Instance != null)
        {
            ProgressManager.Instance.SetProgress(progress);
        }
        else
        {
            Debug.LogWarning("ProgressManager instance not found in the scene.");
        }
    }
}