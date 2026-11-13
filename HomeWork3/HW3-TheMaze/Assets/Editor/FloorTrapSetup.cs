using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-off editor tool: uses the imported "Dungeon Floor Traps" asset as the floor
// of the doorway and raises a field of spikes out of it.
// Menu: Tools -> Setup Imported Floor Trap (also runs once automatically).
public static class FloorTrapSetup
{
    private const string ScenePath = "Assets/Scenes/Maze.unity";
    private const string PlatePrefabPath = "Assets/Dungeon Floor Traps/Prefabs/PBR/Dungeon_Floor_Trap_Grid.prefab";
    private const string TipMeshPath = "Assets/Materials/SpearTip.asset";
    private const string MaterialPath = "Assets/Materials/SpearMetal.mat";

    private const string TrapName = "SpikeWall";
    private const string PlatesName = "TrapFloorPlates";

    // Doorway between Wall_4 and Wall_13: 1 unit thick in x, 3.04 units wide in z
    private static readonly Vector3 TrapCenter = new Vector3(9.02f, 0f, -2.08f);
    private const float DoorWidth = 3.04f;     // along z
    private const float DoorThickness = 1.0f;  // along x
    private const int PlateCount = 3;

    // Spike field inside the doorway
    private const int SpikeColumns = 3;   // across the door thickness (x)
    private const int SpikeRows = 9;      // along the door width (z)
    private const float MinSpikeHeight = 0.95f;
    private const float MaxSpikeHeight = 1.3f;
    private const float ShaftRadius = 0.045f;
    private const float TipRadius = 0.09f;

    private static string AutoKey => "SWE585.FloorTrapSetup.v5." + Application.dataPath.GetHashCode();

    [MenuItem("Tools/Setup Imported Floor Trap")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogWarning($"Open {ScenePath} before setting up the floor trap.");
            return;
        }

