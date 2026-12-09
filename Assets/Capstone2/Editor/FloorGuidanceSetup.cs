using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Capstone2.Editor
{
    // Señalización pintada: tres paradas y dos recorridos. No añade instrucciones ni colisiones.
    public static class FloorGuidanceSetup
    {
        public const string RootName = "Recorrido en el suelo";
        private const string MeshFolder = "Assets/Capstone2/Models/FloorGuidance";
        private const float RingRadius = 0.59f;
        private const float HalfLane = 0.30f;
        private static readonly Vector3 Micro = new Vector3(2.25f, 0, -5.35f);
        private static readonly Vector3 Magnification = new Vector3(-9.8f, 0, -7.4f);
        private static readonly Vector3 MixedReality = new Vector3(-12, 0, 6.7f);

        [MenuItem("Capstone 2/Colocar círculos y recorrido en el suelo")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre la escena principal y detén Play Mode.");
            var roots = scene.GetRootGameObjects();
            var floors = roots.SelectMany(r => r.GetComponentsInChildren<Collider>())
                .Where(c => c.name.StartsWith("Plane Floor", StringComparison.Ordinal)).ToArray();
            var origin = roots.SelectMany(r => r.GetComponentsInChildren<XROrigin>()).Single();
            var experience = roots.SelectMany(r => r.GetComponentsInChildren<MixedRealityExperience>()).Single();
            if (floors.Length != 4) throw new InvalidOperationException("Faltan las cuatro superficies del suelo.");
            Physics.SyncTransforms();
            var names = new[] { "Círculo - Microscopio", "Círculo - Magnificación", "Círculo - Realidad mixta" };
            var previous = roots.FirstOrDefault(r => r.name == RootName);
            var defaults = new[] { Micro, Magnification, MixedReality };
            // Las marcas guardan sus vértices en coordenadas del laboratorio. El centro
            // visible incluye cualquier desplazamiento que el usuario hizo en el Editor.
            var stops = names.Select((name, i) =>
            {
                var mark = previous != null ? previous.transform.Find(name) : null;
                var renderer = mark != null ? mark.GetComponent<Renderer>() : null;
                return Ground(renderer != null ? renderer.bounds.center : defaults[i], floors);
            }).ToArray();
            var first = Round(new[] { stops[0], new Vector3(0.4f, 0, -10.2f), new Vector3(-8.8f, 0, -10.2f), stops[1] });
            var second = Round(new[] { stops[1], new Vector3(-9.2f, 0, -6), new Vector3(-9.2f, 0, -0.5f),
                new Vector3(-11.8f, 0, 1), new Vector3(-11.8f, 0, 4.6f), stops[2] });
            var routes = new[] { first, second }.Select(route => route.Select(p => Ground(p, floors)).ToArray()).ToArray();
            int samples = 0;
            foreach (var point in stops) AssertClear(point, 0.62f, origin.transform);
            foreach (var route in routes)
                for (int i = 1; i < route.Length; i++)
                {
                    int count = Mathf.CeilToInt(Vector3.Distance(route[i - 1], route[i]) / 0.12f);
                    for (int n = 0; n <= count; n++)
                    {
                        var point = Ground(Vector3.Lerp(route[i - 1], route[i], n / (float)count), floors);
                        AssertClear(point, 0.38f, origin.transform);
                        samples++;
                    }
                }
            var textBefore = TextSnapshot(scene);
            int collidersBefore = roots.Sum(r => r.GetComponentsInChildren<Collider>(true).Length);
            if (previous != null) Undo.DestroyObjectImmediate(previous);
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Capstone2/Models", "FloorGuidance");
            var outline = Material("Contorno", new Color(0.018f, 0.055f, 0.085f));
            var paint = Material("Cian", new Color(0.035f, 0.72f, 0.85f));
            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Señalizar el suelo del laboratorio");
            var materials = new[] { outline, paint };
            var targets = new[] { new Vector3(2.84f, 0, -3.85f), new Vector3(-11.13f, 0, -6.99f), new Vector3(-12, 0, 10) };
            ConfigureStart(root.transform, origin, stops[0], targets[0]);
            for (int i = 0; i < stops.Length; i++)
            {
                var mesh = new PaintMesh();
                mesh.Ring(stops[i], RingRadius + 0.035f, RingRadius - 0.085f, 0);
                mesh.Ring(stops[i], RingRadius, RingRadius - 0.05f, 1);
                mesh.Ring(stops[i], 0.477f, 0.440f, 0);
                mesh.Ring(stops[i], 0.465f, 0.452f, 1);
                var direction = Vector3.ProjectOnPlane(targets[i] - stops[i], Vector3.up).normalized;
                mesh.Arrow(stops[i] + direction * 0.30f, direction, 0.20f, 0.19f);
                SaveMark(root.transform, names[i], "Stop" + (i + 1), mesh, materials);
            }
            for (int i = 0; i < routes.Length; i++)
            {
                var mesh = new PaintMesh();
                var path = Trim(routes[i], 0.68f);
                foreach (float side in new[] { -HalfLane, HalfLane })
                {
                    mesh.Ribbon(path, side, 0.10f, 0);
                    mesh.Ribbon(path, side, 0.042f, 1);
                }
                float length = Length(path);
                for (float distance = 0.5f; distance < length - 0.25f; distance += 1.4f)
                {
                    Vector3 direction;
                    var point = At(path, distance, out direction);
                    mesh.Arrow(point, direction, 0.43f, 0.28f);
                }
                SaveMark(root.transform, i == 0 ? "Ruta - Microscopio a magnificación" : "Ruta - Magnificación a realidad mixta",
                    "Route" + (i + 1), mesh, materials);
            }
            Undo.RecordObject(experience, "Ocultar señalización al entrar en realidad mixta");
            experience.laboratoryRoots = experience.laboratoryRoots.Where(r => r != null && r != root && r.name != RootName)
                .Concat(new[] { root }).ToArray();
            EditorUtility.SetDirty(experience);
            bool unchangedText = textBefore == TextSnapshot(scene);
            bool noColliders = collidersBefore == scene.GetRootGameObjects().Sum(r => r.GetComponentsInChildren<Collider>(true).Length);
            if (!unchangedText || !noColliders) throw new InvalidOperationException("La señalización debe conservar los textos y las colisiones existentes.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("No se pudo guardar la señalización.");
            Directory.CreateDirectory("Assets/Capstone2/Documentation");
            File.WriteAllText("Assets/Capstone2/Documentation/FloorGuidanceValidation.json", Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                utc = DateTime.UtcNow.ToString("o"), scene = scene.path,
                circles = stops.Select(p => new { p.x, p.y, p.z }).ToArray(),
                routes = routes.Select(route => route.Select(p => new { p.x, p.y, p.z }).ToArray()).ToArray(),
                routeLengths = routes.Select(Length).ToArray(), checkedWalkwaySamples = samples,
                routeClearanceRadius = 0.38f, stopClearanceRadius = 0.62f,
                instructionsAndAllUITextUnchanged = unchangedText, colliderCountUnchanged = noColliders,
                floorTextComponents = root.GetComponentsInChildren<Text>(true).Length,
                hiddenWithLaboratoryInMixedReality = experience.laboratoryRoots.Contains(root),
                initialCamera = new { origin.Camera.transform.position.x, origin.Camera.transform.position.y, origin.Camera.transform.position.z },
                initialCameraOverMicroscopeCircle = Vector2.Distance(new Vector2(origin.Camera.transform.position.x, origin.Camera.transform.position.z),
                    new Vector2(stops[0].x, stops[0].z)) < 0.001f,
                alignAfterInitialHeadTracking = origin.GetComponent<XRInitialPlacement>() != null
            }, Newtonsoft.Json.Formatting.Indented));
            AssetDatabase.ImportAsset("Assets/Capstone2/Documentation/FloorGuidanceValidation.json");
            Debug.Log("CAPSTONE2: tres círculos y dos rutas pintadas en el suelo; recorrido libre de muebles y puerta comprobado.");
        }

        private static void ConfigureStart(Transform root, XROrigin origin, Vector3 ground, Vector3 target)
        {
            var welcome = root.gameObject.scene.GetRootGameObjects().FirstOrDefault(r => r.name == "Bienvenida e instrucciones");
            if (welcome != null && welcome.transform.Find(ControllerInstructionsSetup.GuideName) != null)
                target = ControllerInstructionsSetup.OrientToViewer(welcome.transform, ground);
            var start = new GameObject("Inicio - Círculo del microscopio").transform;
            start.SetParent(root, false);
            start.SetPositionAndRotation(ground + Vector3.up * 0.019f,
                Quaternion.LookRotation(Vector3.ProjectOnPlane(target - ground, Vector3.up), Vector3.up));
            Undo.RecordObject(origin.transform, "Iniciar sobre el círculo del microscopio");
            origin.transform.SetPositionAndRotation(start.position, start.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(origin.transform);
            // Conserva la altura del visor y compensa cualquier pose local existente.
            Undo.RecordObject(origin.transform, "Centrar cámara sobre el nuevo círculo");
            float height = Vector3.Dot(origin.Camera.transform.position - origin.transform.position, Vector3.up);
            origin.MoveCameraToWorldLocation(start.position + Vector3.up * height);
            PrefabUtility.RecordPrefabInstancePropertyModifications(origin.transform);
            var placement = origin.GetComponent<XRInitialPlacement>();
            if (placement == null) placement = Undo.AddComponent<XRInitialPlacement>(origin.gameObject);
            Undo.RecordObject(placement, "Centrar el visor al recibir su pose inicial");
            placement.origin = origin;
            placement.startingPoint = start;
            EditorUtility.SetDirty(placement);
        }

        private static string TextSnapshot(Scene scene) => string.Join("\n", scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Text>(true)).OrderBy(t => t.GetInstanceID())
            .Select(t => t.GetInstanceID() + ":" + t.text));

        private static Vector3 Ground(Vector3 p, Collider[] floors)
        {
            foreach (var floor in floors)
                if (floor.Raycast(new Ray(new Vector3(p.x, 5, p.z), Vector3.down), out var hit, 8))
                    return new Vector3(p.x, hit.point.y, p.z);
            throw new InvalidOperationException("La ruta sale del suelo del laboratorio: " + p);
        }

        private static void AssertClear(Vector3 p, float radius, Transform origin)
        {
            float lower = radius > 0.5f ? 0.7f : 0.5f;
            var hit = Physics.OverlapCapsule(p + Vector3.up * lower, p + Vector3.up * 1.5f, radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !c.transform.IsChildOf(origin));
            if (hit != null) throw new InvalidOperationException("Recorrido obstruido en " + p + ": " + hit.name);
        }

        private static Material Material(string name, Color color)
        {
            string path = "Assets/Capstone2/Materials/Recorrido_" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("Falta el shader URP Unlit.");
                material = new Material(shader) { name = "Recorrido_" + name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SaveMark(Transform root, string name, string assetName, PaintMesh data, Material[] materials)
        {
            var mesh = data.Build(assetName);
            string path = MeshFolder + "/" + assetName + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) AssetDatabase.CreateAsset(mesh, path);
            else
            {
                // Actualiza también los buffers de renderizado: CopySerialized puede
                // dejar en pantalla los vértices anteriores hasta reimportar el asset.
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.subMeshCount = mesh.subMeshCount;
                for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i);
                existing.RecalculateBounds();
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = existing;
                EditorUtility.SetDirty(mesh);
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.layer = LayerMask.NameToLayer("Ignore Raycast");
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        private static Vector3[] Round(Vector3[] points)
        {
            var result = new List<Vector3> { points[0] };
            for (int i = 1; i < points.Length - 1; i++)
            {
                float cut = Mathf.Min(0.45f, Vector3.Distance(points[i - 1], points[i]) * 0.25f, Vector3.Distance(points[i], points[i + 1]) * 0.25f);
                var a = Vector3.MoveTowards(points[i], points[i - 1], cut);
                var b = Vector3.MoveTowards(points[i], points[i + 1], cut);
                for (int n = 0; n <= 10; n++)
                {
                    float t = n / 10f;
                    result.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * points[i] + t * t * b);
                }
            }
            result.Add(points[points.Length - 1]);
            return result.ToArray();
        }

        private static float Length(Vector3[] points)
        {
            float result = 0;
            for (int i = 1; i < points.Length; i++) result += Vector3.Distance(points[i - 1], points[i]);
            return result;
        }

        private static Vector3 At(Vector3[] points, float distance, out Vector3 direction)
        {
            for (int i = 1; i < points.Length; i++)
            {
                float segment = Vector3.Distance(points[i - 1], points[i]);
                if (distance <= segment || i == points.Length - 1)
                {
                    direction = (points[i] - points[i - 1]).normalized;
                    return Vector3.Lerp(points[i - 1], points[i], Mathf.Clamp01(distance / segment));
                }
                distance -= segment;
            }
            throw new InvalidOperationException("Recorrido vacío.");
        }

        private static Vector3[] Trim(Vector3[] points, float margin)
        {
            float total = Length(points);
            var result = new List<Vector3>();
            Vector3 direction;
            result.Add(At(points, margin, out direction));
            float current = 0;
            for (int i = 1; i < points.Length; i++)
            {
                current += Vector3.Distance(points[i - 1], points[i]);
                if (current > margin && current < total - margin) result.Add(points[i]);
            }
            result.Add(At(points, total - margin, out direction));
            return result.ToArray();
        }

        private sealed class PaintMesh
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<int>[] triangles = { new List<int>(), new List<int>() };

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
            {
                if (Vector3.Cross(b - a, c - a).y < 0) { var swap = b; b = c; c = swap; }
                float lift = material == 0 ? 0.010f : 0.013f;
                int start = vertices.Count;
                vertices.Add(a + Vector3.up * lift); vertices.Add(b + Vector3.up * lift); vertices.Add(c + Vector3.up * lift);
                triangles[material].Add(start); triangles[material].Add(start + 1); triangles[material].Add(start + 2);
            }

            private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
            { Triangle(a, b, c, material); Triangle(a, c, d, material); }

            public void Ring(Vector3 center, float outer, float inner, int material)
            {
                for (int i = 0; i < 96; i++)
                {
                    float a = i * Mathf.PI * 2 / 96, b = (i + 1) * Mathf.PI * 2 / 96;
                    var u = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var v = new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                    Quad(center + u * inner, center + u * outer, center + v * outer, center + v * inner, material);
                }
            }

            public void Ribbon(Vector3[] path, float offset, float width, int material)
            {
                var left = new Vector3[path.Length]; var right = new Vector3[path.Length];
                for (int i = 0; i < path.Length; i++)
                {
                    var direction = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var side = Vector3.Cross(Vector3.up, direction).normalized;
                    left[i] = path[i] + side * (offset - width * 0.5f);
                    right[i] = path[i] + side * (offset + width * 0.5f);
                }
                for (int i = 1; i < path.Length; i++) Quad(left[i - 1], right[i - 1], right[i], left[i], material);
            }

            public void Arrow(Vector3 p, Vector3 forward, float length, float width)
            {
                var side = Vector3.Cross(Vector3.up, forward).normalized;
                for (int material = 0; material < 2; material++)
                {
                    float extra = material == 0 ? 0.035f : 0;
                    float l = length + extra, w = width + extra;
                    var basePoint = p;
                    var tail = p - forward * (l * 0.5f);
                    float stem = w * 0.18f;
                    Quad(tail - side * stem, tail + side * stem, basePoint + side * stem, basePoint - side * stem, material);
                    Triangle(basePoint - side * (w * 0.5f), basePoint + side * (w * 0.5f), p + forward * (l * 0.5f), material);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, subMeshCount = 2 };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles[0], 0); mesh.SetTriangles(triangles[1], 1);
                mesh.SetNormals(Enumerable.Repeat(Vector3.up, vertices.Count).ToList());
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
