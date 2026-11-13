using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-off editor tool: assigns the Dark Ambiance track to the Music object in the maze scene.
public static class MusicSetup
{
    private const string ClipPath = "Assets/Audio/DarkAmbiance.ogg";
    private const string ScenePath = "Assets/Scenes/Maze.unity";
    private const double RetrySeconds = 90.0;

    private static string AutoKey => "SWE585.MusicSetup." + Application.dataPath.GetHashCode();

    [MenuItem("Tools/Setup Dark Ambiance Music")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogWarning($"Open {ScenePath} before assigning the music.");
            return;
        }

        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClipPath);
        if (clip == null)
        {
            Debug.LogError($"Could not load {ClipPath}.");
            return;
        }

        GameObject music = GameObject.Find("Music");
        if (music == null)
        {
            Debug.LogError("Music object not found in the scene.");
            return;
        }

        AudioSource source = music.GetComponent<AudioSource>();
        if (source == null) source = music.AddComponent<AudioSource>();

        // Nothing to do when the setup is already in place, so the scene is not rewritten
        if (source.clip == clip && source.playOnAwake && source.loop) return;

        Undo.RecordObject(source, "Setup Dark Ambiance Music");
        source.clip = clip;
        source.playOnAwake = true;
        source.loop = true;
        source.spatialBlend = 0f;
        EditorUtility.SetDirty(source);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Dark Ambiance music assigned to the Music object.");
    }

    // Apply automatically the first time this script is compiled. The scene may not be
    // loaded yet right after a domain reload, so keep retrying for a while.
    [InitializeOnLoadMethod]
    private static void AutoApplyOnce()
    {
        if (EditorPrefs.GetBool(AutoKey, false)) return;

        double deadline = EditorApplication.timeSinceStartup + RetrySeconds;
        double nextTry = 0.0;

        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (EditorPrefs.GetBool(AutoKey, false) || EditorApplication.timeSinceStartup > deadline)
            {
                EditorApplication.update -= tick;
                return;
            }

            if (EditorApplication.timeSinceStartup < nextTry) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded || scene.path != ScenePath)
            {
                nextTry = EditorApplication.timeSinceStartup + 0.5;
                return;
            }

            EditorApplication.update -= tick;
            Run();
            EditorPrefs.SetBool(AutoKey, true);
        };

        EditorApplication.update += tick;
    }
}
