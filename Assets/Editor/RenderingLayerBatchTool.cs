using UnityEngine;
using UnityEditor;

public class RenderingLayerBatchTool : EditorWindow
{
    private GameObject targetObject;
    private bool sunLight = true;
    private bool flashLight = false;
    private bool handlerLight = false;
    private bool includeInactive = true;

    [MenuItem("Tools/Batch Set Rendering Layers")]
    static void ShowWindow()
    {
        RenderingLayerBatchTool window = GetWindow<RenderingLayerBatchTool>("Rendering Layer Tool");
        window.minSize = new Vector2(300, 220);
    }

    void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("Batch Set Rendering Layers", EditorStyles.boldLabel);
        GUILayout.Space(10);

        EditorGUILayout.HelpBox("Select a parent object and choose which rendering layers to apply to all children.", MessageType.Info);
        GUILayout.Space(5);

        targetObject = (GameObject)EditorGUILayout.ObjectField("Target Object", targetObject, typeof(GameObject), true);

        GUILayout.Space(10);
        GUILayout.Label("Rendering Layers:", EditorStyles.boldLabel);

        sunLight = EditorGUILayout.ToggleLeft("SunLight (Layer 1)", sunLight);
        flashLight = EditorGUILayout.ToggleLeft("FlashLight (Layer 2)", flashLight);
        handlerLight = EditorGUILayout.ToggleLeft("HandlerLight (Layer 3)", handlerLight);

        GUILayout.Space(10);
        includeInactive = EditorGUILayout.Toggle("Include Inactive", includeInactive);

        GUILayout.Space(15);

        GUI.enabled = targetObject != null;
        if (GUILayout.Button("Apply to All Children", GUILayout.Height(30)))
        {
            ApplyRenderingLayers();
        }
        GUI.enabled = true;

        GUILayout.Space(10);

        if (targetObject != null)
        {
            int rendererCount = targetObject.GetComponentsInChildren<Renderer>(includeInactive).Length;
            EditorGUILayout.HelpBox($"Found {rendererCount} renderer(s) in '{targetObject.name}'", MessageType.None);
        }
    }

    void ApplyRenderingLayers()
    {
        if (targetObject == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select a target object first.", "OK");
            return;
        }

        // Calculate rendering layer mask
        // Layer 0 (Default) = 1, Layer 1 = 2, Layer 2 = 4, Layer 3 = 8, etc.
        // Assuming: SunLight = Layer 1, FlashLight = Layer 2, HandlerLight = Layer 3
        uint mask = 0;
        if (sunLight) mask |= (1u << 1);      // Layer 1
        if (flashLight) mask |= (1u << 2);    // Layer 2
        if (handlerLight) mask |= (1u << 3);  // Layer 3

        if (mask == 0)
        {
            EditorUtility.DisplayDialog("Warning", "Please select at least one rendering layer.", "OK");
            return;
        }

        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>(includeInactive);

        if (renderers.Length == 0)
        {
            EditorUtility.DisplayDialog("Warning", "No renderers found in the selected object or its children.", "OK");
            return;
        }

        Undo.RecordObjects(renderers, "Set Rendering Layers");

        foreach (Renderer renderer in renderers)
        {
            renderer.renderingLayerMask = mask;
            EditorUtility.SetDirty(renderer);
        }

        Debug.Log($"<color=green>✓ Applied rendering layer mask {mask} ({GetLayerNames()}) to {renderers.Length} renderer(s) in '{targetObject.name}'</color>");
        EditorUtility.DisplayDialog("Success", $"Applied rendering layers to {renderers.Length} renderer(s).\n\nLayers: {GetLayerNames()}", "OK");
    }

    string GetLayerNames()
    {
        string names = "";
        if (sunLight) names += "SunLight, ";
        if (flashLight) names += "FlashLight, ";
        if (handlerLight) names += "HandlerLight, ";
        return names.TrimEnd(',', ' ');
    }
}
