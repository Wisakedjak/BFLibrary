using System.Collections;
using UnityEngine;

namespace BFL.CameraExtensions
{
    [DefaultExecutionOrder(10000)]
    public class CamShake : MonoBehaviour
    {
        [Range(0f, 1f)]
        public float shakeInfluence = 0.5f;
        [Range(0f, 10f)]
        public float rotationInfluence = 0f;

        private float remaining, durationSeconds, intensity;
        private Vector3 basePosition, shakenPosition;
        private Quaternion baseRotation, shakenRotation;
        private bool applied;
        private readonly WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();

        /// <summary>
        /// Will shake the camera with a random value between minIntensity and maxIntensity for duration
        /// </summary>
        /// <param name="minIntensity"></param>
        /// <param name="maxIntensity"></param>
        /// <param name="duration"></param>
        public void Shake(float minIntensity, float maxIntensity, float duration)
        {
            if (remaining > 0f || !isActiveAndEnabled) return;
            durationSeconds = duration * shakeInfluence;
            remaining = durationSeconds;
            intensity = Random.Range(minIntensity, maxIntensity) * shakeInfluence;
        }

        /// <summary>Applies the shake offset after normal camera movement.</summary>
        private void LateUpdate()
        {
            RestorePose();
            if (remaining <= 0f) return;
            float amplitude = intensity * remaining / durationSeconds;
            remaining -= Time.deltaTime;
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
            shakenPosition = basePosition + Random.insideUnitSphere * amplitude;
            shakenRotation = baseRotation * Quaternion.Euler(Random.insideUnitSphere * amplitude * rotationInfluence);
            transform.SetLocalPositionAndRotation(shakenPosition, shakenRotation);
            applied = true;
            StartCoroutine(RestoreAfterRender());
        }

        /// <summary>Restores the camera pose after the shaken frame renders.</summary>
        private IEnumerator RestoreAfterRender()
        {
            yield return endOfFrame;
            RestorePose();
        }

        /// <summary>Removes the last applied shake offset if it still owns the pose.</summary>
        private void RestorePose()
        {
            if (!applied) return;
            if (transform.localPosition == shakenPosition) transform.localPosition = basePosition;
            if (transform.localRotation == shakenRotation) transform.localRotation = baseRotation;
            applied = false;
        }

        /// <summary>Stops shake processing and restores the last camera pose.</summary>
        private void OnDisable()
        {
            StopAllCoroutines();
            RestorePose();
            remaining = 0f;
        }
    }
}
