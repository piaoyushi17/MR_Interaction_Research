using UnityEngine;

public class Light_Controller : MonoBehaviour
{
    private Slider_Light_Channel _sliderLightChannel;
    public Slider_Light_Channel sliderLightChannel
    {
        get => _sliderLightChannel;
        set
        {
            // 取消旧通道的订阅
            if (_sliderLightChannel != null)
            {
                _sliderLightChannel.OnChannelMessageReceived -= OnSliderLightChannelReceived;
            }

            // 设置新通道
            _sliderLightChannel = value;

            // 订阅新通道
            if (_sliderLightChannel != null && _light != null)
            {
                _sliderLightChannel.OnChannelMessageReceived += OnSliderLightChannelReceived;
                Debug.Log($"[Light_Controller] Channel updated for {gameObject.name}");
            }
        }
    }

    private Light _light;



    private void OnSliderLightChannelReceived(Slider_Light_Channel.LightParameterType type, float value)
    {
        switch (type)
        {
            case Slider_Light_Channel.LightParameterType.Intensity:
                // Intensity 范围: 0 到 0.15
                _light.intensity = value * 0.15f;
                break;
            case Slider_Light_Channel.LightParameterType.OutterAngle:
                // OutterAngle 范围: 0 到 140
                _light.spotAngle = value * 140f;
                break;
            case Slider_Light_Channel.LightParameterType.InnerAngle:
                // InnerAngle 范围: 0 到 100
                _light.innerSpotAngle = value * 100f;
                break;
            case Slider_Light_Channel.LightParameterType.ShadowStrength:
                // ShadowStrength 范围: 0 到 1
                _light.shadowStrength = value;
                break;
        }
    }

    void Awake()
    {
        _light = GetComponentInChildren<Light>();

        // 如果在Inspector中已经设置了channel，进行订阅
        if (_light != null && _sliderLightChannel != null)
        {
            _sliderLightChannel.OnChannelMessageReceived += OnSliderLightChannelReceived;
        }
    }

    void OnDestroy()
    {
        // 取消订阅
        if (_sliderLightChannel != null)
        {
            _sliderLightChannel.OnChannelMessageReceived -= OnSliderLightChannelReceived;
        }
    }
}
