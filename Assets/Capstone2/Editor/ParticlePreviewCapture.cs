using System.IO;
using UnityEditor;
using UnityEngine;

namespace Capstone2.EditorTools
{
    /// Renderiza cada prefab de Prefabs/Particulas a un PNG en Temp/ParticleColorQA para revisar materiales y texturas.
    public static class ParticlePreviewCapture
    {
        [MenuItem("Capstone 2/Capturar vista previa de partículas")]
        public static void Capture()
        {
            const string outDir = "Temp/ParticleColorQA";
            Directory.CreateDirectory(outDir);
            var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Capstone2/Prefabs/Particulas" });
            int count = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                var util = new PreviewRenderUtility();
                try
                {
                    var go = (GameObject)Object.Instantiate(prefab);
                    foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true)) b.enabled = false;
                    util.AddSingleGO(go);
                    var renderers = go.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) continue;
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    float radius = Mathf.Max(bounds.extents.magnitude, 0.001f);
                    var cam = util.camera;
                    cam.fieldOfView = 30f;
                    cam.nearClipPlane = radius * 0.05f;
                    cam.farClipPlane = radius * 20f;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.82f, 0.84f, 0.86f, 1f);
                    var dir = Quaternion.Euler(20f, -35f, 0f) * Vector3.back;
                    cam.transform.position = bounds.center + dir * radius / Mathf.Sin(15f * Mathf.Deg2Rad);
                    cam.transform.LookAt(bounds.center);
                    util.lights[0].intensity = 1.2f;
                    util.lights[0].transform.rotation = Quaternion.Euler(40f, -30f, 0f);
                    util.lights[1].intensity = 0.6f;
                    util.ambientColor = new Color(0.35f, 0.35f, 0.38f);
                    util.BeginStaticPreview(new Rect(0, 0, 512, 512));
                    util.Render(true);
                    var tex = util.EndStaticPreview();
                    File.WriteAllBytes(Path.Combine(outDir, Path.GetFileNameWithoutExtension(path) + ".png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    count++;
                }
                finally { util.Cleanup(); }
            }
            Debug.Log($"CAPSTONE2: {count} vistas previas de partículas guardadas en {outDir}.");
        }
    }
}
