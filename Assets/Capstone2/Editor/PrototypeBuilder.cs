using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using Unity.XR.CoreUtils;

namespace Capstone2.Editor
{
    public static class PrototypeBuilder
    {
        public const string ScenePath = "Assets/Capstone2/Scenes/CapstoneVR_Prototype.unity";
        private const string SourceScene = "Assets/3D Laboratory Environment with Appratus/Scenes/Laboratory Scene.unity";
        private const string Root = "Assets/Capstone2/";
        private static readonly Color Ink = new Color(0.035f, 0.075f, 0.12f);
        private static readonly Color Accent = new Color(0.08f, 0.43f, 0.6f);
        private static Font font;
        private static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();

        [MenuItem("Capstone 2/Crear prototipo independiente")]
        public static void Create()
        {
            // Nunca sustituye una escena existente ni guarda las escenas abiertas del usuario.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("El prototipo ya existe. Ábrelo sin regenerar ni sobrescribirlo.");
            foreach (var folder in new[] { "Scenes", "Prefabs", "Materials", "ScriptableObjects", "Documentation" })
                Directory.CreateDirectory(Root + folder);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var prototype = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(prototype);
            var environment = new GameObject("Laboratorio reutilizado");
            converted.Clear();
            CopyLaboratory(environment.transform);
            var pale = CreateMaterial("Prototipo_Claro", new Color(0.75f, 0.83f, 0.87f));
            var dark = CreateMaterial("Prototipo_Grafito", new Color(0.07f, 0.12f, 0.17f));
            var blue = CreateMaterial("Prototipo_Azul", new Color(0.12f, 0.55f, 0.75f));

            var lighting = new GameObject("Iluminación del prototipo").AddComponent<Light>();
            lighting.type = LightType.Directional;
            lighting.intensity = 1.1f;
            lighting.shadows = LightShadows.None;
            lighting.transform.rotation = Quaternion.Euler(55, -25, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.65f, 0.7f, 0.75f);

            var systems = new GameObject("Capstone2 Systems");
            systems.AddComponent<XRInteractionManager>();
            var ui = systems.AddComponent<LaboratoryUIManager>();
            var images = systems.AddComponent<MicroscopeImageViewer>();
            var info = systems.AddComponent<EducationalInfoPanel>();
            var selection = systems.AddComponent<SampleSelectionController>();
            var models = systems.AddComponent<ParticleModelViewer>();
            ui.selection = selection; ui.models = models;
            selection.ui = ui; selection.images = images; models.information = info;
            selection.repository = CreateCatalog();
            models.catalog = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Meshy3D Assets", Root + "Models/Acaro" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path.Contains("Acaro") ? 1 : 0).ThenBy(path => path)
                .Select((path, index) => new ParticleModelEntry
                {
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                    displayName = "Muestra " + (index + 1).ToString("D3") + (path.Contains("Acaro") ? " · Ácaro" : ""),
                    description = path.Contains("Acaro") ? "Modelo de ácaro. Observa el cuerpo y sus apéndices durante la rotación automática."
                        : "Representación tridimensional para la exploración visual de partículas.",
                    source = path.Contains("Acaro") ? "Colección de modelos 3D del laboratorio AirQualityVR." : "Colección de modelos 3D del laboratorio Capstone2.",
                    credits = "Asset del proyecto reutilizado con fines educativos."
                }).Where(entry => entry.prefab != null).ToArray();
            models.displayRoot = new GameObject("Área de modelos 3D").transform;
            models.displayRoot.position = new Vector3(2.85f, 1.6f, 5.3f);
            models.displayRoot.gameObject.AddComponent<Rotationz>();
            Primitive("Soporte de exhibición", PrimitiveType.Cylinder, new Vector3(2.85f, 0.6f, 5.3f), new Vector3(0.8f, 0.6f, 0.8f), dark, null);

            Primitive("Mesa del microscopio", PrimitiveType.Cube, new Vector3(-2, 0.85f, 5), new Vector3(1.5f, 0.12f, 0.8f), pale, null);
            foreach (float x in new[] { -2.6f, -1.4f })
                foreach (float z in new[] { 4.7f, 5.3f })
                    Primitive("Pata de mesa", PrimitiveType.Cube, new Vector3(x, 0.4f, z), new Vector3(0.08f, 0.8f, 0.08f), dark, null);
            var microscope = CreateMicroscope(pale, dark, blue);
            microscope.ui = ui;
            PrefabUtility.SaveAsPrefabAsset(microscope.gameObject, Root + "Prefabs/Microscope_Prototype.prefab");
            BuildInterface(ui, selection, images, info, models, microscope);
            GroupStations();
            ConfigureRig(microscope, ui);
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            var input = events.AddComponent<XRUIInputModule>();
            input.enableMouseInput = input.enableTouchInput = input.enableGamepadInput = input.enableJoystickInput = false;
            // El piso real debe recibir el primer impacto del gaze; no colocar otro collider debajo.
            var floor = environment.GetComponentsInChildren<Collider>().FirstOrDefault(collider => collider.name == "floor (1)");
            TeleportSetup.Configure(UnityEngine.Object.FindFirstObjectByType<XROrigin>(), floor);
            ui.CloseMicroscope();
            ui.technicalModelPanel.SetActive(true);
            EditorSceneManager.MarkSceneDirty(prototype);
            if (!EditorSceneManager.SaveScene(prototype, ScenePath)) throw new IOException("No se pudo guardar la escena nueva.");
            Debug.Log("CAPSTONE2: prototipo creado. Las escenas originales siguen intactas y no se han guardado.");
        }

