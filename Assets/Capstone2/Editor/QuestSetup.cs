using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Capstone2.Editor
{
    public static class QuestSetup
    {
        [MenuItem("Capstone 2/Crear Build Profile Android")]
        public static void CreateBuildProfile()
        {
            const string path = "Assets/Capstone2/ScriptableObjects/CapstoneQuestAndroid.asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEditor.Build.Profile.BuildProfile>(path) != null) return;
            // Sobrecarga verificada en Unity 6000.2.10f1; no está expuesta como API pública en esta versión.
            var method = typeof(UnityEditor.Build.Profile.BuildProfile).GetMethod("CreateInstance", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(BuildTarget), typeof(StandaloneBuildSubtarget) }, null);
            if (method == null) throw new NotSupportedException("Esta versión no expone el constructor esperado de BuildProfile.");
            var profile = method.Invoke(null, new object[] { BuildTarget.Android, StandaloneBuildSubtarget.Player }) as UnityEditor.Build.Profile.BuildProfile;
            if (profile == null) throw new InvalidOperationException("No se pudo crear el Build Profile de Android.");
            profile.name = "Capstone Quest Android";
            profile.overrideGlobalScenes = true;
            profile.scenes = new[] { new EditorBuildSettingsScene(PrototypeBuilder.ScenePath, true) };
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        [MenuItem("Capstone 2/Configurar Android Quest")]
        public static void Configure()
        {
            XRGeneralSettingsPerBuildTarget targets;
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out targets))
            {
                targets = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(targets, "Assets/Capstone2/ScriptableObjects/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, targets, true);
            }
            // Crea solamente la configuración ausente; conserva otros proveedores y plataformas.
            if (!targets.HasSettingsForBuildTarget(BuildTargetGroup.Android)) targets.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.Android);
            if (!targets.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android)) targets.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
            var general = targets.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (!XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android))
                throw new InvalidOperationException("No se pudo asignar el loader OpenXR a Android.");
            general.InitManagerOnStart = true;
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (settings == null) throw new InvalidOperationException("OpenXR no generó los ajustes de Android.");
            settings.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            settings.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
            var touch = settings.GetFeature<OculusTouchControllerProfile>();
            var plus = settings.GetFeature<MetaQuestTouchPlusControllerProfile>();
            var quest = settings.GetFeature<MetaQuestFeature>();
            if (touch == null || plus == null || quest == null) throw new InvalidOperationException("Faltan features Quest en OpenXR.");
            touch.enabled = true; plus.enabled = true; quest.enabled = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "edu.capstone2.airpollutants");
            foreach (var asset in new UnityEngine.Object[] { targets, general, general.Manager, settings, touch, plus, quest })
            { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
            Debug.Log("CAPSTONE2: Android ARM64/IL2CPP y OpenXR configurados. Prueba en Quest pendiente.");
        }
    }

    // OpenXR 1.18 consulta el grupo seleccionado en una regla de Quest, incluso con un Build Profile Android.
    // Se sincroniza antes de la validación del paquete, sin modificar su código ni otros destinos.
    internal sealed class QuestBuildPreparation : IPreprocessBuildWithReport
    {
        public int callbackOrder => -10000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android)
                EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Android;
        }
    }
}
