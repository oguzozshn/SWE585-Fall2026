using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MazeEscape.EditorTools
{
    /// <summary>
    /// Builds the whole playable scene from code so the maze, lighting and
    /// gameplay wiring stay reproducible. Run it from the "Maze Escape" menu or
    /// from the command line with -executeMethod MazeEscape.EditorTools.MazeSceneBuilder.Build.
    /// </summary>
    public static class MazeSceneBuilder
    {
        private const float CellSize = 4f;
        private const float WallHeight = 2.6f;
        private const int MazeWidth = 17;
        private const int MazeHeight = 13;

        // # wall, . floor, P player start, K key, D exit door.
        private static readonly string[] MazeRows =
        {
            "#################",
            "#...#K....#.....D",
            "###.#.#.###.#.#.#",
            "#.#.........#...#",
            "#.#.#.###.###.#.#",
            "#...#.......#.#.#",
            "#.#.#########.#.#",
            "#.#.....#.....#.#",
            "#.#####.#.#####.#",
            "#P..#.....#.#...#",
            "#.#.#.###.#.#.###",
            "#.#.......#.....#",
            "#################"
        };

        // Cell coordinates used by the builder.
        private static readonly Vector2Int StartCell = new Vector2Int(1, 9);
        private static readonly Vector2Int KeyCell = new Vector2Int(5, 1);
        private static readonly Vector2Int DoorCell = new Vector2Int(16, 1);
        private static readonly Vector2Int SpikeTrapCell = new Vector2Int(5, 2);
        private static readonly Vector2Int FlameTrapCell = new Vector2Int(13, 1);
        private static readonly Vector2Int GuardOneStart = new Vector2Int(6, 3);
        private static readonly Vector2Int GuardOneEnd = new Vector2Int(10, 3);
        private static readonly Vector2Int GuardTwoStart = new Vector2Int(11, 3);
        private static readonly Vector2Int GuardTwoEnd = new Vector2Int(11, 1);

        private const string GeneratedFolder = "Assets/Generated";
        private const string MaterialsFolder = GeneratedFolder + "/Materials";
        private const string TexturesFolder = GeneratedFolder + "/Textures";
        private const string MeshesFolder = GeneratedFolder + "/Meshes";
        private const string ScenesFolder = "Assets/Scenes";
        private const string ScenePath = ScenesFolder + "/MazeEscape.unity";
        private const string MusicPath = "Assets/Audio/BackgroundMusic.wav";

        private static Font uiFont;

        private static Material floorMaterial;
        private static Material outerGroundMaterial;
        private static Material wallMaterial;
        private static Material keyMaterial;
        private static Material keyTileMaterial;
        private static Material doorMaterial;
        private static Material doorFrameMaterial;
        private static Material metalMaterial;
        private static Material darkMetalMaterial;
        private static Material spikeMaterial;
        private static Material flameMaterial;
        private static Material flameCoreMaterial;
        private static Material guardBodyMaterial;
        private static Material guardSkinMaterial;
        private static Material guardDarkMaterial;
        private static Material playerBodyMaterial;
        private static Material playerSkinMaterial;
        private static Material playerAccentMaterial;
        private static Material dangerMaterial;
        private static Material lanternMaterial;
        private static Material skyboxMaterial;

        private static PhysicsMaterial keyPhysicsMaterial;
        private static PhysicsMaterial playerPhysicsMaterial;

        private static Mesh coneMesh;

        [MenuItem("Maze Escape/Rebuild Demo Scene")]
        public static void Build()
        {
            if (!ValidateMap())
            {
                throw new System.InvalidOperationException("Maze rows are invalid.");
            }

            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "Maze Escape";
            PlayerSettings.companyName = "SWE585";

            PrepareFolders();
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            CreatePalette();
            coneMesh = CreateConeMesh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupEnvironment();

            var mazeRoot = new GameObject("Maze").transform;
            BuildFloor(mazeRoot);
            BuildWalls(mazeRoot);
            BuildLanterns(mazeRoot);

            GameObject player = BuildPlayer();
            BuildKey();
            BuildDoor();
            BuildSpikeTrap();
            BuildFlameTrap();
            BuildGuard("Guard Corridor", GuardOneStart, GuardOneEnd);
            BuildGuard("Guard Turn", GuardTwoStart, GuardTwoEnd);
            BuildManagers(player, out GameManager gameManager, out MusicManager musicManager);
            BuildUi(gameManager, musicManager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Maze Escape scene built at {ScenePath}.");
        }

        private static bool ValidateMap()
        {
            if (MazeRows.Length != MazeHeight)
            {
                Debug.LogError($"Maze has {MazeRows.Length} rows, expected {MazeHeight}.");
                return false;
            }

            for (int row = 0; row < MazeRows.Length; row++)
            {
                if (MazeRows[row].Length != MazeWidth)
                {
                    Debug.LogError($"Maze row {row} has {MazeRows[row].Length} columns, expected {MazeWidth}.");
                    return false;
                }
            }

            return true;
        }

        private static void PrepareFolders()
        {
            if (AssetDatabase.IsValidFolder(GeneratedFolder))
            {
                AssetDatabase.DeleteAsset(GeneratedFolder);
            }

            AssetDatabase.CreateFolder("Assets", "Generated");
            AssetDatabase.CreateFolder(GeneratedFolder, "Materials");
            AssetDatabase.CreateFolder(GeneratedFolder, "Textures");
            AssetDatabase.CreateFolder(GeneratedFolder, "Meshes");

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }
        }

        private static void CreatePalette()
        {
            var grassChecker = CreateCheckerTexture(TexturesFolder + "/GrassChecker.png",
                new Color(0.40f, 0.55f, 0.31f), new Color(0.33f, 0.47f, 0.25f), 256, 2);
            var stoneBrick = CreateBrickTexture(TexturesFolder + "/StoneBrick.png");
            var woodPlanks = CreatePlankTexture(TexturesFolder + "/WoodPlanks.png");

            floorMaterial = CreateMaterial("Floor", Color.white, 0f, 0.08f, grassChecker);
            floorMaterial.mainTextureScale = new Vector2(MazeWidth, MazeHeight);

            outerGroundMaterial = CreateMaterial("OuterGround", new Color(0.24f, 0.32f, 0.19f), 0f, 0.05f);
            wallMaterial = CreateMaterial("Wall", new Color(0.86f, 0.83f, 0.79f), 0f, 0.12f, stoneBrick);

            keyMaterial = CreateMaterial("Key", new Color(1f, 0.78f, 0.2f), 0.75f, 0.85f, null,
                new Color(0.45f, 0.28f, 0.03f));
            keyTileMaterial = CreateMaterial("KeyTile", new Color(0.65f, 0.5f, 0.15f), 0.2f, 0.3f, null,
                new Color(0.3f, 0.18f, 0.02f));

            doorMaterial = CreateMaterial("Door", new Color(0.72f, 0.55f, 0.35f), 0f, 0.25f, woodPlanks);
            doorFrameMaterial = CreateMaterial("DoorFrame", new Color(0.34f, 0.32f, 0.3f), 0.1f, 0.2f, stoneBrick);

            metalMaterial = CreateMaterial("Metal", new Color(0.5f, 0.52f, 0.56f), 0.9f, 0.6f);
            darkMetalMaterial = CreateMaterial("DarkMetal", new Color(0.18f, 0.18f, 0.2f), 0.8f, 0.35f);
            spikeMaterial = CreateMaterial("Spike", new Color(0.78f, 0.79f, 0.84f), 1f, 0.75f);
            flameMaterial = CreateMaterial("Flame", new Color(1f, 0.45f, 0.08f), 0f, 0f, null,
                new Color(1f, 0.32f, 0.03f));
            flameCoreMaterial = CreateMaterial("FlameCore", new Color(1f, 0.9f, 0.4f), 0f, 0f, null,
                new Color(1f, 0.75f, 0.2f));

            guardBodyMaterial = CreateMaterial("GuardBody", new Color(0.62f, 0.12f, 0.14f), 0f, 0.2f);
            guardSkinMaterial = CreateMaterial("GuardSkin", new Color(0.9f, 0.72f, 0.55f), 0f, 0.15f);
            guardDarkMaterial = CreateMaterial("GuardDark", new Color(0.12f, 0.12f, 0.14f), 0.2f, 0.25f);

            playerBodyMaterial = CreateMaterial("PlayerBody", new Color(0.18f, 0.42f, 0.85f), 0f, 0.25f);
            playerSkinMaterial = CreateMaterial("PlayerSkin", new Color(0.95f, 0.78f, 0.6f), 0f, 0.15f);
            playerAccentMaterial = CreateMaterial("PlayerAccent", new Color(1f, 0.78f, 0.18f), 0.3f, 0.4f);

            dangerMaterial = CreateMaterial("Danger", new Color(0.85f, 0.08f, 0.08f), 0f, 0.1f, null,
                new Color(0.55f, 0.02f, 0.02f));
            lanternMaterial = CreateMaterial("Lantern", new Color(1f, 0.78f, 0.4f), 0f, 0.3f, null,
                new Color(1f, 0.55f, 0.15f));

            skyboxMaterial = new Material(Shader.Find("Skybox/Procedural"));
            skyboxMaterial.name = "Skybox";
            skyboxMaterial.SetFloat("_AtmosphereThickness", 0.9f);
            skyboxMaterial.SetColor("_SkyTint", new Color(0.42f, 0.6f, 0.85f));
            skyboxMaterial.SetColor("_GroundColor", new Color(0.3f, 0.34f, 0.26f));
            skyboxMaterial.SetFloat("_Exposure", 1.15f);
            skyboxMaterial.SetFloat("_SunSize", 0.05f);
            AssetDatabase.CreateAsset(skyboxMaterial, MaterialsFolder + "/Skybox.mat");

            keyPhysicsMaterial = new PhysicsMaterial("KeySurface");
            keyPhysicsMaterial.dynamicFriction = 0.18f;
            keyPhysicsMaterial.staticFriction = 0.18f;
            keyPhysicsMaterial.bounciness = 0.02f;
            keyPhysicsMaterial.frictionCombine = PhysicsMaterialCombine.Multiply;
            AssetDatabase.CreateAsset(keyPhysicsMaterial, MaterialsFolder + "/KeySurface.asset");

            playerPhysicsMaterial = new PhysicsMaterial("PlayerSurface");
            playerPhysicsMaterial.dynamicFriction = 0.02f;
            playerPhysicsMaterial.staticFriction = 0.02f;
            playerPhysicsMaterial.bounciness = 0f;
            playerPhysicsMaterial.frictionCombine = PhysicsMaterialCombine.Multiply;
            AssetDatabase.CreateAsset(playerPhysicsMaterial, MaterialsFolder + "/PlayerSurface.asset");
        }

        private static void SetupEnvironment()
        {
            RenderSettings.skybox = skyboxMaterial;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.62f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.14f);
            RenderSettings.ambientIntensity = 1f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.66f, 0.75f, 0.85f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 170f;

            var sunObject = new GameObject("Sun", typeof(Light));
            sunObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var sun = sunObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            QualitySettings.shadowDistance = 90f;
            RenderSettings.sun = sun;
        }

        private static void BuildFloor(Transform mazeRoot)
        {
            var floor = CreatePrimitive(PrimitiveType.Plane, "Floor", mazeRoot, Vector3.zero,
                new Vector3(MazeWidth * CellSize / 10f, 1f, MazeHeight * CellSize / 10f), floorMaterial, true);
            floor.isStatic = true;

            var outer = CreatePrimitive(PrimitiveType.Plane, "OuterGround", mazeRoot,
                new Vector3(0f, -0.08f, 0f), new Vector3(60f, 1f, 60f), outerGroundMaterial, true);
            outer.isStatic = true;
        }

        private static void BuildWalls(Transform mazeRoot)
        {
            var wallsRoot = new GameObject("Walls").transform;
            wallsRoot.SetParent(mazeRoot, false);

            for (int row = 0; row < MazeHeight; row++)
            {
                for (int col = 0; col < MazeWidth; col++)
                {
                    if (MazeRows[row][col] != '#')
                    {
                        continue;
                    }

                    var wall = CreatePrimitive(PrimitiveType.Cube, $"Wall_{col}_{row}", wallsRoot,
                        CellToWorld(col, row) + Vector3.up * (WallHeight * 0.5f),
                        new Vector3(CellSize, WallHeight, CellSize), wallMaterial, true);
                    wall.isStatic = true;
                }
            }
        }

        private static void BuildLanterns(Transform mazeRoot)
        {
            Vector2Int[] lanternCells =
            {
                new Vector2Int(4, 1),
                new Vector2Int(12, 3),
                new Vector2Int(8, 7),
                new Vector2Int(10, 11)
            };

            var lanternsRoot = new GameObject("Lanterns").transform;
            lanternsRoot.SetParent(mazeRoot, false);

            foreach (Vector2Int cell in lanternCells)
            {
                Vector3 basePosition = CellToWorld(cell.x, cell.y);
                CreatePrimitive(PrimitiveType.Sphere, $"Lantern_{cell.x}_{cell.y}", lanternsRoot,
                    basePosition + Vector3.up * (WallHeight + 0.28f), Vector3.one * 0.3f, lanternMaterial, false);

                var lightObject = new GameObject("LanternLight", typeof(Light));
                lightObject.transform.SetParent(lanternsRoot, false);
                lightObject.transform.position = basePosition + Vector3.up * (WallHeight + 0.35f);
                var light = lightObject.GetComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.72f, 0.4f);
                light.intensity = 1.1f;
                light.range = 10f;
                light.shadows = LightShadows.None;
            }
        }

        private static GameObject BuildPlayer()
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.layer = 2; // Ignore Raycast so the follow camera does not collide with it.
            player.transform.position = CellToWorld(StartCell) + Vector3.up * 0.15f;

            var body = player.AddComponent<Rigidbody>();
            body.mass = 1.2f;
            body.linearDamping = 0f;
            body.angularDamping = 0.05f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var capsule = player.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 0.95f, 0f);
            capsule.height = 1.9f;
            capsule.radius = 0.42f;
            capsule.material = playerPhysicsMaterial;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(player.transform, false);

            CreatePrimitive(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 0.8f, 0f),
                new Vector3(0.5f, 0.55f, 0.5f), playerBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.55f, 0f),
                Vector3.one * 0.5f, playerSkinMaterial, false);
            CreatePrimitive(PrimitiveType.Sphere, "EyeL", visual, new Vector3(-0.11f, 1.6f, 0.2f),
                Vector3.one * 0.09f, guardDarkMaterial, false);
            CreatePrimitive(PrimitiveType.Sphere, "EyeR", visual, new Vector3(0.11f, 1.6f, 0.2f),
                Vector3.one * 0.09f, guardDarkMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "ArmL", visual, new Vector3(-0.33f, 1.02f, 0f),
                new Vector3(0.16f, 0.28f, 0.16f), playerBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "ArmR", visual, new Vector3(0.33f, 1.02f, 0f),
                new Vector3(0.16f, 0.28f, 0.16f), playerBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "LegL", visual, new Vector3(-0.15f, 0.25f, 0f),
                new Vector3(0.18f, 0.22f, 0.18f), guardDarkMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "LegR", visual, new Vector3(0.15f, 0.25f, 0f),
                new Vector3(0.18f, 0.22f, 0.18f), guardDarkMaterial, false);

            var hat = new GameObject("Hat", typeof(MeshFilter), typeof(MeshRenderer));
            hat.transform.SetParent(visual, false);
            hat.transform.localPosition = new Vector3(0f, 1.78f, 0f);
            hat.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
            hat.GetComponent<MeshFilter>().sharedMesh = coneMesh;
            hat.GetComponent<MeshRenderer>().sharedMaterial = playerAccentMaterial;

            var controller = player.AddComponent<PlayerController>();
            Wire(controller, "visualRoot", visual);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(ThirdPersonCamera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = player.transform.position + new Vector3(0f, 6.5f, -8.5f);
            cameraObject.transform.rotation = Quaternion.Euler(30f, 0f, 0f);

            var cameraComponent = cameraObject.GetComponent<Camera>();
            cameraComponent.fieldOfView = 60f;
            cameraComponent.nearClipPlane = 0.15f;
            cameraComponent.farClipPlane = 400f;
            cameraComponent.clearFlags = CameraClearFlags.Skybox;

            var followCamera = cameraObject.GetComponent<ThirdPersonCamera>();
            Wire(followCamera, "target", player.transform);
            Wire(controller, "cameraTransform", cameraObject.transform);

            return player;
        }

        private static void BuildKey()
        {
            Vector3 position = CellToWorld(KeyCell.x, KeyCell.y);

            CreatePrimitive(PrimitiveType.Cube, "KeyTile", null, position + Vector3.up * 0.03f,
                new Vector3(3.9f, 0.06f, 3.9f), keyTileMaterial, false);

            var key = GameObject.CreatePrimitive(PrimitiveType.Cube);
            key.name = "Golden Key";
            key.transform.position = position + Vector3.up * 0.55f;
            key.transform.localScale = Vector3.one * 0.9f;
            key.GetComponent<Renderer>().sharedMaterial = keyMaterial;
            key.GetComponent<BoxCollider>().material = keyPhysicsMaterial;

            var body = key.AddComponent<Rigidbody>();
            body.mass = 1.6f;
            body.linearDamping = 0.6f;
            body.angularDamping = 4f;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var keyObject = key.AddComponent<KeyObject>();

            var glowObject = new GameObject("KeyGlow", typeof(Light));
            glowObject.transform.SetParent(key.transform, false);
            glowObject.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            var glow = glowObject.GetComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.78f, 0.3f);
            glow.intensity = 1.2f;
            glow.range = 6f;
            glow.shadows = LightShadows.None;
            Wire(keyObject, "glowLight", glow);

            CreateWorldText("KEY", null, position + Vector3.up * 3.1f, Quaternion.identity,
                new Color(1f, 0.85f, 0.3f));
        }

        private static void BuildDoor()
        {
            Vector3 position = CellToWorld(DoorCell.x, DoorCell.y);
            var doorRoot = new GameObject("Exit Door").transform;
            doorRoot.position = position;

            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(doorRoot, false);
            hinge.localPosition = new Vector3(1.5f, 0f, 1.4f);

            var panel = CreatePrimitive(PrimitiveType.Cube, "DoorPanel", hinge,
                new Vector3(0f, 1.3f, -1.4f), new Vector3(0.25f, 2.6f, 2.8f), doorMaterial, true);
            var doorScript = panel.AddComponent<KeyDoor>();

            CreatePrimitive(PrimitiveType.Cube, "PostNorth", doorRoot, new Vector3(1.55f, 1.4f, 1.55f),
                new Vector3(0.35f, 2.8f, 0.35f), doorFrameMaterial, false);
            CreatePrimitive(PrimitiveType.Cube, "PostSouth", doorRoot, new Vector3(1.55f, 1.4f, -1.55f),
                new Vector3(0.35f, 2.8f, 0.35f), doorFrameMaterial, false);
            CreatePrimitive(PrimitiveType.Cube, "Lintel", doorRoot, new Vector3(1.55f, 2.85f, 0f),
                new Vector3(0.35f, 0.35f, 3.45f), doorFrameMaterial, false);

            var lightObject = new GameObject("DoorLight", typeof(Light));
            lightObject.transform.SetParent(doorRoot, false);
            lightObject.transform.localPosition = new Vector3(1.3f, 3.6f, 0f);
            var doorLight = lightObject.GetComponent<Light>();
            doorLight.type = LightType.Point;
            doorLight.color = new Color(1f, 0.25f, 0.2f);
            doorLight.intensity = 1.6f;
            doorLight.range = 9f;
            doorLight.shadows = LightShadows.None;

            Wire(doorScript, "hinge", hinge);
            Wire(doorScript, "doorLight", doorLight);

            CreateWorldText("EXIT", null, position + new Vector3(1.45f, 3.55f, 0f),
                Quaternion.Euler(0f, 90f, 0f), new Color(0.45f, 1f, 0.55f));
        }

        private static void BuildSpikeTrap()
        {
            Vector3 position = CellToWorld(SpikeTrapCell.x, SpikeTrapCell.y);
            var trap = new GameObject("Spike Trap");
            trap.transform.position = position;

            var trigger = trap.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.85f, 0f);
            trigger.size = new Vector3(3.3f, 1.7f, 3.3f);

            CreatePrimitive(PrimitiveType.Cube, "Base", trap.transform, new Vector3(0f, 0.04f, 0f),
                new Vector3(3.9f, 0.08f, 3.9f), darkMetalMaterial, false);

            var spikeRoot = new GameObject("Spikes").transform;
            spikeRoot.SetParent(trap.transform, false);
            spikeRoot.localPosition = Vector3.zero;

            float[] offsets = { -1.45f, -0.48f, 0.48f, 1.45f };
            foreach (float x in offsets)
            {
                foreach (float z in offsets)
                {
                    var spike = new GameObject("Spike", typeof(MeshFilter), typeof(MeshRenderer));
                    spike.transform.SetParent(spikeRoot, false);
                    spike.transform.localPosition = new Vector3(x, 0f, z);
                    spike.transform.localScale = new Vector3(0.34f, 1.3f, 0.34f);
                    spike.GetComponent<MeshFilter>().sharedMesh = coneMesh;
                    spike.GetComponent<MeshRenderer>().sharedMaterial = spikeMaterial;
                }
            }

            var lightObject = new GameObject("TrapLight", typeof(Light));
            lightObject.transform.SetParent(trap.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            var trapLight = lightObject.GetComponent<Light>();
            trapLight.type = LightType.Point;
            trapLight.color = new Color(1f, 0.25f, 0.1f);
            trapLight.intensity = 0.3f;
            trapLight.range = 7f;
            trapLight.shadows = LightShadows.None;

            var spikeTrap = trap.AddComponent<SpikeTrap>();
            Wire(spikeTrap, "spikeRoot", spikeRoot);
            Wire(spikeTrap, "warningLight", trapLight);

            CreateWorldText("DANGER", null, position + Vector3.up * 2.6f, Quaternion.identity,
                new Color(1f, 0.35f, 0.3f));
        }

        private static void BuildFlameTrap()
        {
            Vector3 position = CellToWorld(FlameTrapCell.x, FlameTrapCell.y);
            var trap = new GameObject("Flame Vent");
            trap.transform.position = position;

            var trigger = trap.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.1f, 0f);
            trigger.size = new Vector3(3.85f, 2.2f, 3.85f);

            CreatePrimitive(PrimitiveType.Cylinder, "Grate", trap.transform, new Vector3(0f, 0.05f, 0f),
                new Vector3(1.6f, 0.05f, 1.6f), darkMetalMaterial, false);

            var flameRoots = new Transform[3];
            float[] offsets = { -1.15f, 0f, 1.15f };
            for (int i = 0; i < offsets.Length; i++)
            {
                var flame = new GameObject("Flame");
                flame.transform.SetParent(trap.transform, false);
                flame.transform.localPosition = new Vector3(0f, 0.1f, offsets[i]);
                flame.transform.localScale = new Vector3(1.15f, 2.5f, 1.15f);

                var outerCone = new GameObject("OuterCone", typeof(MeshFilter), typeof(MeshRenderer));
                outerCone.transform.SetParent(flame.transform, false);
                outerCone.transform.localPosition = Vector3.zero;
                outerCone.transform.localScale = Vector3.one;
                outerCone.GetComponent<MeshFilter>().sharedMesh = coneMesh;
                outerCone.GetComponent<MeshRenderer>().sharedMaterial = flameMaterial;

                var coreCone = new GameObject("CoreCone", typeof(MeshFilter), typeof(MeshRenderer));
                coreCone.transform.SetParent(flame.transform, false);
                coreCone.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                coreCone.transform.localScale = Vector3.one * 0.55f;
                coreCone.GetComponent<MeshFilter>().sharedMesh = coneMesh;
                coreCone.GetComponent<MeshRenderer>().sharedMaterial = flameCoreMaterial;

                flameRoots[i] = flame.transform;
            }

            var lightObject = new GameObject("FlameLight", typeof(Light));
            lightObject.transform.SetParent(trap.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var flameLight = lightObject.GetComponent<Light>();
            flameLight.type = LightType.Point;
            flameLight.color = new Color(1f, 0.45f, 0.1f);
            flameLight.intensity = 0f;
            flameLight.range = 8f;
            flameLight.shadows = LightShadows.None;

            var flameTrap = trap.AddComponent<FlameTrap>();
            WireObjectArray(flameTrap, "flames", flameRoots);
            Wire(flameTrap, "flameLight", flameLight);
        }

        private static void BuildGuard(string name, Vector2Int startCell, Vector2Int endCell)
        {
            var guard = new GameObject(name);
            Vector3 start = CellToWorld(startCell.x, startCell.y);
            Vector3 end = CellToWorld(endCell.x, endCell.y);
            guard.transform.position = start;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(guard.transform, false);
            visual.rotation = Quaternion.LookRotation(end - start);

            CreatePrimitive(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 0.8f, 0f),
                new Vector3(0.52f, 0.6f, 0.52f), guardBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.62f, 0f),
                Vector3.one * 0.48f, guardSkinMaterial, false);
            CreatePrimitive(PrimitiveType.Sphere, "Helmet", visual, new Vector3(0f, 1.75f, 0f),
                new Vector3(0.54f, 0.3f, 0.54f), guardDarkMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "ArmL", visual, new Vector3(-0.34f, 1.0f, 0f),
                new Vector3(0.16f, 0.28f, 0.16f), guardBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "ArmR", visual, new Vector3(0.34f, 1.0f, 0f),
                new Vector3(0.16f, 0.28f, 0.16f), guardBodyMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "LegL", visual, new Vector3(-0.15f, 0.22f, 0f),
                new Vector3(0.18f, 0.2f, 0.18f), guardDarkMaterial, false);
            CreatePrimitive(PrimitiveType.Capsule, "LegR", visual, new Vector3(0.15f, 0.22f, 0f),
                new Vector3(0.18f, 0.2f, 0.18f), guardDarkMaterial, false);

            CreatePrimitive(PrimitiveType.Cylinder, "DangerDisc", guard.transform, new Vector3(0f, 0.03f, 0f),
                new Vector3(2f, 0.01f, 2f), dangerMaterial, false);

            var lightObject = new GameObject("AlertLight", typeof(Light));
            lightObject.transform.SetParent(guard.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            var alertLight = lightObject.GetComponent<Light>();
            alertLight.type = LightType.Point;
            alertLight.color = new Color(1f, 0.15f, 0.12f);
            alertLight.intensity = 0.9f;
            alertLight.range = 6f;
            alertLight.shadows = LightShadows.None;

            var patrol = guard.AddComponent<GuardPatrol>();
            WireVector3Array(patrol, "waypoints", new[] { start, end });
            Wire(patrol, "visualRoot", visual);
            Wire(patrol, "alertLight", alertLight);
        }

        private static void BuildManagers(GameObject player, out GameManager gameManager,
            out MusicManager musicManager)
        {
            var managers = new GameObject("Managers");
            gameManager = managers.AddComponent<GameManager>();
            musicManager = managers.AddComponent<MusicManager>();

            var audioSource = managers.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = true;
            audioSource.volume = 0.35f;
            audioSource.spatialBlend = 0f;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (clip != null)
            {
                audioSource.clip = clip;
            }
            else
            {
                Debug.LogWarning($"Background music not found at {MusicPath}.");
            }

            Wire(musicManager, "source", audioSource);
            Wire(gameManager, "player", player.GetComponent<PlayerController>());
        }

        private static void BuildUi(GameManager gameManager, MusicManager musicManager)
        {
            var canvasObject = new GameObject("HUD",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HudController));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvasObject.GetComponent<HudController>();

            CreateLabel(canvas.transform, "Objective",
                "Objective: Find the golden key and push it into the EXIT door.",
                30, TextAnchor.UpperLeft, Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -34f), new Vector2(1200f, 70f));

            CreateLabel(canvas.transform, "SubObjective",
                "Mind the spike trap, the flame vent and the patrolling guards.",
                22, TextAnchor.UpperLeft, new Color(0.85f, 0.9f, 0.95f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -96f), new Vector2(1200f, 50f));

            Text timer = CreateLabel(canvas.transform, "Timer", "Time  0.0s",
                24, TextAnchor.UpperLeft, new Color(1f, 0.85f, 0.4f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -140f), new Vector2(600f, 46f));

            Text hint = CreateLabel(canvas.transform, "Hint",
                "WASD / Arrows: move   |   Right mouse drag: orbit camera   |   Wheel: zoom   |   M: music   |   R: reset key",
                22, TextAnchor.MiddleCenter, new Color(0.92f, 0.92f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 48f), new Vector2(1500f, 44f));

            Button musicButton = CreateButton(canvas.transform, "MusicButton", "Music: ON  [M]",
                new Color(0.12f, 0.16f, 0.22f, 0.9f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(280f, 64f));
            UnityEventTools.AddPersistentListener(musicButton.onClick, musicManager.Toggle);

            Text musicLabel = musicButton.GetComponentInChildren<Text>();
            Wire(musicManager, "statusLabel", musicLabel);
            Wire(hud, "timerLabel", timer);
            Wire(hud, "hintLabel", hint);

            var panel = new GameObject("EndPanel", typeof(RectTransform), typeof(Image));
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.SetParent(canvas.transform, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.86f);

            Text title = CreateLabel(panel.transform, "Title", "YOU ESCAPED!",
                84, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 140f), new Vector2(1400f, 140f));
            title.fontStyle = FontStyle.Bold;

            Text message = CreateLabel(panel.transform, "Message", string.Empty,
                30, TextAnchor.MiddleCenter, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(1400f, 100f));

            Button playAgain = CreateButton(panel.transform, "PlayAgainButton", "PLAY AGAIN",
                new Color(0.16f, 0.42f, 0.2f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-200f, -130f), new Vector2(340f, 86f));

            Button quit = CreateButton(panel.transform, "QuitButton", "QUIT",
                new Color(0.45f, 0.13f, 0.13f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(200f, -130f), new Vector2(340f, 86f));

            panel.SetActive(false);

            Wire(gameManager, "endPanel", panel);
            Wire(gameManager, "endTitle", title);
            Wire(gameManager, "endMessage", message);
            Wire(gameManager, "playAgainButton", playAgain);
            Wire(gameManager, "quitButton", quit);

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(canvasObject.transform, false);
        }

        private static Text CreateLabel(Transform parent, string name, string content, int fontSize,
            TextAnchor alignment, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            var labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rect = labelObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var label = labelObject.GetComponent<Text>();
            label.font = uiFont;
            label.text = content;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            var shadow = labelObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(2f, -2f);

            return label;
        }

        private static Button CreateButton(Transform parent, string name, string content, Color background,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = buttonObject.GetComponent<Image>();
            image.color = background;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            CreateLabel(buttonObject.transform, "Label", content, 30, TextAnchor.MiddleCenter, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            return button;
        }

        private static void CreateWorldText(string content, Transform parent, Vector3 position,
            Quaternion rotation, Color color)
        {
            var textObject = new GameObject("Sign_" + content, typeof(TextMesh), typeof(MeshRenderer));
            textObject.transform.SetParent(parent, true);
            textObject.transform.position = position;
            textObject.transform.rotation = rotation;
            textObject.transform.localScale = Vector3.one;

            var text = textObject.GetComponent<TextMesh>();
            text.text = content;
            text.font = uiFont;
            text.fontSize = 64;
            text.characterSize = 0.15f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;

            textObject.GetComponent<MeshRenderer>().sharedMaterial = uiFont.material;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent,
            Vector3 position, Vector3 scale, Material material, bool keepCollider)
        {
            var primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;

            if (parent != null)
            {
                primitive.transform.SetParent(parent, false);
                primitive.transform.localPosition = position;
                primitive.transform.localRotation = Quaternion.identity;
            }
            else
            {
                primitive.transform.position = position;
            }

            primitive.transform.localScale = scale;

            var renderer = primitive.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!keepCollider)
            {
                Object.DestroyImmediate(primitive.GetComponent<Collider>());
            }

            return primitive;
        }

        private static Vector3 CellToWorld(int col, int row)
        {
            float x = (col - (MazeWidth - 1) * 0.5f) * CellSize;
            float z = ((MazeHeight - 1) * 0.5f - row) * CellSize;
            return new Vector3(x, 0f, z);
        }

        private static Vector3 CellToWorld(Vector2Int cell)
        {
            return CellToWorld(cell.x, cell.y);
        }

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness,
            Texture texture = null, Color? emission = null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Legacy Shaders/Diffuse");
            }

            var material = new Material(shader)
            {
                name = name,
                color = color
            };

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }

            if (texture != null)
            {
                material.mainTexture = texture;
            }

            if (emission.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            AssetDatabase.CreateAsset(material, MaterialsFolder + "/" + name + ".mat");
            return material;
        }

        private static Texture2D CreateCheckerTexture(string path, Color first, Color second, int size, int checks)
        {
            var pixels = new Color[size * size];
            int cell = size / checks;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool even = ((x / cell) + (y / cell)) % 2 == 0;
                    Color color = even ? first : second;
                    float noise = (Mathf.PerlinNoise(x * 0.08f, y * 0.08f) - 0.5f) * 0.06f;
                    color.r += noise;
                    color.g += noise;
                    color.b += noise;
                    color.a = 1f;
                    pixels[y * size + x] = color;
                }
            }

            return SaveTexture(path, pixels, size);
        }

        private static Texture2D CreateBrickTexture(string path)
        {
            const int size = 256;
            const int mortar = 3;
            const int brickHeight = 32;
            const int brickWidth = 64;

            var pixels = new Color[size * size];
            Color mortarColor = new Color(0.3f, 0.28f, 0.26f);
            Color brickA = new Color(0.52f, 0.47f, 0.42f);
            Color brickB = new Color(0.45f, 0.41f, 0.37f);

            for (int y = 0; y < size; y++)
            {
                int row = y / brickHeight;
                int offset = (row % 2) * (brickWidth / 2);
                for (int x = 0; x < size; x++)
                {
                    int shifted = (x + offset) % size;
                    int column = shifted / brickWidth;
                    int localX = shifted % brickWidth;
                    int localY = y % brickHeight;

                    bool isMortar = localX < mortar || localY < mortar;
                    Color color = isMortar ? mortarColor : ((column + row) % 2 == 0 ? brickA : brickB);
                    float noise = (Mathf.PerlinNoise(x * 0.11f, y * 0.11f) - 0.5f) * 0.09f;
                    color.r += noise;
                    color.g += noise;
                    color.b += noise;
                    color.a = 1f;
                    pixels[y * size + x] = color;
                }
            }

            return SaveTexture(path, pixels, size);
        }

        private static Texture2D CreatePlankTexture(string path)
        {
            const int size = 256;
            const int planks = 5;
            const int gap = 4;

            var pixels = new Color[size * size];
            Color gapColor = new Color(0.22f, 0.14f, 0.08f);
            Color woodA = new Color(0.62f, 0.44f, 0.26f);
            Color woodB = new Color(0.52f, 0.36f, 0.2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int column = x / (size / planks);
                    int localX = x % (size / planks);
                    bool isGap = localX < gap;

                    Color color = isGap ? gapColor : ((column % 2 == 0) ? woodA : woodB);
                    float grain = Mathf.PerlinNoise(x * 0.02f + column * 13.1f, y * 0.35f) * 0.12f - 0.06f;
                    color.r += grain;
                    color.g += grain * 0.8f;
                    color.b += grain * 0.6f;
                    color.a = 1f;
                    pixels[y * size + x] = color;
                }
            }

            return SaveTexture(path, pixels, size);
        }

        private static Texture2D SaveTexture(string path, Color[] pixels, int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Mesh CreateConeMesh()
        {
            const int segments = 20;
            const float radius = 0.5f;
            const float height = 1f;

            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();

            vertices.Add(new Vector3(0f, height, 0f));
            uv.Add(new Vector2(0.5f, 1f));

            for (int i = 0; i <= segments; i++)
            {
                float angle = i / (float)segments * Mathf.PI * 2f;
                vertices.Add(new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
                uv.Add(new Vector2(i / (float)segments, 0f));
            }

            for (int i = 1; i <= segments; i++)
            {
                triangles.Add(0);
                triangles.Add(i);
                triangles.Add(i + 1);
            }

            int baseCenter = vertices.Count;
            vertices.Add(Vector3.zero);
            uv.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i < segments; i++)
            {
                triangles.Add(baseCenter);
                triangles.Add(i + 2);
                triangles.Add(i + 1);
            }

            var mesh = new Mesh
            {
                name = "SpikeCone"
            };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, MeshesFolder + "/SpikeCone.asset");
            return mesh;
        }

        private static void Wire(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"MazeSceneBuilder: '{propertyName}' not found on {target.name}.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireVector3Array(Object target, string propertyName, Vector3[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"MazeSceneBuilder: '{propertyName}' not found on {target.name}.");
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).vector3Value = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireObjectArray(Object target, string propertyName, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"MazeSceneBuilder: '{propertyName}' not found on {target.name}.");
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
