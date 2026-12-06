using UnityEngine;

// Optimization 3: watches the frame time and, while it stays over budget, trades physics
// quality for frame rate in steps:
//   level 1: fewer solver iterations on every body
//   level 2: at most 2 physics steps per frame
//   level 3: at most 1 physics step per frame
// Levels 2 and 3 stop the catch-up steps that cause the spiral of death; the price is that
// the simulation runs slower than real time while the cap is active. When the frame time
// is well under budget again, it steps back down.
public class PhysicsBudgetGovernor : MonoBehaviour
{
    private const int MaxLevel = 3;

    [SerializeField] private float budgetMs = 33.3f;      // 30 FPS
    [SerializeField] private float recoverRatio = 0.6f;   // step down below 60 % of the budget
    [SerializeField] private float holdTime = 0.5f;       // seconds a state must last
    [SerializeField] private float smoothing = 0.1f;      // weight of the newest frame
    [SerializeField] private int reducedSolverIterations = 2;

    private Rigidbody[] bodies;
    private int baseSolverIterations;
    private float baseMaximumTimestep;
    private float smoothedMs;
    private float overBudgetFor;
    private float underBudgetFor;
    private int level;

    public int Level => level;

    private void Start()
    {
        // Read here, after PhysicsSettingsOverride may have changed them in OnEnable.
        baseSolverIterations = Physics.defaultSolverIterations;
        baseMaximumTimestep = Time.maximumDeltaTime;
        bodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        smoothedMs = 0f;
    }

    private void Update()
    {
        float deltaTime = Time.unscaledDeltaTime;
        smoothedMs += (deltaTime * 1000f - smoothedMs) * smoothing;

        if (smoothedMs > budgetMs)
        {
            overBudgetFor += deltaTime;
            underBudgetFor = 0f;
        }
        else if (smoothedMs < budgetMs * recoverRatio)
        {
            underBudgetFor += deltaTime;
            overBudgetFor = 0f;
        }
        else
        {
            overBudgetFor = 0f;
            underBudgetFor = 0f;
        }

        if (overBudgetFor >= holdTime && level < MaxLevel)
        {
            SetLevel(level + 1);
            overBudgetFor = 0f;
        }
        else if (underBudgetFor >= holdTime && level > 0)
        {
            SetLevel(level - 1);
            underBudgetFor = 0f;
        }
    }

    private void SetLevel(int newLevel)
    {
        level = newLevel;

        int iterations = level >= 1 ? reducedSolverIterations : baseSolverIterations;
        foreach (Rigidbody body in bodies)
        {
            if (body != null)
            {
                body.solverIterations = iterations;
            }
        }

        if (level == 3)
        {
            Time.maximumDeltaTime = Time.fixedDeltaTime;
        }
        else if (level == 2)
        {
            Time.maximumDeltaTime = Time.fixedDeltaTime * 2f;
        }
        else
        {
            Time.maximumDeltaTime = baseMaximumTimestep;
        }
    }
}
