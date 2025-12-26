using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// 让 Light_handler 在释放时可以吸附到 Light_Anchor 上
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(Rigidbody))]
public class LightHandlerSnapToAnchor : MonoBehaviour
{
    /// <summary>
    /// 吸附完成时触发的事件
    /// </summary>
    public event Action<LightHandlerSnapToAnchor> OnSnapCompleted;

    [Header("Snap Settings")]
    [Tooltip("Light_Anchor 的 Transform")]
    public Transform anchorTransform;

    [Tooltip("吸附动画的持续时间（秒）")]
    public float snapDuration = 0.3f;

    [Tooltip("Light_Anchor 的标签")]
    public string anchorTag = "LightAnchor_0";

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;

    // 用于检测是否在锚点区域内
    private bool isTouchingAnchor = false;

    // 用于管理吸附动画的协程
    private Coroutine snapCoroutine;

    // 记录初始位置和旋转
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    // 防止重复吸附的状态锁
    private bool hasSnapped = false;

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();

        // 记录初始状态
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectExited.AddListener(OnRelease);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectExited.RemoveListener(OnRelease);
        }
    }

    /// <summary>
    /// 当用户释放 handler 时触发
    /// </summary>
    private void OnRelease(SelectExitEventArgs args)
    {
        // 防护：如果已经吸附过，直接返回
        if (hasSnapped)
        {
            Debug.LogWarning($"[LightHandlerSnapToAnchor] {gameObject.name} already snapped, ignoring duplicate release");
            return;
        }

        // 停止之前的吸附动画
        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
        }

        // 如果在锚点区域内释放
        if (isTouchingAnchor && anchorTransform != null)
        {
            // 立即设置标志，防止协程期间的重复触发
            hasSnapped = true;
            Debug.Log($"[LightHandlerSnapToAnchor] {gameObject.name} starting snap, locked to prevent duplicates");

            // 开始吸附动画
            snapCoroutine = StartCoroutine(SnapToAnchor());
        }
    }

    /// <summary>
    /// 检测是否进入了锚点的碰撞区域
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(anchorTag))
        {
            isTouchingAnchor = true;
        }
    }

    /// <summary>
    /// 检测是否离开了锚点的碰撞区域
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(anchorTag))
        {
            isTouchingAnchor = false;
        }
    }

    /// <summary>
    /// 吸附到锚点的动画协程
    /// </summary>
    private IEnumerator SnapToAnchor()
    {
        if (anchorTransform == null)
        {
            yield break;
        }

        // 在开始吸附动画前，将 spot light 的 intensity 设置为 0
        Light spotLight = GetComponentInChildren<Light>();
        if (spotLight != null)
        {
            spotLight.intensity = 0f;
            Debug.Log($"[LightHandlerSnapToAnchor] Set spot light intensity to 0 for {gameObject.name}");
        }

        // 记录起始位置和旋转
        transform.GetPositionAndRotation(out Vector3 startPosition, out Quaternion startRotation);

        // 目标位置和旋转（锚点的位置和旋转）
        anchorTransform.GetPositionAndRotation(out Vector3 targetPosition, out Quaternion targetRotation);
        float elapsedTime = 0f;

        while (elapsedTime < snapDuration)
        {
            float progress = elapsedTime / snapDuration;
            // 使用 SmoothStep 让动画更自然
            progress = Mathf.SmoothStep(0, 1, progress);

            // 插值位置和旋转
            transform.SetPositionAndRotation(Vector3.Lerp(startPosition, targetPosition, progress), Quaternion.Slerp(startRotation, targetRotation, progress));
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 确保最终精确对齐
        transform.SetPositionAndRotation(targetPosition, targetRotation);

        // 吸附完成后，禁用抓取功能，防止用户再次抓取
        if (grabInteractable != null)
        {
            grabInteractable.enabled = false;
            Debug.Log($"[LightHandlerSnapToAnchor] Grab disabled for {gameObject.name}");
        }

        // 隐藏 anchor
        if (anchorTransform != null)
        {
            anchorTransform.gameObject.SetActive(false);
            Debug.Log($"[LightHandlerSnapToAnchor] Anchor {anchorTransform.name} is now hidden");
        }

        // 触发吸附完成事件
        OnSnapCompleted?.Invoke(this);
    }
}
