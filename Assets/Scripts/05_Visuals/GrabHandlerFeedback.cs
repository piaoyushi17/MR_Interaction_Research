using System.Collections; // 需要这个来使用协程 (IEnumerator)
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables; // XRGrabInteractable 所在的命名空间

// 确保这个脚本总是和XR Grab Interactable组件挂在同一个物体上
[RequireComponent(typeof(XRGrabInteractable))]
public class GrabHandlerFeedback : MonoBehaviour
{
    [Header("Object References")]
    [Tooltip("需要被缩放的子Canvas对象")]
    public Transform canvasTransform;

    [Header("Event Channels")]
    [Tooltip("绑定请求事件通道")]
    public SliderBindingRequestEventChannel bindingRequestChannel;

    [Header("Animation Settings")]
    [Tooltip("当物体被抓取时，Canvas缩小到的目标尺寸")]
    public Vector3 grabScale = new Vector3(0.1f, 0.1f, 0.1f);

    [Tooltip("所有过渡动画（缩放、位移、旋转）的持续时间（秒）")]
    public float transitionDuration = 0.25f;

    private XRGrabInteractable grabInteractable;

    // 用于存储初始状态的变量
    private Vector3 initialHandlerPosition;
    private Quaternion initialHandlerRotation;
    private Vector3 initialCanvasScale;
    private Vector3 initialCanvasPosition; // 新增：保存 canvas 的初始局部位置

    // 用于管理正在运行的协程，防止动画冲突
    private Coroutine scaleCoroutine;
    private Coroutine transformCoroutine;

    // 碰撞检测状态
    private bool isTouchingTracker = false;
    private int touchingTrackerIndex = -1;

    // 缩放锚点相关
    private Vector3 grabAttachPointParentLocal; // 手指抓取点在 canvas 父空间的局部坐标

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();

        if (canvasTransform == null)
        {
            Debug.LogError("请在Inspector中指定Canvas Transform!", this);
            return;
        }

