using System.Collections;
using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Flame vent that periodically erupts and blocks the corridor. Uses the
    /// same warning / active pattern as the spike trap.
    /// </summary>
    public class FlameTrap : MonoBehaviour
    {
        [Header("Flames")]
        [SerializeField] private Transform[] flames;

        [Header("Timing")]
        [SerializeField] private float idleTime = 2f;
        [SerializeField] private float warningTime = 0.5f;
        [SerializeField] private float activeTime = 1.6f;
        [SerializeField] private float growTime = 0.2f;
        [SerializeField] private float shrinkTime = 0.25f;

        [Header("Feedback")]
        [SerializeField] private Light flameLight;
        [SerializeField] private float activeLightIntensity = 3.5f;

        private Vector3[] flameBaseScales;
        private bool dangerous;

        private void Awake()
        {
            if (flames == null)
            {
                return;
            }

            flameBaseScales = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] != null)
                {
                    flameBaseScales[i] = flames[i].localScale;
                    flames[i].localScale = new Vector3(flameBaseScales[i].x, 0.01f, flameBaseScales[i].z);
                }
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
                GameManager.Instance.KillPlayer("a flame vent");
            }
        }

        private IEnumerator TrapCycle()
        {
            while (true)
            {
                dangerous = false;
                SetFlameScale(0f);
                SetLight(0f);

                yield return new WaitForSeconds(idleTime);
                yield return WarningRoutine();

                dangerous = true;
                yield return AnimateFlames(0f, 1f, growTime);

                float elapsed = 0f;
                while (elapsed < activeTime)
                {
                    elapsed += Time.deltaTime;
                    FlickerFlames(elapsed);
                    yield return null;
                }

                dangerous = false;
                yield return AnimateFlames(1f, 0f, shrinkTime);
                SetLight(0f);
            }
        }

        private IEnumerator WarningRoutine()
        {
            float elapsed = 0f;
            while (elapsed < warningTime)
            {
                elapsed += Time.deltaTime;
                if (flameLight != null)
                {
                    flameLight.intensity = Mathf.PingPong(elapsed * 10f, 1f) * activeLightIntensity * 0.4f;
                }

                yield return null;
            }
        }

        private IEnumerator AnimateFlames(float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetFlameScale(Mathf.Lerp(from, to, t));
                if (flameLight != null)
                {
                    flameLight.intensity = Mathf.Lerp(flameLight.intensity, activeLightIntensity * Mathf.Lerp(from, to, t), 0.4f);
                }

                yield return null;
            }

            SetFlameScale(to);
        }

        private void FlickerFlames(float elapsed)
        {
            if (flames == null)
            {
                return;
            }

            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null)
                {
                    continue;
                }

                float flicker = 0.85f + Mathf.PerlinNoise(elapsed * 6f + i * 3.1f, i * 1.7f) * 0.3f;
                Vector3 baseScale = flameBaseScales[i];
                flames[i].localScale = new Vector3(baseScale.x * flicker, baseScale.y * flicker, baseScale.z * flicker);
            }

            if (flameLight != null)
            {
                flameLight.intensity = activeLightIntensity * (0.85f + Mathf.PerlinNoise(elapsed * 9f, 2.3f) * 0.3f);
            }
        }

        private void SetFlameScale(float factor)
        {
            if (flames == null)
            {
                return;
            }

            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null)
                {
                    continue;
                }

                Vector3 baseScale = flameBaseScales[i];
                float horizontal = Mathf.Max(0.01f, factor);
                flames[i].localScale = new Vector3(baseScale.x * horizontal,
                    Mathf.Max(0.01f, baseScale.y * factor), baseScale.z * horizontal);
            }
        }

        private void SetLight(float intensity)
        {
            if (flameLight != null)
            {
                flameLight.intensity = intensity;
            }
        }
    }
}
