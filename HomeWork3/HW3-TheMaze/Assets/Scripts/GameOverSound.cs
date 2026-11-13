using UnityEngine;

// Plays a one-shot sound when the round ends and stops the background music.
// It creates itself at startup and survives scene reloads, so nothing has to be placed in the scene.
public class GameOverSound : MonoBehaviour
{
    private const string LoseClipPath = "Audio/GameOver";
    private const string WinClipPath = "Audio/Victory";
    private const float Volume = 0.8f;

    private AudioSource source;
    private AudioClip loseClip;
    private AudioClip winClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject host = new GameObject(nameof(GameOverSound));
        DontDestroyOnLoad(host);
        host.AddComponent<GameOverSound>();
    }

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        loseClip = Resources.Load<AudioClip>(LoseClipPath);
        winClip = Resources.Load<AudioClip>(WinClipPath);
        GameManager.GameEnded += OnGameEnded;
    }

    private void OnDestroy()
    {
        GameManager.GameEnded -= OnGameEnded;
    }

    private void OnGameEnded(bool won)
    {
        AudioClip clip = won ? winClip : loseClip;
        if (clip == null) return;

        // Silence the music so the end sound is heard clearly; reloading the scene restarts it
        MusicToggle music = FindAnyObjectByType<MusicToggle>();
        if (music != null) music.GetComponent<AudioSource>().Stop();

        source.PlayOneShot(clip, Volume);
    }

    private void Update()
    {
        // A new round started (Play Again reloads the scene), so cut the end sound
        if (source.isPlaying && Time.timeScale > 0f) source.Stop();
    }
}
