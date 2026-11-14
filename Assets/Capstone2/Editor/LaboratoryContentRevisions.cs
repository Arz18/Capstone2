using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Capstone2.Editor
{
    // Texto editable y legible en VR; las láminas anteriores se conservan como assets de origen.
    public static class LaboratoryContentRevisions
    {
        public const string OfficialTitle = "Immersive Environment for Air Pollutant Education";
        public const string ARDirections = "Realidad aumentada: entra al cuarto contiguo y busca la cámara azul. En su pedestal, apunta al botón INICIAR AR y presiona el gatillo frontal.";

        [MenuItem("Capstone 2/Aplicar correcciones de contenido del laboratorio")]
        public static void ApplyToActiveScene()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Detén Play antes de actualizar la escena.");
            var scene = SceneManager.GetActiveScene();
            var texts = All<Text>(scene);
            var font = texts.First(text => text.font != null).font;
            foreach (var text in texts)
            {
                if (text.text.IndexOf("laboratorio de estudio del aire", StringComparison.OrdinalIgnoreCase) >= 0
                    || (text.name == "Title" && text.transform.parent != null && text.transform.parent.name == "Instrucciones"))
                {
                    Undo.RecordObject(text, "Actualizar nombre oficial del laboratorio");
                    if (text.transform.parent != null && text.transform.parent.name == "Instrucciones")
                    {
                        text.text = "CAPSTONE 2\n" + OfficialTitle;
                        text.fontSize = 31;
                        text.resizeTextForBestFit = true;
                        text.resizeTextMinSize = 24;
                        text.resizeTextMaxSize = 31;
                    }
                    else
                    {
                        text.text = OfficialTitle;
                        text.fontSize = 108;
                        text.resizeTextForBestFit = true;
                        text.resizeTextMinSize = 90;
                        text.resizeTextMaxSize = 108;
                    }
                    EditorUtility.SetDirty(text);
                }
                if (text.name == "Instructions" && text.text.Contains("Realidad aumentada:"))
                {
                    Undo.RecordObject(text, "Actualizar instrucciones de realidad aumentada");
                    text.text = text.text.Substring(0, text.text.IndexOf("Realidad aumentada:", StringComparison.Ordinal)).TrimEnd() + "\n\n" + ARDirections;
                    text.resizeTextForBestFit = true;
                    text.resizeTextMinSize = 18;
                    text.resizeTextMaxSize = 25;
                    EditorUtility.SetDirty(text);
                }
                if (text.name == "ChamberSubtitle")
                {
                    Undo.RecordObject(text, "Quitar numeración del módulo AR");
                    text.text = "";
                    text.enabled = false;
                    EditorUtility.SetDirty(text);
                }
                if (text.name == "ChamberTitle")
                {
                    Undo.RecordObject(text, "Centrar título del módulo AR");
                    Undo.RecordObject(text.rectTransform, "Centrar título del módulo AR");
                    text.text = "CÁMARA DE REALIDAD AUMENTADA";
                    text.rectTransform.anchoredPosition = new Vector2(35, -60);
                    text.rectTransform.sizeDelta = new Vector2(1830, 180);
                    text.alignment = TextAnchor.MiddleCenter;
                    EditorUtility.SetDirty(text);
                }
            }

            var processPoster = All<Renderer>(scene).FirstOrDefault(renderer => renderer.name == "Lámina - Pizarra_Proceso");
            if (processPoster != null) ConfigureProcessPoster(processPoster, font);
            var laboratoryPoster = All<Renderer>(scene).FirstOrDefault(renderer => renderer.name == "Lámina - Laboratorio");
            if (laboratoryPoster != null) ConfigureLaboratoryPoster(laboratoryPoster, font);
            foreach (var viewer in All<ParticleModelViewer>(scene)) RemoveUnidentifiedModel(scene, viewer);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static void RemoveUnidentifiedModel(Scene scene, ParticleModelViewer viewer)
        {
            var previous = viewer.catalog ?? Array.Empty<ParticleModelEntry>();
            var revised = previous.Where(entry => entry != null && entry.displayName != "Muestra 002").ToArray();
            int rowsPerColumn = Mathf.CeilToInt(revised.Length / 2f);
            foreach (var button in All<Button>(scene))
            {
                var serialized = new SerializedObject(button);
                var calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                if (calls == null) continue;
                for (int i = 0; i < calls.arraySize; i++)
                {
                    var call = calls.GetArrayElementAtIndex(i);
                    if (call.FindPropertyRelative("m_Target").objectReferenceValue != viewer
                        || call.FindPropertyRelative("m_MethodName").stringValue != "ShowTechnical") continue;
                    int oldIndex = call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue;
                    if (oldIndex < 0 || oldIndex >= previous.Length) continue;
                    var model = previous[oldIndex];
                    int newIndex = Array.IndexOf(revised, model);
                    if (newIndex < 0)
                    {
                        Undo.DestroyObjectImmediate(button.gameObject);
                        break;
                    }
                    call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue = newIndex;
                    serialized.ApplyModifiedProperties();
                    var label = button.GetComponentInChildren<Text>(true);
                    if (label != null) label.text = (newIndex + 1) + ". " + model.displayName;
                    // Compacta las dos columnas tras retirar una muestra; no deja su fila vacía.
                    if (button.transform.parent != null && button.transform.parent.name == "Lista de partículas")
                    {
                        var rect = (RectTransform)button.transform;
                        Undo.RecordObject(rect, "Compactar selección de partículas");
                        rect.anchoredPosition = new Vector2(30 + (newIndex / rowsPerColumn) * 300,
                            -110 - (newIndex % rowsPerColumn) * 94);
                        EditorUtility.SetDirty(rect);
                    }
                    EditorUtility.SetDirty(button);
                }
            }
            viewer.catalog = revised;
            EditorUtility.SetDirty(viewer);
            foreach (var experience in All<MixedRealityExperience>(scene))
            {
                experience.catalogSource = viewer;
                // Una única lista para las fichas, modelos y materiales de ambos módulos.
                experience.catalog = Array.Empty<ParticleModelEntry>();
                EditorUtility.SetDirty(experience);
            }
        }

        private static void ConfigureProcessPoster(Renderer poster, Font font)
        {
            var panel = PosterPanel(poster, "Proceso de las muestras", 1400, 1244, new Color(0.035f, 0.09f, 0.085f));
            Label(panel, font, "Kicker", "DEL MUESTREO AL LABORATORIO VIRTUAL", 76, 60, 1248, 48, 30, new Color(0.55f, 0.87f, 0.78f), FontStyle.Bold);
            Label(panel, font, "Título", "¿Cómo fueron tomadas las muestras en este laboratorio?", 76, 127, 1248, 170, 65, Color.white, FontStyle.Bold);
            string[] headings = { "Recolección", "Observación e identificación", "Imágenes microscópicas", "Investigación de efectos en la salud", "Modelado y laboratorio virtual" };
            string[] bodies = {
                "Las muestras fueron recolectadas en estaciones de muestreo de los recintos de Ciencias Médicas, Mayagüez y Río Piedras de la Universidad de Puerto Rico.",
                "Las muestras fueron trasladadas al laboratorio del Dr. Benjamín Bolaños para su observación e identificación.",
                "El Dr. Bolaños proporcionó las imágenes microscópicas utilizadas en el proyecto.",
                "Se consultaron investigaciones científicas del Dr. Bolaños y otros autores para documentar los posibles efectos en la salud.",
                "Se desarrollaron modelos tridimensionales de la mayoría de las partículas y se incorporaron imágenes microscópicas reales al laboratorio virtual."
            };
            for (int i = 0; i < headings.Length; i++)
            {
                float y = 330 + i * 169;
                Label(panel, font, "Paso " + (i + 1), (i + 1).ToString("D2"), 76, y, 87, 60, 43, new Color(0.55f, 0.87f, 0.78f), FontStyle.Bold);
                Label(panel, font, "Encabezado " + (i + 1), headings[i], 186, y, 1138, 47, 34, new Color(1f, 0.87f, 0.58f), FontStyle.Bold);
                Label(panel, font, "Explicación " + (i + 1), bodies[i], 186, y + 51, 1138, 112, 32, new Color(0.94f, 0.96f, 0.94f));
            }
        }

        private static void ConfigureLaboratoryPoster(Renderer poster, Font font)
        {
            var panel = PosterPanel(poster, "Presentación del laboratorio", 1452, 1020, new Color(0.025f, 0.10f, 0.17f));
            Label(panel, font, "Kicker", "CAPSTONE 2 · PUERTO RICO", 100, 86, 1252, 65, 34, new Color(0.12f, 0.78f, 0.91f), FontStyle.Bold);
            Label(panel, font, "Título", OfficialTitle, 100, 195, 1252, 300, 88, Color.white, FontStyle.Bold);
            Label(panel, font, "Presentación", "Explora el material particulado del aire mediante imágenes microscópicas reales y modelos tridimensionales.", 100, 540, 1252, 180, 43, new Color(0.83f, 0.91f, 0.96f));
            Label(panel, font, "Estaciones", "MICROSCOPIO\nMuestras reales de aire\n\nCÁMARA DE MAGNIFICACIÓN\nPartículas en 3D", 100, 765, 1252, 225, 35, Color.white);
        }

        private static RectTransform PosterPanel(Renderer poster, string name, float width, float height, Color color)
        {
            var existing = poster.transform.Find(name);
            GameObject go;
            if (existing != null) go = existing.gameObject;
            else
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Actualizar lámina educativa");
                go.transform.SetParent(poster.transform, false);
            }
            go.layer = poster.gameObject.layer;
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            rect.localPosition = new Vector3(0, 0, -0.002f);
            rect.localRotation = Quaternion.identity;
            rect.localScale = new Vector3(1f / width, 1f / height, 1f);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 10;
            go.GetComponent<Image>().color = color;
            go.GetComponent<Image>().raycastTarget = false;
            // Se oculta la impresión anterior para evitar textos duplicados y conservar su archivo de origen.
            poster.enabled = false;
            return rect;
        }

        private static void Label(RectTransform parent, Font font, string name, string text, float x, float y, float width, float height, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var existing = parent.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.UpperLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
        }
    }
}
