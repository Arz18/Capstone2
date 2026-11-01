using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    public sealed class EducationalInfoPanel : MonoBehaviour
    {
        public Text content;
        public Text pageLabel;
        private string[] pages = new string[0];
        private int page;

        public void ShowModel(ParticleModelEntry model)
        {
            page = 0;
            pages = model == null ? new[] { "Selecciona un modelo." } : new[]
            {
                "DESCRIPCIÓN\n\n" + model.description,
                "PROCEDENCIA\n\n" + model.source + "\n\n" + model.credits,
                "LECTURA DEL MODELO\n\nRepresentación tridimensional con fines educativos.\n\n"
                    + "La escala de exhibición no representa el tamaño real de la partícula.\n\n"
                    + "El catálogo 3D es independiente de las fotografías del microscopio."
            };
            Refresh();
        }

        public void NextPage() { if (pages.Length > 0) page = (page + 1) % pages.Length; Refresh(); }
        public void PreviousPage() { if (pages.Length > 0) page = (page + pages.Length - 1) % pages.Length; Refresh(); }
        private void Refresh()
        {
            if (content != null) content.text = pages.Length > 0 ? pages[page] : "Selecciona un modelo.";
            if (pageLabel != null) pageLabel.text = (page + 1) + " / " + Mathf.Max(1, pages.Length);
        }
    }
}
