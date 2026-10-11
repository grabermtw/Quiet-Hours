using UnityEngine;
using UnityEditor;

public class FixPinkPrimitives : EditorWindow
{
    [MenuItem("Tools/Fix Pink Primitives Only")]
    public static void FixPinkObjects()
    {
        // 1. Find your new HDRP material in the project
        // (Make sure you actually created a material named "HDRP_Default" first!)
        string[] guids = AssetDatabase.FindAssets("HDRP_Default t:Material");
        if (guids.Length == 0)
        {
            Debug.LogError("Could not find a material named 'HDRP_Default' in your Project. Please create it first!");
            return;
        }
        Material hdrpDefaultMat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));

        // 2. Grab every MeshRenderer currently loaded in the scene
        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int changedCount = 0;

        foreach (MeshRenderer renderer in renderers)
        {
            // Get the shared materials array so we don't accidentally instantiate new instances
            Material[] sharedMats = renderer.sharedMaterials;
            bool modified = false;

            for (int i = 0; i < sharedMats.Length; i++)
            {
                // If the material slot is completely empty, or its shader is missing/broken (Built-in Standard in HDRP)
                if (sharedMats[i] == null || sharedMats[i].shader == null || sharedMats[i].shader.name == "Hidden/InternalErrorShader" || sharedMats[i].name == "Default-Material")
                {
                    sharedMats[i] = hdrpDefaultMat;
                    modified = true;
                }
            }

            if (modified)
            {
                // Apply the changes back to the object
                renderer.sharedMaterials = sharedMats;
                EditorUtility.SetDirty(renderer.gameObject);
                changedCount++;
            }
        }

        Debug.Log($"Successfully swapped {changedCount} pink primitive material slots!");
    }
}
