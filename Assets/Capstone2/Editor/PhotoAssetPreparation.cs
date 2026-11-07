using System.IO;
using UnityEditor;
using UnityEngine;

namespace Capstone2.Editor
{
    public static class PhotoAssetPreparation
    {
        [MenuItem("Capstone 2/Preparar copias JPG para Quest")]
        public static void Prepare() => PrepareRange(0, int.MaxValue);
        public static void PrepareRange(int start, int count)
        {
            const string folder = "Assets/Capstone2/Resources/Capstone2Photos";
            Directory.CreateDirectory(folder);
            var repository = AssetDatabase.LoadAssetAtPath<SampleRepository>("Assets/Capstone2/ScriptableObjects/SampleRepository.asset");
            if (repository == null) return;
            for (int i = start; i < repository.Samples.Count && i - start < count; i++)
            {
                var sample = repository.Samples[i];
                if (sample == null || string.IsNullOrEmpty(sample.originalImageFile) || !File.Exists(sample.originalImageFile)) continue;
                var resourceName = "U" + sample.id;
                var path = folder + "/" + resourceName + ".jpg";
                // Copia binaria auténtica; el importador optimiza la copia y conserva el JPG original.
                if (!File.Exists(path)) File.Copy(sample.originalImageFile, path);
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Default;
                // Evita el redimensionado independiente de ancho y alto a potencias de dos.
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.textureCompression = TextureImporterCompression.Compressed;
                var android = importer.GetPlatformTextureSettings("Android");
                android.overridden = true; android.maxTextureSize = 1024; android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
                importer.GetSourceTextureWidthAndHeight(out var width, out var height);
                sample.originalImageAspectRatio = height > 0 ? (float)width / height : 0;
                sample.imageResourcePath = "Capstone2Photos/" + resourceName;
                sample.microscopyImage = null;
                EditorUtility.SetDirty(sample);
                AssetDatabase.SaveAssetIfDirty(sample);
            }
            Debug.Log("CAPSTONE2: copias JPG preparadas a 1024 px; carga de una fotografía por selección.");
        }
    }
}
