using System;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Capstone2.Editor
{
    public static class MixedRealitySceneSetup
    {
        public const string ChamberName = "Camara Realidad Aumentada";
        private const string MaterialFolder = "Assets/Capstone2/Materials/";
        private static readonly Color Ink = new Color(0.025f, 0.065f, 0.14f, 0.97f);
        private static readonly Color Accent = new Color(0.02f, 0.43f, 0.8f);
        private static Font font;

        [MenuItem("Capstone 2/Configurar cámara de realidad aumentada")]
        public static void Configure()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isPlaying || scene.path != ChemistrySceneBuilder.ScenePath)
                throw new InvalidOperationException("Abre Chemistry Lab y detén Play Mode para configurar AR.");
            if (scene.GetRootGameObjects().Any(root => root.name == ChamberName))
            {
                MixedRealityPassthroughSetup.Configure();
                return;
            }

            var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>();
            var models = UnityEngine.Object.FindFirstObjectByType<ParticleModelViewer>();
            var sourceShell = GameObject.Find("Chemistry Lab - Entorno del pack/Chemistry_Digital__Lab1");
            if (origin == null || models == null || sourceShell == null)
                throw new InvalidOperationException("Faltan el rig XR, el catálogo o la cámara azul de referencia.");
            font = models.status.font;
            var roots = scene.GetRootGameObjects();
            var systems = new GameObject("Realidad Mixta - Sistemas");
            var experience = systems.AddComponent<MixedRealityExperience>();
            var passthrough = systems.AddComponent<MixedRealityPassthrough>();
            experience.catalogSource = models;
            experience.playerCamera = origin.Camera;
            experience.xrOrigin = origin.transform;
            experience.passthrough = passthrough;
            experience.locomotionBehaviours = origin.GetComponentsInChildren<LocomotionProvider>(true).Cast<Behaviour>()
                .Concat(origin.GetComponentsInChildren<XRBodyTransformer>(true)).ToArray();

            var chamber = new GameObject(ChamberName);
            chamber.transform.position = new Vector3(-12f, 0.24f, 10f);
            var shell = UnityEngine.Object.Instantiate(sourceShell, chamber.transform);
            shell.name = "Cámara azul - carcasa del laboratorio";
            shell.transform.localPosition = new Vector3(0, 0.04f, 0);
            shell.transform.localRotation = Quaternion.Euler(0, 135, 0);

            var blue = Material("AR_Azul", new Color(0.035f, 0.14f, 0.32f), false);
            var glow = Material("AR_Cian", new Color(0.06f, 0.72f, 1f), true);
            var dark = Material("AR_Pedestal", new Color(0.045f, 0.07f, 0.105f), false);
            Solid(chamber.transform, "Base del pedestal AR", PrimitiveType.Cylinder,
                new Vector3(0, 0.08f, -0.1f), new Vector3(0.95f, 0.08f, 0.95f), blue);
            Solid(chamber.transform, "Pedestal del botón AR", PrimitiveType.Cylinder,
                new Vector3(0, 0.58f, -0.1f), new Vector3(0.48f, 0.45f, 0.48f), dark);
            Solid(chamber.transform, "Borde luminoso del pedestal", PrimitiveType.Cylinder,
                new Vector3(0, 1.04f, -0.1f), new Vector3(0.67f, 0.035f, 0.67f), glow);
            var dome = Solid(chamber.transform, "Consola azul", PrimitiveType.Cube,
                new Vector3(0, 1.19f, -0.12f), new Vector3(0.86f, 0.46f, 0.18f), blue);
            dome.transform.localRotation = Quaternion.Euler(16, 0, 0);

            var entry = CanvasAt(chamber.transform, "Consola AR", new Vector2(880, 490), 0.0009f);
            entry.localPosition = new Vector3(0, 1.22f, -0.235f);
            entry.localRotation = Quaternion.Euler(16, 0, 0);
            var panel = Panel(entry, "Pantalla del pedestal");
            Label(panel, "EntryTitle", "REALIDAD AUMENTADA", 30, 18, 820, 55, 38, TextAnchor.MiddleCenter);
            Label(panel, "EntryInstruction", "Tu habitación + partículas 3D", 30, 85, 820, 48, 31, TextAnchor.MiddleCenter);
            var enter = ButtonAt(panel, "EnterAR", "INICIAR AR", 75, 163, 730, 135, experience.Enter);
            experience.entryStatus = Label(panel, "EntryStatus", "Apunta y presiona el gatillo", 35, 325, 810, 125, 28, TextAnchor.MiddleCenter);
            var hoverCanvas = CanvasAt(chamber.transform, "Indicación al apuntar", new Vector2(1050, 190), 0.001f);
            hoverCanvas.localPosition = new Vector3(0, 1.88f, -0.28f);
            var hoverPanel = Panel(hoverCanvas, "ARHoverPrompt");
            Label(hoverPanel, "Prompt", MixedRealityPedestalPrompt.PromptText, 35, 15, 980, 160, 39, TextAnchor.MiddleCenter);
            var prompt = enter.gameObject.AddComponent<MixedRealityPedestalPrompt>();
            prompt.prompt = hoverPanel.gameObject;
            hoverPanel.gameObject.SetActive(false);

            var sign = CanvasAt(chamber.transform, "Rótulo de la cámara AR", new Vector2(1900, 300), 0.002f);
            sign.localPosition = new Vector3(0, 3.65f, -2.8f);
            var signPanel = Panel(sign, "Rótulo azul");
            Label(signPanel, "ChamberTitle", ChamberName, 35, 25, 1830, 130, 76, TextAnchor.MiddleCenter);
            Label(signPanel, "ChamberSubtitle", "03   /   EXPLORA LAS PARTÍCULAS EN TU HABITACIÓN", 35, 172, 1830, 85, 37, TextAnchor.MiddleCenter);

            var contents = new GameObject("Contenido AR").transform;
            contents.SetParent(systems.transform, false);
            experience.experienceRoot = contents;
            var fill = new GameObject("Luz de partículas AR", typeof(Light));
            fill.transform.SetParent(contents, false);
            fill.transform.localRotation = Quaternion.Euler(38, -30, 0);
            fill.GetComponent<Light>().type = LightType.Directional;
            fill.GetComponent<Light>().intensity = 1.5f;
            fill.GetComponent<Light>().shadows = LightShadows.None;

            var controls = CanvasAt(contents, "Controles AR", new Vector2(1100, 360), 0.0007f);
            experience.controls = controls;
            var controlsPanel = Panel(controls, "Barra de realidad aumentada");
            Label(controlsPanel, "ControlsTitle", "PARTÍCULAS A TU ALREDEDOR", 30, 16, 1040, 60, 34, TextAnchor.MiddleCenter);
            experience.status = Label(controlsPanel, "ARStatus", "Apunta una partícula y presiona el gatillo.", 35, 80, 1030, 95, 29, TextAnchor.MiddleCenter);
            ButtonAt(controlsPanel, "ExitAR", "VOLVER AL LABORATORIO", 45, 205, 1010, 110, experience.Exit);

            var info = CanvasAt(contents, "Información de la partícula AR", new Vector2(780, 850), 0.0007f);
            experience.infoCanvas = info.gameObject;
            var infoPanel = Panel(info, "Ficha de la partícula");
            experience.selectedTitle = Label(infoPanel, "ParticleTitle", "PARTÍCULA", 30, 20, 720, 85, 40, TextAnchor.MiddleCenter);
            var educational = info.gameObject.AddComponent<EducationalInfoPanel>();
            experience.infoPanel = educational;
            educational.content = Label(infoPanel, "ParticleInformation", "", 35, 123, 710, 435, 28, TextAnchor.UpperLeft);
            ButtonAt(infoPanel, "PreviousARInfo", "Anterior", 35, 584, 245, 75, educational.PreviousPage);
            educational.pageLabel = Label(infoPanel, "ARInfoPage", "1 / 1", 290, 590, 200, 55, 27, TextAnchor.MiddleCenter);
            ButtonAt(infoPanel, "NextARInfo", "Siguiente", 500, 584, 245, 75, educational.NextPage);
            Label(infoPanel, "GrabHint", "Agarre lateral: tomar y girar el modelo", 30, 678, 720, 45, 25, TextAnchor.MiddleCenter);
            ButtonAt(infoPanel, "CloseARModel", "CERRAR MODELO", 35, 746, 710, 80, experience.CloseModel);
            contents.gameObject.SetActive(false);

            experience.laboratoryRoots = roots.Where(root => root != origin.gameObject && root.name != "EventSystem"
                && root.name != "Capstone2 Systems").Concat(new[] { chamber }).ToArray();
            var marker = new GameObject("Acceso a realidad aumentada");
            marker.transform.position = new Vector3(-12f, 0.24f, 6.7f);
            AddWelcomeDirections();
            MixedRealityPassthroughSetup.Configure();
            EditorUtility.SetDirty(experience);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CAPSTONE2: cámara azul AR instalada en el cuarto vacío; catálogo, controles y passthrough conectados.");
        }

        private static void AddWelcomeDirections()
        {
            var welcome = GameObject.Find("Bienvenida e instrucciones");
            if (welcome == null) return;
            var label = welcome.GetComponentsInChildren<Text>(true).FirstOrDefault(text => text.name == "Instructions");
            if (label != null && !label.text.Contains("realidad aumentada"))
            {
                label.text += "\n\nRealidad aumentada: entra al cuarto contiguo, busca la cámara azul y activa el pedestal.";
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 18;
                label.resizeTextMaxSize = label.fontSize;
            }
        }

        private static Material Material(string name, Color color, bool emission)
        {
            string path = MaterialFolder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            if (emission) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 1.5f); }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Solid(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private static Transform CanvasAt(Transform parent, string name, Vector2 size, float scale)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(TrackedDeviceGraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<Canvas>().worldCamera = Camera.main;
            go.GetComponent<RectTransform>().sizeDelta = size;
            go.transform.localScale = Vector3.one * scale;
            return go.transform;
        }

        private static Transform Panel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = Ink;
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Capstone2/UI/ReferenceSprites/Round Radius 10.png");
            image.type = Image.Type.Sliced;
            // Only buttons intercept rays; decorative cards never conceal particles.
            image.raycastTarget = false;
            return go.transform;
        }

        private static Text Label(Transform parent, string name, string text, float x, float y, float width, float height, int size, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Rect(go.GetComponent<RectTransform>(), x, y, width, height);
            var label = go.GetComponent<Text>();
            label.font = font; label.text = text; label.color = Color.white; label.fontSize = size;
            label.alignment = alignment; label.raycastTarget = false; label.lineSpacing = 1.08f;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        private static Button ButtonAt(Transform parent, string name, string text, float x, float y, float width, float height, UnityAction action)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Rect(go.GetComponent<RectTransform>(), x, y, width, height);
            go.GetComponent<Image>().color = Accent;
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(0.35f, 0.9f, 1f);
            colors.pressedColor = new Color(0.1f, 0.7f, 0.9f);
            button.colors = colors;
            Label(go.transform, "Label", text, 12, 5, width - 24, height - 10, 34, TextAnchor.MiddleCenter);
            UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        private static void Rect(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
    }
}
