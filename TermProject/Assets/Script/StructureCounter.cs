using System.Collections.Generic;
using System.Text;
using UnityEngine;
// Counts what the physics engine has to simulate: buildings per type, rigid bodies and joints.
// Totals are taken once at start. Intact joints and awake bodies are sampled a few times per
// second, so the counting itself adds no noticeable cost to the measured frames.
public class StructureCounter : MonoBehaviour
{
    [SerializeField] private string buildingPrefix = "Low";
    [SerializeField] private float sampleInterval = 0.5f; // seconds
    private readonly SortedDictionary<string, int> buildingsByType = new SortedDictionary<string, int>();
    private Rigidbody[] bodies;
    private Joint[] joints;
    private int groundJointCount;
    private int intactJoints;
    private int awakeBodies;
    private float nextSampleTime;
    private string summary;
    public int BodyCount => bodies.Length;
    public int JointCount => joints.Length;
    public int IntactJoints => intactJoints;
    public int AwakeBodies => awakeBodies;
    public string Summary => summary;
    private void Start()
    {
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            if (!root.name.StartsWith(buildingPrefix))
            {
                continue;
            }
            string type = root.name.Split(' ')[0];
            buildingsByType.TryGetValue(type, out int count);
            buildingsByType[type] = count + 1;
        }
        List<Rigidbody> dynamicBodies = new List<Rigidbody>();
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
        {
            if (!body.isKinematic)
            {
                dynamicBodies.Add(body);
            }
        }
        bodies = dynamicBodies.ToArray();
        joints = FindObjectsByType<Joint>(FindObjectsSortMode.None);
        foreach (Joint joint in joints)
        {
            if (joint.connectedBody != null && joint.connectedBody.isKinematic)
            {
                groundJointCount++;
            }
        }
        Sample();
        summary = BuildSummary();
        Debug.Log("StructureCounter: " + summary.Replace("\n", " | "));
    }
    private void Update()
    {
        if (Time.unscaledTime < nextSampleTime)
        {
            return;
        }
        nextSampleTime = Time.unscaledTime + sampleInterval;
        Sample();
    }
    private void Sample()
    {
        intactJoints = 0;
        foreach (Joint joint in joints)
        {
            if (joint != null)
            {
                intactJoints++;
            }
        }
        awakeBodies = 0;
        foreach (Rigidbody body in bodies)
        {
            if (body != null && !body.IsSleeping())
            {
                awakeBodies++;
            }
        }
    }
    private string BuildSummary()
    {
        StringBuilder text = new StringBuilder();
        foreach (KeyValuePair<string, int> pair in buildingsByType)
        {
            text.Append($"{pair.Key}: {pair.Value} ");
        }
        text.Append($"\nBodies: {bodies.Length} Joints: {joints.Length} (ground {groundJointCount})");
        return text.ToString();
    }
    private void OnGUI()
    {
        GUI.Label(new Rect(10, 40, 700, 80),
        $"{summary}\nIntact joints: {intactJoints} Awake bodies: {awakeBodies}");
    }
}