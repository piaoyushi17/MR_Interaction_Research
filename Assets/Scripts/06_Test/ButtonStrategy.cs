using Unity.VisualScripting;
using UnityEngine;

public class ButtonStrategy : MonoBehaviour, ILightControlStrategy
{

    private bool _shouldLightControl = false;
    public void ApplyControl(Light light)
    {

        if (!_shouldLightControl) return;
        Debug.Log("ApplyControl");
        light.intensity += 5.0f;

        _shouldLightControl = false;
    }

    public void OnButtonClick()
    {
        Debug.Log("OnButtonClick");
        _shouldLightControl = true;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}
