using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Capstone2.Editor
{
    // Runs the production UI and XRI interactions with simulated Touch controllers.
    // Only physical pose tracking and the native passthrough compositor are simulated.
    [InitializeOnLoad]
    public static class MixedRealityValidation
    {
        private const string Pending = "Capstone2.MixedRealityValidation.Pending";
        public const string ReportPath = ".utmp/mixed-reality-validation.json";
        private static readonly Dictionary<string, bool> checks = new Dictionary<string, bool>();
        private static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private static readonly List<InputDevice> devices = new List<InputDevice>();
        private static XROrigin origin;
        private static MixedRealityExperience experience;
        private static XRInputModalityManager modality;
        private static InputDevice left, right;
        private static int lastFrame;
        private static double deadline;
        private static float observedRotationDegrees, rotationObservationSeconds;
        private static int rotationSamples;

        static MixedRealityValidation() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem("Capstone 2/Probar realidad mixta en Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Detén Play Mode y espera la compilación antes de probar realidad mixta.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre CapstoneVR_ChemistryLab con la cámara AR configurada.");
            if (UnityEngine.Object.FindFirstObjectByType<MixedRealityExperience>() == null)
                throw new InvalidOperationException("Configura la cámara de realidad aumentada antes de probarla.");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                checks.Clear();
                observedRotationDegrees = rotationObservationSeconds = 0f;
                rotationSamples = 0;
                lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 150;
                routines.Push(Exercise());
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
        }

        private static void Tick()
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("La validación de realidad mixta excedió 150 segundos.");
                while (routines.Count > 0)
                {
                    var routine = routines.Peek();
                    if (!routine.MoveNext()) { routines.Pop(); continue; }
                    if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                    return;
                }
                Finish(null);
            }
            catch (Exception exception) { Finish(exception.ToString()); }
        }

        private static IEnumerator Exercise()
        {
            yield return Frames(6);
            origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            experience = UnityEngine.Object.FindFirstObjectByType<MixedRealityExperience>();
            Check("experience_and_xr_camera_wired", experience != null && origin != null
                && experience.playerCamera == origin.Camera && experience.xrOrigin == origin.transform);
            Check("native_passthrough_provider_wired", experience.passthrough != null);
            experience.passthrough.allowEditorSimulation = true;
            foreach (var driver in origin.GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            modality = origin.GetComponent<XRInputModalityManager>();
            modality.enabled = false;
            modality.leftController.SetActive(true);
            modality.rightController.SetActive(true);
            left = AddController(UnityEngine.InputSystem.CommonUsages.LeftHand);
            right = AddController(UnityEngine.InputSystem.CommonUsages.RightHand);
            origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            origin.Camera.transform.localPosition = Vector3.zero;
            origin.Camera.transform.localRotation = Quaternion.identity;
            var enter = FindButton("EnterAR");
            var entry = GameObject.Find("Acceso a realidad aumentada");
            if (entry != null) origin.transform.SetPositionAndRotation(entry.transform.position, entry.transform.rotation);
            else
            {
                var center = Center(enter);
                var cameraPosition = center - enter.transform.forward * 1.4f;
                cameraPosition.y = center.y + 0.35f;
                origin.transform.SetPositionAndRotation(cameraPosition - Vector3.up * 1.65f,
                    Quaternion.LookRotation(Vector3.ProjectOnPlane(center - cameraPosition, Vector3.up)));
            }
            modality.leftController.transform.localPosition = new Vector3(-0.25f, -0.35f, 0.1f);
            modality.rightController.transform.localPosition = new Vector3(0.25f, -0.35f, 0.1f);
            yield return Frames(8);
            var labStates = experience.laboratoryRoots.ToDictionary(item => item, item => item.activeSelf);
            var locomotionStates = experience.locomotionBehaviours.ToDictionary(item => item, item => item.enabled);
            var cameraFlags = origin.Camera.clearFlags;
            var cameraColor = origin.Camera.backgroundColor;
            var cameraHDR = origin.Camera.allowHDR;
            var savedPosition = origin.transform.position;
            var savedRotation = origin.transform.rotation;

            Aim(modality.rightController, Center(enter));
            Canvas.ForceUpdateCanvases();
            yield return Settle(1f);
            CheckUIHit(modality.rightController, enter, "entry_controller_ray_hits_button");
            Check("entry_hover_shows_requested_prompt", UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                .Any(label => label.gameObject.activeInHierarchy
                    && label.text == "Presiona para ver las particulas a tu alrededor."));
            yield return Click(right);
            Check("entry_trigger_starts_mixed_reality", experience.IsActive);
            Check("editor_passthrough_simulation_is_explicit", experience.passthrough.IsRunning && experience.passthrough.IsSimulated);
            Check("laboratory_hidden_in_ar", labStates.Where(pair => pair.Value).All(pair => !pair.Key.activeSelf));
            Check("virtual_locomotion_disabled_in_ar", locomotionStates.Keys.All(item => !item.enabled));
            Check("camera_background_transparent_in_ar", origin.Camera.clearFlags == CameraClearFlags.SolidColor
                && origin.Camera.backgroundColor.a < 0.001f);
            var catalog = experience.catalogSource != null ? experience.catalogSource.catalog : experience.catalog;
            Check("all_existing_particle_models_spawned", experience.Particles.Count == catalog.Count(item => item != null && item.prefab != null)
                && experience.Particles.Count > 1);
            Check("each_particle_has_ray_selection_and_grab", experience.Particles.All(particle => particle.Selector != null && particle.Grab != null));
            var floating = experience.Particles.ToArray();
            var floatPositions = floating.Select(item => item.transform.position).ToArray();
            yield return Settle(0.6f);
            Check("floating_particles_move_slowly", floating.Select((item, i) => Vector3.Distance(item.transform.position, floatPositions[i])).All(distance => distance < 0.2f));
            Check("floating_particles_are_not_grabbed_before_inspection", floating.All(item => !item.IsHeld && !item.IsPresented));

            var first = floating[0];
            yield return Select(first);
            Check("selection_approaches_user", experience.SelectedParticle == first && first.IsPresented
                && Vector3.Distance(first.transform.position, origin.Camera.transform.position) > 0.35f
                && Vector3.Distance(first.transform.position, origin.Camera.transform.position) < 1.6f
                && Vector3.Dot((first.transform.position - origin.Camera.transform.position).normalized, origin.Camera.transform.forward) > 0.65f);
            Check("selected_particle_has_information", experience.infoCanvas.activeInHierarchy
                && experience.infoPanel.content.text.Contains(first.Entry.description));
            Check("selected_particle_can_be_grabbed", first.Grab.enabled);
            var card = experience.infoCanvas.GetComponent<RectTransform>();
            Check("information_card_is_small_beside_particle", card != null
                && card.rect.width * Mathf.Abs(card.lossyScale.x) <= 0.65f
                && card.rect.height * Mathf.Abs(card.lossyScale.y) <= 0.70f
                && Vector3.Distance(card.position, first.transform.position) > 0.45f);
            // Quaternion.Angle can round tiny per-frame rotations to zero at high
            // editor frame rates. Measure signed yaw at intervals so both a full
            // turn and a stalled/reversing rotation are observed reliably.
            var previousForward = Vector3.ProjectOnPlane(first.transform.forward, Vector3.up).normalized;
            float rotationStarted = Time.realtimeSinceStartup;
            float previousSample = rotationStarted;
            float until = rotationStarted + 45f;
            while (Mathf.Abs(observedRotationDegrees) < 360f && Time.realtimeSinceStartup < until)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                if (now - previousSample < 0.125f) continue;
                var forward = Vector3.ProjectOnPlane(first.transform.forward, Vector3.up).normalized;
                observedRotationDegrees += Vector3.SignedAngle(previousForward, forward, Vector3.up);
                previousForward = forward;
                previousSample = now;
                rotationSamples++;
            }
            rotationObservationSeconds = Time.realtimeSinceStartup - rotationStarted;
            Check("selected_particle_rotates_full_360", Mathf.Abs(observedRotationDegrees) >= 359f);

            Aim(modality.rightController, first.transform.position);
            yield return Settle(0.5f);
            Button(right, "gripPressed", 1f);
            yield return Settle(0.35f);
            Check("real_grip_holds_selected_particle", first.IsHeld && first.Grab.isSelected);
            var heldPosition = first.transform.position;
            modality.rightController.transform.position += origin.Camera.transform.right * 0.3f;
            yield return Settle(0.35f);
            Check("held_particle_follows_controller", Vector3.Distance(first.transform.position, heldPosition) > 0.12f);
            Button(right, "gripPressed", 0f);
            yield return Settle(1.5f);
            Check("released_particle_returns_to_front", !first.IsHeld && first.IsPresented
                && Vector3.Distance(first.transform.position, origin.Camera.transform.position) < 1.6f);

            var close = FindButton("CloseARModel");
            yield return ClickUI(modality.rightController, right, close, "close_model_button_reachable");
            yield return Settle(1.5f);
            Check("close_returns_to_floating_choices", experience.SelectedParticle == null && !experience.infoCanvas.activeSelf
                && experience.Particles.All(item => !item.IsPresented && item.Selector.enabled));
            var second = experience.Particles[1];
            yield return Select(second);
            Check("another_floating_particle_can_be_selected", experience.SelectedParticle == second && second.IsPresented);
            Aim(modality.rightController, second.transform.position);
            yield return Settle(0.5f);
            Button(right, "gripPressed", 1f);
            yield return Settle(0.3f);
            Check("second_particle_can_be_held_before_exit", second.IsHeld);
            var exit = FindButton("ExitAR");
            yield return ClickUI(modality.leftController, left, exit, "exit_button_reachable_while_holding");
            Button(right, "gripPressed", 0f);
            yield return Frames(5);
            Check("exit_button_returns_to_laboratory", !experience.IsActive && !experience.passthrough.IsRunning);
            Check("laboratory_active_states_restored", labStates.All(pair => pair.Key.activeSelf == pair.Value));
            Check("locomotion_states_restored", locomotionStates.All(pair => pair.Key.enabled == pair.Value));
            Check("camera_render_state_restored", origin.Camera.clearFlags == cameraFlags
                && origin.Camera.backgroundColor == cameraColor && origin.Camera.allowHDR == cameraHDR);
            Check("laboratory_pose_restored", Vector3.Distance(savedPosition, origin.transform.position) < 0.02f
                && Quaternion.Angle(savedRotation, origin.transform.rotation) < 0.1f);
            Check("exit_releases_and_removes_ar_models", experience.Particles.Count == 0
                && UnityEngine.Object.FindObjectsByType<MixedRealityParticle>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0);
            Check("exit_deactivates_ar_content_root", experience.experienceRoot != null && !experience.experienceRoot.gameObject.activeSelf);
            var arLights = experience.experienceRoot.GetComponentsInChildren<Light>(true);
            Check("exit_deactivates_ar_fill_light", arLights.Length > 0 && arLights.All(light => !light.isActiveAndEnabled));

            experience.Enter();
            yield return Frames(4);
            int count = experience.Particles.Count;
            experience.Enter();
            yield return Frames(4);
            Check("reenter_is_idempotent", experience.IsActive && count == floating.Length && experience.Particles.Count == count);
            experience.Exit();
            yield return Frames(4);
            experience.passthrough.allowEditorSimulation = false;
            experience.Enter();
            yield return Frames(4);
            Check("unsupported_passthrough_does_not_hide_laboratory", !experience.IsActive
                && labStates.All(pair => pair.Key.activeSelf == pair.Value)
                && locomotionStates.All(pair => pair.Key.enabled == pair.Value)
                && origin.Camera.clearFlags == cameraFlags && origin.Camera.backgroundColor == cameraColor);
            Check("unsupported_passthrough_does_not_spawn_particles", experience.Particles.Count == 0);
        }

        private static IEnumerator Select(MixedRealityParticle particle)
        {
            origin.Camera.transform.rotation = Quaternion.LookRotation(particle.transform.position - origin.Camera.transform.position);
            Aim(modality.rightController, particle.transform.position);
            yield return Settle(0.75f);
            Button(right, "gripPressed", 1f);
            yield return Frames(4);
            Button(right, "gripPressed", 0f);
            yield return Settle(1.5f);
            Check("controller_selects_" + particle.Entry.displayName, experience.SelectedParticle == particle);
        }

        private static IEnumerator ClickUI(GameObject hand, InputDevice device, UnityEngine.UI.Button button, string check)
        {
            Aim(hand, Center(button));
            Canvas.ForceUpdateCanvases();
            yield return Settle(0.75f);
            CheckUIHit(hand, button, check);
            yield return Click(device);
        }

        private static void CheckUIHit(GameObject hand, UnityEngine.UI.Button button, string check)
        {
            var near = hand.GetComponentInChildren<NearFarInteractor>();
            Check(check, near != null && near.TryGetCurrentUIRaycastResult(out var hit) && hit.gameObject == button.gameObject);
        }

        private static IEnumerator Click(InputDevice device)
        {
            Button(device, "triggerPressed", 1f);
            yield return Frames(4);
            Button(device, "triggerPressed", 0f);
            yield return Frames(6);
        }

        private static UnityEngine.UI.Button FindButton(string name) =>
            UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(item => item.name == name);
        private static Vector3 Center(UnityEngine.UI.Button button)
        {
            var rect = button.GetComponent<RectTransform>();
            return rect.TransformPoint(rect.rect.center);
        }
        private static void Aim(GameObject hand, Vector3 target)
        {
            hand.transform.rotation = Quaternion.LookRotation(target - hand.transform.position);
            Physics.SyncTransforms();
        }
        private static InputDevice AddController(UnityEngine.InputSystem.Utilities.InternedString hand)
        {
            var device = InputSystem.AddDevice("OculusTouchController");
            devices.Add(device);
            InputSystem.SetDeviceUsage(device, hand);
            Button(device, "isTracked", 1f);
            return device;
        }
        private static void Button(InputDevice device, string control, float value)
        {
            using (StateEvent.From(device, out var inputEvent))
            {
                ((ButtonControl)device[control]).WriteValueIntoEvent(value, inputEvent);
                InputSystem.QueueEvent(inputEvent);
            }
        }
        private static IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }
        private static IEnumerator Settle(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }
        private static void Check(string name, bool passed)
        {
            checks[name] = passed;
            if (!passed) throw new InvalidOperationException("Failed: " + name);
        }
        private static void Finish(string error)
        {
            Directory.CreateDirectory(".utmp");
            File.WriteAllText(ReportPath, Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                utc = DateTime.UtcNow.ToString("o"),
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                passed = checks.Count(pair => pair.Value), checks, error,
                observedRotationDegrees, rotationObservationSeconds, rotationSamples,
                input = "Simulated Oculus Touch controllers through production UI and XRI actions",
                passthrough = "Explicit Editor simulation; native room passthrough requires physical Quest validation",
                physicalQuestTest = false
            }, Newtonsoft.Json.Formatting.Indented));
            Debug.Log("CAPSTONE MIXED REALITY VALIDATION: " + (error == null ? "PASS" : error) + " (" + ReportPath + ")");
            Cleanup();
            EditorApplication.isPlaying = false;
        }
        private static void Cleanup()
        {
            EditorApplication.update -= Tick;
            routines.Clear();
            if (experience != null && experience.IsActive) experience.Exit();
            foreach (var device in devices) if (device.added) InputSystem.RemoveDevice(device);
            devices.Clear();
        }
    }
}
