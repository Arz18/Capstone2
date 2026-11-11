using System;
using System.Runtime.InteropServices;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
#endif

namespace Capstone2
{
#if UNITY_EDITOR
    [OpenXRFeature(UiName = "Capstone Room Passthrough", Company = "Capstone 2", Version = "1.0.0",
        Desc = "XR_FB_passthrough room underlay for the augmented-reality particle chamber.",
        OpenxrExtensionStrings = "XR_FB_passthrough", FeatureId = FeatureId,
        DocumentationLink = "https://developers.meta.com/vr/documentation/native/android/mobile-passthrough/",
        BuildTargetGroups = new[] { BuildTargetGroup.Android })]
#endif
    public sealed class CapstonePassthroughFeature : OpenXRFeature
    {
        public const string FeatureId = "edu.capstone2.openxr.room-passthrough";
        private bool extensionAvailable;
        private bool sessionRunning;
        private bool requested;

        public bool IsRunning
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return requested && NativeIsRunning() != 0;
#else
                return false;
#endif
            }
        }

        protected override IntPtr HookGetInstanceProcAddr(IntPtr func)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return NativeHook(func);
#else
            return func;
#endif
        }

        protected override bool OnInstanceCreate(ulong instance)
        {
            extensionAvailable = OpenXRRuntime.IsExtensionEnabled("XR_FB_passthrough");
#if UNITY_ANDROID && !UNITY_EDITOR
            if (extensionAvailable) extensionAvailable = NativeInitialize(instance) != 0;
#endif
            // The laboratory remains usable when a runtime does not offer passthrough.
            return true;
        }

        protected override void OnSessionCreate(ulong session)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            NativeSetSession(session);
#endif
        }

        protected override void OnSessionBegin(ulong session) => sessionRunning = true;

        protected override void OnSessionEnd(ulong session)
        {
            End();
            sessionRunning = false;
        }

        protected override void OnSessionExiting(ulong session)
        {
            End();
            sessionRunning = false;
        }

        protected override void OnSessionLossPending(ulong session)
        {
            End();
            sessionRunning = false;
        }

        protected override void OnSessionDestroy(ulong session)
        {
            End();
            sessionRunning = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            NativeSetSession(0);
#endif
        }

        protected override void OnInstanceDestroy(ulong instance)
        {
            End();
            extensionAvailable = false;
        }

        public bool TryBegin(out string reason)
        {
            reason = null;
            if (IsRunning) return true;
            if (!extensionAvailable)
            {
                reason = "Este visor no ofrece passthrough o no permite acceder a la vista de la habitación.";
                return false;
            }
            if (!sessionRunning)
            {
                reason = "El visor todavía no está listo. Ponte el visor y vuelve a intentarlo.";
                return false;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            int result = NativeBegin();
            if (result < 0)
            {
                reason = "No se pudo activar la vista de tu habitación (OpenXR " + result + "). Vuelve a intentarlo.";
                return false;
            }
            requested = true;
            return true;
#else
            reason = "La vista de tu habitación requiere la compilación Android para Quest.";
            return false;
#endif
        }

        public void End()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            NativeEnd();
#endif
            requested = false;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // This C++ source plug-in is compiled directly into libil2cpp by Unity.
        [DllImport("__Internal", EntryPoint = "CapstonePT_Hook")] private static extern IntPtr NativeHook(IntPtr original);
        [DllImport("__Internal", EntryPoint = "CapstonePT_Initialize")] private static extern int NativeInitialize(ulong instance);
        [DllImport("__Internal", EntryPoint = "CapstonePT_SetSession")] private static extern void NativeSetSession(ulong session);
        [DllImport("__Internal", EntryPoint = "CapstonePT_Begin")] private static extern int NativeBegin();
        [DllImport("__Internal", EntryPoint = "CapstonePT_End")] private static extern void NativeEnd();
        [DllImport("__Internal", EntryPoint = "CapstonePT_IsRunning")] private static extern int NativeIsRunning();
#endif
    }
}
