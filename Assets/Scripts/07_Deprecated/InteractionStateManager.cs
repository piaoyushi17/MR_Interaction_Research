using UnityEngine;
using System;
using System.Collections;

public class InteractionStateManager : MonoBehaviour
{
    public static InteractionStateManager Instance { get; private set; }
    public bool IsAdjustmentModeActive { get; private set; }
    public static event Action<bool> OnAdjustmentModeChanged;

    // --- 新增：用于存储被隐藏的抓取控制器 ---
    private GameObject _hiddenGrabHandler;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    public void ActivateAdjustmentMode(GameObject objectToHide)
    {
        if (IsAdjustmentModeActive) return;

        IsAdjustmentModeActive = true;
        Debug.Log("Adjustment Mode ACTIVATED.");

        if (objectToHide != null)
        {
            // --- 核心修改：在隐藏前，先把它存起来 ---
            _hiddenGrabHandler = objectToHide;
            StartCoroutine(HideObjectAfterFrame(_hiddenGrabHandler));
        }

        OnAdjustmentModeChanged?.Invoke(true);
    }

    public void DeactivateAdjustmentMode()
    {
        if (!IsAdjustmentModeActive) return;

        IsAdjustmentModeActive = false;
        Debug.Log("Adjustment Mode DEACTIVATED.");

        // --- 核心修改：重新显示被隐藏的物体 ---
        if (_hiddenGrabHandler != null)
        {
            _hiddenGrabHandler.SetActive(true);
            // 可选：清空引用，以备将来使用
            _hiddenGrabHandler = null;
        }

        OnAdjustmentModeChanged?.Invoke(false);
    }

    private IEnumerator HideObjectAfterFrame(GameObject objectToHide)
    {
        yield return new WaitForEndOfFrame();
        objectToHide.SetActive(false);
    }
}