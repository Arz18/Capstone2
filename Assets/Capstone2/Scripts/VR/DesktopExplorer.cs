using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Capstone2
{
    // Prueba de escritorio. Se desactiva cuando existe un visor XR en ejecución.
    public sealed class DesktopExplorer : MonoBehaviour
    {
        public Transform head;
        public CharacterController body;
        public MicroscopeController microscope;
        public LaboratoryUIManager ui;
        public Behaviour[] xrLocomotion;
        private float pitch;
        private bool xrActive;
        private float nextCheck;
        private readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        public bool DesktopActive => !xrActive;
        private void Update()
        {
            if (Time.unscaledTime >= nextCheck)
            {
                SubsystemManager.GetSubsystems(displays);
                xrActive = displays.Exists(display => display.running);
                nextCheck = Time.unscaledTime + 1f;
                if (xrLocomotion != null) foreach (var item in xrLocomotion) if (item != null) item.enabled = xrActive;
            }
            if (xrActive || head == null) return;
            if (head.parent != null) head.parent.localPosition = new Vector3(0, 1.65f, 0);
            var keyboard = Keyboard.current; var mouse = Mouse.current;
            if (keyboard != null)
            {
                var input = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
                    (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
                var movement = transform.TransformDirection(new Vector3(input.x, 0, input.y).normalized) * (1.8f * Time.deltaTime);
                if (body != null) body.Move(movement + Vector3.down * (2f * Time.deltaTime));
                if (keyboard.eKey.wasPressedThisFrame && microscope != null && Vector3.Distance(head.position, microscope.transform.position) < 3f) microscope.Activate();
                if (keyboard.escapeKey.wasPressedThisFrame && ui != null) ui.Close();
            }
            if (mouse != null && mouse.rightButton.isPressed)
            {
                var delta = mouse.delta.ReadValue() * 0.12f;
                transform.Rotate(0, delta.x, 0);
                pitch = Mathf.Clamp(pitch - delta.y, -65, 65);
                head.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
        }
    }
}
