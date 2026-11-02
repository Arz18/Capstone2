using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Capstone2
{
    // Al soltar la partícula, vuelve suavemente a su posición sobre el pedestal.
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class ParticleGrabReturn : MonoBehaviour
    {
        public MagnificationChamber chamber;
        public float returnDuration = 0.7f;

        private XRGrabInteractable grab;
        private Coroutine returning;

        private void Awake() => grab = GetComponent<XRGrabInteractable>();

        private void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        private void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
            if (chamber != null) chamber.SetHeld(false);
        }

        private void OnGrabbed(SelectEnterEventArgs args)
        {
            if (returning != null) { StopCoroutine(returning); returning = null; }
            if (chamber != null) chamber.SetHeld(true);
        }

        private void OnReleased(SelectExitEventArgs args)
        {
            if (grab.isSelected) return; // todavía la sostiene la otra mano
            returning = StartCoroutine(ReturnHome());
        }

        private IEnumerator ReturnHome()
        {
            // Esperar a que XRI devuelva el objeto a su padre original (el pedestal giratorio).
            yield return null;
            var fromPos = transform.localPosition;
            var fromRot = transform.localRotation;
            float t = 0f;
            while (t < returnDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / returnDuration));
                transform.localPosition = Vector3.Lerp(fromPos, Vector3.zero, k);
                transform.localRotation = Quaternion.Slerp(fromRot, Quaternion.identity, k);
                yield return null;
            }
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            if (chamber != null) chamber.SetHeld(false);
            returning = null;
        }
    }
}
