using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-off editor tool: builds the castle brick wall material and applies it to every maze wall.
public static class LevelArtSetup
{
    private const string Folder = "Assets/Materials/CastleBrick/";
    private const string DiffusePath = Folder + "castle_brick_07_diff_1k.jpg";
    private const string NormalPath = Folder + "castle_brick_07_nor_gl_1k.jpg";
    private const string MaterialPath = Folder + "CastleBrick.mat";

    [MenuItem("Tools/Apply Castle Brick Walls")]
    public static void ApplyWalls()
    {
        var normalImporter = (TextureImporter)AssetImporter.GetAtPath(NormalPath);
        if (normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(DiffusePath));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();

        // Every object named Wall... anywhere in the scene gets the brick material
        int count = 0;
        foreach (GameObject root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.name.StartsWith("Wall")) continue;

                renderer.sharedMaterial = material;
                if (renderer.GetComponent<TextureTiler>() == null) renderer.gameObject.AddComponent<TextureTiler>();
                count++;
            }
        }

        Scene();
        Debug.Log($"Castle brick applied to {count} walls.");
    }

    private static void Scene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
