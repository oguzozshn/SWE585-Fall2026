using UnityEngine;

public class ForceApplier : MonoBehaviour
{
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Vector3 force = new Vector3(2f, 0f, 0f);

    private void FixedUpdate()
    {
        rb.AddForce(force);
    }
}