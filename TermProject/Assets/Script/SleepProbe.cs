using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Diagnostic only (not part of the experiment): puts every building body to sleep like
// WakeOnDemand does, then logs after each of the first physics steps how many bodies are
// still asleep per building type, how many joints are intact and whether the ground sleeps.
// Used to find out why Sleep() holds for some buildings and not for others.
public class SleepProbe : MonoBehaviour
{
    [SerializeField] private int stepsToLog = 30;
    [SerializeField] private bool putToSleep = true;

    private readonly List<Rigidbody> bodies = new List<Rigidbody>();
    private readonly List<string> bodyTypes = new List<string>();
    private Joint[] joints;
    private Rigidbody ground;

    private IEnumerator Start()
    {
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (body.isKinematic)
            {
                ground = body;
                continue;
            }

            bodies.Add(body);
            bodyTypes.Add(body.transform.root.name.Split(' ')[0]);  // "Low7 (3)" -> "Low7"
        }
        joints = FindObjectsByType<Joint>(FindObjectsSortMode.None);

        Log("before Sleep");
        if (putToSleep)
        {
            foreach (Rigidbody body in bodies)
            {
                body.Sleep();
            }
        }
        Log("after Sleep, same frame");

        // WaitForFixedUpdate resumes after the physics step of that fixed update.
        for (int step = 1; step <= stepsToLog; step++)
        {
            yield return new WaitForFixedUpdate();
            Log($"after physics step {step}");
        }
    }

    private void Log(string label)
    {
        var asleep = new SortedDictionary<string, int>();
        var total = new SortedDictionary<string, int>();
        for (int i = 0; i < bodies.Count; i++)
        {
            string type = bodyTypes[i];
            total.TryGetValue(type, out int count);
            total[type] = count + 1;
            asleep.TryGetValue(type, out int sleeping);
            asleep[type] = sleeping + (bodies[i] != null && bodies[i].IsSleeping() ? 1 : 0);
        }

        int intact = 0;
        foreach (Joint joint in joints)
        {
            if (joint != null)
            {
                intact++;
            }
        }

        var line = new StringBuilder($"SleepProbe [{label}] frame {Time.frameCount}: asleep");
        foreach (KeyValuePair<string, int> pair in total)
        {
            line.Append($" {pair.Key} {asleep[pair.Key]}/{pair.Value}");
        }
        line.Append($" | joints {intact}/{joints.Length}");
        line.Append($" | ground asleep {(ground != null && ground.IsSleeping())}");
        Debug.Log(line.ToString());
    }
}
