using UnityEngine;

// Drives the guard model's walk/idle animation from how fast the guard is actually moving
// and plays a footstep sound every time the guard covers one step's worth of ground.
public class GuardAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float walkAnimationSpeed = 1.4f;

    [Header("Footsteps")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float stepDistance = 0.9f;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.55f;
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.08f;

    private const string DefaultFootstepPath = "Audio/GuardFootstep";

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AnimSpeedId = Animator.StringToHash("AnimSpeed");

    private Vector3 lastPosition;
    private AudioSource footstepSource;
    private float distanceSinceStep;
    private int lastClipIndex = -1;

    private void Awake()
    {
        footstepSource = GetComponent<AudioSource>();
        if (footstepSource == null) footstepSource = gameObject.AddComponent<AudioSource>();

        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.spatialBlend = 1f;
        footstepSource.rolloffMode = AudioRolloffMode.Logarithmic;
        footstepSource.minDistance = 2f;
        footstepSource.maxDistance = 22f;

        // Allow the clip to be assigned in the Inspector; otherwise pick it up from Resources
        if (footstepClips == null || footstepClips.Length == 0)
        {
            AudioClip clip = Resources.Load<AudioClip>(DefaultFootstepPath);
            if (clip != null) footstepClips = new[] { clip };
        }
    }

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (animator == null || Time.deltaTime <= 0f) return;

        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        lastPosition = transform.position;

        float speed = delta.magnitude / Time.deltaTime;
        animator.SetFloat(SpeedId, speed);
        animator.SetFloat(AnimSpeedId, Mathf.Clamp(speed / walkAnimationSpeed, 0.5f, 3f));

        UpdateFootsteps(delta.magnitude);
    }

    private void UpdateFootsteps(float distanceMoved)
    {
        if (distanceMoved <= 0f || stepDistance <= 0f) return;

        distanceSinceStep += distanceMoved;
        if (distanceSinceStep < stepDistance) return;

        // Keep the leftover distance so the rhythm stays even at any frame rate
        distanceSinceStep %= stepDistance;
        PlayFootstep();
    }

    private void PlayFootstep()
    {
        if (footstepSource == null || footstepClips == null || footstepClips.Length == 0) return;

        AudioClip clip;
        if (footstepClips.Length == 1)
        {
            clip = footstepClips[0];
        }
        else
        {
            int index = Random.Range(0, footstepClips.Length - 1);
            if (index >= lastClipIndex) index++;
            lastClipIndex = index;
            clip = footstepClips[index];
        }

        if (clip == null) return;

        footstepSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        footstepSource.PlayOneShot(clip, footstepVolume);
    }
}
