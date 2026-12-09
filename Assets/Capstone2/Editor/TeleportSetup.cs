using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace Capstone2.Editor
{
    public static class TeleportSetup
    {
        public const string InstructionsText = "1. Caminar: mueve el joystick izquierdo.\n\n"
            + "2. Teletransportarte: apunta al suelo con el control derecho, empuja el joystick derecho hacia delante y suéltalo.\n\n"
            + "3. Girar: mueve el joystick derecho a los lados.\n\n"
            + "4. Tomar modelos o seleccionar el microscopio: usa el botón lateral derecho o el botón lateral izquierdo, según la mano. Mantén para tomar; suelta para dejar.\n\n"
            + "5. Elegir botones: apunta y pulsa el gatillo frontal.";

        [MenuItem("Capstone 2/Configurar locomoción de controles")]
        public static void ApplyToPrototype()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Detén Play Mode antes de configurar la escena.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != PrototypeBuilder.ScenePath && scene.path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre una escena CapstoneVR antes de configurar teleport.");
            var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            var environment = GameObject.Find("Laboratorio reutilizado");
            var surface = scene.path == ChemistrySceneBuilder.ScenePath
                ? UnityEngine.Object.FindObjectsByType<TeleportationArea>(FindObjectsSortMode.None).First().colliders.First()
                : environment.GetComponentsInChildren<Collider>().FirstOrDefault(collider => collider.name == "floor (1)");
            Configure(origin, surface);

            // El collider de respaldo estaba por debajo del piso y nunca recibía el primer impacto.
            var legacy = GameObject.Find("Suelo navegable");
            if (legacy != null) Undo.DestroyObjectImmediate(legacy);
            foreach (var label in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (label.name != "Instructions") continue;
                Undo.RecordObject(label, "Actualizar instrucciones del gaze");
                bool hasAR = label.text.Contains("Realidad aumentada:");
                label.text = InstructionsText + (hasAR ? "\n\n" + LaboratoryContentRevisions.ARDirections : "");
                EditorUtility.SetDirty(label);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Configure(XROrigin origin, Collider surface)
        {
            if (origin == null || origin.Camera == null || surface == null)
                throw new InvalidOperationException("Teleport requiere el XR Origin, su cámara y el collider del piso real.");
            var provider = origin.GetComponentInChildren<TeleportationProvider>(true);
            var mediator = origin.GetComponentInChildren<LocomotionMediator>(true);
            var body = origin.GetComponentInChildren<XRBodyTransformer>(true);
            if (provider == null || mediator == null || body == null)
                throw new InvalidOperationException("Falta el proveedor, mediador o transformador del rig XR.");
            Undo.RecordObjects(new UnityEngine.Object[] { provider, body, surface }, "Configurar locomoción de controles");
            provider.mediator = mediator;
            provider.enabled = true;
            body.xrOrigin = origin;
            body.enabled = true;
            surface.enabled = true;
            surface.isTrigger = false;

            var area = surface.GetComponent<TeleportationArea>();
            if (area == null) area = Undo.AddComponent<TeleportationArea>(surface.gameObject);
            Undo.RecordObject(area, "Habilitar piso como Teleport Platform");
            area.enabled = true;
            area.colliders.Clear();
            area.colliders.Add(surface);
            area.teleportationProvider = provider;
            area.interactionLayers = new InteractionLayerMask { value = 1 << 31 };
            area.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
            area.matchOrientation = MatchOrientation.WorldSpaceUp;
            area.filterSelectionByHitNormal = true;
            area.upNormalToleranceDegrees = 20f;

            var movement = origin.GetComponentInChildren<DynamicMoveProvider>(true);
            if (movement == null) throw new InvalidOperationException("Falta DynamicMoveProvider en el rig XR.");
            Undo.RecordObject(movement, "Restaurar caminar con joystick izquierdo");
            movement.mediator = mediator;
            movement.headTransform = origin.Camera.transform;
            movement.leftHandMovementDirection = DynamicMoveProvider.MovementDirection.HeadRelative;
            movement.enabled = true;
            SaveOverrides(movement);

            var cancellation = origin.GetComponent<TeleportCancellation>();
            if (cancellation == null) cancellation = Undo.AddComponent<TeleportCancellation>(origin.gameObject);
            Undo.RecordObject(cancellation, "Configurar cancelación del salto");

            foreach (var controller in origin.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                Undo.RecordObject(controller, "Activar teleport al soltar joystick");
                var serialized = new SerializedObject(controller);
                var ray = serialized.FindProperty("m_TeleportInteractor").objectReferenceValue as XRRayInteractor;
                if (ray == null) throw new InvalidOperationException("Mando sin Teleport Interactor: " + controller.name);
                // Reference rig: left stick walks; right stick teleports and snap-turns.
                controller.smoothMotionEnabled = ray.handedness == InteractorHandedness.Left;
                controller.smoothTurnEnabled = false;
                var cancel = serialized.FindProperty("m_TeleportModeCancel").objectReferenceValue as UnityEngine.InputSystem.InputActionReference;
                if (ray.handedness == InteractorHandedness.Left)
                {
                    cancellation.leftRay = ray;
                    cancellation.leftCancel = cancel;
                }
                else
                {
                    cancellation.rightRay = ray;
                    cancellation.rightCancel = cancel;
                }
                Undo.RecordObject(ray, "Restaurar rayo desde el control");
                ray.rayOriginTransform = ray.transform;
                ray.referenceFrame = origin.transform;
                ray.lineType = XRRayInteractor.LineType.ProjectileCurve;
                ray.maxRaycastDistance = 30f;
                ray.raycastMask = Physics.DefaultRaycastLayers;
                ray.hitClosestOnly = true;
                ray.manipulateAttachTransform = false;
                var line = ray.GetComponent<XRInteractorLineVisual>();
                if (line != null)
                {
                    Undo.RecordObject(line, "Alinear indicador con el control");
                    line.overrideInteractorLineOrigin = false;
                    line.lineOriginTransform = null;
                    line.lineOriginOffset = 0f;
                    SaveOverrides(line);
                }
                SaveOverrides(ray);
                SaveOverrides(controller);
            }
            foreach (var item in new UnityEngine.Object[] { provider, body, surface, area }) SaveOverrides(item);
            SaveOverrides(cancellation);
        }

        private static void SaveOverrides(UnityEngine.Object target)
        {
            EditorUtility.SetDirty(target);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
