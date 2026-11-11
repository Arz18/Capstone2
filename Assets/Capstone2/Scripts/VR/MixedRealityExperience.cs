using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Capstone2
{
    // Mantiene el mismo rig XR al pasar del laboratorio al entorno real.
    // El mundo virtual se oculta sólo después de iniciar el passthrough real.
    public sealed class MixedRealityExperience : MonoBehaviour
    {
        [Header("Catálogo y rig")]
        public ParticleModelViewer catalogSource;
        public ParticleModelEntry[] catalog;
        public Camera playerCamera;
        public Transform xrOrigin;
        public MixedRealityPassthrough passthrough;

        [Header("Estado del laboratorio")]
        public GameObject[] laboratoryRoots;
        public Behaviour[] locomotionBehaviours;

        [Header("Interfaz AR (fuera de las raíces que se ocultan)")]
        public Transform experienceRoot;
        public EducationalInfoPanel infoPanel;
        public GameObject infoCanvas;
        public Text selectedTitle;
        public Text status;
        public Transform controls;
        [Tooltip("Mensaje del pedestal para avisar si el dispositivo no dispone de passthrough.")]
        public Text entryStatus;

        [Header("Partículas")]
        [Tooltip("Distancia media del volumen de movimiento aleatorio alrededor del usuario.")]
        [Min(0.8f)] public float orbitRadius = 1.45f;
        [Tooltip("Velocidad del desplazamiento aleatorio; 1.25 equivale a un máximo de 5 cm/s.")]
        [Range(0f, 5f)] public float orbitSpeed = 1.25f;
        [Min(0.15f)] public float floatingSize = 0.29f;
        [Min(0.2f)] public float inspectionSize = 0.46f;
        [Range(0f, 12f)] public float floatingSpinSpeed = 4f;
        [Range(2f, 30f)] public float inspectionSpinSpeed = 16f;
        [Min(0.2f)] public float approachDuration = 0.8f;
        [Min(0.65f)] public float inspectionDistance = 0.95f;

        public bool IsActive { get; private set; }
        public MixedRealityParticle SelectedParticle { get; private set; }
        public IReadOnlyList<MixedRealityParticle> Particles => particles;

        private readonly List<MixedRealityParticle> particles = new List<MixedRealityParticle>();
        private readonly Dictionary<GameObject, bool> rootStates = new Dictionary<GameObject, bool>();
        private readonly Dictionary<Behaviour, bool> locomotionStates = new Dictionary<Behaviour, bool>();
        private InputAction exitAction;
        private Vector3 originPosition;
        private Quaternion originRotation;
        private bool savedPose;
        private bool exiting;

        private void OnEnable()
        {
            if (exitAction == null)
            {
                exitAction = new InputAction("Salir de realidad aumentada", InputActionType.Button);
                exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
                exitAction.AddBinding("<Keyboard>/escape");
            }
            exitAction.performed += OnExitPressed;
            exitAction.Enable();
        }

        private void Start()
        {
            if (IsActive) return;
            if (infoCanvas != null) infoCanvas.SetActive(false);
            if (controls != null) controls.gameObject.SetActive(false);
            if (experienceRoot != null && !transform.IsChildOf(experienceRoot)) experienceRoot.gameObject.SetActive(false);
        }

        public void Enter()
        {
            if (IsActive || exiting) return;
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera == null || passthrough == null)
            {
                ReportEntryFailure("No se encontró la cámara XR o el servicio de realidad mixta.");
                return;
            }
            var entries = catalog != null && catalog.Length > 0 ? catalog : catalogSource != null ? catalogSource.catalog : null;
            if (entries == null || !HasValidModel(entries))
            {
                ReportEntryFailure("No hay partículas disponibles para realidad aumentada.");
                return;
            }
            if (!passthrough.TryBegin(playerCamera, out string reason))
            {
                ReportEntryFailure(reason);
                return;
            }

            IsActive = true;
            try { InitializeExperience(entries); }
            catch (System.Exception exception)
            {
                // Una importación incompleta del catálogo no debe dejar al usuario
                // sin laboratorio, controles ni una forma de recuperar la vista.
                Exit();
                ReportEntryFailure("No se pudieron preparar las partículas. Vuelve a intentarlo desde el pedestal.");
                Debug.LogException(exception, this);
            }
        }

        private void InitializeExperience(ParticleModelEntry[] entries)
        {
            if (experienceRoot == null)
            {
                var generated = new GameObject("Partículas en realidad aumentada");
                generated.transform.SetParent(transform, false);
                experienceRoot = generated.transform;
            }
            if (xrOrigin != null)
            {
                originPosition = xrOrigin.position;
                originRotation = xrOrigin.rotation;
                savedPose = true;
            }
            SaveAndHideLaboratory();
            experienceRoot.gameObject.SetActive(true);
            var cameraTransform = playerCamera.transform;
            var forward = HorizontalForward();
            var center = cameraTransform.position + Vector3.down * 0.14f;
            var validEntries = new List<ParticleModelEntry>();
            foreach (var entry in entries) if (entry != null && entry.prefab != null) validEntries.Add(entry);
            for (int i = 0; i < validEntries.Count; i++)
            {
                var particleObject = new GameObject("AR - " + validEntries[i].displayName);
                particleObject.transform.SetParent(experienceRoot, false);
                var particle = particleObject.AddComponent<MixedRealityParticle>();
                particles.Add(particle);
                // Sólo la distribución inicial usa dos alturas; después cada modelo
                // deriva en una dirección, altura y distancia aleatorias.
                int ringCount = validEntries.Count > 12 ? (validEntries.Count + 1) / 2 : validEntries.Count;
                int ringIndex = validEntries.Count > 12 ? i / 2 : i;
                float height = validEntries.Count > 12 ? (i % 2 == 0 ? -0.24f : 0.24f) : Mathf.Sin(i * 2.4f) * 0.12f;
                particle.Initialize(this, validEntries[i], center, forward, 360f * ringIndex / ringCount,
                    height, i * 1.7f);
            }
            if (controls != null) controls.gameObject.SetActive(true);
            if (infoCanvas != null) infoCanvas.SetActive(false);
            if (entryStatus != null) entryStatus.text = "Presiona para ver las particulas a tu alrededor.";
            SetStatus("Apunta a una partícula y selecciónala.\nB: volver al laboratorio.");
            RecenterControls();
        }

        public void SelectParticle(MixedRealityParticle particle)
        {
            if (!IsActive || particle == null || !particles.Contains(particle) || SelectedParticle == particle) return;
            if (SelectedParticle != null) SelectedParticle.ReturnToOrbit();
            SelectedParticle = particle;
            var forward = HorizontalForward();
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var position = playerCamera.transform.position + forward * inspectionDistance + Vector3.down * 0.08f;
            var rotation = Quaternion.LookRotation(forward, Vector3.up);
            particle.Present(position, rotation);
            InteractionAudio.PlayARSelection();
            if (infoPanel != null) infoPanel.ShowModel(particle.Entry);
            if (selectedTitle != null) selectedTitle.text = particle.Entry.displayName;
            if (infoCanvas != null)
            {
                infoCanvas.transform.SetPositionAndRotation(position + right * 0.58f + Vector3.down * 0.08f,
                    Quaternion.LookRotation(forward, Vector3.up));
                infoCanvas.SetActive(true);
            }
            SetStatus("Puedes agarrar la partícula para examinarla.\nCierra el modelo para elegir otro. B: salir de AR.");
            RecenterControls();
        }

        public void CloseModel()
        {
            if (SelectedParticle != null) SelectedParticle.ReturnToOrbit();
            SelectedParticle = null;
            if (infoCanvas != null) infoCanvas.SetActive(false);
            if (IsActive) SetStatus("Apunta a otra partícula y selecciónala.\nB: volver al laboratorio.");
        }

        public void RecenterControls()
        {
            if (!IsActive || controls == null || playerCamera == null) return;
            var forward = HorizontalForward();
            controls.SetPositionAndRotation(playerCamera.transform.position + forward * 1.1f + Vector3.down * 0.49f,
                Quaternion.LookRotation(forward, Vector3.up));
        }

        public void Exit()
        {
            if (!IsActive || exiting) return;
            exiting = true;
            IsActive = false;
            SelectedParticle = null;
            foreach (var particle in particles)
            {
                if (particle == null) continue;
                particle.Shutdown();
                particle.gameObject.SetActive(false);
                Destroy(particle.gameObject);
            }
            particles.Clear();
            if (infoCanvas != null) infoCanvas.SetActive(false);
            if (controls != null) controls.gameObject.SetActive(false);
            if (experienceRoot != null && !transform.IsChildOf(experienceRoot)) experienceRoot.gameObject.SetActive(false);
            if (passthrough != null) passthrough.End();
            foreach (var state in rootStates) if (state.Key != null) state.Key.SetActive(state.Value);
            rootStates.Clear();
            if (xrOrigin != null && savedPose) xrOrigin.SetPositionAndRotation(originPosition, originRotation);
            savedPose = false;
            foreach (var state in locomotionStates) if (state.Key != null) state.Key.enabled = state.Value;
            locomotionStates.Clear();
            SetStatus("");
            exiting = false;
        }

        private void SaveAndHideLaboratory()
        {
            rootStates.Clear();
            locomotionStates.Clear();
            if (locomotionBehaviours != null)
                foreach (var behaviour in locomotionBehaviours)
                {
                    if (behaviour == null || locomotionStates.ContainsKey(behaviour)) continue;
                    locomotionStates.Add(behaviour, behaviour.enabled);
                    behaviour.enabled = false;
                }
            if (laboratoryRoots == null) return;
            foreach (var root in laboratoryRoots)
            {
                if (root == null || rootStates.ContainsKey(root)) continue;
                if (transform.IsChildOf(root.transform) || playerCamera.transform.IsChildOf(root.transform)
                    || (experienceRoot != null && experienceRoot.IsChildOf(root.transform))) continue;
                rootStates.Add(root, root.activeSelf);
                foreach (var interactable in root.GetComponentsInChildren<XRBaseInteractable>())
                    if (interactable.isSelected && interactable.interactionManager != null)
                        interactable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)interactable);
                root.SetActive(false);
            }
        }

        private Vector3 HorizontalForward()
        {
            var forward = Vector3.ProjectOnPlane(playerCamera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = xrOrigin != null ? xrOrigin.forward : Vector3.forward;
            return forward.normalized;
        }

        private static bool HasValidModel(ParticleModelEntry[] entries)
        {
            foreach (var entry in entries) if (entry != null && entry.prefab != null) return true;
            return false;
        }

        private void Update()
        {
            if (!IsActive) return;
            // Recupera los controles tras girar o caminar, sin moverlos mientras se apuntan.
            if (controls != null && playerCamera != null)
            {
                var delta = controls.position - playerCamera.transform.position;
                if (Vector3.Angle(HorizontalForward(), Vector3.ProjectOnPlane(delta, Vector3.up)) > 70f
                    || delta.magnitude > 1.8f) RecenterControls();
            }
            if (passthrough == null || !passthrough.IsRunning) Exit();
        }

        private void OnExitPressed(InputAction.CallbackContext context) { if (IsActive) Exit(); }

        private void OnApplicationPause(bool paused)
        {
            // Al quitarse el visor o suspender la aplicación, cancela los agarres y
            // restituye el laboratorio antes de que OpenXR destruya la sesión.
            // Al volver a ponerse el visor se puede entrar de nuevo desde el pedestal.
            if (paused && IsActive) Exit();
        }

        private void SetStatus(string message) { if (status != null) status.text = message; }
        private void ReportEntryFailure(string reason)
        {
            string message = string.IsNullOrWhiteSpace(reason) ? "No se pudo iniciar el modo de realidad mixta." : reason;
            if (entryStatus != null) entryStatus.text = message;
            Debug.LogWarning("Realidad aumentada: " + message, this);
        }

        private void OnDisable()
        {
            Exit();
            if (exitAction != null)
            {
                exitAction.performed -= OnExitPressed;
                exitAction.Disable();
            }
        }

        private void OnDestroy()
        {
            Exit();
            exitAction?.Dispose();
        }
    }
}
