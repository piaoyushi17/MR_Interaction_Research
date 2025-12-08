// ��ո����ӵ� TrackerVisualConfig ��Ӧ��������
using System.Collections.Generic;
using Unity.XR.PXR;
using UnityEngine;

[System.Serializable]
public class TrackerVisualConfig
{
    [Tooltip("���ڴ�׷�������Ӿ�ģ��Ԥ����")]
    public GameObject prefab;
    [Tooltip("ģ�������׷������λ��ƫ��")]
    public Vector3 positionOffset = Vector3.zero;
    [Tooltip("ģ�������׷��������תƫ�ƣ�ŷ���ǣ�")]
    public Vector3 rotationOffset = Vector3.zero;
}


// ���࿪ʼ
public class ObjectTrackerManager : MonoBehaviour
{

    // --- �������ڲ��࣬���ڴ洢ÿ��׷������״̬ ---
    private class TrackedObjectState
    {
        public GameObject VisualObject { get; set; }
        public bool HasBeenFound { get; set; } // ������׷�����Ƿ����ٱ��ɹ���λ��һ��
        public Vector3 InitialScale { get; set; } // ���������ڴ洢Ԥ�����ԭʼ����
    }

    [Header("Tracker Visuals Configuration")]
    [Tooltip("Ϊÿ��׷���������Ӿ�ģ�͡��б��еĵ�һ��Ԫ�ض�Ӧ��һ�����ӵ�׷�������ڶ�����Ӧ�ڶ������Դ����ơ�")]
    public List<TrackerVisualConfig> trackerVisuals; // <--- �����޸ģ�ʹ�������б�

    [Header("Event Channels")]
    [Tooltip("Tracker 数据广播通道")]
    public TrackerDataEventChannel trackerDataEventChannel;

    public const string TrackerTag = "TrackerObject";

    // --- ������ȫ�־�̬�¼� ---
    // Action<int, GameObject> ��ʾ����¼��ᴫ������������׷����������(int)�ͱ�ʵ����������(GameObject)
    public static event System.Action<int, GameObject> OnTrackerObjectInstantiated;

    private Transform objectTrackers;
    private bool updateOT = true;
    private List<long> trackerIds = new List<long>();

    // ���ڴ洢��ʵ������׷����ģ�ͣ��������
    private List<GameObject> instantiatedTrackerObjects = new List<GameObject>();

    // --- �޸ģ�ʹ���µ�״̬���б� ---
    private List<TrackedObjectState> trackedObjects = new List<TrackedObjectState>();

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

                // === ���´��룺���� TrackerIdentifier ��� ===
                TrackerIdentifier identifier = newInstance.AddComponent<TrackerIdentifier>();
                identifier.SetTrackerIndex(i);
            }
            else
            {
                newInstance = new GameObject($"Tracker_{i}_Placeholder");
                newInstance.transform.parent = objectTrackers;
            }

            // --- �����޸ģ���ȡ���洢ԭʼ���� ---
            Vector3 prefabScale = newInstance.transform.localScale; // 1. ��ȡ
            newInstance.transform.localScale = Vector3.zero;      // 2. ����

            // 3. �洢���µ�״̬������
            trackedObjects.Add(new TrackedObjectState
            {
                VisualObject = newInstance,
                HasBeenFound = false,
                InitialScale = prefabScale // �洢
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
                        // --- �����޸ģ����Ԥ�����ԭʼ���ţ�������Ӳ����ֵ ---
                        child.transform.localScale = state.InitialScale;
                        state.HasBeenFound = true;
                    }
                    // --- �����޸ģ�ɾ����ԭ��������� child.transform.localScale = ... ��һ�� ---

                    // === ���´��룺�㲥 tracker ��ת���� ===
                    if (trackerDataEventChannel != null)
                    {
                        trackerDataEventChannel.BroadcastTrackerRotation(i, trackerRotation);
                    }
                }
            }
        }
#endif
    }
}