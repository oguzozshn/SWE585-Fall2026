using UnityEngine;

// Drives the character model's Animator from the player's movement and actions
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody body;
    [SerializeField] private float walkAnimationSpeed = 1.4f;
    [SerializeField] private float pushCheckDistance = 1.2f;

    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int AnimSpeedId = Animator.StringToHash("AnimSpeed");
    private static readonly int PushingId = Animator.StringToHash("Pushing");
    private static readonly int KickId = Animator.StringToHash("Kick");

    private void Update()
    {
        if (animator == null || body == null) return;

        Vector3 velocity = body.linearVelocity;
        velocity.y = 0f;
        float speed = velocity.magnitude;

        animator.SetFloat(SpeedId, speed);
        // Speed up the walk cycle so the feet roughly match the movement speed
        animator.SetFloat(AnimSpeedId, Mathf.Clamp(speed / walkAnimationSpeed, 0.5f, 3f));
        animator.SetBool(PushingId, speed > 0.1f && IsKeyInFront());
    }

    public void PlayKick()
    {
        if (animator != null) animator.SetTrigger(KickId);
    }

    private bool IsKeyInFront()
    {
        Vector3 origin = body.position + Vector3.down * 0.5f;
        return Physics.Raycast(origin, transform.forward, out RaycastHit hit, pushCheckDistance, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.CompareTag("Key");
    }
}
