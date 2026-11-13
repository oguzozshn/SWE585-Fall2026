using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-off editor tool: moves the spike trap across the key room entrance and
// converts the Dungeon Floor Traps materials from the Built-in Standard shader to URP Lit.
public static class SpikeTrapFix
{
    private const string TrapMaterialFolder = "Assets/Dungeon Floor Traps/Materials";

    // The key room (x 6..12) is only reachable through its south edge at z = -3
    private static readonly Vector3 LeftCenter = new Vector3(7.52f, 0f, -2.75f);
    private static readonly Vector3 RightCenter = new Vector3(10.56f, 0f, -2.75f);
    private static readonly Quaternion AcrossCorridor = Quaternion.Euler(0f, 90f, 0f);

    [MenuItem("Tools/Fix Spike Trap")]
    public static void Run()
    {
        ConvertMaterials();
        PlacePair("SpikeWall");
        PlacePair("TrapFloorPlates");

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Spike trap moved to the key room entrance.");
    }

    private static void PlacePair(string objectName)
    {
        GameObject first = GameObject.Find(objectName);
        if (first == null)
        {
            Debug.LogWarning(objectName + " not found.");
            return;
        }

        GameObject second = GameObject.Find(objectName + "_2");
        if (second == null)
        {
            second = Object.Instantiate(first, first.transform.parent);
            second.name = objectName + "_2";
        }

        first.transform.SetPositionAndRotation(LeftCenter, AcrossCorridor);
        second.transform.SetPositionAndRotation(RightCenter, AcrossCorridor);
    }

    private static void ConvertMaterials()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { TrapMaterialFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null || material.shader == lit) continue;

            Texture mainTexture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
            Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            Texture normal = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
            Texture metallicMap = material.HasProperty("_MetallicGlossMap") ? material.GetTexture("_MetallicGlossMap") : null;
            float metallic = material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f;
            float smoothness = material.HasProperty("_Glossiness") ? material.GetFloat("_Glossiness") : 0.4f;

            material.shader = lit;
            material.SetTexture("_BaseMap", mainTexture);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }
            if (metallicMap != null)
            {
                material.SetTexture("_MetallicGlossMap", metallicMap);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            EditorUtility.SetDirty(material);
        }
        AssetDatabase.SaveAssets();
    }
}
