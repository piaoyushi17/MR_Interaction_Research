using UnityEngine;
using UnityEngine.UI;
using System;

[RequireComponent(typeof(Slider))]
public class SmartSlider : MonoBehaviour
{
    public FloatEventChannel sliderEventChannel;
    private Slider _slider;

    void Awake()
    {
        _slider = GetComponent<Slider>();
        if (_slider != null)
        {
            _slider.onValueChanged.AddListener(BroadcastSliderValueChanged);
        }
    }

    private void BroadcastSliderValueChanged(float value)
    {
        if (sliderEventChannel != null)
        {
            sliderEventChannel.BroadcastChannel(value);
        }
    }


    void OnDestroy()
    {
        // 这是一个好习惯：销毁时移除监听，防止潜在的内存泄漏或错误调用
        if (_slider != null)
        {
            _slider.onValueChanged.RemoveListener(BroadcastSliderValueChanged);
        }
    }
}
