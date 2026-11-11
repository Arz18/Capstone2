using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;

namespace Capstone2
{
    /// <summary>Shows the headset's physical-room feed behind transparent virtual content.</summary>
    public sealed class MixedRealityPassthrough : MonoBehaviour
    {
        [Tooltip("Sólo Editor: permite comprobar interacciones sin una cámara de visor. No muestra la habitación real.")]
        public bool allowEditorSimulation;

        private Camera activeCamera;
        private CameraClearFlags originalClearFlags;
        private Color originalBackground;
        private bool originalHdr;
        private UniversalAdditionalCameraData additionalCamera;
        private bool originalPostProcessing;
        private CapstonePassthroughFeature feature;
        private bool running;

        public bool IsRunning => running && (IsSimulated || (feature != null && feature.IsRunning));
        public bool IsSimulated { get; private set; }

        public bool TryBegin(Camera camera, out string reason)
        {
            reason = null;
            if (IsRunning) return true;
            if (running) End();
            if (camera == null)
            {
                reason = "No se encontró la cámara del visor.";
                return false;
            }

#if UNITY_EDITOR
            if (!allowEditorSimulation)
            {
                reason = "La vista de tu habitación está disponible en un visor Quest compatible. La simulación del Editor está desactivada.";
                return false;
            }
            IsSimulated = true;
#elif UNITY_ANDROID
            feature = OpenXRSettings.Instance != null
                ? OpenXRSettings.Instance.GetFeature<CapstonePassthroughFeature>() : null;
            if (feature == null || !feature.enabled)
            {
                reason = "La realidad aumentada no está habilitada en esta compilación.";
                return false;
            }
            if (!feature.TryBegin(out reason)) return false;
#else
            reason = "La vista de tu habitación requiere un visor Quest con passthrough compatible.";
            return false;
#endif

            activeCamera = camera;
            originalClearFlags = camera.clearFlags;
            originalBackground = camera.backgroundColor;
            originalHdr = camera.allowHDR;
            additionalCamera = camera.GetComponent<UniversalAdditionalCameraData>();
            if (additionalCamera != null)
            {
                originalPostProcessing = additionalCamera.renderPostProcessing;
                additionalCamera.renderPostProcessing = false;
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = false;
            running = true;
            return true;
        }

        public void End()
        {
            if (feature != null) feature.End();
            feature = null;
            if (running && activeCamera != null)
            {
                activeCamera.clearFlags = originalClearFlags;
                activeCamera.backgroundColor = originalBackground;
                activeCamera.allowHDR = originalHdr;
                if (additionalCamera != null) additionalCamera.renderPostProcessing = originalPostProcessing;
            }
            activeCamera = null;
            additionalCamera = null;
            running = false;
            IsSimulated = false;
        }

        private void OnDisable() => End();
        private void OnDestroy() => End();
    }
}
