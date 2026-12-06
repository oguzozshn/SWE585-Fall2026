using UnityEngine;

// Optimization 0: cheaper physics settings, applied at runtime so the same build can run
// with and without them. OptimizationSwitchboard puts the project values back before every
// scene, so this component does not need to undo its changes.
public class PhysicsSettingsOverride : MonoBehaviour
{
    [SerializeField] private float fixedTimestep = 0.03f;          // project: 0.02
    [SerializeField] private float maximumAllowedTimestep = 0.1f;  // project: 0.333
    [SerializeField] private int solverIterations = 4;             // project: 6
    [SerializeField] private float sleepThreshold = 0.05f;         // project: 0.005

    private void OnEnable()
    {
        Time.fixedDeltaTime = fixedTimestep;
        Time.maximumDeltaTime = maximumAllowedTimestep;
        Physics.defaultSolverIterations = solverIterations;
        Physics.sleepThreshold = sleepThreshold;

        // Bodies copy the defaults when they are created, so the ones already in the
        // scene are changed one by one.
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            body.solverIterations = solverIterations;
            body.sleepThreshold = sleepThreshold;
        }
    }
}