        // 在游戏开始时，记录下初始的位置、旋转和缩放
        initialHandlerPosition = transform.position;
        initialHandlerRotation = transform.rotation;
        initialCanvasScale = canvasTransform.localScale;
        initialCanvasPosition = canvasTransform.localPosition;
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrab);
            grabInteractable.selectExited.AddListener(OnRelease);
        }

        // --- BUG FIX ---
        // 当这个物体被重新激活时（例如从调节模式退出时），
        // 立刻将它的位置、旋转和Canvas的缩放恢复到初始状态。
        // 这确保了它总是出现在正确的位置。
        transform.position = initialHandlerPosition;
        transform.rotation = initialHandlerRotation;
        if (canvasTransform != null)
        {
            canvasTransform.localScale = initialCanvasScale;
            canvasTransform.localPosition = initialCanvasPosition;
        }

        // 同时清空物理速度，防止它出现时带有残余的动量
        //Rigidbody rb = GetComponent<Rigidbody>();
        //if (rb != null)
        //{
        //    rb.linearVelocity = Vector3.zero;
        //    rb.angularVelocity = Vector3.zero;
        //}

        // 重置碰撞状态
        isTouchingTracker = false;
        touchingTrackerIndex = -1;
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnGrab);
            grabInteractable.selectExited.RemoveListener(OnRelease);
        }
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        // 在开始新动画前，先停止任何正在运行的旧动画，防止冲突
        StopAllRunningCoroutines();

        // 启动缩放动画的协程
        if (canvasTransform != null)
        {
            // 获取手指的附着点位置（世界坐标）
            Vector3 attachPointWorld = args.interactorObject.GetAttachTransform(args.interactableObject).position;

            // 转换为 canvas 父对象的局部坐标（用于缩放锚点计算）
            grabAttachPointParentLocal = canvasTransform.parent.InverseTransformPoint(attachPointWorld);

            scaleCoroutine = StartCoroutine(AnimateScale(grabScale, true));
        }
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        StopAllRunningCoroutines();

        // 检查松手时是否正与追踪器接触
        if (isTouchingTracker && touchingTrackerIndex >= 0)
        {
            // 找到所属的 Slider_Panel
            GameObject sliderPanel = FindParentSliderPanel();

            if (sliderPanel != null && bindingRequestChannel != null)
            {
                // BUG FIX: 在建立绑定时，也要恢复 Canvas 的缩放和位置
                // 但不恢复 Handler 的位置和旋转（由 DynamicBindingManager 控制）
                if (canvasTransform != null)
                {
                    scaleCoroutine = StartCoroutine(AnimateScale(initialCanvasScale, false));
                }

                // 广播绑定请求事件
                bindingRequestChannel.BroadcastBindingRequest(
                    this.gameObject,        // grab handler
                    sliderPanel,            // slider panel
                    touchingTrackerIndex    // tracker index
                );
                Debug.Log($"[GrabHandlerFeedback] Binding requested for Tracker {touchingTrackerIndex}");
            }
            else
            {
                Debug.LogWarning("[GrabHandlerFeedback] Cannot request binding: slider panel or channel not found");
                // 执行返回动画
                ExecuteReturnAnimation();
            }
        }
        else
        {
            // 如果没有接触 tracker，执行返回动画
            ExecuteReturnAnimation();
        }

        //Rigidbody rb = GetComponent<Rigidbody>();
        //if (rb != null)
        //{
        //    rb.linearVelocity = Vector3.zero;
        //    rb.angularVelocity = Vector3.zero;
        //}
    }

    /// <summary>
    /// 执行返回初始位置的动画
    /// </summary>
    private void ExecuteReturnAnimation()
    {
        if (canvasTransform != null)
        {
            scaleCoroutine = StartCoroutine(AnimateScale(initialCanvasScale, false));
        }
        transformCoroutine = StartCoroutine(AnimateTransform(initialHandlerPosition, initialHandlerRotation));
    }

    /// <summary>
    /// 向上查找所属的 Slider_Panel
    /// </summary>
    private GameObject FindParentSliderPanel()
    {
        Transform current = transform;
        while (current != null)
        {
            if (current.name.Contains("Slider_Panel"))
            {
                return current.gameObject;
            }
            current = current.parent;
        }
        return null;
    }

    // --- 新增：触发器检测方法 ---
    /// <summary>
    /// 公开方法：更新记录的初始状态（用于运行时调整后保存新的初始位置）
    /// </summary>
    public void UpdateInitialTransform()
    {
        initialHandlerPosition = transform.position;
        initialHandlerRotation = transform.rotation;
        if (canvasTransform != null)
        {
            initialCanvasScale = canvasTransform.localScale;
            initialCanvasPosition = canvasTransform.localPosition;
        }
        Debug.Log($"[GrabHandlerFeedback] Updated initial transform for {gameObject.name}");
    }

    private void OnTriggerEnter(Collider other)
    {
        // 当进入一个触发器时，检查它的标签是否是追踪器
        if (other.CompareTag(ObjectTrackerManager.TrackerTag))
        {
            // 获取 tracker 索引
            TrackerIdentifier identifier = other.GetComponent<TrackerIdentifier>();
            if (identifier != null)
            {
                touchingTrackerIndex = identifier.GetTrackerIndex();
                isTouchingTracker = true;
                Debug.Log($"[GrabHandlerFeedback] Touching Tracker {touchingTrackerIndex}");
            }
            else
            {
                Debug.LogWarning("[GrabHandlerFeedback] Tracker object missing TrackerIdentifier component");
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // 当离开一个触发器时，同样检查标签
        if (other.CompareTag(ObjectTrackerManager.TrackerTag))
        {
            Debug.Log($"[GrabHandlerFeedback] Stopped touching Tracker {touchingTrackerIndex}");
            isTouchingTracker = false;
            touchingTrackerIndex = -1;
        }
    }

    /// <summary>
    /// 停止所有正在运行的动画协程。
    /// </summary>
    private void StopAllRunningCoroutines()
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
            scaleCoroutine = null;
        }
        if (transformCoroutine != null)
        {
            StopCoroutine(transformCoroutine);
            transformCoroutine = null;
        }
    }

    /// <summary>
    /// 协程：在指定时间内平滑地将Canvas缩放到目标尺寸。
    /// </summary>
    /// <param name="targetScale">目标缩放值</param>
    /// <param name="useGrabAnchor">是否使用手指抓取点作为缩放锚点（true=以手指为锚点，false=以canvas中心为锚点并恢复初始位置）</param>
    private IEnumerator AnimateScale(Vector3 targetScale, bool useGrabAnchor)
    {
        float elapsedTime = 0f;
        Vector3 startingScale = canvasTransform.localScale;
        Vector3 startingPosition = canvasTransform.localPosition;

        while (elapsedTime < transitionDuration)
        {
            // 计算动画进度 (0到1)
            float progress = elapsedTime / transitionDuration;
            // 使用SmoothStep让动画有缓入缓出的效果，看起来更自然
            progress = Mathf.SmoothStep(0, 1, progress);

            // 使用线性插值计算当前帧的缩放值
            Vector3 currentScale = Vector3.Lerp(startingScale, targetScale, progress);
            canvasTransform.localScale = currentScale;

            // 如果使用手指抓取点作为锚点，需要调整位置以保持锚点位置不变
            if (useGrabAnchor)
            {
                // 计算缩放比例（当前缩放 / 起始缩放）
                Vector3 scaleRatio = new Vector3(
                    currentScale.x / startingScale.x,
                    currentScale.y / startingScale.y,
                    currentScale.z / startingScale.z
                );

                // 计算锚点相对于起始 pivot 的向量
                Vector3 anchorToPivot = grabAttachPointParentLocal - startingPosition;

                // 缩放后的向量（锚点到新 pivot 的距离）
                Vector3 scaledVector = Vector3.Scale(anchorToPivot, scaleRatio);

                // 新的 pivot 位置 = 锚点位置 - 缩放后的向量
                // 这样可以保证锚点在世界空间的位置保持不变
                canvasTransform.localPosition = grabAttachPointParentLocal - scaledVector;
            }
            else
            {
                // 不使用锚点时，同时恢复到初始位置
                canvasTransform.localPosition = Vector3.Lerp(startingPosition, initialCanvasPosition, progress);
            }

            elapsedTime += Time.deltaTime; // 更新经过的时间
            yield return null; // 等待下一帧
        }

        // 循环结束后，确保最终值被精确设置，防止浮点数误差
        canvasTransform.localScale = targetScale;

        // 设置最终位置
        if (useGrabAnchor)
        {
            Vector3 finalScaleRatio = new Vector3(
                targetScale.x / startingScale.x,
                targetScale.y / startingScale.y,
                targetScale.z / startingScale.z
            );
            Vector3 finalAnchorToPivot = grabAttachPointParentLocal - startingPosition;
            Vector3 finalScaledVector = Vector3.Scale(finalAnchorToPivot, finalScaleRatio);
            canvasTransform.localPosition = grabAttachPointParentLocal - finalScaledVector;
        }
        else
        {
            canvasTransform.localPosition = initialCanvasPosition;
        }
    }

    /// <summary>
    /// 协程：在指定时间内平滑地将Handler移动和旋转到目标状态。
    /// </summary>
    private IEnumerator AnimateTransform(Vector3 targetPosition, Quaternion targetRotation)
    {
        float elapsedTime = 0f;
        Vector3 startingPosition = transform.position;
        Quaternion startingRotation = transform.rotation;

        while (elapsedTime < transitionDuration)
        {
            float progress = Mathf.SmoothStep(0, 1, elapsedTime / transitionDuration);

            // 对位置使用线性插值 (Lerp)
            transform.position = Vector3.Lerp(startingPosition, targetPosition, progress);
            // 对旋转使用球面线性插值 (Slerp)，这是处理旋转的正确方式
            transform.rotation = Quaternion.Slerp(startingRotation, targetRotation, progress);

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 确保最终状态被精确设置
        transform.position = targetPosition;
        transform.rotation = targetRotation;
    }
}