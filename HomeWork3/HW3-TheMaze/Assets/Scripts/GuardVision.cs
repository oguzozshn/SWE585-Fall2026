using UnityEngine;

// Kills the player only when the guard has a clear line of sight (no wall in between)
public class GuardVision : MonoBehaviour
{
    [SerializeField] private float eyeHeight = 0.6f;
    [SerializeField] private string deathMessage = "A guard spotted you!";

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Vector3 eyes = transform.position + Vector3.up * eyeHeight;
        Vector3 target = other.bounds.center;

        // The first solid thing between the eyes and the player must be the player itself
        if (Physics.Linecast(eyes, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider == other)
        {
            GameManager.Instance.Lose(deathMessage);
        }
    }
}
