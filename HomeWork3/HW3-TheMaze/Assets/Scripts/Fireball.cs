using UnityEngine;

// A single fireball thrown by the wall brazier trap.
// Flies straight ahead, kills the player on contact and bursts on anything solid.
[RequireComponent(typeof(Rigidbody))]
public class Fireball : MonoBehaviour
{
    [SerializeField] private float speed = 6.5f;
    [SerializeField] private float lifeTime = 2.2f;
    [SerializeField] private string deathMessage = "You were burned alive!";
    [SerializeField] private GameObject impactPrefab;

    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        body.useGravity = false;
        body.linearVelocity = transform.forward * speed;
        Destroy(gameObject, lifeTime);
    }

    private void FixedUpdate()
    {
        // Keep a constant speed even if something nudges the ball
        body.linearVelocity = transform.forward * speed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Player") && GameManager.Instance != null)
        {
            GameManager.Instance.Lose(deathMessage);
        }

        if (impactPrefab != null)
        {
            Instantiate(impactPrefab, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
