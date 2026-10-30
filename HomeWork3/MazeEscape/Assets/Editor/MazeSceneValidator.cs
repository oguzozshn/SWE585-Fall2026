using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MazeEscape.EditorTools
{
    /// <summary>
    /// Opens the built scene and checks that every gameplay reference survived
    /// serialization. Run from the menu or with -executeMethod MazeEscape.EditorTools.MazeSceneValidator.Validate.
    /// </summary>
    public static class MazeSceneValidator
    {
        private const string ScenePath = "Assets/Scenes/MazeEscape.unity";

        [MenuItem("Maze Escape/Validate Scene")]
        public static void Validate()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var errors = new List<string>();
            Scene scene = SceneManager.GetActiveScene();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                CheckMissingScripts(root.transform, errors);
            }

            var gameManager = Object.FindFirstObjectByType<GameManager>();
            Require(gameManager, "GameManager", errors);
            if (gameManager != null)
            {
                SerializedObject serialized = new SerializedObject(gameManager);
                RequireReference(serialized, "player", errors);
                RequireReference(serialized, "endPanel", errors);
                RequireReference(serialized, "endTitle", errors);
                RequireReference(serialized, "endMessage", errors);
                RequireReference(serialized, "playAgainButton", errors);
                RequireReference(serialized, "quitButton", errors);
            }

            var player = GameObject.FindGameObjectWithTag("Player");
            Require(player != null, "Player tagged 'Player'", errors);
            if (player != null)
            {
                Require(player.GetComponent<Rigidbody>() != null, "Player Rigidbody", errors);
                Require(player.GetComponent<CapsuleCollider>() != null, "Player CapsuleCollider", errors);
                Require(player.GetComponent<PlayerController>() != null, "PlayerController", errors);

                var controller = player.GetComponent<PlayerController>();
                if (controller != null)
                {
                    SerializedObject serialized = new SerializedObject(controller);
                    RequireReference(serialized, "cameraTransform", errors);
                    RequireReference(serialized, "visualRoot", errors);
                }
            }

            var camera = Camera.main;
            Require(camera != null, "Main Camera", errors);
            if (camera != null)
            {
                var follow = camera.GetComponent<ThirdPersonCamera>();
                Require(follow != null, "ThirdPersonCamera", errors);
                if (follow != null)
                {
                    SerializedObject serialized = new SerializedObject(follow);
                    RequireReference(serialized, "target", errors);
                }
            }

            var key = Object.FindFirstObjectByType<KeyObject>();
            Require(key != null, "KeyObject", errors);
            if (key != null)
            {
                Require(key.GetComponent<Rigidbody>() != null, "Key Rigidbody", errors);
                Require(key.GetComponent<BoxCollider>() != null, "Key BoxCollider", errors);
                SerializedObject serialized = new SerializedObject(key);
                RequireReference(serialized, "glowLight", errors);
            }

            var door = Object.FindFirstObjectByType<KeyDoor>();
            Require(door != null, "KeyDoor", errors);
            if (door != null)
            {
                Require(door.GetComponent<BoxCollider>() != null, "Door BoxCollider", errors);
                SerializedObject serialized = new SerializedObject(door);
                RequireReference(serialized, "hinge", errors);
            }

            var spikeTrap = Object.FindFirstObjectByType<SpikeTrap>();
            Require(spikeTrap != null, "SpikeTrap", errors);
            if (spikeTrap != null)
            {
                Require(spikeTrap.GetComponent<Collider>() is BoxCollider box && box.isTrigger,
                    "SpikeTrap trigger collider", errors);
                SerializedObject serialized = new SerializedObject(spikeTrap);
                RequireReference(serialized, "spikeRoot", errors);
                RequireReference(serialized, "warningLight", errors);
            }

            var flameTrap = Object.FindFirstObjectByType<FlameTrap>();
            Require(flameTrap != null, "FlameTrap", errors);
            if (flameTrap != null)
            {
                SerializedObject serialized = new SerializedObject(flameTrap);
                RequireReference(serialized, "flameLight", errors);
                SerializedProperty flames = serialized.FindProperty("flames");
                Require(flames != null && flames.arraySize == 3, "FlameTrap has 3 flames", errors);
            }

            var guards = Object.FindObjectsByType<GuardPatrol>(FindObjectsSortMode.None);
            Require(guards.Length == 2, $"Two guards (found {guards.Length})", errors);
            foreach (GuardPatrol guard in guards)
            {
                SerializedObject serialized = new SerializedObject(guard);
                SerializedProperty waypoints = serialized.FindProperty("waypoints");
                Require(waypoints != null && waypoints.arraySize == 2, $"{guard.name} has 2 waypoints", errors);
                RequireReference(serialized, "visualRoot", errors);
                RequireReference(serialized, "alertLight", errors);
            }

            var music = Object.FindFirstObjectByType<MusicManager>();
            Require(music != null, "MusicManager", errors);
            if (music != null)
            {
                SerializedObject serialized = new SerializedObject(music);
                SerializedProperty sourceProperty = serialized.FindProperty("source");
                var source = sourceProperty?.objectReferenceValue as AudioSource;
                Require(source != null, "MusicManager AudioSource", errors);
                Require(source != null && source.clip != null, "Music clip assigned", errors);
                RequireReference(serialized, "statusLabel", errors);
            }

            var hud = Object.FindFirstObjectByType<HudController>();
            Require(hud != null, "HudController", errors);
            if (hud != null)
            {
                SerializedObject serialized = new SerializedObject(hud);
                RequireReference(serialized, "timerLabel", errors);
                RequireReference(serialized, "hintLabel", errors);
            }

            Require(Object.FindFirstObjectByType<EventSystem>() != null, "EventSystem", errors);
            Require(Object.FindFirstObjectByType<Canvas>() != null, "Canvas", errors);

            bool inBuildSettings = false;
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (buildScene.path == ScenePath)
                {
                    inBuildSettings = true;
                }
            }

            Require(inBuildSettings, "Scene in Build Settings", errors);

            if (errors.Count > 0)
            {
                var builder = new StringBuilder();
                builder.AppendLine($"Scene validation failed with {errors.Count} problem(s):");
                foreach (string error in errors)
                {
                    builder.AppendLine(" - " + error);
                }

                Debug.LogError(builder.ToString());
                throw new System.InvalidOperationException(builder.ToString());
            }

            Debug.Log("Scene validation passed: all gameplay references are wired.");
        }

        private static void CheckMissingScripts(Transform transform, List<string> errors)
        {
            foreach (Component component in transform.GetComponents<Component>())
            {
                if (component == null)
                {
                    errors.Add($"Missing script on '{transform.name}'");
                }
            }

            for (int i = 0; i < transform.childCount; i++)
            {
                CheckMissingScripts(transform.GetChild(i), errors);
            }
        }

        private static void Require(bool condition, string description, List<string> errors)
        {
            if (!condition)
            {
                errors.Add(description);
            }
        }

        private static void RequireReference(SerializedObject serialized, string propertyName, List<string> errors)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                errors.Add($"Serialized property '{propertyName}' missing on {serialized.targetObject.name}");
                return;
            }

            if (property.objectReferenceValue == null)
            {
                errors.Add($"'{propertyName}' is not assigned on {serialized.targetObject.name}");
            }
        }
    }
}
