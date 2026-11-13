using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// One-off editor tool: guard route and vision, trap spears, floor/door/key materials,
// exit zone, dark torch-lit atmosphere and a closer camera.
public static class PolishSetup
{
    private const string MatFolder = "Assets/Materials/";

    [MenuItem("Tools/Apply Final Polish")]
    public static void Run()
    {
        SetupGuard();
        SetupSpears();
        SetupMaterials();
        SetupExit();
        SetupAtmosphere();
        SetupTorches();
        SetupCamera();

        Scene activeScene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        Debug.Log("Final polish applied.");
    }

    // ---------- Guard ----------

    private static void SetupGuard()
    {
        // Straight, wall-free corridor through the middle of the maze (z = 4)
        Vector3 pointA = new Vector3(-10f, 1f, 4f);
        Vector3 pointB = new Vector3(8f, 1f, 4f);

        GameObject a = GameObject.Find("PointA");
        GameObject b = GameObject.Find("PointB");
        GameObject guard = GameObject.Find("Guard1");
        if (a != null) a.transform.position = pointA;
        if (b != null) b.transform.position = pointB;
        if (guard == null) return;
        guard.transform.position = pointA;

        Transform vision = guard.transform.Find("VisionZone");
        if (vision == null) return;
        KillZone oldKill = vision.GetComponent<KillZone>();
        if (oldKill != null) Object.DestroyImmediate(oldKill);
        if (vision.GetComponent<GuardVision>() == null) vision.gameObject.AddComponent<GuardVision>();
    }

    // ---------- Trap spears ----------

