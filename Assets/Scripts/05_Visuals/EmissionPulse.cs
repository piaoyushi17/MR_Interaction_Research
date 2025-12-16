using UnityEngine;

public class EmissionPulse : MonoBehaviour
{
    [Header("Intensity Settings")]
    [Tooltip("Emission intensity curve over time. X-axis = time in seconds, Y-axis = intensity value")]
    public AnimationCurve emissionCurve = AnimationCurve.EaseInOut(0f, 3f, 3f, 0f);

    [Header("Color Settings")]
    [Tooltip("Emission color")]
    public Color emissionColor = Color.white;

    private Material[] materials;
    private float currentTime;
    private float cycleDuration;
    private static readonly int EmissionColorProperty = Shader.PropertyToID("_EmissionColor");

    void Start()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning($"[EmissionPulse] {gameObject.name} has no child Renderers found");
            enabled = false;
            return;
        }

        // Collect material instances (use material instead of sharedMaterial to create instances)
        materials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            materials[i] = renderers[i].material;

            // Ensure emission is enabled on the material
            materials[i].EnableKeyword("_EMISSION");
        }

        // Calculate cycle duration from the curve's last keyframe
        if (emissionCurve != null && emissionCurve.length > 0)
        {
            cycleDuration = emissionCurve.keys[emissionCurve.length - 1].time;
        }
        else
        {
            Debug.LogWarning($"[EmissionPulse] {gameObject.name} has invalid emission curve");
            cycleDuration = 1f;
        }

        currentTime = 0f;

        Debug.Log($"[EmissionPulse] Initialized with {materials.Length} materials, cycle duration: {cycleDuration}s");
    }

    void Update()
    {
        if (materials == null || materials.Length == 0 || emissionCurve == null)
            return;

        // Update current time
        currentTime += Time.deltaTime;

        // Loop the animation when reaching the end of the cycle
        if (currentTime >= cycleDuration)
        {
            currentTime = currentTime % cycleDuration;
        }

        // Sample intensity from the curve
        float currentIntensity = emissionCurve.Evaluate(currentTime);

        // Update emission color for all materials
        Color finalColor = emissionColor * currentIntensity;

        foreach (Material mat in materials)
        {
            if (mat != null)
            {
                mat.SetColor(EmissionColorProperty, finalColor);
            }
        }
    }

    void OnDestroy()
    {
        // Clean up material instances to prevent memory leaks
        if (materials != null)
        {
            foreach (Material mat in materials)
            {
                if (mat != null)
                {
                    Destroy(mat);
                }
            }
        }
    }
}
