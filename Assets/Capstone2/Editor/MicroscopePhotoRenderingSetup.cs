using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Capstone2.Editor
{
    /// <summary>
    /// Configures exposure on the photograph's material only.
    /// Source JPGs and the laboratory camera's grading remain unchanged.
    /// </summary>
    public static class MicroscopePhotoRenderingSetup
    {
        public const string OverlayCameraName = "Microscope UI Camera";
        public const int MicroscopeLayer = 5;

        [MenuItem("Capstone 2/Corregir fidelidad de fotografías del microscopio")]
        public static void ApplyToActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre Chemistry Lab y detén Play Mode para configurar el microscopio.");

            var objects = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var viewer = objects.Select(item => item.GetComponent<MicroscopeImageViewer>())
                .FirstOrDefault(item => item != null && item.image != null);
            if (viewer == null)
                throw new InvalidOperationException("No se encontró el visor de fotografías del microscopio.");

            var canvas = viewer.image.GetComponentInParent<Canvas>(true);
            if (canvas == null)
                throw new InvalidOperationException("La fotografía del microscopio no pertenece a un Canvas.");
            canvas = canvas.rootCanvas;
            var microscopeRoot = canvas.transform;
            var observation = microscopeRoot.Find("Observación microscópica");
            if (observation == null)
                throw new InvalidOperationException("No se encontró el panel de observación microscópica.");

            var baseCamera = objects.Select(item => item.GetComponent<Camera>())
                .FirstOrDefault(item => item != null && item.CompareTag("MainCamera") && item.gameObject.activeInHierarchy);
            if (baseCamera == null || !baseCamera.TryGetComponent<UniversalAdditionalCameraData>(out var baseData))
                throw new InvalidOperationException("No se encontró la cámara principal URP.");
            // Remove only the overlay camera created by the previous configuration.
            var overlayTransform = baseCamera.transform.Find(OverlayCameraName);
            if (overlayTransform != null)
            {
                var overlay = overlayTransform.GetComponent<Camera>();
                if (baseData.renderType == CameraRenderType.Base && baseData.cameraStack != null)
                {
                    Undo.RecordObject(baseData, "Retirar overlay del microscopio");
                    baseData.cameraStack.RemoveAll(item => item == overlay);
                }
                Undo.DestroyObjectImmediate(overlayTransform.gameObject);
            }
            Undo.RecordObject(baseCamera, "Restaurar máscara original de la cámara principal");
            baseCamera.cullingMask |= 1 << MicroscopeLayer;

            foreach (var item in microscopeRoot.GetComponentsInChildren<Transform>(true))
            {
                Undo.RecordObject(item.gameObject, "Restaurar capa del microscopio");
                item.gameObject.layer = 0;
                EditorUtility.SetDirty(item.gameObject);
            }
            Undo.RecordObject(canvas, "Restaurar cámara del Canvas del microscopio");
            canvas.worldCamera = baseCamera;

            var scope = observation.GetComponent<MicroscopePhotoDisplayScope>();
            if (scope == null) scope = Undo.AddComponent<MicroscopePhotoDisplayScope>(observation.gameObject);
            Undo.RecordObject(scope, "Configurar vista neutral de fotografías");
            var materialPath = "Assets/Capstone2/Materials/MicroscopePhotoExposure.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Capstone2/UI/MicroscopyExposure"));
                material.name = "MicroscopePhotoExposure";
                material.SetFloat("_Exposure", 1.1f);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            scope.image = viewer.image;
            scope.photoMaterial = material;
            scope.enabled = true;

            Undo.RecordObject(viewer.image, "Conservar colores originales de fotografías");
            viewer.image.color = Color.white;
            viewer.image.material = material;

            EditorUtility.SetDirty(baseCamera);
            EditorUtility.SetDirty(baseData);
            EditorUtility.SetDirty(canvas);
            EditorUtility.SetDirty(scope);
            EditorUtility.SetDirty(viewer.image);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("CAPSTONE2: exposición corregida sólo en la fotografía; cámara y ambiente conservan su configuración.");
        }
    }
}
