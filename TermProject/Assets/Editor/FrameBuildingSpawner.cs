using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only generator: creates a requested number of each building prefab,
/// lays them out on a grid that stays inside the Ground collider, and leaves the
/// result in the scene (nothing happens at runtime).
/// </summary>
public class FrameBuildingSpawner : EditorWindow
{
    private const string PrefabFolder = "Assets/Prefabs/Buildings";
    private const float Footprint = 4.4f;   // 4 columns at +-2 with 0.4 width
    private const float Margin = 2f;        // keep away from the ground edge

    [SerializeField] private int low3Count = 1;
    [SerializeField] private int low5Count = 1;
    [SerializeField] private int low7Count = 1;
    [SerializeField] private int low10Count = 1;
    [SerializeField] private float gap = 2f;
    [SerializeField] private bool clearExisting = true;

    [MenuItem("Tools/Earthquake/Building Generator")]
    public static void Open()
    {
        var window = GetWindow<FrameBuildingSpawner>("Building Generator");
        window.minSize = new Vector2(340f, 300f);
        window.Show();
    }

    private int Total
    {
        get { return low3Count + low5Count + low7Count + low10Count; }
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Bina sayilari", EditorStyles.boldLabel);
        low3Count = Mathf.Max(0, EditorGUILayout.IntField("Low3", low3Count));
        low5Count = Mathf.Max(0, EditorGUILayout.IntField("Low5", low5Count));
        low7Count = Mathf.Max(0, EditorGUILayout.IntField("Low7", low7Count));
        low10Count = Mathf.Max(0, EditorGUILayout.IntField("Low10", low10Count));

        EditorGUILayout.Space();
        gap = Mathf.Max(0f, EditorGUILayout.FloatField("Binalar arasi bosluk (m)", gap));
        clearExisting = EditorGUILayout.Toggle("Mevcut Low* binalari sil", clearExisting);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Toplam: " + Total, EditorStyles.miniBoldLabel);

        using (new EditorGUI.DisabledScope(Total == 0))
        {
            if (GUILayout.Button("Generate", GUILayout.Height(32f)))
            {
                Generate();
            }
        }
    }

    private void Generate()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null)
        {
            EditorUtility.DisplayDialog("Building Generator", "'Ground' objesi bulunamadi.", "Tamam");
            return;
        }

        var groundCollider = ground.GetComponent<BoxCollider>();
        var groundBody = ground.GetComponent<Rigidbody>();
        if (groundCollider == null || groundBody == null)
        {
            EditorUtility.DisplayDialog("Building Generator",
                "Ground uzerinde hem Collider hem Rigidbody olmali.", "Tamam");
            return;
        }

        var bounds = groundCollider.bounds;
        var usableX = bounds.size.x - Margin * 2f;
        var usableZ = bounds.size.z - Margin * 2f;
        var requiredCell = Footprint + gap;

        var total = Total;
        var bestCols = 0;
        var bestRows = 0;
        var bestCell = 0f;

        for (var cols = 1; cols <= total; cols++)
        {
            var rows = (total + cols - 1) / cols;
            var cell = Mathf.Min(usableX / cols, usableZ / rows);
            if (cell > bestCell)
            {
                bestCell = cell;
                bestCols = cols;
                bestRows = rows;
            }
        }

        if (bestCell < requiredCell)
        {
            EditorUtility.DisplayDialog("Building Generator",
                string.Format("Bu sayida bina zemine sigmiyor.\nGereken hucre: {0:0.0} m, mevcut: {1:0.0} m.",
                    requiredCell, bestCell), "Tamam");
            return;
        }

        var prefabs = new List<GameObject>();
        if (!AddPrefabs(prefabs, "Low3", low3Count) ||
            !AddPrefabs(prefabs, "Low5", low5Count) ||
            !AddPrefabs(prefabs, "Low7", low7Count) ||
            !AddPrefabs(prefabs, "Low10", low10Count))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        var group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate buildings");

        if (clearExisting)
        {
            var existing = new List<GameObject>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name.StartsWith("Low"))
                {
                    existing.Add(root);
                }
            }

            foreach (var go in existing)
            {
                Undo.DestroyObjectImmediate(go);
            }
        }

        // Choose the column count that leaves the most room per cell; the actual
        // spacing stays at the requested footprint + gap so the layout is compact.
        var cellSize = requiredCell;
        var surfaceY = groundCollider.center.y + groundCollider.size.y * 0.5f;
        var index = 0;

        for (var row = 0; row < bestRows; row++)
        {
            for (var col = 0; col < bestCols; col++)
            {
                if (index >= prefabs.Count)
                {
                    break;
                }

                var x = bounds.center.x + (col - (bestCols - 1) * 0.5f) * cellSize;
                var z = bounds.center.z + (row - (bestRows - 1) * 0.5f) * cellSize;

                // Ask the collider for the local surface height, so the layout also works on a rotated ground.
                var local = ground.transform.InverseTransformPoint(new Vector3(x, 0f, z));
                local.y = surfaceY;
                var y = ground.transform.TransformPoint(local).y;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[index]);
                instance.transform.position = new Vector3(x, y, z);
                instance.transform.rotation = Quaternion.identity;
                Undo.RegisterCreatedObjectUndo(instance, "Generate buildings");

                AttachToGround(instance, groundBody);
                index++;
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log(string.Format("FrameBuildingSpawner: {0} bina olusturuldu ({1}x{2}, hucre {3:0.0} m). Kaydetmek icin Ctrl+S.",
            prefabs.Count, bestCols, bestRows, cellSize));
    }

    private static bool AddPrefabs(List<GameObject> target, string name, int count)
    {
        if (count <= 0)
        {
            return true;
        }

        var path = PrefabFolder + "/" + name + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Building Generator", "Prefab bulunamadi: " + path, "Tamam");
            return false;
        }

        for (var i = 0; i < count; i++)
        {
            target.Add(prefab);
        }

        return true;
    }

    /// <summary>
    /// The ground joints live in the scene (a prefab cannot reference Ground), so a
    /// generated building needs its own four column-to-ground joints, otherwise it
    /// slides on the shaking ground instead of moving with it.
    /// </summary>
    private static void AttachToGround(GameObject building, Rigidbody groundBody)
    {
        var story1 = building.transform.Find("Story_1");
        if (story1 == null)
        {
            return;
        }

        foreach (var columnName in new[] { "Column_ A1", "Column_A2", "Column_B1", "Column_B2" })
        {
            var column = story1.Find(columnName);
            if (column == null)
            {
                continue;
            }

            var joint = Undo.AddComponent<FixedJoint>(column.gameObject);
            joint.connectedBody = groundBody;
            joint.breakForce = 1500f;
            joint.breakTorque = 1500f;
            joint.enableCollision = false;
            joint.enablePreprocessing = false;
        }
    }
}
