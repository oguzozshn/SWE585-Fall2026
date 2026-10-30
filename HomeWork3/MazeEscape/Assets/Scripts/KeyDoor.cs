using System.Collections;
using UnityEngine;

namespace MazeEscape
{
    /// <summary>
    /// Door that swings open when the physics key collides with it. Uses
    /// OnCollisionEnter as required by the assignment and ends the round.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class KeyDoor : MonoBehaviour
    {
        [SerializeField] private Transform hinge;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float openDuration = 1.2f;
        [SerializeField] private Light doorLight;
        [SerializeField] private Color lockedColor = new Color(1f, 0.25f, 0.2f);
        [SerializeField] private Color unlockedColor = new Color(0.3f, 1f, 0.45f);

        private bool opened;

        private void Start()
        {
            if (doorLight != null)
            {
                doorLight.color = lockedColor;
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (opened)
            {
                return;
            }

            if (collision.collider.GetComponentInParent<KeyObject>() == null)
            {
                return;
            }

            opened = true;
            if (doorLight != null)
            {
                doorLight.color = unlockedColor;
            }

            StartCoroutine(OpenRoutine());
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Win();
            }
        }

        private IEnumerator OpenRoutine()
        {
            if (hinge == null)
            {
                yield break;
            }

            Quaternion startRotation = hinge.localRotation;
            Quaternion endRotation = startRotation * Quaternion.Euler(0f, -openAngle, 0f);
            float elapsed = 0f;

            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / openDuration);
                hinge.localRotation = Quaternion.Slerp(startRotation, endRotation, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            hinge.localRotation = endRotation;
        }
    }
}
