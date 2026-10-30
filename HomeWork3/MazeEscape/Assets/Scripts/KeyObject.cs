using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Marker for the physics driven golden key, plus a pulsing glow so the
    /// player can spot it inside the maze. Press R to return the key to its
    /// starting chamber if it gets wedged into a corner.
    /// </summary>
    public class KeyObject : MonoBehaviour
    {
        [SerializeField] private Light glowLight;
        [SerializeField] private float minIntensity = 0.7f;
        [SerializeField] private float maxIntensity = 1.8f;
        [SerializeField] private float pulseSpeed = 1.6f;
        [SerializeField] private KeyCode resetKey = KeyCode.R;

        private Rigidbody body;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
        }

        private void Update()
        {
            if (glowLight != null)
            {
                float pulse = Mathf.PingPong(Time.time * pulseSpeed, 1f);
                glowLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, pulse);
            }

            bool roundActive = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            if (roundActive && Input.GetKeyDown(resetKey))
            {
                ResetToSpawn();
            }
        }

        private void ResetToSpawn()
        {
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = spawnPosition;
                body.rotation = spawnRotation;
            }
            else
            {
                transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            }
        }
    }
}

