using UnityEngine;

// Optimization 1: every building starts asleep, so standing buildings cost almost nothing
// until the earthquake begins. PhysX skips sleeping bodies. In this scene the bodies never
// fall asleep on their own at rest (StructureCounter shows all of them awake), so they are
// put to sleep at start and woken together when the shake starts.
// A newly loaded kinematic ground counts as awake for its first physics steps and wakes every
// building jointed to it (measured with SleepProbe: all bodies asleep after Sleep(), all awake
// after the first step, ground asleep from step 3). So the bodies are put to sleep again
// before each step until the ground itself is asleep; no joint breaks in those steps.
public class WakeOnDemand : MonoBehaviour
{
    [SerializeField] private GroundShaker shaker;

    private Rigidbody[] bodies;
    private Rigidbody ground;
    private bool settled;
    private bool woken;

    private void Start()
    {
        if (shaker == null)
        {
            shaker = FindAnyObjectByType<GroundShaker>();
        }

        ground = shaker.GetComponent<Rigidbody>();
        bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        SleepAll();
    }

    // FixedUpdate runs before the physics step of the same fixed update.
    private void FixedUpdate()
    {
        if (!settled)
        {
            SleepAll();
            settled = ground.IsSleeping();
        }

        if (woken || !shaker.IsShaking)
        {
            return;
        }

        woken = true;
        foreach (Rigidbody body in bodies)
        {
            if (body != null && !body.isKinematic)
            {
                body.WakeUp();
            }
        }
    }

    private void SleepAll()
    {
        foreach (Rigidbody body in bodies)
        {
            if (body != null && !body.isKinematic)
            {
                body.Sleep();
            }
        }
    }
}
