using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor.Events;

namespace Capstone2.Editor
{
    // Modelo y ficha originales de AirQualityVR-Collab; procedencia en SaharanDust.json.
    public static class SaharanDustSetup
    {
        public const string DataPath = "Assets/Capstone2/Data/SaharanDust.json";
        public const string ModelPath = "Assets/Capstone2/Models/PolvoSahara/Polvo.fbx";
        public const string MaterialPath = "Assets/Capstone2/Models/PolvoSahara/PolvoSahara_Original.mat";
        public const string MineralMaterialPath = "Assets/Capstone2/Models/PolvoSahara/PolvoSahara_Mineral.mat";
        public const string PrefabPath = "Assets/Capstone2/Prefabs/Particulas/Particula_PolvoSahara.prefab";

        public static ParticleModelEntry ReadEntry()
        {
            var entry = JsonUtility.FromJson<ParticleModelEntry>(File.ReadAllText(DataPath));
            entry.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (entry.prefab == null || string.IsNullOrWhiteSpace(entry.displayName)
                || string.IsNullOrWhiteSpace(entry.description) || string.IsNullOrWhiteSpace(entry.healthEffects))
                throw new InvalidDataException("Falta el prefab o la ficha original del polvo del Sahara.");
            if (entry.descriptionPages == null || entry.descriptionPages.Length == 0
                || string.Join(" ", entry.descriptionPages) != entry.description)
                throw new InvalidDataException("Las páginas deben conservar la descripción original completa.");
            return entry;
        }

        [MenuItem("Capstone 2/Añadir polvo del Sahara original")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de añadir el polvo del Sahara.");
            SaharanDustAppearance.CreateMaterial();
            CreatePrefab();
            ReadEntry();
            var active = SceneManager.GetActiveScene();
            try
            {
                foreach (var path in new[] { ChemistrySceneBuilder.ScenePath, PrototypeBuilder.ScenePath })
                {
                    var scene = SceneManager.GetSceneByPath(path);
                    bool opened = !scene.IsValid() || !scene.isLoaded;
                    if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    try
                    {
                        ConfigureScene(scene);
                        EditorSceneManager.MarkSceneDirty(scene);
                        if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se pudo guardar " + path);
                    }
                    finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
                }
            }
            finally { if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active); }
            Debug.Log("CAPSTONE2: polvo del Sahara original añadido al catálogo 3D y compartido con realidad aumentada.");
        }

        private static void CreatePrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(MineralMaterialPath);
            if (model == null || material == null) throw new FileNotFoundException("Falta el modelo o el material original del Sahara.");
            var root = new GameObject("Particula_PolvoSahara");
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                // Escala original; el acabado mineral se deriva de la descripción conservada.
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one * 0.7f;
                var renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) throw new InvalidDataException("El FBX del Sahara no contiene geometría visible.");
                foreach (var renderer in renderers)
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, PrefabPath) == null)
                    throw new IOException("No se pudo crear el prefab del polvo del Sahara.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        public static void ConfigureScene(Scene scene)
        {
            var viewers = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ParticleModelViewer>(true)).ToArray();
            foreach (var viewer in viewers)
            {
                Undo.RecordObject(viewer, "Añadir polvo del Sahara");
                viewer.catalog = Upsert(viewer.catalog);
                ConfigureCatalogButton(scene, viewer);
                EditorUtility.SetDirty(viewer);
            }
            foreach (var experience in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MixedRealityExperience>(true)))
            {
                Undo.RecordObject(experience, "Compartir polvo del Sahara con AR");
                if (experience.catalog != null && experience.catalog.Length > 0) experience.catalog = Upsert(experience.catalog);
                else if (experience.catalogSource == null) experience.catalogSource = viewers.Single();
                EditorUtility.SetDirty(experience);
            }
        }

        private static void ConfigureCatalogButton(Scene scene, ParticleModelViewer viewer)
        {
            var buttons = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true))
                .Where(b => b.transform.parent != null && b.transform.parent.name == "Lista de partículas"
                    && Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i =>
                        b.onClick.GetPersistentTarget(i) == viewer && b.onClick.GetPersistentMethodName(i) == "ShowTechnical"))
                .ToArray();
            // El prototipo anterior usa navegación anterior/siguiente y no tiene esta lista.
            if (buttons.Length == 0) return;
            int index = Array.FindIndex(viewer.catalog, e => e != null && e.prefab == AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            var button = buttons.FirstOrDefault(b => b.GetComponentInChildren<Text>(true).text.EndsWith(". Polvo del Sahara", StringComparison.Ordinal));
            if (button == null)
            {
                button = UnityEngine.Object.Instantiate(buttons[0], buttons[0].transform.parent);
                button.name = "Partícula - Polvo del Sahara";
                Undo.RegisterCreatedObjectUndo(button.gameObject, "Añadir botón del Sahara al catálogo");
            }
            Undo.RecordObject(button, "Vincular selección del Sahara");
            button.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddIntPersistentListener(button.onClick, viewer.ShowTechnical, index);
            var label = button.GetComponentInChildren<Text>(true);
            Undo.RecordObject(label, "Numerar polvo del Sahara");
            label.text = (index + 1) + ". " + viewer.catalog[index].displayName;
            int rows = Mathf.CeilToInt(viewer.catalog.Length / 2f);
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(30 + (index / rows) * 300, -110 - (index % rows) * 94);
            EditorUtility.SetDirty(button);
            EditorUtility.SetDirty(label);
        }

        private static ParticleModelEntry[] Upsert(ParticleModelEntry[] catalog)
        {
            var entry = ReadEntry();
            var entries = (catalog ?? new ParticleModelEntry[0]).ToList();
            int index = entries.FindIndex(e => e != null && (e.prefab == entry.prefab || e.displayName == entry.displayName));
            if (index < 0) entries.Add(entry);
            else entries[index] = entry;
            return entries.ToArray();
        }
    }
}
