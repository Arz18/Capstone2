using System;
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace Capstone2.Editor
{
    public static class ChemistrySceneBuilder
    {
        public const string ScenePath = "Assets/Capstone2/Scenes/CapstoneVR_ChemistryLab.unity";
        private const string PackScene = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Capstone 2/Crear escena Chemistry Lab")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("La escena Chemistry Lab ya existe. Ábrela sin sobrescribirla.");
            if (!AssetDatabase.CopyAsset(PackScene, ScenePath))
                throw new InvalidOperationException("No se pudo copiar la escena URP del pack.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            Populate();
        }

        // Also accepts a fresh copy of the pack scene created through AssetDatabase.CopyAsset.
        public static void Populate()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ScenePath)
                throw new InvalidOperationException("Abre la copia de Chemistry Lab en Edit Mode.");
            if (scene.GetRootGameObjects().Any(root => root.name == "Capstone2 Systems"))
                throw new InvalidOperationException("Los módulos ya fueron trasladados; no se duplicarán.");

            var authorRoots = scene.GetRootGameObjects();
            var environment = new GameObject("Chemistry Lab - Entorno del pack").transform;
            var lighting = new GameObject("Chemistry Lab - Iluminación del pack").transform;
            foreach (var root in authorRoots)
            {
                if (root.GetComponent<Camera>() != null)
                {
                    root.name = "Cámara de referencia del pack (inactiva)";
                    root.SetActive(false);
                    root.transform.SetParent(lighting, true);
                }
                else if (root.GetComponent<Light>() != null || root.GetComponent<ReflectionProbe>() != null
                    || root.GetComponent<UnityEngine.Rendering.Volume>() != null) root.transform.SetParent(lighting, true);
                else root.transform.SetParent(environment, true);
            }

            CopyModuleGraph(scene);
            var micro = scene.GetRootGameObjects().First(root => root.name == "Estación 01 - Microscopio");
            foreach (Transform child in micro.transform.Cast<Transform>().ToArray())
                if (child.name == "Mesa del microscopio" || child.name == "Pata de mesa") UnityEngine.Object.DestroyImmediate(child.gameObject);
            micro.transform.SetPositionAndRotation(new Vector3(2.84f, 1.545f, -3.85f), Quaternion.identity);
            micro.GetComponentInChildren<MicroscopeController>(true).transform.localPosition = Vector3.zero;
            var microscopeCanvas = micro.GetComponentsInChildren<Canvas>(true).First().transform;
            microscopeCanvas.localPosition = new Vector3(1.65f, 0.95f, 0.25f);
            microscopeCanvas.localScale = Vector3.one * 0.0016f;

            var particles = scene.GetRootGameObjects().First(root => root.name == "Estación 02 - Partículas 3D");
            particles.transform.SetPositionAndRotation(new Vector3(-14.2f, 0.22f, -11.25f), Quaternion.Euler(0, 225, 0));
            var modelViewer = particles.GetComponent<ParticleModelViewer>();
            modelViewer.displaySize = 1f;
            modelViewer.displayRoot.localPosition = new Vector3(0.85f, 1.85f, 0.3f);
            particles.GetComponentInChildren<Canvas>(true).transform.localPosition = new Vector3(-0.9f, 1.8f, -0.3f);

            // Clear the working area inside the capsule while retaining the author's shell/counter.
            foreach (Transform root in environment)
            {
                var position = root.position;
                if ((root.name.StartsWith("Chair") || root.name.StartsWith("Stool_Chair"))
                    && Vector2.Distance(new Vector2(position.x, position.z), new Vector2(-14.2f, -11.47f)) < 4f)
                    root.gameObject.SetActive(false);
                if (root.name == "Microscopre (4)") root.gameObject.SetActive(false);
            }

            var collidableNames = new[] { "Table", "table", "shelf", "Shelf", "Chair", "Rack", "Door", "Roof", "Chemistry_Digital", "Chemistry Environment Base" };
            foreach (Transform root in environment)
            {
                if (!root.gameObject.activeSelf || !collidableNames.Any(name => root.name.Contains(name))) continue;
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                    var collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                }
            }

            Physics.SyncTransforms();
            var table = environment.Cast<Transform>().First(root => root.name == "Round_Table").GetComponent<Collider>();
            if (table.Raycast(new Ray(micro.transform.position + Vector3.up * 2, Vector3.down), out var tabletop, 4f))
                micro.transform.position = new Vector3(micro.transform.position.x, tabletop.point.y + 0.005f, micro.transform.position.z);

            var origin = scene.GetRootGameObjects().Select(root => root.GetComponent<XROrigin>()).First(item => item != null);
            origin.transform.SetPositionAndRotation(new Vector3(0.5f, 0.24f, -7.5f), Quaternion.Euler(0, 15, 0));
            origin.CameraFloorOffsetObject.transform.localPosition = new Vector3(0, 1.65f, 0);
            origin.Camera.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var floors = environment.Cast<Transform>().Where(root => root.name.StartsWith("Plane Floor")).ToArray();
            if (floors.Length != 4) throw new InvalidOperationException("Se esperaban cuatro secciones de piso del pack.");
            var surfaces = new List<MeshCollider>();
            foreach (var floor in floors)
            {
                var filter = floor.GetComponent<MeshFilter>();
                var collider = floor.GetComponent<MeshCollider>();
                if (collider == null) collider = floor.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                surfaces.Add(collider);
            }
            TeleportSetup.Configure(origin, surfaces[0]);
            var provider = origin.GetComponentInChildren<TeleportationProvider>(true);
            foreach (var floor in surfaces.Skip(1))
            {
                var area = floor.gameObject.AddComponent<TeleportationArea>();
                area.colliders.Clear();
                area.colliders.Add(floor);
                area.teleportationProvider = provider;
                area.interactionLayers = new InteractionLayerMask { value = 1 << 31 };
                area.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                area.filterSelectionByHitNormal = true;
                area.upNormalToleranceDegrees = 20f;
            }

            var welcome = scene.GetRootGameObjects().First(root => root.name == "Bienvenida e instrucciones");
            welcome.transform.SetPositionAndRotation(new Vector3(-0.8f, 1.9f, -5.8f), Quaternion.identity);
            welcome.transform.localScale = Vector3.one * 0.0018f;
            AddMarker("Acceso al microscopio", new Vector3(3.8f, 0.24f, -5.8f));
            AddMarker("Acceso a partículas", new Vector3(-10.7f, 0.24f, -7.97f));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            SetStartupScene();
            Debug.Log("CAPSTONE2: Chemistry Lab creado con iluminación del pack, microscopio, cápsula y locomoción XR.");
        }

        public static void SetStartupScene()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath)).ToArray();
            var profile = AssetDatabase.LoadAssetAtPath<UnityEditor.Build.Profile.BuildProfile>(
                "Assets/Capstone2/ScriptableObjects/CapstoneQuestAndroid.asset");
            if (profile == null) return;
            profile.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        private static void AddMarker(string name, Vector3 position)
        {
            var marker = new GameObject(name);
            marker.transform.position = position;
        }

        private static void CopyModuleGraph(Scene destination)
        {
            var preview = EditorSceneManager.OpenPreviewScene(PrototypeBuilder.ScenePath);
            try
            {
                var names = new[] { "Capstone2 Systems", "Estación 01 - Microscopio", "Estación 02 - Partículas 3D",
                    "XR Origin (XR Rig)", "EventSystem", "Bienvenida e instrucciones" };
                var map = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
                var components = new List<Component>();
                foreach (var name in names)
                {
                    var source = preview.GetRootGameObjects().First(root => root.name == name);
                    var clone = UnityEngine.Object.Instantiate(source);
                    clone.name = name;
                    SceneManager.MoveGameObjectToScene(clone, destination);
                    var from = source.GetComponentsInChildren<Transform>(true);
                    var to = clone.GetComponentsInChildren<Transform>(true);
                    for (int i = 0; i < from.Length; i++)
                    {
                        map[from[i].gameObject] = to[i].gameObject;
                        to[i].gameObject.hideFlags = HideFlags.None;
                        var sourceComponents = from[i].GetComponents<Component>();
                        var targetComponents = to[i].GetComponents<Component>();
                        for (int c = 0; c < sourceComponents.Length; c++)
                        {
                            if (sourceComponents[c] == null) continue;
                            map[sourceComponents[c]] = targetComponents[c];
                            components.Add(targetComponents[c]);
                        }
                    }
                }
                // Rebind cross-root UnityEvents, UI fields, repositories and rig references to the copies.
                foreach (var component in components)
                {
                    var serialized = new SerializedObject(component);
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var reference = property.objectReferenceValue;
                        if (reference != null && map.TryGetValue(reference, out var replacement)) property.objectReferenceValue = replacement;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
    }
}
