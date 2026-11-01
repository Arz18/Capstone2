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
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Capstone2.Editor
{
    // Exercises the actual Input System -> ControllerInputActionManager -> XRRayInteractor
    // -> TeleportationArea -> TeleportationProvider -> XRBodyTransformer pipeline.
    // No direct calls to QueueTeleportRequest or synthetic select events are used.
    [InitializeOnLoad]
    public static class TeleportPlayModeValidation
    {
        private const string Pending = "Capstone2.TeleportValidation.Pending";
        public const string ReportPath = ".utmp/TeleportValidation.json";
        private static readonly Dictionary<string, bool> checks = new Dictionary<string, bool>();
        private static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private static readonly List<InputDevice> devices = new List<InputDevice>();
        private static XROrigin origin;
        private static TeleportationArea area;
        private static int requests, lastFrame;
        private static double deadline;
        private static Vector3 lastDestination;

        static TeleportPlayModeValidation()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        [MenuItem("Capstone 2/Probar controles y locomoción en Play Mode")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Detén Play Mode y espera la compilación antes de iniciar la prueba.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != PrototypeBuilder.ScenePath
                && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre una escena CapstoneVR.");
            SessionState.SetBool(Pending, true);
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                checks.Clear(); requests = 0; lastFrame = -1;
                deadline = EditorApplication.timeSinceStartup + 90;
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
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Teleport validation exceeded 90 seconds.");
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

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator SettlePose(float seconds)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private static void Check(string name, bool passed)
        {
            checks[name] = passed;
            if (!passed) throw new InvalidOperationException("Failed: " + name);
        }

        private static IEnumerator Exercise()
        {
            yield return Frames(5);
            origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            bool chemistry = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == ChemistrySceneBuilder.ScenePath;
            var testStart = chemistry ? new Vector3(0.5f, 0.24f, -8f) : new Vector3(-2, 0.08f, 2.7f);
            area = UnityEngine.Object.FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None).First(item =>
                item.colliders.Count > 0 && item.colliders[0].bounds.min.x <= testStart.x && item.colliders[0].bounds.max.x >= testStart.x
                && item.colliders[0].bounds.min.z <= testStart.z && item.colliders[0].bounds.max.z >= testStart.z);
            area.teleporting.AddListener(OnTeleport);
            // Only the simulated session bypasses headset pose/tracking availability.
            // All joystick actions, interaction selection and locomotion remain the production components.
            foreach (var driver in origin.GetComponentsInChildren<TrackedPoseDriver>(true)) driver.enabled = false;
            var modality = origin.GetComponent<XRInputModalityManager>();
            modality.enabled = false;
            modality.leftController.SetActive(true);
            modality.rightController.SetActive(true);
            var left = AddController(CommonUsages.LeftHand);
            var right = AddController(CommonUsages.RightHand);
            origin.transform.SetPositionAndRotation(new Vector3(testStart.x, area.colliders[0].bounds.max.y + 0.01f, testStart.z), Quaternion.identity);
            origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            origin.Camera.transform.localPosition = new Vector3(0.18f, 0, 0.11f);
            yield return Frames(10);

            modality.leftController.transform.localPosition = new Vector3(-0.25f, -0.35f, 0.1f);
            modality.rightController.transform.localPosition = new Vector3(0.25f, -0.35f, 0.1f);
            origin.Camera.transform.localRotation = Quaternion.identity;
            var start = Ground();
            Stick(left, Vector2.up);
            yield return Frames(10);
            Check("left_stick_walks_forward", Ground().z > start.z + 0.1f);
            Check("left_walking_does_not_teleport", requests == 0 && ActiveTeleportRay() == null);
            Stick(left, Vector2.zero);
            yield return Frames(4);
            var stopped = Ground();
            yield return Frames(6);
            Check("walking_stops_on_release", DistanceXZ(stopped, Ground()) < 0.01f);
            Stick(left, Vector2.right);
            yield return Frames(8);
            Check("left_stick_strafes", Ground().x > stopped.x + 0.1f);
            Stick(left, Vector2.zero);
            yield return Frames(4);

            origin.transform.position = new Vector3(testStart.x, area.colliders[0].bounds.max.y + 0.01f, testStart.z);
            origin.Camera.transform.rotation = Quaternion.LookRotation(Vector3.back);
            Physics.SyncTransforms();
            yield return Frames(4);
            var cameraRotation = origin.Camera.transform.rotation;
            var rightRay = modality.rightController.GetComponentsInChildren<XRRayInteractor>(true)
                .First(ray => ray.name == "Teleport Interactor");
            var line = rightRay.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>();
            Check("teleport_ray_origin_is_controller", rightRay.rayOriginTransform == rightRay.transform
                && rightRay.transform.IsChildOf(modality.rightController.transform));
            Check("teleport_line_follows_controller", !line.overrideInteractorLineOrigin && line.lineOriginTransform == null);
            start = Ground();
            AimHand(modality.rightController.transform, new Vector3(chemistry ? 1f : -2.8f, area.colliders[0].bounds.max.y, chemistry ? -6.7f : 3.9f));
            Stick(right, Vector2.up);
            yield return Frames(8);
            var ray = ActiveTeleportRay();
            RaycastHit hit;
            Check("right_controller_hits_real_floor", ray != null && ray.TryGetCurrent3DRaycastHit(out hit)
                && hit.collider == area.colliders[0]);
            ray.TryGetCurrent3DRaycastHit(out hit);
            var firstDestination = hit.point;
            Check("right_stick_does_not_walk_or_teleport_while_held", DistanceXZ(start, Ground()) < 0.01f);
            Check("floor_selected_by_right_joystick", area.isSelected);
            AimHand(modality.rightController.transform, new Vector3(chemistry ? 2f : -1.1f, area.colliders[0].bounds.max.y, chemistry ? -6.6f : 4f));
            yield return Frames(8);
            Check("controller_aim_updates_destination", ray.TryGetCurrent3DRaycastHit(out hit)
                && hit.collider == area.colliders[0] && DistanceXZ(firstDestination, hit.point) > 0.3f);
            var target = hit.point;
            Check("head_can_face_elsewhere", Quaternion.Angle(cameraRotation, origin.Camera.transform.rotation) < 0.01f
                && Vector3.Dot(origin.Camera.transform.forward, ray.rayOriginTransform.forward) < 0f);
            Stick(right, Vector2.zero);
            yield return Frames(12);
            Check("one_teleport_on_right_release", requests == 1);
            Check("latest_controller_destination", DistanceXZ(lastDestination, target) < 0.01f);
            Check("body_actually_moved", DistanceXZ(start, Ground()) > 0.4f);
            Check("body_arrived_under_head", DistanceXZ(Ground(), target) < 0.025f);
            Check("teleport_ray_hidden_after_release", !ray.gameObject.activeInHierarchy);

            var unchanged = Ground();
            int countBefore = requests;
            var positionBeforeInvalid = origin.transform.position;
            if (chemistry)
            {
                origin.transform.position = new Vector3(17.4f, positionBeforeInvalid.y, -8f);
                Physics.SyncTransforms();
                yield return Frames(4);
                unchanged = Ground();
            }
            AimHand(modality.rightController.transform, chemistry ? new Vector3(20, 1.5f, -8f)
                : modality.rightController.transform.position + new Vector3(30, 60, 0));
            Stick(right, Vector2.up);
            yield return Frames(8);
            Check("invalid_aim_has_no_floor_selection", !area.isSelected);
            Stick(right, Vector2.zero);
            yield return Frames(8);
            Check("invalid_aim_does_not_teleport", requests == countBefore && DistanceXZ(unchanged, Ground()) < 0.01f);
            if (chemistry)
            {
                origin.transform.position = positionBeforeInvalid;
                Physics.SyncTransforms();
                yield return Frames(4);
                unchanged = Ground();
            }

            AimHand(modality.rightController.transform, new Vector3(chemistry ? 0.5f : -2.8f, area.colliders[0].bounds.max.y, chemistry ? -7.5f : 3.4f));
            Stick(right, Vector2.up);
            yield return Frames(6);
            Check("cancel_test_has_valid_selection", area.isSelected);
            Button(right, "gripPressed", 1f);
            yield return Frames(4);
            Stick(right, Vector2.zero);
            yield return Frames(8);
            Check("grip_cancel_does_not_teleport", requests == countBefore && DistanceXZ(unchanged, Ground()) < 0.01f);
            Button(right, "gripPressed", 0f);
            yield return Frames(4);

            if (chemistry) modality.rightController.transform.localPosition = new Vector3(0.25f, 0.1f, 0.1f);
            AimHand(modality.rightController.transform, chemistry ? new Vector3(3.7f, 1.54f, -3.8f) : new Vector3(-2, 0.96f, 5));
            Stick(right, Vector2.up);
            yield return Frames(8);
            Check("table_is_not_a_teleport_surface", !area.isSelected);
            Stick(right, Vector2.zero);
            yield return Frames(8);
            Check("table_does_not_teleport", requests == countBefore && DistanceXZ(unchanged, Ground()) < 0.01f);

            var rotationBefore = origin.transform.rotation;
            Stick(right, Vector2.right);
            yield return Frames(8);
            Stick(right, Vector2.zero);
            yield return Frames(4);
            Check("right_snap_turn_still_works", Quaternion.Angle(rotationBefore, origin.transform.rotation) > 20f);

            var ui = UnityEngine.Object.FindFirstObjectByType<LaboratoryUIManager>();
            if (chemistry)
            {
                modality.rightController.transform.localPosition = new Vector3(0.25f, -0.35f, 0.1f);
                Check("particle_module_has_five_models", ui.models.catalog.Length == 5 && ui.models.HasModel);
                ui.models.ShowTechnical(4);
                yield return Frames(4);
                Check("mite_loaded_inside_blue_capsule", ui.models.HasModel && ui.models.displayRoot.position.x < -10
                    && ui.models.displayRoot.position.z < -7);
                Check("microscope_on_pack_table", ui.selection.GetComponentInChildren<MicroscopeController>(true).transform.position.y > 1.5f);
            }
            var selection = ui.selection;
            foreach (var handObject in new[] { modality.leftController, modality.rightController })
            {
                ui.OpenSelector();
                yield return Frames(4);
                var handName = handObject == modality.leftController ? "left" : "right";
                var device = handName == "left" ? left : right;
                var near = handObject.GetComponentInChildren<NearFarInteractor>();
                var button = selection.sampleButtons[0].GetComponent<RectTransform>();
                var buttonCenter = button.TransformPoint(button.rect.center);
                origin.Camera.transform.rotation = Quaternion.LookRotation(origin.Camera.transform.position - buttonCenter);
                AimHand(handObject.transform, buttonCenter);
                yield return Frames(20);
                UnityEngine.EventSystems.RaycastResult uiHit;
                Check(handName + "_controller_points_at_ui", near.TryGetCurrentUIRaycastResult(out uiHit)
                    && uiHit.gameObject == button.gameObject);
                UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceModel model;
                Check(handName + "_ui_ray_starts_at_controller", near.TryGetUIModel(out model)
                    && Vector3.Distance(model.position, handObject.transform.position) < 0.2f
                    && Vector3.Distance(model.position, origin.Camera.transform.position) > 0.25f);
                Button(device, "triggerPressed", 1f);
                yield return Frames(4);
                Button(device, "triggerPressed", 0f);
                yield return Frames(6);
                Check(handName + "_trigger_click_selects_sample", selection.Selected == selection.repository.Samples[0]
                    && ui.observationPanel.activeSelf && selection.images.HasImage);
            }
            if (chemistry)
            {
                var approach = GameObject.Find("Acceso a partículas").transform.position;
                var inside = Vector3.Lerp(approach, new Vector3(-14.2f, approach.y, -11.25f), 0.45f);
                origin.transform.SetPositionAndRotation(inside, Quaternion.Euler(0, 225, 0));
                origin.Camera.transform.localRotation = Quaternion.identity;
                ui.models.ShowTechnical(4);
                var nextInfo = ui.models.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(button => button.name == "NextInfo");
                var rect = nextInfo.GetComponent<RectTransform>();
                AimHand(modality.rightController.transform, rect.TransformPoint(rect.rect.center));
                Canvas.ForceUpdateCanvases();
                // Direct test relocation spans twenty metres; allow the native world-space aim stabilizer to settle.
                yield return SettlePose(1f);
                var near = modality.rightController.GetComponentInChildren<NearFarInteractor>();
                UnityEngine.EventSystems.RaycastResult infoHit;
                Check("capsule_information_button_reachable", near.TryGetCurrentUIRaycastResult(out infoHit)
                    && infoHit.gameObject == nextInfo.gameObject);
                Button(right, "triggerPressed", 1f);
                yield return Frames(4);
                Button(right, "triggerPressed", 0f);
                yield return Frames(6);
                Check("capsule_information_page_changes", ui.models.information.pageLabel.text == "2 / 3");
                var entry = GameObject.Find("Acceso a partículas").transform.position + Vector3.up * 0.9f;
                var towardCenter = new Vector3(-14.2f, entry.y, -11.25f) - entry;
                Check("capsule_entry_is_clear", !Physics.SphereCast(entry, 0.22f, towardCenter.normalized,
                    out var obstacle, towardCenter.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            }
        }

        private static InputDevice AddController(UnityEngine.InputSystem.Utilities.InternedString hand)
        {
            var device = InputSystem.AddDevice("OculusTouchController");
            devices.Add(device);
            InputSystem.SetDeviceUsage(device, hand);
            Button(device, "isTracked", 1f);
            return device;
        }

        private static void Stick(InputDevice device, Vector2 value) =>
            InputSystem.QueueDeltaStateEvent(device["thumbstick"] as Vector2Control, value);
        private static void Button(InputDevice device, string control, float value)
        {
            // XR layouts pack buttons into bytes/bits; write their native format through a state event.
            using (StateEvent.From(device, out var inputEvent))
            {
                ((ButtonControl)device[control]).WriteValueIntoEvent(value, inputEvent);
                InputSystem.QueueEvent(inputEvent);
            }
        }
        private static void AimHand(Transform hand, Vector3 target)
        {
            hand.rotation = Quaternion.LookRotation(target - hand.position);
            Physics.SyncTransforms();
        }
        private static Vector3 Ground() => new Vector3(origin.Camera.transform.position.x,
            origin.transform.position.y, origin.Camera.transform.position.z);
        private static float DistanceXZ(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        private static XRRayInteractor ActiveTeleportRay() => origin.GetComponentsInChildren<XRRayInteractor>()
            .FirstOrDefault(ray => ray.name == "Teleport Interactor" && ray.gameObject.activeInHierarchy);
        private static void OnTeleport(TeleportingEventArgs args) { requests++; lastDestination = args.teleportRequest.destinationPosition; }

        private static void Finish(string error)
        {
            Directory.CreateDirectory(".utmp");
            File.WriteAllText(ReportPath, Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                utc = DateTime.UtcNow.ToString("o"), scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                passed = checks.Count(pair => pair.Value), checks, error, requests,
                input = "Simulated Oculus Touch controllers through the real Input System actions",
                physicalQuestTest = false
            }, Newtonsoft.Json.Formatting.Indented));
            Debug.Log("CAPSTONE TELEPORT VALIDATION: " + (error == null ? "PASS" : error) + " (" + ReportPath + ")");
            Cleanup();
            EditorApplication.isPlaying = false;
        }

        private static void Cleanup()
        {
            EditorApplication.update -= Tick;
            routines.Clear();
            if (area != null) area.teleporting.RemoveListener(OnTeleport);
            foreach (var device in devices) if (device.added) InputSystem.RemoveDevice(device);
            devices.Clear();
        }
    }
}
