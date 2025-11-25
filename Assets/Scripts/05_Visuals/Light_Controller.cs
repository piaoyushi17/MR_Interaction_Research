using UnityEngine;

public class Light_Controller : MonoBehaviour
{
    public Slider_Light_Channel sliderLightChannel;

    private Light _light;



    private void OnSliderLightChannelReceived(Slider_Light_Channel.LightParameterType type, float value)
    {
        switch (type)
        {
            case Slider_Light_Channel.LightParameterType.Intensity:
                _light.intensity = value * 20f;
                break;
            case Slider_Light_Channel.LightParameterType.Range:
                _light.spotAngle = value * 100f;
                break;
            case Slider_Light_Channel.LightParameterType.SpotAngle:
                _light.innerSpotAngle = value * 100f;
                Debug.Log("value = " + value);
                break;
            case Slider_Light_Channel.LightParameterType.ShadowStrength:
                _light.shadowStrength = value;
                break;
        }
    }

    void Awake()
    {
        _light = GetComponentInChildren<Light>();
        if (_light != null)
        {
            sliderLightChannel.OnChannelMessageReceived += OnSliderLightChannelReceived;
        }
    }



    void OnDestroy()
    {
        if (_light != null)
        {
            sliderLightChannel.OnChannelMessageReceived -= OnSliderLightChannelReceived;
        }
    }
}
