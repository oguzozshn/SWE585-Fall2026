using System;
using System.Globalization;
using System.Text;
using UnityEngine;

// One level of the parameter sweep (one factor at a time). Every field changes one physics or
// scene parameter; 0 keeps the project value, so a condition names only the parameter it varies.
// OptimizationSwitchboard applies it after it has put the project values back, so a value never
// leaks into the next condition.
[Serializable]
public class ParameterOverrides
{
    public float fixedTimestep;           // s, project 0.02
    public float maximumAllowedTimestep;  // s, project 0.333
    public int solverIterations;          // project 6
    public float sleepThreshold;          // project 0.005
    public float breakForceScale;         // multiplies the break force and torque of every joint
    public float shakeAmplitude;          // m, scene 0.5

    public bool IsEmpty =>
        fixedTimestep <= 0f && maximumAllowedTimestep <= 0f && solverIterations <= 0 &&
        sleepThreshold <= 0f && breakForceScale <= 0f && shakeAmplitude <= 0f;

    public void Apply()
    {
        if (fixedTimestep > 0f)
        {
            Time.fixedDeltaTime = fixedTimestep;
        }
        if (maximumAllowedTimestep > 0f)
        {
            Time.maximumDeltaTime = maximumAllowedTimestep;
        }
        if (solverIterations > 0)
        {
            Physics.defaultSolverIterations = solverIterations;
        }
        if (sleepThreshold > 0f)
        {
            Physics.sleepThreshold = sleepThreshold;
        }

        // Bodies copy the solver and sleep defaults when they are created, so the ones already
        // in the scene are changed one by one.
        if (solverIterations > 0 || sleepThreshold > 0f)
        {
            foreach (Rigidbody body in UnityEngine.Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (solverIterations > 0)
                {
                    body.solverIterations = solverIterations;
                }
                if (sleepThreshold > 0f)
                {
                    body.sleepThreshold = sleepThreshold;
                }
            }
        }

        // Joints are loaded with the scene, so scaling them here does not carry over to the
        // next run. Unbreakable joints (infinite break force) stay unbreakable.
        if (breakForceScale > 0f)
        {
            foreach (Joint joint in UnityEngine.Object.FindObjectsByType<Joint>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!float.IsInfinity(joint.breakForce))
                {
                    joint.breakForce *= breakForceScale;
                }
                if (!float.IsInfinity(joint.breakTorque))
                {
                    joint.breakTorque *= breakForceScale;
                }
            }
        }

        if (shakeAmplitude > 0f)
        {
            GroundShaker shaker = UnityEngine.Object.FindAnyObjectByType<GroundShaker>();
            if (shaker != null)
            {
                shaker.Amplitude = shakeAmplitude;
            }
        }
    }

    // Short text for the player log, e.g. "solverIterations=2".
    public override string ToString()
    {
        var text = new StringBuilder();
        Append(text, "fixedTimestep", fixedTimestep);
        Append(text, "maximumAllowedTimestep", maximumAllowedTimestep);
        Append(text, "solverIterations", solverIterations);
        Append(text, "sleepThreshold", sleepThreshold);
        Append(text, "breakForceScale", breakForceScale);
        Append(text, "shakeAmplitude", shakeAmplitude);
        return text.Length > 0 ? text.ToString() : "project values";
    }

    private static void Append(StringBuilder text, string name, float value)
    {
        if (value <= 0f)
        {
            return;
        }
        if (text.Length > 0)
        {
            text.Append(", ");
        }
        text.Append(name).Append('=').Append(value.ToString(CultureInfo.InvariantCulture));
    }
}