    private static void SetupSpears()
    {
        GameObject trap = GameObject.Find("FireWall");
        if (trap == null) return;

        Transform old = trap.transform.Find("Spears");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // Sink the trap deeper so the spear tips are fully hidden when it is down
        RisingTrap rising = trap.GetComponent<RisingTrap>();
        if (rising != null)
        {
            var trapSettings = new SerializedObject(rising);
            trapSettings.FindProperty("hiddenDepth").floatValue = 3.3f;
            trapSettings.ApplyModifiedProperties();
        }

        // Undo the trap's non-uniform scale so the spears keep their real proportions
        Vector3 s = trap.transform.localScale;
        var root = new GameObject("Spears").transform;
        root.SetParent(trap.transform, false);
        root.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        Material metal = MakeMaterial("SpearMetal", "metal_plate", new Color(0.55f, 0.55f, 0.6f), 0.9f, 0.6f, Vector2.one);
        Mesh tipMesh = GetConeMesh();

        float width = s.x;
        float top = s.y * 0.5f;
        int count = Mathf.Max(3, Mathf.RoundToInt(width / 0.55f));
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(-width * 0.5f + 0.25f, width * 0.5f - 0.25f, count == 1 ? 0.5f : i / (float)(count - 1));

            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.name = "SpearShaft";
            Object.DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.transform.SetParent(root, false);
            shaft.transform.localPosition = new Vector3(x, top + 0.35f, 0f);
            shaft.transform.localScale = new Vector3(0.06f, 0.35f, 0.06f);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = metal;

            var tip = new GameObject("SpearTip");
            tip.transform.SetParent(root, false);
            tip.transform.localPosition = new Vector3(x, top + 0.7f, 0f);
            tip.transform.localScale = new Vector3(0.14f, 0.3f, 0.14f);
            tip.AddComponent<MeshFilter>().sharedMesh = tipMesh;
            tip.AddComponent<MeshRenderer>().sharedMaterial = metal;
        }
    }

    private static Mesh GetConeMesh()
    {
        const string path = MatFolder + "SpearTip.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;

        const int segments = 12;
        var vertices = new List<Vector3> { new Vector3(0f, 1f, 0f), Vector3.zero };
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices.Add(new Vector3(Mathf.Cos(angle) * 0.5f, 0f, Mathf.Sin(angle) * 0.5f));
        }
        var triangles = new List<int>();
        for (int i = 0; i < segments; i++)
        {
            int current = 2 + i;
            int next = 2 + (i + 1) % segments;
            triangles.AddRange(new[] { 0, next, current });
            triangles.AddRange(new[] { 1, current, next });
        }
        var mesh = new Mesh { name = "SpearTip" };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // ---------- Materials ----------

    private static void SetupMaterials()
    {
        GameObject ground = GameObject.Find("Ground");
        if (ground != null)
        {
            Vector3 g = ground.transform.localScale;
            Material floor = MakeMaterial("CobbleFloor", "cobblestone_floor_04", Color.white, 0f, 0.2f,
                new Vector2(g.x * 10f / 2.5f, g.z * 10f / 2.5f));
            ground.GetComponent<MeshRenderer>().sharedMaterial = floor;
        }

        GameObject door = GameObject.Find("Door");
        if (door != null)
        {
            Material steel = MakeMaterial("SteelDoor", "metal_plate", new Color(0.7f, 0.72f, 0.78f), 0.95f, 0.55f, new Vector2(1.5f, 1.5f));
            door.GetComponent<MeshRenderer>().sharedMaterial = steel;
        }

        GameObject key = GameObject.Find("Key");
        if (key != null)
        {
            Material gold = MakeMaterial("GoldKey", "metal_plate_02", new Color(1f, 0.78f, 0.25f), 1f, 0.75f, Vector2.one);
            gold.EnableKeyword("_EMISSION");
            gold.SetColor("_EmissionColor", new Color(0.35f, 0.25f, 0.05f));
            gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            key.GetComponent<MeshRenderer>().sharedMaterial = gold;

            if (key.GetComponentInChildren<Light>() == null)
            {
                var glow = new GameObject("KeyGlow");
                glow.transform.SetParent(key.transform, false);
                Light light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.8f, 0.35f);
                light.range = 3f;
                light.intensity = 1.5f;
                light.shadows = LightShadows.None;
            }
        }
    }

    private static Material MakeMaterial(string name, string textureId, Color tint, float metallic, float smoothness, Vector2 tiling)
    {
        string folder = MatFolder + "Textures_" + textureId + "/";
        string diffuse = folder + textureId + "_diff_1k.jpg";
        string normal = folder + textureId + "_nor_gl_1k.jpg";

        var normalImporter = AssetImporter.GetAtPath(normal) as TextureImporter;
        if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }

        string path = MatFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse));
        material.SetTextureScale("_BaseMap", tiling);
        material.SetColor("_BaseColor", tint);
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
        material.EnableKeyword("_NORMALMAP");
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    // ---------- Exit ----------

    private static void SetupExit()
    {
        GameObject door = GameObject.Find("Door");
        if (door == null) return;

        foreach (string oldName in new[] { "ExitPad", "ExitZone" })
        {
            GameObject old = GameObject.Find(oldName);
            if (old != null) Object.DestroyImmediate(old);
        }

        // Small floor outside the doorway so the player has somewhere to step
        Vector3 doorPos = door.transform.position;
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pad.name = "ExitPad";
        pad.transform.position = new Vector3(doorPos.x - 2.5f, -0.05f, doorPos.z);
        pad.transform.localScale = new Vector3(4f, 0.1f, 3f);
        pad.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MatFolder + "CobbleFloor.mat");

        var zone = new GameObject("ExitZone");
        zone.transform.position = new Vector3(doorPos.x - 1.5f, 1.25f, doorPos.z);
        BoxCollider trigger = zone.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1.5f, 2.5f, 3f);
        zone.AddComponent<ExitZone>();
    }

    // ---------- Atmosphere ----------

    private static void SetupAtmosphere()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.06f, 0.09f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = new Color(0.03f, 0.03f, 0.05f);
        RenderSettings.fogDensity = 0.06f;
        RenderSettings.skybox = null;

        GameObject sun = GameObject.Find("Directional Light");
        if (sun != null)
        {
            Light light = sun.GetComponent<Light>();
            light.intensity = 0.12f;
            light.color = new Color(0.55f, 0.65f, 1f);
        }

        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
        }
    }

    private static void SetupTorches()
    {
        GameObject old = GameObject.Find("Torches");
        if (old != null) Object.DestroyImmediate(old);
        Physics.SyncTransforms();

        Transform parent = new GameObject("Torches").transform;
        Material wood = MakePlainMaterial("TorchWood", new Color(0.25f, 0.15f, 0.08f), Color.black);
        Material flame = MakePlainMaterial("TorchFlame", new Color(1f, 0.5f, 0.1f), new Color(4f, 1.6f, 0.3f));

        var placed = new List<Vector3>();
        Vector3[] directions = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        for (float x = -15f; x <= 12.5f; x += 1f)
        {
            for (float z = -13.5f; z <= 15.5f; z += 1f)
            {
                Vector3 point = new Vector3(x, 1.8f, z);
                if (Physics.CheckSphere(point, 0.45f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (placed.Exists(p => (p - point).sqrMagnitude < 7f * 7f)) continue;

                foreach (Vector3 direction in directions)
                {
                    if (!Physics.Raycast(point, direction, out RaycastHit hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!hit.collider.name.StartsWith("Wall")) continue;

                    CreateTorch(parent, hit.point + hit.normal * 0.12f, hit.normal, wood, flame);
                    placed.Add(point);
                    break;
                }
                if (placed.Count >= 14) return;
            }
        }
    }

    private static void CreateTorch(Transform parent, Vector3 position, Vector3 wallNormal, Material wood, Material flame)
    {
        var torch = new GameObject("Torch").transform;
        torch.SetParent(parent, false);
        torch.position = position;
        torch.rotation = Quaternion.LookRotation(wallNormal);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        handle.name = "Handle";
        handle.transform.SetParent(torch, false);
        handle.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        handle.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
        handle.transform.localScale = new Vector3(0.07f, 0.22f, 0.07f);
        handle.GetComponent<MeshRenderer>().sharedMaterial = wood;

        GameObject fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.DestroyImmediate(fire.GetComponent<Collider>());
        fire.name = "Flame";
        fire.transform.SetParent(torch, false);
        fire.transform.localPosition = new Vector3(0f, 0.22f, 0.17f);
        fire.transform.localScale = new Vector3(0.14f, 0.2f, 0.14f);
        MeshRenderer fireRenderer = fire.GetComponent<MeshRenderer>();
        fireRenderer.sharedMaterial = flame;
        fireRenderer.shadowCastingMode = ShadowCastingMode.Off;

        var lightObject = new GameObject("TorchLight");
        lightObject.transform.SetParent(torch, false);
        lightObject.transform.localPosition = new Vector3(0f, 0.3f, 0.35f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.2f);
        light.range = 7f;
        light.intensity = 2.5f;
        light.shadows = LightShadows.None;
        lightObject.AddComponent<TorchFlicker>();
    }

    private static Material MakePlainMaterial(string name, Color color, Color emission)
    {
        string path = MatFolder + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        if (emission != Color.black)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    // ---------- Camera ----------

    private static void SetupCamera()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        ThirdPersonCamera follow = camera.GetComponent<ThirdPersonCamera>();
        if (follow == null) return;

        var settings = new SerializedObject(follow);
        settings.FindProperty("distance").floatValue = 3.5f;
        settings.FindProperty("height").floatValue = 1.6f;
        settings.FindProperty("maxPitch").floatValue = 40f;
        settings.ApplyModifiedProperties();
    }
}