        private static void CopyLaboratory(Transform parent)
        {
            var source = EditorSceneManager.OpenPreviewScene(SourceScene);
            try
            {
                foreach (var root in source.GetRootGameObjects())
                {
                    // Se reutiliza el entorno; cámaras, animaciones y luces de la demo quedan en el original.
                    if (root.GetComponentsInChildren<Camera>(true).Length > 0
                        || root.GetComponentsInChildren<Light>(true).Length > 0
                        || root.GetComponentsInChildren<ReflectionProbe>(true).Length > 0
                        || root.name.StartsWith("CM ") || root.name.StartsWith("Dolly") || root.name == "cm") continue;
                    var clone = UnityEngine.Object.Instantiate(root, parent);
                    clone.name = root.name;
                    foreach (var transform in clone.GetComponentsInChildren<Transform>(true))
                    {
                        transform.gameObject.hideFlags = HideFlags.None;
                        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                    }
                    foreach (var renderer in clone.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(ConvertMaterial).ToArray();
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    // Colisiones sencillas en muebles y paredes, sin colliders complejos en cada vaso.
                    string name = clone.name.ToLowerInvariant();
                    if (name.Contains("table") || name.Contains("wall") || name.Contains("shelf") || name.Contains("rack"))
                    {
                        var renderers = clone.GetComponentsInChildren<Renderer>();
                        if (renderers.Length > 0)
                        {
                            var bounds = renderers[0].bounds;
                            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                            var obstacle = new GameObject("Colisión simple " + clone.name);
                            obstacle.transform.SetParent(parent);
                            obstacle.transform.position = bounds.center;
                            obstacle.AddComponent<BoxCollider>().size = bounds.size;
                        }
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(source); }
        }

        private static Material ConvertMaterial(Material source)
        {
            if (source == null) return null;
            if (source.shader != null && source.shader.name.StartsWith("Universal Render Pipeline")) return source;
            if (converted.TryGetValue(source, out var found)) return found;
            var target = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            target.name = "URP_" + source.name;
            if (source.HasProperty("_Color")) target.SetColor("_BaseColor", source.GetColor("_Color"));
            if (source.HasProperty("_MainTex")) target.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
            if (source.HasProperty("_BumpMap"))
            {
                target.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                if (source.GetTexture("_BumpMap") != null) target.EnableKeyword("_NORMALMAP");
            }
            if (source.HasProperty("_Metallic")) target.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            target.SetFloat("_Smoothness", 0.25f);
            // El prototipo utiliza vidrio opaco para evitar sorting y sobrecoste de transparencias.
            var color = target.GetColor("_BaseColor"); color.a = 1; target.SetColor("_BaseColor", color);
            string path = AssetDatabase.GenerateUniqueAssetPath(Root + "Materials/" + target.name + ".mat");
            AssetDatabase.CreateAsset(target, path);
            converted.Add(source, target);
            return target;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name; material.color = color;
            AssetDatabase.CreateAsset(material, AssetDatabase.GenerateUniqueAssetPath(Root + "Materials/" + name + ".mat"));
            return material;
        }

        private static SampleRepository CreateCatalog()
        {
            var samples = new List<SampleData>();
            string[] files = Directory.GetFiles("Assets/Imagenes Microscopio Bolaños")
                .Where(path => new[] { ".jpg", ".jpeg" }.Contains(Path.GetExtension(path).ToLowerInvariant())).OrderBy(path => path).ToArray();
            for (int i = 0; i <= files.Length; i++)
            {
                var sample = ScriptableObject.CreateInstance<SampleData>();
                sample.id = "M-" + (i + 1).ToString("D3");
                sample.displayName = "Muestra " + (i + 1).ToString("D3");
                if (i < files.Length)
                {
                    sample.originalImageFile = files[i].Replace('\\', '/');
                    sample.microscopyImage = AssetDatabase.LoadAssetAtPath<Texture2D>(sample.originalImageFile);
                }
                sample.validationStatus = "Identificación, fuente y autorización de uso pendientes de validar";
                AssetDatabase.CreateAsset(sample, Root + "ScriptableObjects/" + sample.id + ".asset");
                samples.Add(sample);
            }
            var repository = ScriptableObject.CreateInstance<SampleRepository>();
            repository.SetSamples(samples);
            AssetDatabase.CreateAsset(repository, Root + "ScriptableObjects/SampleRepository.asset");
            return repository;
        }

        private static MicroscopeController CreateMicroscope(Material pale, Material dark, Material blue)
        {
            var root = new GameObject("Microscopio interactivo"); root.transform.position = new Vector3(-2, 0.92f, 5);
            Primitive("Base", PrimitiveType.Cube, new Vector3(0, 0.04f, 0), new Vector3(0.45f, 0.08f, 0.38f), dark, root.transform);
            Primitive("Soporte", PrimitiveType.Cube, new Vector3(0, 0.28f, 0.11f), new Vector3(0.1f, 0.48f, 0.12f), pale, root.transform);
            Primitive("Plataforma de muestra", PrimitiveType.Cube, new Vector3(0, 0.2f, -0.04f), new Vector3(0.32f, 0.04f, 0.3f), dark, root.transform);
            var body = Primitive("Cabezal y cuerpo", PrimitiveType.Cylinder, new Vector3(0, 0.48f, 0), new Vector3(0.14f, 0.18f, 0.14f), blue, root.transform);
            body.transform.localRotation = Quaternion.Euler(-25, 0, 0);
            Primitive("Ocular", PrimitiveType.Cylinder, new Vector3(0, 0.67f, -0.08f), new Vector3(0.075f, 0.06f, 0.075f), dark, root.transform);
            foreach (var collider in root.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(collider);
            var hitbox = root.AddComponent<BoxCollider>(); hitbox.center = new Vector3(0, 0.35f, 0); hitbox.size = new Vector3(0.6f, 0.8f, 0.5f);
            var controller = root.AddComponent<MicroscopeController>(); controller.feedback = body.GetComponent<Renderer>();
            return controller;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void ConfigureRig(MicroscopeController microscope, LaboratoryUIManager ui)
        {
            string path = "Assets/Samples/XR Interaction Toolkit/3.3.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("Importa Starter Assets de XRI 3.3.0 antes de crear el prototipo.");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.position = new Vector3(-2, 0.02f, 2.7f);
            var origin = rig.GetComponent<XROrigin>();
            origin.CameraYOffset = 1.65f;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            var camera = rig.GetComponentInChildren<Camera>();
            camera.nearClipPlane = 0.05f; camera.farClipPlane = 50f;
            var urp = camera.GetComponent<UniversalAdditionalCameraData>() ?? camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = false;
            // TeleportSetup configures left-hand walking and right-hand teleport after the rig is created.
            foreach (var behaviour in rig.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour.GetType().Name == "ContinuousTurnProvider" || behaviour.GetType().Name == "ClimbProvider"
                    || behaviour.GetType().Name == "JumpProvider" || behaviour.GetType().Name.Contains("GrabMoveProvider")) behaviour.enabled = false;
            }
            var body = rig.GetComponent<CharacterController>();
            if (body != null) { body.height = 1.7f; body.center = new Vector3(0, 0.85f, 0); body.radius = 0.22f; }
        }

        private static void GroupStations()
        {
            var microscope = new GameObject("Estación 01 - Microscopio").transform;
            microscope.position = new Vector3(-2, 0, 5);
            var particles = new GameObject("Estación 02 - Partículas 3D").transform;
            particles.position = new Vector3(2, 0, 5);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == "Microscopio interactivo" || root.name == "Mesa del microscopio"
                    || root.name == "Pata de mesa" || root.name == "Interfaz del microscopio") root.transform.SetParent(microscope, true);
                else if (root.name == "Área de modelos 3D" || root.name == "Soporte de exhibición"
                    || root.name == "Interfaz del catálogo técnico") root.transform.SetParent(particles, true);
            }
        }

        private static void BuildInterface(LaboratoryUIManager ui, SampleSelectionController selection, MicroscopeImageViewer images,
            EducationalInfoPanel info, ParticleModelViewer models, MicroscopeController microscope)
        {
            var canvas = CanvasAt("Interfaz del microscopio", new Vector3(-2, 1.75f, 4.65f), new Vector2(1440, 900));
            canvas.localScale = Vector3.one * 0.0022f;
            var selector = Panel(canvas, "Selector de muestras"); ui.selectorPanel = selector;
            Label(selector.transform, "Title", "MICROSCOPIO", 40, 35, 1360, 65, 40);
            Label(selector.transform, "Description", "Selecciona el número de muestra para observar su fotografía.", 40, 115, 1360, 60, 28);
            selection.sampleButtons = new Button[6];
            for (int i = 0; i < 6; i++) selection.sampleButtons[i] = ButtonAt(selector.transform, "Muestra " + i,
                "M-" + (i + 1).ToString("D3"), 50 + (i % 2) * 690, 210 + (i / 2) * 170, 650, 140, null);
            ButtonAt(selector.transform, "Previous", "Anterior", 50, 785, 240, 70, selection.PreviousPage);
            selection.pageLabel = Label(selector.transform, "Page", "Página", 310, 795, 380, 55, 28);
            ButtonAt(selector.transform, "Next", "Siguiente", 700, 785, 240, 70, selection.NextPage);
            ButtonAt(selector.transform, "Close", "Cerrar microscopio", 1010, 785, 380, 70, ui.CloseMicroscope);

            var observation = Panel(canvas, "Observación microscópica"); ui.observationPanel = observation;
            Label(observation.transform, "Title", "OBSERVACIÓN MICROSCÓPICA", 40, 30, 1360, 65, 36);
            var frame = new GameObject("Marco de fotografía", typeof(RectTransform), typeof(Image)); frame.transform.SetParent(observation.transform, false);
            SetRect(frame.GetComponent<RectTransform>(), 40, 135, 780, 555); frame.GetComponent<Image>().color = Ink;
            var picture = new GameObject("Fotografía microscópica", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter)); picture.transform.SetParent(frame.transform, false);
            var pictureRect = picture.GetComponent<RectTransform>(); pictureRect.anchorMin = Vector2.zero; pictureRect.anchorMax = Vector2.one; pictureRect.offsetMin = pictureRect.offsetMax = Vector2.zero;
            images.image = picture.GetComponent<RawImage>(); images.image.raycastTarget = false;
            images.aspect = picture.GetComponent<AspectRatioFitter>(); images.aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            images.status = Label(observation.transform, "ImageStatus", "Selecciona una muestra", 40, 710, 780, 45, 27);
            images.details = Label(observation.transform, "SampleDetails", "", 855, 135, 535, 620, 24);
            ButtonAt(observation.transform, "Back", "Cambiar muestra", 50, 785, 390, 70, ui.OpenSelector);
            ButtonAt(observation.transform, "Close", "Cerrar microscopio", 1010, 785, 380, 70, ui.CloseMicroscope);

            var modelCanvas = CanvasAt("Interfaz del catálogo técnico", new Vector3(1.35f, 1.75f, 4.65f), new Vector2(1440, 900));
            modelCanvas.localScale = Vector3.one * 0.0014f;
            var technical = Panel(modelCanvas, "Catálogo de partículas"); ui.technicalModelPanel = technical;
            Label(technical.transform, "Title", "PARTÍCULAS 3D", 40, 40, 1360, 75, 38);
            models.status = Label(technical.transform, "ModelStatus", "Muestra 001", 60, 145, 1320, 75, 40);
            info.content = Label(technical.transform, "ModelInformation", "Selecciona un modelo.", 60, 270, 1320, 310, 25);
            ButtonAt(technical.transform, "PreviousInfo", "Página anterior", 60, 580, 370, 70, info.PreviousPage);
            info.pageLabel = Label(technical.transform, "InformationPage", "1 / 3", 590, 590, 260, 55, 28);
            info.pageLabel.alignment = TextAnchor.MiddleCenter;
            ButtonAt(technical.transform, "NextInfo", "Página siguiente", 1010, 580, 370, 70, info.NextPage);
            Label(technical.transform, "Notice", "Rotación automática · representación educativa", 60, 660, 1320, 55, 28);
            ButtonAt(technical.transform, "PreviousModel", "Modelo anterior", 60, 770, 620, 80, models.PreviousModel);
            ButtonAt(technical.transform, "Next", "Siguiente modelo", 760, 770, 620, 80, models.NextModel);

            var welcome = CanvasAt("Bienvenida e instrucciones", new Vector3(-4.2f, 1.75f, 4.9f), new Vector2(630, 740));
            welcome.rotation = Quaternion.Euler(0, 20, 0);
            var intro = Panel(welcome, "Instrucciones");
            Label(intro.transform, "Title", "CAPSTONE 2\nLaboratorio educativo", 30, 30, 570, 120, 36);
            Label(intro.transform, "Instructions", TeleportSetup.InstructionsText, 30, 165, 570, 430, 25);
            ButtonAt(intro.transform, "OpenMicroscope", "Abrir microscopio", 30, 620, 570, 80, microscope.Activate);
            ControllerInstructionsSetup.Configure(welcome);
        }

        private static Transform CanvasAt(string name, Vector3 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<RectTransform>().sizeDelta = size;
            go.transform.position = position; go.transform.localScale = Vector3.one * 0.0024f;
            return go.transform;
        }
        private static GameObject Panel(Transform parent, string name)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image)); panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = Ink;
            panel.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "UI/ReferenceSprites/Round Radius 10.png");
            panel.GetComponent<Image>().type = Image.Type.Sliced;
            panel.GetComponent<Image>().pixelsPerUnitMultiplier = 2;
            return panel;
        }
        private static Text Label(Transform parent, string name, string value, float x, float y, float width, float height, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), x, y, width, height);
            var label = go.GetComponent<Text>(); label.font = font; label.fontSize = size; label.color = Color.white;
            label.text = value; label.raycastTarget = false; label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate; label.lineSpacing = 1.12f;
            return label;
        }
        private static Button ButtonAt(Transform parent, string name, string value, float x, float y, float width, float height, UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
            SetRect(go.GetComponent<RectTransform>(), x, y, width, height); go.GetComponent<Image>().color = Accent;
            var button = go.GetComponent<Button>(); button.targetGraphic = go.GetComponent<Image>();
            var image = go.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "UI/ReferenceSprites/Round Radius 10.png");
            image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var text = Label(go.transform, "Label", value, 16, 4, width - 32, height - 8, 28); text.alignment = TextAnchor.MiddleCenter;
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }
        private static void SetRect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
    }
}
