using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Capstone2.Editor
{
    // La lista y las fuentes revisadas se conservan en Data/MicroscopeCatalog.json.
    public static class CuratedCatalogSetup
    {
        public const string ManifestPath = "Assets/Capstone2/Data/MicroscopeCatalog.json";
        private const string DataFolder = "Assets/Capstone2/ScriptableObjects/";
        [Serializable] public sealed class Manifest
        {
            public string reviewedOn;
            public Source[] sources;
            public Particle[] particles;
            public Entry[] samples;
        }
        [Serializable] public sealed class Source
        {
            public string id, title, year, url, use;
        }
        [Serializable] public sealed class Particle
        {
            public string key, name, health, description;
            public string[] sources;
            // Fechas (yyyy-MM-dd) de las fotografías de referencia de modelos 3D que no están en la lista del microscopio.
            public string[] photos;
        }
        [Serializable] public sealed class Entry
        {
            public int listPosition;
            public string id, fileName, date, health, listEntry, description;
            public string[] particles;
        }

        public static Manifest ReadManifest() => JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));

        [MenuItem("Capstone 2/Aplicar lista de muestras y fuentes revisadas")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de aplicar el catálogo.");
            var data = ReadManifest();
            var repository = AssetDatabase.LoadAssetAtPath<SampleRepository>(DataFolder + "SampleRepository.asset");
            if (repository == null || data.samples == null || data.samples.Length == 0
                || data.samples.Select(s => s.id).Distinct().Count() != data.samples.Length)
                throw new InvalidDataException("El catálogo revisado debe contener muestras con identificadores distintos.");
            // Verifica todo antes de modificar datos.
            foreach (var row in data.samples)
            {
                var sample = AssetDatabase.LoadAssetAtPath<SampleData>(DataFolder + row.id + ".asset");
                if (sample == null || !File.Exists("Assets/Imagenes Microscopio Bolaños/" + row.fileName)
                    || !File.Exists("Assets/Capstone2/Resources/Capstone2Photos/U" + row.id + ".jpg"))
                    throw new FileNotFoundException("Falta la muestra o su fotografía: " + row.id);
                DateTime.ParseExact(row.date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                foreach (var key in row.particles) data.particles.Single(p => p.key == key);
            }
            foreach (var row in data.samples)
            {
                var sample = AssetDatabase.LoadAssetAtPath<SampleData>(DataFolder + row.id + ".asset");
                sample.sampleParticles = string.Join(", ", row.particles.Select(k => data.particles.Single(p => p.key == k).name));
                sample.sampleDate = FormatDate(row.date);
                sample.listEntry = row.listEntry;
                sample.displayName = sample.id + " · " + sample.sampleParticles;
                sample.description = string.IsNullOrWhiteSpace(row.description)
                    ? "Composición indicada en la lista proporcionada por el usuario: " + sample.sampleParticles + "."
                    : row.description;
                sample.category = "Muestra de aire";
                sample.originalImageFile = "Assets/Imagenes Microscopio Bolaños/" + row.fileName;
                sample.imageResourcePath = "Capstone2Photos/U" + row.id;
                sample.microscopyImage = null;
                sample.documentedHealthEffects = row.health;
                sample.scientificSource = SourceText(data, row.particles);
                sample.environmentalInformation = "Identificación y contexto: lista.txt proporcionada por el usuario. La fotografía no mide la concentración en el aire.";
                sample.validationStatus = row.particles.Contains("spiny") || row.particles.Contains("diatripella")
                    ? "Composición según lista del usuario; identidad de la espora pendiente de confirmar."
                    : "Composición según lista del usuario; efectos generales documentados en la bibliografía.";
                sample.credits = "Identificación: lista.txt del usuario. Fecha extraída del nombre del archivo original.";
                sample.updatedDate = data.reviewedOn;
                EditorUtility.SetDirty(sample);
                AssetDatabase.SaveAssetIfDirty(sample);
            }
            repository.SetSamples(data.samples.Select(row => AssetDatabase.LoadAssetAtPath<SampleData>(DataFolder + row.id + ".asset")));
            EditorUtility.SetDirty(repository);
            AssetDatabase.SaveAssetIfDirty(repository);

            var active = SceneManager.GetActiveScene();
            foreach (var path in new[] { "Assets/Capstone2/Scenes/Capstone2- Main Scene.unity", "Assets/Capstone2/Scenes/CapstoneVR_Prototype.unity" })
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                ConfigureScene(scene, data);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se pudo guardar " + path);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            Debug.Log($"CAPSTONE2: {data.samples.Length} muestras aplicadas; información del microscopio y coincidencias 3D actualizadas.");
        }

        // Partículas que solo tienen modelo 3D (no están en la lista del microscopio); sus datos vienen del manifiesto.
        private static readonly string[] ModelOnlyKeys = { "arthroconidia", "cercospora_puccinia", "spegazzinia", "stemphylium", "zygosporium", "mite" };

        // Crédito de una línea al final del panel 3D.
        private static string ModelCredit(string displayName) => displayName == "Ácaro"
            ? "Modelo 3D reutilizado del proyecto Air Quality VR (Software Engineering)."
            : "Modelo 3D: Marco A. Carrasquillo, a partir de fotografías de microscopio (Meshy).";

        public static string FormatDate(string isoDate) => DateTime.ParseExact(isoDate, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            .ToString("d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-PR"));

        private static string SourceText(Manifest data, string[] keys)
        {
            var ids = keys.SelectMany(k => data.particles.Single(p => p.key == k).sources).Distinct();
            return string.Join("\n\n", ids.Select(id => {
                var s = data.sources.Single(source => source.id == id);
                return s.id + " · " + s.title + " (" + s.year + ")\n" + s.url;
            }));
        }

        private static void ConfigureScene(Scene scene, Manifest data)
        {
            foreach (var viewer in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MicroscopeImageViewer>(true)))
            {
                if (viewer.image == null || viewer.status == null) continue;
                SetRect((RectTransform)viewer.image.transform.parent, 40, 135, 780, 555);
                SetRect(viewer.status.rectTransform, 40, 710, 780, 45);
                var parent = viewer.status.transform.parent;
                var details = parent.Find("SampleDetails");
                if (details == null)
                {
                    var go = new GameObject("SampleDetails", typeof(RectTransform), typeof(Text));
                    go.layer = viewer.status.gameObject.layer;
                    go.transform.SetParent(parent, false);
                    details = go.transform;
                }
                viewer.details = details.GetComponent<Text>();
                SetRect(viewer.details.rectTransform, 855, 135, 535, 620);
                viewer.details.font = viewer.status.font;
                viewer.details.fontSize = 24;
                viewer.details.color = Color.white;
                viewer.details.alignment = TextAnchor.UpperLeft;
                viewer.details.horizontalOverflow = HorizontalWrapMode.Wrap;
                viewer.details.verticalOverflow = VerticalWrapMode.Truncate;
                viewer.details.lineSpacing = 1.05f;
                viewer.details.raycastTarget = false;
                viewer.details.text = "";
            }
            foreach (var viewer in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ParticleModelViewer>(true)))
            {
                // El modelo sin identificar se excluye de la cámara y del catálogo compartido con AR.
                viewer.catalog = viewer.catalog.Where(model => model != null && model.displayName != "Muestra 002").ToArray();
                foreach (var model in viewer.catalog)
                {
                    string[] keys;
                    switch (model.displayName)
                    {
                        case "Ascosporas": keys = new[] { "ascospores" }; break;
                        case "Cristales de sal": keys = new[] { "salt" }; break;
                        case "Curvularia": keys = new[] { "curvularia" }; break;
                        case "Espora espinosa": keys = new[] { "spiny" }; break;
                        case "Hifas": keys = new[] { "hyphae" }; break;
                        case "Polen": keys = new[] { "pollen", "cecropia", "pinus" }; break;
                        case "Torula": keys = new[] { "torula" }; break;
                        case "Alternaria": keys = new[] { "alternaria" }; break;
                        case "Arthroconidias": keys = new[] { "arthroconidia" }; break;
                        case "Cercospora": case "Cercospora o Puccinia (por confirmar)": keys = new[] { "cercospora_puccinia" }; break;
                        case "Nigrosporas": case "Nigrospora": keys = new[] { "nigrospora" }; break;
                        case "Spegazzinia": keys = new[] { "spegazzinia" }; break;
                        case "Stemphilium": case "Stemphylium": keys = new[] { "stemphylium" }; break;
                        case "Zygosporium": keys = new[] { "zygosporium" }; break;
                        case "Muestra 005 · Ácaro": case "Ácaro": keys = new[] { "mite" }; break;
                        default: continue;
                    }
                    if (keys.Length == 1 && ModelOnlyKeys.Contains(keys[0]))
                    {
                        // Modelos 3D fuera de la lista del microscopio: nombre corregido y fechas de sus fotografías de referencia.
                        var particle = data.particles.Single(p => p.key == keys[0]);
                        model.displayName = particle.name;
                        model.description = particle.description;
                        model.healthEffects = particle.health;
                        model.sampleReferences = string.Join("\n", (particle.photos ?? new string[0]).Select(iso => "Fotografía de referencia · "
                            + DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd/MM/yyyy")));
                        model.source = SourceText(data, keys);
                        model.credits = ModelCredit(model.displayName);
                        continue;
                    }
                    model.description = model.displayName == "Polen"
                        ? "El polen transporta las células reproductoras masculinas de las plantas. La lista incluye polen sin identificar, de yagrumo y de pino; este modelo ilustra polen en general y no distingue esas especies."
                        : string.Join("\n\n", keys.Select(k => data.particles.Single(p => p.key == k).description));
                    if (keys.Length == 1 && keys[0] == "nigrospora") model.displayName = "Nigrospora";
                    model.healthEffects = string.Join("\n\n", keys.Select(k => data.particles.Single(p => p.key == k).health));
                    model.sampleReferences = string.Join("\n", data.samples.Where(s => s.particles.Intersect(keys).Any())
                        .Select(s => s.id + " · " + DateTime.ParseExact(s.date, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("dd/MM/yyyy")));
                    model.source = SourceText(data, keys);
                    if (string.IsNullOrWhiteSpace(model.source))
                        model.source = "Identificación morfológica según lista.txt del usuario. Falta identificar el organismo para atribuirle efectos específicos en la salud.";
                    model.credits = ModelCredit(model.displayName);
                }
                EditorUtility.SetDirty(viewer);
            }
            SaharanDustSetup.ConfigureScene(scene);
        }

        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}

