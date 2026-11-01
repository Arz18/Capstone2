using UnityEditor;
using UnityEngine;

namespace Capstone2.Editor
{
    // El flujo de escritorio de la fase anterior fue sustituido por comprobaciones manuales en Quest.
    public static class PrototypeValidation
    {
        [MenuItem("Capstone 2/Abrir lista de comprobaciones manuales")]
        public static void OpenChecklist()
        {
            var path = System.IO.Path.GetFullPath("Assets/Capstone2/Documentation/Fase2-PruebasManuales.md");
            if (System.IO.File.Exists(path)) EditorUtility.RevealInFinder(path);
            else Debug.LogWarning("No se encontró la lista de comprobaciones manuales.");
        }
    }
}
