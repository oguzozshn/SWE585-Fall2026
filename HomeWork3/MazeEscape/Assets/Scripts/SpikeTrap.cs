using System.Collections;
using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Spike trap that periodically rises and sinks. The kill trigger stays
    /// enabled, but only kills while the spikes are up.
    /// </summary>
    public class SpikeTrap : MonoBehaviour
    {
        [Header("Spikes")]
        [SerializeField] private Transform spikeRoot;
        [SerializeField] private float hiddenOffset = -1.55f;
        [SerializeField] private float exposedOffset = 0f;

        [Header("Timing")]
        [SerializeField] private float hiddenTime = 1.6f;
        [SerializeField] private float warningTime = 0.55f;
        [SerializeField] private float riseTime = 0.35f;
        [SerializeField] private float exposedTime = 1.5f;
        [SerializeField] private float sinkTime = 0.4f;

        [Header("Feedback")]
        [SerializeField] private Light warningLight;
        [SerializeField] private float idleLightIntensity = 0.3f;
        [SerializeField] private float dangerLightIntensity = 2.2f;

        private Vector3 spikeBasePosition;
        private bool dangerous;

        private void Awake()
        {
            if (spikeRoot != null)
            {
                spikeBasePosition = spikeRoot.localPosition;
            }
        }

        private void Start()
        {
            StartCoroutine(TrapCycle());
        }

        private void OnTriggerStay(Collider other)
        {
            if (!dangerous || GameManager.Instance == null)
            {
                return;
            }

            if (other.CompareTag("Player"))
            {
                GameManager.Instance.KillPlayer("a spike trap");
            }
        }

        private IEnumerator TrapCycle()
        {
            while (true)
            {
                dangerous = false;
                SetSpikeHeight(hiddenOffset);
                SetLight(idleLightIntensity);

                yield return new WaitForSeconds(hiddenTime);
                yield return WarningRoutine();

                dangerous = true;
                yield return MoveSpikes(exposedOffset, riseTime);

                float elapsed = 0f;
                while (elapsed < exposedTime)
                {
                    elapsed += Time.deltaTime;
                    if (warningLight != null)
                    {
                        warningLight.intensity = dangerLightIntensity * (0.8f + Mathf.PingPong(elapsed * 8f, 0.4f));
                    }

                    yield return null;
                }

                dangerous = false;
                SetLight(idleLightIntensity);
                yield return MoveSpikes(hiddenOffset, sinkTime);
            }
        }

        private IEnumerator WarningRoutine()
        {
            float elapsed = 0f;
            while (elapsed < warningTime)
            {
                elapsed += Time.deltaTime;
                if (warningLight != null)
                {
                    warningLight.intensity = Mathf.PingPong(elapsed * 12f, 1f) * dangerLightIntensity;
                }

                yield return null;
            }
        }

        private IEnumerator MoveSpikes(float targetOffset, float duration)
        {
            if (spikeRoot == null)
            {
                yield break;
            }

            Vector3 start = spikeRoot.localPosition;
            Vector3 target = spikeBasePosition + Vector3.up * targetOffset;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                spikeRoot.localPosition = Vector3.Lerp(start, target, t);
                yield return null;
            }

            spikeRoot.localPosition = target;
        }

        private void SetSpikeHeight(float offset)
        {
            if (spikeRoot != null)
            {
                spikeRoot.localPosition = spikeBasePosition + Vector3.up * offset;
            }
        }

        private void SetLight(float intensity)
        {
            if (warningLight != null)
            {
                warningLight.intensity = intensity;
            }
        }
    }
}
