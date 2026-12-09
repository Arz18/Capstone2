using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

namespace Capstone2
{
    // Ajusta el origen una sola vez al iniciar, después de recibir la pose del visor.
    [DisallowMultipleComponent]
    public sealed class XRInitialPlacement : MonoBehaviour
    {
        public XROrigin origin;
        public Transform startingPoint;
        public bool HasPlaced { get; private set; }

        private IEnumerator Start()
        {
            if (origin == null) origin = GetComponent<XROrigin>();
            if (origin == null || origin.Camera == null || startingPoint == null) yield break;
            yield return null;
            yield return null;
            if (!Application.isEditor || XRSettings.isDeviceActive)
            {
                while (!HeadIsTracked()) yield return null;
                yield return null;
            }
            PlaceAtStart();
        }

        private static bool HeadIsTracked()
        {
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
        }

        public bool PlaceAtStart()
        {
            if (origin == null || origin.Camera == null || startingPoint == null) return false;
            float height = Vector3.Dot(origin.Camera.transform.position - origin.transform.position, Vector3.up);
            origin.MatchOriginUpCameraForward(Vector3.up, startingPoint.forward);
            HasPlaced = origin.MoveCameraToWorldLocation(startingPoint.position + Vector3.up * height);
            return HasPlaced;
        }
    }
}
