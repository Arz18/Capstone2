using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Capstone2.Editor
{
    // Modelos y flechas estáticos: siguen al panel y se ocultan con él al entrar en AR.
    public static class ControllerInstructionsSetup
    {
        public const string GuideName = "Guía de controles Meta Quest";
        private const string Folder = "Assets/Capstone2/Models/QuestTouchPlus/";
        private const string PrefabPath = "Assets/Capstone2/Prefabs/QuestControlsGuide.prefab";
        private static readonly Color Cyan = new Color(0.20f, 0.86f, 1f);
        private static readonly Color Gold = new Color(1f, 0.77f, 0.23f);

        [MenuItem("Capstone 2/Actualizar instrucciones y controles Meta Quest")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (Application.isPlaying || (scene.path != ChemistrySceneBuilder.ScenePath && scene.path != PrototypeBuilder.ScenePath))
                throw new InvalidOperationException("Abre una escena Capstone 2 y detén Play Mode.");
            var welcome = scene.GetRootGameObjects().Single(root => root.name == "Bienvenida e instrucciones");
            Configure(welcome.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void Configure(Transform welcome)
        {
            var label = welcome.GetComponentsInChildren<Text>(true).Single(text => text.name == "Instructions");
            bool hasAR = label.text.Contains("Realidad aumentada:");
            Undo.RecordObject(label, "Aclarar instrucciones por mano");
            Undo.RecordObject(label.rectTransform, "Dar espacio a las instrucciones");
            label.text = TeleportSetup.InstructionsText + (hasAR ? "\n\n" + LaboratoryContentRevisions.ARDirections : "");
            label.fontSize = 24;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = 24;
            label.lineSpacing = 1.02f;
            label.raycastTarget = false;
            label.rectTransform.anchoredPosition = new Vector2(30, -155);
            label.rectTransform.sizeDelta = new Vector2(570, 470);
            EditorUtility.SetDirty(label);
            var button = welcome.GetComponentsInChildren<Button>(true).Single(b => b.name == "OpenMicroscope");
            Undo.RecordObject(button.transform, "Dar espacio a las instrucciones");
            var buttonRect = (RectTransform)button.transform;
            buttonRect.anchoredPosition = new Vector2(30, -650);
            buttonRect.sizeDelta = new Vector2(570, 60);
            var buttonLabel = button.GetComponentInChildren<Text>();
            Undo.RecordObject(buttonLabel.rectTransform, "Centrar texto del botón");
            buttonLabel.rectTransform.sizeDelta = new Vector2(538, 52);

            var previous = welcome.Cast<Transform>().Where(t => t.name == GuideName
                || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) == PrefabPath).ToArray();
            foreach (var item in previous) Undo.DestroyObjectImmediate(item.gameObject);
            var guide = BuildGuide(label.font);
            PrefabUtility.SaveAsPrefabAsset(guide, PrefabPath);
            UnityEngine.Object.DestroyImmediate(guide);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), welcome);
            Undo.RegisterCreatedObjectUndo(instance, "Añadir controles Meta Quest con flechas");
            instance.name = GuideName;
            instance.transform.localPosition = new Vector3(-800, 0, 0);
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            var placement = welcome.gameObject.scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<XRInitialPlacement>(true)).FirstOrDefault();
            if (placement != null && placement.startingPoint != null)
                OrientToViewer(welcome, placement.startingPoint.position);
        }

        public static Vector3 OrientToViewer(Transform welcome, Vector3 viewerGroundPosition)
        {
            var instructions = welcome.Find("Instrucciones") as RectTransform;
            var guide = welcome.Find(GuideName) as RectTransform;
            if (instructions == null || guide == null) return welcome.position;
            var corners = new Vector3[4];
            var bounds = new Bounds();
            bool first = true;
            foreach (var panel in new[] { instructions, guide })
            {
                panel.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    var local = welcome.InverseTransformPoint(corner);
                    if (first) { bounds = new Bounds(local, Vector3.zero); first = false; }
                    else bounds.Encapsulate(local);
                }
            }
            var center = welcome.TransformPoint(bounds.center);
            var direction = Vector3.ProjectOnPlane(center - viewerGroundPosition, Vector3.up);
            if (direction.sqrMagnitude < 0.001f) return center;
            float yaw = Quaternion.LookRotation(direction, Vector3.up).eulerAngles.y;
            Undo.RecordObject(welcome, "Orientar ambas pantallas hacia el círculo de inicio");
            // Un solo plano y un pivote común conservan el espacio entre las pantallas.
            welcome.RotateAround(center, Vector3.up, Mathf.DeltaAngle(welcome.eulerAngles.y, yaw));
            EditorUtility.SetDirty(welcome);
            if (PrefabUtility.IsPartOfPrefabInstance(welcome))
                PrefabUtility.RecordPrefabInstancePropertyModifications(welcome);
            return center;
        }

        private static GameObject BuildGuide(Font font)
        {
            var root = new GameObject(GuideName, typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(880, 740);
            var panel = new GameObject("Fondo de la guía", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = panel.GetComponent<Image>();
            image.color = new Color(0.035f, 0.045f, 0.075f, 1f);
            image.raycastTarget = false;
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capstone2/UI/ReferenceSprites/Round Radius 10.png");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
            Label(root.transform, font, "Título de la guía", "TUS CONTROLES · META QUEST", 0, 325, 820, 50, 31, Color.white);
            Label(root.transform, font, "Ayuda de la guía", "Identifica el joystick y el botón lateral de cada mano", 0, 278, 820, 42, 24, new Color(0.76f, 0.83f, 0.9f));
            var cyan = Material("Joystick_Cian", Cyan, true);
            var gold = Material("Lateral_Amarillo", Gold, true);
            AddController(root.transform, font, "left", "izquierdo", -220, cyan, gold);
            AddController(root.transform, font, "right", "derecho", 220, cyan, gold);
            Label(root.transform, font, "Nota de gatillos", "Gatillo frontal: apunta y pulsa para elegir botones", 0, -300, 820, 45, 25, Color.white);
            Label(root.transform, font, "Nota de agarre", "Botón lateral: mantén para tomar · suelta para dejar", 0, -340, 820, 40, 23, new Color(0.76f, 0.83f, 0.9f));
            return root;
        }

        private static void AddController(Transform parent, Font font, string hand, string side, float x, Material cyan, Material gold)
        {
            Label(parent, font, "Nombre del control " + side, "CONTROL " + side.ToUpperInvariant(), x, 225, 410, 45, 29, Color.white);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "QuestTouchPlus_" + hand + ".obj");
            if (source == null) throw new InvalidOperationException("Falta el modelo Meta Quest " + hand);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            model.name = "Modelo Meta Quest " + side;
            model.transform.localPosition = new Vector3(x, 10, -140);
            // OBJ importa X reflejado; el giro muestra la cara superior y el lateral interior.
            model.transform.localRotation = Quaternion.Euler(65, hand == "left" ? 155 : 205, hand == "left" ? -8 : 8);
            model.transform.localScale = Vector3.one * 2550;
            var body = Material("Cuerpo_" + hand, Color.white, false);
            body.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "QuestTouchPlus_" + hand + "_BaseColor.png"));
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = renderer.name == "thumbstick" ? cyan : renderer.name == "squeeze" ? gold : body;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var stick = model.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "thumbstick");
            var grip = model.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "squeeze");
            Label(parent, font, "Etiqueta joystick " + side, "Joystick " + side, x, 165, 410, 45, 27, Cyan);
            Label(parent, font, "Etiqueta botón lateral " + side, "Botón lateral " + side, x, -225, 420, 50, 27, Gold);
            Arrow(parent, "Flecha joystick " + side, new Vector3(x, 135, -10), Anchor(parent, stick), cyan);
            // El trazo sube por el lado interior para que el mango no lo tape.
            float innerSide = hand == "left" ? 85 : -85;
            Arrow(parent, "Flecha botón lateral " + side, new Vector3(x + innerSide, -192, -10), Anchor(parent, grip), gold);
        }

        private static Vector3 Anchor(Transform guide, Renderer renderer)
        {
            var center = guide.InverseTransformPoint(renderer.bounds.center);
            var front = guide.InverseTransformPoint(renderer.bounds.center - guide.forward * renderer.bounds.extents.z);
            return new Vector3(center.x, center.y, front.z - 12);
        }

        private static void Arrow(Transform parent, string name, Vector3 start, Vector3 tip, Material material)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var bend = new Vector3(start.x, (start.y + tip.y) * 0.5f, start.z);
            Segment(root, "Trazo", start, bend, material);
            var direction = (tip - bend).normalized;
            var neck = tip - direction * 18;
            Segment(root, "Punta - trazo", bend, neck, material);
            var head = new GameObject("Punta de flecha", typeof(MeshFilter), typeof(MeshRenderer));
            head.transform.SetParent(root, false);
            head.transform.localPosition = neck;
            head.transform.localRotation = Quaternion.FromToRotation(Vector3.up, direction);
            head.transform.localScale = new Vector3(18, 18, 18);
            head.GetComponent<MeshFilter>().sharedMesh = ArrowMesh();
            head.GetComponent<MeshRenderer>().sharedMaterial = material;
            head.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Segment(Transform parent, string name, Vector3 start, Vector3 end, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (start + end) * 0.5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, end - start);
            go.transform.localScale = new Vector3(4, Vector3.Distance(start, end) * 0.5f, 4);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Mesh ArrowMesh()
        {
            const string path = Folder + "CalloutArrowHead.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            var vertices = new Vector3[14];
            vertices[0] = Vector3.up;
            for (int i = 0; i < 12; i++) vertices[i + 1] = new Vector3(Mathf.Cos(i * Mathf.PI / 6) * 0.5f, 0, Mathf.Sin(i * Mathf.PI / 6) * 0.5f);
            vertices[13] = Vector3.zero;
            var triangles = new int[72];
            for (int i = 0; i < 12; i++)
            {
                int current = i + 1, next = (i + 1) % 12 + 1;
                triangles[i * 6] = 0; triangles[i * 6 + 1] = next; triangles[i * 6 + 2] = current;
                triangles[i * 6 + 3] = 13; triangles[i * 6 + 4] = current; triangles[i * 6 + 5] = next;
            }
            mesh = new Mesh { name = "Punta de flecha", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static Material Material(string name, Color color, bool unlit)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            if (!unlit) material.SetFloat("_Smoothness", 0.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Text Label(Transform parent, Font font, string name, string text, float x, float y, float width, float height, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            rect.localPosition = new Vector3(x, y, -5);
            var label = go.GetComponent<Text>();
            label.font = font; label.fontSize = size; label.text = text; label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }
    }
}