        GameObject platePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePrefabPath);
        if (platePrefab == null)
        {
            Debug.LogError($"Could not load {PlatePrefabPath}.");
            return;
        }

        Mesh tipMesh = AssetDatabase.LoadAssetAtPath<Mesh>(TipMeshPath);
        Material metal = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (tipMesh == null || metal == null)
        {
            Debug.LogError($"Missing spike assets ({TipMeshPath} / {MaterialPath}).");
            return;
        }

        Mesh shaftMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Setup Imported Floor Trap");

        GameObject trap = FindObject(scene, TrapName);
        if (trap == null)
        {
            // The old trap was deleted from the scene, so build it again from scratch
            trap = new GameObject(TrapName);
            Undo.RegisterCreatedObjectUndo(trap, "Setup Imported Floor Trap");
            trap.AddComponent<RisingTrap>();
            trap.AddComponent<KillZone>();
            trap.AddComponent<BoxCollider>();
            Debug.Log($"Recreated missing {TrapName} object at {TrapCenter}.");
        }

        GameObject plates = FindObject(scene, PlatesName);
        if (plates == null)
        {
            plates = new GameObject(PlatesName);
            Undo.RegisterCreatedObjectUndo(plates, "Setup Imported Floor Trap");
        }

        // Floor plates never move, the spike carrier does
        plates.transform.position = TrapCenter;
        plates.transform.rotation = Quaternion.identity;
        plates.transform.localScale = Vector3.one;
        ClearChildren(plates.transform);

        Transform root = trap.transform;
        Undo.RecordObject(root, "Setup Imported Floor Trap");
        root.position = TrapCenter;
        root.rotation = Quaternion.identity;
        root.localScale = Vector3.one;
        ClearChildren(root);

        // --- imported floor plates, tiled across the doorway and flush with the floor ---
        float slotStep = DoorWidth / PlateCount;
        for (int i = 0; i < PlateCount; i++)
        {
            float zOffset = -DoorWidth * 0.5f + slotStep * (i + 0.5f);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(platePrefab, plates.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Setup Imported Floor Trap");

            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.transform.localPosition = Vector3.zero;

            // The imported prefab ships as a static mesh with a solid collider
            GameObjectUtility.SetStaticEditorFlags(instance, 0);
            foreach (MeshCollider collider in instance.GetComponentsInChildren<MeshCollider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            Bounds local = MeasureLocalBounds(instance);
            float footprint = Mathf.Max(local.size.x, local.size.z, 0.001f);
            float scale = slotStep / footprint;
            instance.transform.localScale = Vector3.one * scale;

            Vector3 center = local.center * scale;
            instance.transform.localPosition = new Vector3(
                -center.x,                             // centred across the door thickness
                -0.02f - (local.center.y - local.size.y * 0.5f) * scale, // sunk slightly into the floor
                zOffset - center.z);

            Debug.Log($"Floor plate {i}: {local.size.x * scale:0.00} x {local.size.z * scale:0.00}, " +
                      $"thickness {local.size.y * scale:0.00}");
        }

        // --- spikes that rise out of the plates ---
        float maxHeight = 0f;
        int spikeIndex = 0;

        for (int row = 0; row < SpikeRows; row++)
        {
            float z = -DoorWidth * 0.5f + (DoorWidth / (SpikeRows - 1)) * row;

            for (int column = 0; column < SpikeColumns; column++)
            {
                float x = SpikeColumns == 1
                    ? 0f
                    : -DoorThickness * 0.28f + (DoorThickness * 0.56f / (SpikeColumns - 1)) * column;

                float t = Mathf.PerlinNoise(spikeIndex * 1.73f + 0.37f, 2.61f);
                float height = Mathf.Lerp(MinSpikeHeight, MaxSpikeHeight, t);
                maxHeight = Mathf.Max(maxHeight, height);

                CreateSpike(root, new Vector3(x, 0f, z), height, shaftMesh, tipMesh, metal);
                spikeIndex++;
            }
        }

        // The kill zone follows the spikes up and down
        BoxCollider box = trap.GetComponent<BoxCollider>();
        if (box == null) box = trap.AddComponent<BoxCollider>();
        Undo.RecordObject(box, "Setup Imported Floor Trap");
        box.isTrigger = true;
        box.center = new Vector3(0f, maxHeight * 0.5f, 0f);
        box.size = new Vector3(DoorThickness, maxHeight, DoorWidth);

        RisingTrap rising = trap.GetComponent<RisingTrap>();
        if (rising == null) rising = trap.AddComponent<RisingTrap>();
        var risingSerialized = new SerializedObject(rising);
        SerializedProperty depth = risingSerialized.FindProperty("hiddenDepth");
        if (depth != null) depth.floatValue = maxHeight + 0.3f;
        risingSerialized.ApplyModifiedProperties();

        KillZone killZone = trap.GetComponent<KillZone>();
        if (killZone == null) killZone = trap.AddComponent<KillZone>();
        var killSerialized = new SerializedObject(killZone);
        SerializedProperty message = killSerialized.FindProperty("deathMessage");
        if (message != null) message.stringValue = "You were impaled!";
        killSerialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Floor trap ready: {PlateCount} imported plates, {spikeIndex} spikes, " +
                  $"max height {maxHeight:0.00}.");
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Undo.DestroyObjectImmediate(parent.GetChild(i).gameObject);
        }
    }

    private static void CreateSpike(Transform parent, Vector3 localPosition, float height,
                                    Mesh shaftMesh, Mesh tipMesh, Material metal)
    {
        var spike = new GameObject("Spike");
        spike.transform.SetParent(parent, false);
        spike.transform.localPosition = localPosition;

        float shaftHeight = height * 0.45f;
        float tipHeight = height - shaftHeight;

        var shaft = new GameObject("Shaft", typeof(MeshFilter), typeof(MeshRenderer));
        shaft.transform.SetParent(spike.transform, false);
        shaft.GetComponent<MeshFilter>().sharedMesh = shaftMesh;
        shaft.GetComponent<MeshRenderer>().sharedMaterial = metal;
        // The built-in cylinder is 2 units tall
        shaft.transform.localScale = new Vector3(ShaftRadius * 2f, shaftHeight * 0.5f, ShaftRadius * 2f);
        shaft.transform.localPosition = new Vector3(0f, shaftHeight * 0.5f, 0f);

        var tip = new GameObject("Tip", typeof(MeshFilter), typeof(MeshRenderer));
        tip.transform.SetParent(spike.transform, false);
        tip.GetComponent<MeshFilter>().sharedMesh = tipMesh;
        tip.GetComponent<MeshRenderer>().sharedMaterial = metal;
        // The spear tip mesh is 1 unit tall with its base at the pivot
        tip.transform.localScale = new Vector3(TipRadius * 2f, tipHeight, TipRadius * 2f);
        tip.transform.localPosition = new Vector3(0f, shaftHeight - 0.02f, 0f);

        Undo.RegisterCreatedObjectUndo(spike, "Create Spike");
    }

    // Finds an object by name anywhere in the scene, including inside inactive objects
    private static GameObject FindObject(Scene scene, string objectName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.gameObject.name == objectName) return candidate.gameObject;
            }
        }
        return null;
    }

    // Bounds of every mesh under the object, expressed in the object's local space
    private static Bounds MeasureLocalBounds(GameObject target)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;

        foreach (MeshFilter filter in target.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null) continue;

            Matrix4x4 toTarget = target.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Vector3 center = toTarget.MultiplyPoint3x4(mesh.bounds.center);
            Vector3 size = Vector3.Scale(mesh.bounds.size, toTarget.lossyScale);

            if (!hasBounds)
            {
                bounds = new Bounds(center, size);
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(new Bounds(center, size));
            }
        }

        return bounds;
    }

    // Apply automatically the first time this script is compiled, waiting until the
    // maze scene is loaded and the editor is not in play mode.
    [InitializeOnLoadMethod]
    private static void AutoApplyOnce()
    {
        if (EditorPrefs.GetBool(AutoKey, false)) return;

        EditorApplication.CallbackFunction tick = null;
        bool logged = false;
        tick = () =>
        {
            if (EditorPrefs.GetBool(AutoKey, false))
            {
                EditorApplication.update -= tick;
                return;
            }

            // Stay quiet until the maze scene is open and the editor left play mode
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != ScenePath) return;

            if (!logged)
            {
                logged = true;
                Debug.Log("Setting up the imported floor trap.");
            }

            EditorApplication.update -= tick;
            EditorPrefs.SetBool(AutoKey, true);
            Run();
        };

        EditorApplication.update += tick;
    }
}
