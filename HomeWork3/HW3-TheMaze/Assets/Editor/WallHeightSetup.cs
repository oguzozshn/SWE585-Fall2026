using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-off editor tool: doubles the height of every maze wall while keeping its base on the floor.
public static class WallHeightSetup
{
    private const float HeightMultiplier = 2f;
    private const string ScenePath = "Assets/Scenes/Maze.unity";

    [MenuItem("Tools/Double Maze Wall Heights")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogWarning($"Open {ScenePath} before doubling the walls.");
            return;
        }

        var walls = new List<Transform>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform wall in root.GetComponentsInChildren<Transform>(true))
            {
                // Only actual wall pieces; skips OuterWalls and the FireWall trap
                if (wall.name.StartsWith("Wall_") && wall.localScale.y > 0f) walls.Add(wall);
            }
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Double Maze Wall Heights");
        Undo.RecordObjects(walls.ToArray(), "Double Maze Wall Heights");

        foreach (Transform wall in walls)
        {
            // Cube pivots are centered, so move the wall up by half of the added height
            Vector3 scale = wall.localScale;
            Vector3 position = wall.localPosition;
            float baseY = position.y - scale.y * 0.5f;
            scale.y *= HeightMultiplier;
            position.y = baseY + scale.y * 0.5f;
            wall.localScale = scale;
            wall.localPosition = position;

            TextureTiler tiler = wall.GetComponent<TextureTiler>();
            if (tiler != null) tiler.SendMessage("OnValidate", SendMessageOptions.DontRequireReceiver);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Doubled the height of {walls.Count} walls.");
    }
}
