using System.IO;
using UnityEditor;
using UnityEngine;

namespace Capstone2.Editor
{
    // Textura mineral procedural: arcillas ocres, cuarzo claro y zonas de óxidos rojizos.
    // Representación educativa basada en la ficha; no codifica proporciones químicas medidas.
    public static class SaharanDustAppearance
    {
        private const int Size = 512;
        private const string Folder = "Assets/Capstone2/Models/PolvoSahara/";

        public static void CreateMaterial()
        {
            var albedo = new Color32[Size * Size];
            var normal = new Color32[albedo.Length];
            var mask = new Color32[albedo.Length];
            var height = new float[albedo.Length];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float u = x / (float)Size, v = y / (float)Size;
                float clay = Noise(u, v, 7f);
                float iron = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.73f, Noise(u + 0.17f, v + 0.31f, 11f)));
                float grain = Noise(u, v, 76f);
                float fine = Hash(x, y);
                var color = Color.Lerp(new Color(0.62f, 0.39f, 0.20f), new Color(0.88f, 0.70f, 0.43f), clay);
                color = Color.Lerp(color, new Color(0.65f, 0.25f, 0.105f), iron * 0.7f);
                color *= 0.86f + grain * 0.24f + fine * 0.09f;
                // Granos claros dispersos; el conjunto conserva una base terrosa cálida.
                if (fine > 0.968f) color = Color.Lerp(color, new Color(0.91f, 0.84f, 0.66f), 0.7f);
                color.a = 1f;
                albedo[i] = color;
                height[i] = grain * 0.65f + fine * 0.35f;
                // R=metallic (0), G=oclusión, A=suavidad; el material multiplica A por 0.14.
                mask[i] = new Color(0f, 0.72f + height[i] * 0.28f, 0f, 0.45f + (1f - height[i]) * 0.5f);
            }
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = height[y * Size + (x + Size - 1) % Size] - height[y * Size + (x + 1) % Size];
                float dy = height[((y + Size - 1) % Size) * Size + x] - height[((y + 1) % Size) * Size + x];
                var n = new Vector3(dx * 1.8f, dy * 1.8f, 1f).normalized;
                normal[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            var baseMap = WriteTexture("PolvoSahara_BaseColor.png", albedo, false, false);
            var normalMap = WriteTexture("PolvoSahara_Normal.png", normal, true, true);
            var mineralMask = WriteTexture("PolvoSahara_MineralMask.png", mask, true, false);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SaharanDustSetup.MineralMaterialPath);
            if (material == null)
            {
                var original = AssetDatabase.LoadAssetAtPath<Material>(SaharanDustSetup.MaterialPath);
                if (original == null) throw new FileNotFoundException("Falta el material de origen del Sahara.");
                material = new Material(original) { name = "PolvoSahara_Mineral" };
                AssetDatabase.CreateAsset(material, SaharanDustSetup.MineralMaterialPath);
            }
            material.SetTexture("_BaseMap", baseMap);
            material.SetTexture("_MainTex", baseMap);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.SetTexture("_BumpMap", normalMap);
            material.SetFloat("_BumpScale", 0.55f);
            material.SetTexture("_MetallicGlossMap", mineralMask);
            material.SetTexture("_OcclusionMap", mineralMask);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.14f);
            material.SetFloat("_OcclusionStrength", 0.4f);
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }

        private static Texture2D WriteTexture(string name, Color32[] pixels, bool linear, bool normal)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, linear);
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply();
                File.WriteAllBytes(Folder + name, texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(Folder + name, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + name);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !linear;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = Size;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name);
        }

        private static float Noise(float u, float v, float frequency)
        {
            u = Mathf.Repeat(u, 1f); v = Mathf.Repeat(v, 1f);
            float a = Mathf.PerlinNoise(17f + u * frequency, 31f + v * frequency);
            float b = Mathf.PerlinNoise(17f + (u - 1f) * frequency, 31f + v * frequency);
            float c = Mathf.PerlinNoise(17f + u * frequency, 31f + (v - 1f) * frequency);
            float d = Mathf.PerlinNoise(17f + (u - 1f) * frequency, 31f + (v - 1f) * frequency);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + y * 668265263 + 17);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffu) / 65535f;
            }
        }
    }
}
