using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MazeEscape.EditorTools
{
    /// <summary>
    /// Renders a few documentation screenshots from the built scene.
    /// Run from the menu or with -executeMethod MazeEscape.EditorTools.MazePreviewCapture.CaptureAll.
    /// </summary>
    public static class MazePreviewCapture
    {
        private const string ScenePath = "Assets/Scenes/MazeEscape.unity";

        [MenuItem("Maze Escape/Capture Preview Images")]
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene(ScenePath);

            var cameraObject = new GameObject("PreviewCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.Skybox;

            Vector3 heroPosition = new Vector3(0f, 46f, -46f);
            Capture(camera, heroPosition, LookRotation(heroPosition, new Vector3(0f, 0f, 4f)),
                "hero-overview.png", 1600, 1000);

            camera.fieldOfView = 60f;
            Capture(camera, new Vector3(-28f, 5.7f, -18.9f), Quaternion.Euler(30f, 0f, 0f),
                "game-start.png", 1600, 900);

            camera.fieldOfView = 55f;
            Capture(camera, new Vector3(-12f, 6f, 4.5f), Quaternion.Euler(26f, 0f, 0f),
                "key-room.png", 1600, 900);

            Vector3 doorView = new Vector3(14f, 6.4f, 15.5f);
            Capture(camera, doorView, LookRotation(doorView, new Vector3(32f, 1.6f, 20f)),
                "exit-door.png", 1600, 900);

            Object.DestroyImmediate(cameraObject);
            AssetDatabase.Refresh();
            Debug.Log("Preview images written to the Docs folder.");
        }

        private static Quaternion LookRotation(Vector3 from, Vector3 to)
        {
            return Quaternion.LookRotation(to - from);
        }

        private static void Capture(Camera camera, Vector3 position, Quaternion rotation, string fileName,
            int width, int height)
        {
            camera.transform.position = position;
            camera.transform.rotation = rotation;

            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };
            camera.targetTexture = renderTexture;
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;

            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Docs"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, fileName);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Debug.Log($"Preview saved: {path}");

            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(renderTexture);
        }
    }
}
