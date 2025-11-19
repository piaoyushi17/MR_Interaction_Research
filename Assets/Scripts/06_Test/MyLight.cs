using UnityEngine;

[RequireComponent(typeof(Light))]
public class MyLight : MonoBehaviour
{
    public FloatEventChannel sliderEventChannel;
    private Light _light;

    void Awake()
    {
        _light = GetComponent<Light>();
    }

    void OnEnable()
    {
        if (sliderEventChannel != null)
        {
            sliderEventChannel.OnBroadcastReceived += OnSliderValueChanged;
        }
    }

    void OnDisable()
    {
        if (sliderEventChannel != null)
        {
            sliderEventChannel.OnBroadcastReceived -= OnSliderValueChanged;
        }
    }

    private void OnSliderValueChanged(float value)
    {
        if (_light != null)
        {
            _light.intensity = value * 20f;
        }
    }
}
