using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Capstone2.Editor
{
    public static class PrototypeValidation
    {
        [MenuItem("Capstone 2/Verificar flujo en Play Mode")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Inicia Play Mode con el prototipo antes de verificar.");
            var scope = UnityEngine.Object.FindFirstObjectByType<MicroscopeController>();
            if (scope == null) throw new InvalidOperationException("No se encontró el microscopio del prototipo.");
            scope.StartCoroutine(RunChecks());
        }
        private static IEnumerator RunChecks()
        {
            var scope = UnityEngine.Object.FindFirstObjectByType<MicroscopeController>();
            if (scope == null) throw new InvalidOperationException("No se encontró el microscopio del prototipo.");
            var ui = scope.ui; var selection = ui.selection;
            var checks = new Dictionary<string, bool>();
            selection.ResetPage();
            var manager = UnityEngine.Object.FindFirstObjectByType<XRInteractionManager>();
            IXRSelectInteractor interactor = null;
            foreach (var behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour is IXRSelectInteractor candidate) { interactor = candidate; break; }
            if (interactor != null)
            {
                manager.SelectEnter(interactor, scope.GetComponent<XRSimpleInteractable>());
                checks["XR_selection_event"] = ui.selectorPanel.activeSelf;
                manager.SelectExit(interactor, scope.GetComponent<XRSimpleInteractable>());
            }
            else { checks["XR_selection_event"] = false; scope.Activate(); }
            selection.sampleButtons[0].onClick.Invoke();
            checks["Sample_button"] = ui.observationPanel.activeSelf && selection.Selected != null;
            checks["JPG_load"] = selection.images.HasImage;
            var texture = selection.images.image.texture;
            float originalRatio = selection.Selected.originalImageAspectRatio;
            checks["Original_aspect_ratio"] = texture != null && originalRatio > 0
                && Mathf.Abs(selection.images.aspect.aspectRatio - originalRatio) < 0.001f;
            checks["Pending_scientific_information"] = selection.information.content.text.Contains("Pendiente de incorporar o validar");
            checks["Unverified_model_not_associated"] = !ui.models.HasModel;
            ui.OpenSelector(); selection.NextPage(); selection.sampleButtons[0].onClick.Invoke();
            checks["Pagination"] = selection.Selected == selection.repository.Samples[6];
            selection.Select(selection.repository.Samples.Count - 1);
            checks["Missing_image"] = !selection.images.HasImage && selection.images.status.text.Contains("pendiente");
            ui.OpenTechnicalModels(); checks["Technical_FBX"] = ui.models.HasModel;
            var rotation = ui.models.displayRoot.rotation;
            ui.models.RotateRight(); checks["Model_rotation"] = Quaternion.Angle(rotation, ui.models.displayRoot.rotation) > 10;
            ui.models.Enlarge(); checks["Model_scale"] = ui.models.displayRoot.localScale.x > 1;
            ui.models.ResetView(); checks["Model_reset"] = ui.models.displayRoot.localScale == Vector3.one && Quaternion.Angle(rotation, ui.models.displayRoot.rotation) < 0.1f;
            ui.Close(); checks["Return_to_laboratory"] = !ui.IsOpen && !ui.models.HasModel;
            scope.Activate(); checks["Reopen"] = ui.selectorPanel.activeSelf;
            // Los gráficos necesitan un frame para recuperar su profundidad tras reactivar el Canvas.
            yield return null;
            Canvas.ForceUpdateCanvases();
            // En una sesión MCP sin Game View visible, renderiza un frame para preparar las profundidades del Canvas.
            var camera = Camera.main;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            var previousTarget = camera.targetTexture;
            try { camera.targetTexture = target; camera.Render(); }
            finally { camera.targetTexture = previousTarget; RenderTexture.ReleaseTemporary(target); }
            var button = selection.sampleButtons[0].GetComponent<RectTransform>();
            var screenPoint = Camera.main.WorldToScreenPoint(button.TransformPoint(button.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPoint }, hits);
            checks["Desktop_UI_raycast"] = hits.Exists(hit => hit.gameObject == button.gameObject);
            // El raycaster XR registra sus gráficos por frame; espera a la actualización posterior al render.
            yield return null;
            var trackedHits = new List<RaycastResult>();
            var worldPoint = button.TransformPoint(button.rect.center);
            var trackedData = new TrackedDeviceEventData(EventSystem.current)
            {
                rayPoints = new List<Vector3> { Camera.main.transform.position,
                    worldPoint + (worldPoint - Camera.main.transform.position).normalized }, layerMask = ~0,
            };
            button.GetComponentInParent<TrackedDeviceGraphicRaycaster>().Raycast(trackedData, trackedHits);
            checks["XR_UI_raycast"] = trackedHits.Exists(hit => hit.gameObject == button.gameObject);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
            checks["Desktop_UI_pointer_click"] = ui.observationPanel.activeSelf && selection.Selected == selection.repository.Samples[6];
            var desktop = UnityEngine.Object.FindFirstObjectByType<DesktopExplorer>();
            var start = desktop.transform.position;
            desktop.body.Move(Vector3.forward * 2.5f);
            checks["Desktop_route_and_table_collision"] = desktop.transform.position.z > start.z + 0.8f
                && desktop.transform.position.z < 4.6f && Vector3.Distance(desktop.head.position, scope.transform.position) < 3f;
            desktop.body.Move(start - desktop.transform.position);
            int failed = 0; foreach (var check in checks) if (!check.Value) failed++;
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(new { utc = DateTime.UtcNow.ToString("o"), scene = scope.gameObject.scene.path,
                passed = checks.Count - failed, failed, checks, physicalQuestTest = false }, Newtonsoft.Json.Formatting.Indented);
            Directory.CreateDirectory("Assets/Capstone2/Documentation");
            File.WriteAllText("Assets/Capstone2/Documentation/FunctionalValidation.json", json);
            Debug.Log("CAPSTONE2 VALIDATION: " + json);
            if (failed > 0) throw new InvalidOperationException("Fallaron " + failed + " comprobaciones. Consulta FunctionalValidation.json.");
        }
    }
}
