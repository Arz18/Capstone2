using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Capstone2.Editor
{
    public static class MixedRealityPassthroughSetup
    {
        [MenuItem("Capstone 2/Configurar realidad aumentada Quest")]
        public static void Configure()
        {
            var native = AssetImporter.GetAtPath("Assets/Plugins/Android/CapstonePassthrough.cpp") as PluginImporter;
            if (native == null) throw new InvalidOperationException("No se encontró el plug-in nativo de passthrough.");
            if (native.GetCompatibleWithAnyPlatform() || native.GetCompatibleWithEditor()
                || !native.GetCompatibleWithPlatform(BuildTarget.Android)
                || native.GetPlatformData(BuildTarget.Android, "CPU") != "ARM64")
            {
                native.SetCompatibleWithAnyPlatform(false);
                native.SetCompatibleWithEditor(false);
                native.SetCompatibleWithPlatform(BuildTarget.Android, true);
                native.SetPlatformData(BuildTarget.Android, "CPU", "ARM64");
                native.SaveAndReimport();
            }
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (settings == null) throw new InvalidOperationException("Primero configura Android Quest y OpenXR.");
            var feature = settings.GetFeature<CapstonePassthroughFeature>();
            if (feature == null) throw new InvalidOperationException("OpenXR no encontró Capstone Room Passthrough.");
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(feature);
            AssetDatabase.SaveAssetIfDirty(settings);

            // URP otherwise strips alpha-output shader variants, including FinalBlit,
            // which would hide the passthrough under an opaque camera background.
            var pipelines = new HashSet<RenderPipelineAsset> { GraphicsSettings.defaultRenderPipeline };
            for (int i = 0; i < UnityEngine.QualitySettings.names.Length; i++)
                pipelines.Add(UnityEngine.QualitySettings.GetRenderPipelineAssetAt(i));
            foreach (var pipeline in pipelines)
            {
                if (!(pipeline is UniversalRenderPipelineAsset)) continue;
                var serialized = new SerializedObject(pipeline);
                var alpha = serialized.FindProperty("m_AllowPostProcessAlphaOutput");
                if (alpha == null || alpha.boolValue) continue;
                alpha.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(pipeline);
            }
        }
    }

    internal sealed class MixedRealityPassthroughBuildPreparation : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => -9000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.Android) MixedRealityPassthroughSetup.Configure();
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // Merge into Unity's generated manifest; preserve any custom manifest and other plug-ins.
            const string android = "http://schemas.android.com/apk/res/android";
            string manifestPath = Path.Combine(path, "src/main/AndroidManifest.xml");
            var document = new XmlDocument();
            document.Load(manifestPath);
            var root = document.DocumentElement;
            if (root == null) throw new BuildFailedException("No se encontró el manifiesto Android generado.");
            XmlElement declaration = null;
            foreach (XmlNode child in root.ChildNodes)
                if (child is XmlElement element && element.Name == "uses-feature" && element.GetAttribute("name", android) == "com.oculus.feature.PASSTHROUGH")
                    declaration = element;
            if (declaration == null)
            {
                declaration = document.CreateElement("uses-feature");
                root.AppendChild(declaration);
            }
            declaration.SetAttribute("name", android, "com.oculus.feature.PASSTHROUGH");
            declaration.SetAttribute("required", android, "true");
            document.Save(manifestPath);
        }
    }
}
