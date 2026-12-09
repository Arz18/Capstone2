using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Capstone2.Editor
{
    // Ensayo aislado: no sustituye la escena, la iluminación ni el paquete principal.
    public static class LightingPerformanceTrial
    {
        public const string MainScene = "Assets/Capstone2/Scenes/Capstone2- Main Scene.unity";
        public const string Folder = "Assets/Capstone2/PerformanceTrials/LightingTrial";
        public const string TrialScene = Folder + "/Capstone2_LightingTrial.unity";
        public const string TrialPackage = "edu.capstone2.airpollutants.lightingtrial";
        public const string Apk = "Builds/LightingTrial/capstone-lighting-trial.apk";
        private const string ReportFolder = ".utmp/QuestPerformance/LightingTrial";
        // Solo las copias de renderizado usan esta capa existente; los colliders conservan su capa.
        private const int StaticGeometryLayer = 4;
        private const uint StaticRenderingLayer = 2;
        private static SphericalHarmonicsL2 baselineAmbient;
        private static long baselineTriangles;
        private static int baselineColliders;

        [MenuItem("Capstone 2/Pruebas de rendimiento/Preparar iluminación precalculada")]
        public static void PrepareAndBake()
        {
            if (Application.isPlaying || Lightmapping.isRunning)
                throw new InvalidOperationException("Detén Play y espera a que termine la iluminación.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != MainScene) throw new InvalidOperationException("Abre la escena principal antes de crear la copia.");
            if (File.Exists(TrialScene)) throw new InvalidOperationException("La copia ya existe; ábrela para continuar el ensayo.");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(ReportFolder);
            AssetDatabase.Refresh();
            baselineAmbient = RenderSettings.ambientProbe;
            baselineTriangles = TriangleCount(scene);
            baselineColliders = All<Collider>(scene).Length;
            if (!AssetDatabase.CopyAsset(MainScene, TrialScene))
                throw new IOException("No se pudo crear la copia independiente de la escena.");
            scene = EditorSceneManager.OpenScene(TrialScene, OpenSceneMode.Single);

            var settings = UnityEngine.Object.Instantiate(Lightmapping.lightingSettings);
            settings.name = "Lighting Trial - iluminación fija";
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapMaxSize = 2048;
            settings.directSampleCount = Math.Max(64, settings.directSampleCount);
            settings.indirectSampleCount = Math.Max(256, settings.indirectSampleCount);
            settings.denoiserTypeDirect = LightingSettings.DenoiserType.OpenImage;
            settings.denoiserTypeIndirect = LightingSettings.DenoiserType.OpenImage;
            settings.denoiserTypeAO = LightingSettings.DenoiserType.OpenImage;
            AssetDatabase.CreateAsset(settings, Folder + "/LightingTrial.lighting");
            Lightmapping.lightingSettings = settings;
            // Desvincula el LightingData del paquete de origen antes de hornear.
            Lightmapping.lightingDataAsset = null;
            LightmapSettings.lightmaps = Array.Empty<LightmapData>();

            int fixedRenderers = 0;
            foreach (var source in All<MeshRenderer>(scene))
            {
                if (!source.enabled || !source.gameObject.activeInHierarchy) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(source.gameObject);
                if ((flags & StaticEditorFlags.ContributeGI) == 0) continue;
                if (!source.sharedMaterials.Any(m => m != null && m.shader.name == "Universal Render Pipeline/Lit")) continue;
                var mesh = source.GetComponent<MeshFilter>();
                if (mesh == null || mesh.sharedMesh == null) continue;
                var child = new GameObject("Luz fija - " + source.name, typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(source.transform, false);
                child.layer = StaticGeometryLayer;
                child.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                var renderer = child.GetComponent<MeshRenderer>();
                EditorUtility.CopySerialized(source, renderer);
                renderer.renderingLayerMask = StaticRenderingLayer;
                GameObjectUtility.SetStaticEditorFlags(child, flags | StaticEditorFlags.ContributeGI);
                GameObjectUtility.SetStaticEditorFlags(source.gameObject, flags & ~StaticEditorFlags.ContributeGI);
                source.enabled = false;
                fixedRenderers++;
            }

            var lights = All<Light>(scene);
            int bakedPointLights = 0;
            foreach (var light in lights)
            {
                var data = light.GetComponent<UniversalAdditionalLightData>();
                uint originalRenderingMask = data != null ? (uint)data.renderingLayers.value : 1u;
                if (light.type != LightType.Point || light.lightmapBakeType != LightmapBakeType.Realtime)
                {
                    if (data != null) data.renderingLayers = (RenderingLayerMask)(originalRenderingMask | StaticRenderingLayer);
                    continue;
                }
                var dynamicObject = new GameObject("Luz de modelos - " + light.name, typeof(Light));
                dynamicObject.transform.SetParent(light.transform, false);
                var dynamicLight = dynamicObject.GetComponent<Light>();
                EditorUtility.CopySerialized(light, dynamicLight);
                if (data != null)
                {
                    var dynamicData = dynamicObject.GetComponent<UniversalAdditionalLightData>();
                    if (dynamicData == null) dynamicData = dynamicObject.AddComponent<UniversalAdditionalLightData>();
                    EditorUtility.CopySerialized(data, dynamicData);
                    dynamicData.renderingLayers = (RenderingLayerMask)originalRenderingMask;
                }
                dynamicLight.lightmapBakeType = LightmapBakeType.Realtime;
                dynamicLight.cullingMask = light.cullingMask & ~(1 << StaticGeometryLayer);
                light.lightmapBakeType = LightmapBakeType.Baked;
                // Las sombras de luces adicionales están desactivadas en el perfil actual.
                light.shadows = LightShadows.None;
                if (data != null) data.renderingLayers = (RenderingLayerMask)(originalRenderingMask | StaticRenderingLayer);
                bakedPointLights++;
            }
            foreach (var probe in All<ReflectionProbe>(scene))
            {
                if (probe.bakedTexture == null) continue;
                probe.customBakedTexture = probe.bakedTexture;
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
            }
            if (TriangleCount(scene) != baselineTriangles || All<Collider>(scene).Length != baselineColliders)
                throw new InvalidOperationException("El ensayo debe conservar la geometría visible y los colliders.");
            RecordPrefabChanges(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssetIfDirty(settings);
            Write("preparation.json", new { scene = scene.path, fixedRenderers, bakedPointLights,
                baselineTriangles, baselineColliders, texelsPerMeter = settings.lightmapResolution,
                directSamples = settings.directSampleCount, indirectSamples = settings.indirectSampleCount,
                originalSceneModified = false, originalPackageReplaced = false });
            Lightmapping.bakeCompleted -= BakeFinished;
            Lightmapping.bakeCompleted += BakeFinished;
            Write("status.json", new { phase = "baking", utc = DateTime.UtcNow.ToString("o") });
            if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("Unity no pudo iniciar el cálculo de iluminación.");
        }

        private static void BakeFinished()
        {
            Lightmapping.bakeCompleted -= BakeFinished;
            try
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.path != TrialScene) throw new InvalidOperationException("La escena cambió durante el horneado.");
                var path = Lightmapping.lightingDataAsset != null ? AssetDatabase.GetAssetPath(Lightmapping.lightingDataAsset) : "";
                if (!path.StartsWith(Folder + "/", StringComparison.Ordinal) || LightmapSettings.lightmaps.Length == 0)
                    throw new InvalidOperationException("El horneado no produjo datos independientes para la copia: " + path);
                RenderSettings.ambientProbe = baselineAmbient;
                Lightmapping.lightingDataAsset.SetAmbientProbe(baselineAmbient);
                RecordPrefabChanges(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                if (Lightmapping.lightingDataAsset != null) AssetDatabase.SaveAssetIfDirty(Lightmapping.lightingDataAsset);
                Write("status.json", new { phase = "baked", utc = DateTime.UtcNow.ToString("o"),
                    lightmaps = LightmapSettings.lightmaps.Length, lightingData = path,
                    activeTriangles = TriangleCount(scene), colliders = All<Collider>(scene).Length });
            }
            catch (Exception exception)
            {
                Write("status.json", new { phase = "bake_failed", error = exception.ToString() });
                Debug.LogException(exception);
            }
        }

        public static void RebakePreservingOverrides()
        {
            if (Lightmapping.isRunning) throw new InvalidOperationException("Espera al horneado actual.");
            EditorApplication.delayCall -= Build;
            EditorApplication.update -= Build;
            EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            baselineAmbient = RenderSettings.ambientProbe;
            var originalProbe = All<ReflectionProbe>(SceneManager.GetActiveScene()).FirstOrDefault();
            var originalCube = originalProbe != null ? originalProbe.bakedTexture : null;
            var scene = EditorSceneManager.OpenScene(TrialScene, OpenSceneMode.Single);
            foreach (var child in All<MeshRenderer>(scene).Where(r => r.name.StartsWith("Luz fija -", StringComparison.Ordinal)))
            {
                var source = child.transform.parent.GetComponent<MeshRenderer>();
                if (source == null) continue;
                source.enabled = false;
                GameObjectUtility.SetStaticEditorFlags(source.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(source.gameObject) & ~StaticEditorFlags.ContributeGI);
                child.gameObject.layer = StaticGeometryLayer;
                child.renderingLayerMask = StaticRenderingLayer;
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(child.gameObject) | StaticEditorFlags.ContributeGI);
            }
            foreach (var light in All<Light>(scene))
            {
                var data = light.GetComponent<UniversalAdditionalLightData>();
                bool dynamic = light.name.StartsWith("Luz de modelos -", StringComparison.Ordinal);
                if (light.enabled && light.gameObject.activeInHierarchy
                    && light.name.StartsWith("Point Light", StringComparison.Ordinal))
                {
                    light.lightmapBakeType = LightmapBakeType.Baked;
                    light.shadows = LightShadows.None;
                }
                if (data != null) data.renderingLayers = (RenderingLayerMask)(dynamic ? 1u : 3u);
                if (dynamic) light.cullingMask &= ~(1 << StaticGeometryLayer);
            }
            foreach (var probe in All<ReflectionProbe>(scene))
            {
                if (originalCube == null) continue;
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                probe.customBakedTexture = originalCube;
            }
            baselineTriangles = TriangleCount(scene);
            baselineColliders = All<Collider>(scene).Length;
            RecordPrefabChanges(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            scene = EditorSceneManager.OpenScene(TrialScene, OpenSceneMode.Single);
            if (All<Light>(scene).Count(l => l.enabled && l.gameObject.activeInHierarchy
                    && l.name.StartsWith("Point Light", StringComparison.Ordinal)
                    && l.lightmapBakeType == LightmapBakeType.Baked) != 6)
                throw new InvalidOperationException("La copia no conservó las seis luces precalculadas.");
            Lightmapping.bakeCompleted -= BakeFinished;
            Lightmapping.bakeCompleted += BakeFinished;
            Write("build-status.json", new { phase = "waiting_for_bake" });
            Write("status.json", new { phase = "baking", retry = "prefab_overrides_verified", utc = DateTime.UtcNow.ToString("o") });
            if (!Lightmapping.BakeAsync()) throw new InvalidOperationException("No se pudo iniciar el horneado.");
        }

        private static void RecordPrefabChanges(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                Record(transform.gameObject);
                foreach (var component in transform.GetComponents<Component>()) if (component != null) Record(component);
            }
        }

        private static void Record(UnityEngine.Object value)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(value) && PrefabUtility.GetCorrespondingObjectFromSource(value) != null)
                PrefabUtility.RecordPrefabInstancePropertyModifications(value);
        }

        [MenuItem("Capstone 2/Pruebas de rendimiento/Compilar APK de iluminación")]
        public static void ScheduleBuild()
        {
            if (Lightmapping.isRunning || SceneManager.GetActiveScene().path != TrialScene)
                throw new InvalidOperationException("Abre la copia y espera a que termine el horneado.");
            if (LightmapSettings.lightmaps.Length == 0) throw new InvalidOperationException("La copia no tiene iluminación precalculada.");
            Write("build-status.json", new { phase = "scheduled", utc = DateTime.UtcNow.ToString("o") });
            EditorApplication.update -= Build;
            EditorApplication.update += Build;
        }

        private static void Build()
        {
            EditorApplication.update -= Build;
            string identifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            string product = PlayerSettings.productName;
            try
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, TrialPackage);
                PlayerSettings.productName = "Capstone 2 - Prueba de iluminación";
                Directory.CreateDirectory(Path.GetDirectoryName(Apk));
                Write("build-status.json", new { phase = "building", utc = DateTime.UtcNow.ToString("o") });
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { TrialScene }, locationPathName = Apk, target = BuildTarget.Android,
                    options = BuildOptions.CompressWithLz4HC
                });
                Write("build-status.json", new { phase = report.summary.result == BuildResult.Succeeded ? "succeeded" : "failed",
                    result = report.summary.result.ToString(), errors = report.summary.totalErrors,
                    warnings = report.summary.totalWarnings, seconds = report.summary.totalTime.TotalSeconds,
                    apk = Apk, package = TrialPackage });
            }
            catch (Exception exception)
            {
                Write("build-status.json", new { phase = "failed", error = exception.ToString() });
                Debug.LogException(exception);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, identifier);
                PlayerSettings.productName = product;
                AssetDatabase.SaveAssets();
                EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            }
        }

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static long TriangleCount(Scene scene) => All<MeshRenderer>(scene)
            .Where(r => r.enabled && r.gameObject.activeInHierarchy)
            .Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null)
            .Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount)
                .Where(i => f.sharedMesh.GetTopology(i) == MeshTopology.Triangles)
                .Sum(i => (long)f.sharedMesh.GetIndexCount(i) / 3));

        private static void Write(string file, object report)
        {
            Directory.CreateDirectory(ReportFolder);
            File.WriteAllText(Path.Combine(ReportFolder, file), JsonConvert.SerializeObject(report, Formatting.Indented));
        }
    }
}
