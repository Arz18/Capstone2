using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    public sealed class EducationalInfoPanel : MonoBehaviour
    {
        public Text content;
        private static string Available(string value) => string.IsNullOrWhiteSpace(value) ? "Pendiente de incorporar o validar" : value;
        public void Show(SampleData sample)
        {
            if (content == null) return;
            if (sample == null) { content.text = "Selecciona una muestra."; return; }
            content.text = sample.displayName + " · " + sample.id
                + "\n\nClasificación: " + Available(sample.category)
                + "\n\nDescripción: " + Available(sample.description)
                + "\n\nFuente: " + Available(sample.scientificSource)
                + "\n\nInformación ambiental: " + Available(sample.environmentalInformation)
                + "\n\nEfectos documentados sobre la salud: " + Available(sample.documentedHealthEffects)
                + "\n\nEstado: " + Available(sample.validationStatus)
                + "\n\nCréditos: " + Available(sample.credits);
        }
    }
}
