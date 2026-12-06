using UnityEngine;

// Optimization 2: after the shake, a piece that has stayed still for a while is made
// kinematic. A kinematic body is no longer simulated, and two frozen pieces create no
// contact pair, so the settled debris pile stops costing physics time. In this scene the
// debris never falls asleep on its own (StructureCounter shows almost every body awake
// after the shake). Freezing waits for the end of the shake: while the ground moves,
// nothing on it is still.
public class DebrisFreezer : MonoBehaviour
{
    [SerializeField] private GroundShaker shaker;
    [SerializeField] private float speedLimit = 0.1f;         // m/s
    [SerializeField] private float angularSpeedLimit = 0.2f;  // rad/s
    [SerializeField] private float stillTime = 1f;            // seconds below both limits
    [SerializeField] private float checkInterval = 0.2f;      // seconds between checks

    private Rigidbody[] bodies;
    private float[] stillFor;
    private float nextCheckTime;
    private int frozenCount;

    public int FrozenCount => frozenCount;

    private void Start()
    {
        if (shaker == null)
        {
            shaker = FindAnyObjectByType<GroundShaker>();
        }

        bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        stillFor = new float[bodies.Length];
    }

    private void FixedUpdate()
    {
        // Checking ~10 000 bodies every step would add its own cost; a few times per
        // second is enough to notice that a piece has settled.
        if (!shaker.HasShaken || Time.time < nextCheckTime)
        {
            return;
        }

        nextCheckTime = Time.time + checkInterval;
        float speedSqr = speedLimit * speedLimit;
        float angularSqr = angularSpeedLimit * angularSpeedLimit;

        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody body = bodies[i];
            if (body == null || body.isKinematic)
            {
                continue;
            }

            bool still = body.linearVelocity.sqrMagnitude < speedSqr
                && body.angularVelocity.sqrMagnitude < angularSqr;
            stillFor[i] = still ? stillFor[i] + checkInterval : 0f;

            if (stillFor[i] >= stillTime)
            {
                body.isKinematic = true;
                frozenCount++;
            }
        }
    }
}
