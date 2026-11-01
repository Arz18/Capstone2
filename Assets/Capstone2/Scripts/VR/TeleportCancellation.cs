using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Capstone2
{
    // Starter Assets defers hiding the ray on cancel. Cancelling its selection first
    // marks SelectExitEventArgs.isCanceled, so the floor cannot interpret Grip as release-to-teleport.
    public sealed class TeleportCancellation : MonoBehaviour
    {
        public XRRayInteractor leftRay;
        public XRRayInteractor rightRay;
        public InputActionReference leftCancel;
        public InputActionReference rightCancel;

        private void OnEnable()
        {
            if (leftCancel != null) leftCancel.action.performed += CancelLeft;
            if (rightCancel != null) rightCancel.action.performed += CancelRight;
        }

        private void OnDisable()
        {
            if (leftCancel != null) leftCancel.action.performed -= CancelLeft;
            if (rightCancel != null) rightCancel.action.performed -= CancelRight;
        }

        private void CancelLeft(InputAction.CallbackContext context) => Cancel(leftRay);
        private void CancelRight(InputAction.CallbackContext context) => Cancel(rightRay);

        private static void Cancel(XRRayInteractor ray)
        {
            if (ray == null || !ray.gameObject.activeInHierarchy) return;
            if (ray.interactionManager != null) ray.interactionManager.CancelInteractorSelection((IXRSelectInteractor)ray);
            ray.gameObject.SetActive(false);
        }
    }
}
