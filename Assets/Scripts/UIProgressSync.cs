using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIProgressSync : MonoBehaviour
{
    [Header("UI Components to Sync")]
    [SerializeField] private Slider targetSlider;
    [SerializeField] private Image targetFillImage;
    [SerializeField] private TextMeshProUGUI targetText;

    [Header("Text Formatting")]
    [SerializeField] private bool showAsPercentage = true;

    void OnEnable()
    {
        ProgressManager.OnProgressChanged += UpdateUI;
        if (ProgressManager.Instance != null)
        {
            UpdateUI(ProgressManager.Instance.CurrentProgress);
        }
    }

    void OnDisable()
    {
        ProgressManager.OnProgressChanged -= UpdateUI;
    }

    private void UpdateUI(float newProgress)
    {
        if (targetSlider != null)
        {
            targetSlider.value = newProgress;
        }

        if (targetFillImage != null)
        {
            targetFillImage.fillAmount = newProgress;
        }

        if (targetText != null)
        {
            if (showAsPercentage)
            {
                // --- BUG FIX: Format the string to always show one decimal place ---
                // We multiply by 100 to get the percentage value,
                // then use .ToString("F1") to format it.
                // "F1" stands for "Fixed-point, 1 decimal place".
                targetText.text = (newProgress * 100f).ToString("F1");
                // --- END FIX ---
            }
            else
            {
                targetText.text = newProgress.ToString("F3");
            }
        }
    }
}