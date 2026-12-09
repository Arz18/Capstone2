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
            var contentPages = new System.Collections.Generic.List<string>();
            if (model == null) contentPages.Add("Selecciona un modelo.");
            else
            {
                if (model.descriptionPages != null && model.descriptionPages.Length > 0)
                    foreach (var description in model.descriptionPages)
                        contentPages.Add("DESCRIPCIÓN\n\n" + description);
                else contentPages.Add("DESCRIPCIÓN\n\n" + model.description);
                if (!string.IsNullOrWhiteSpace(model.healthEffects))
                    foreach (var effect in model.healthEffects.Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                        contentPages.Add("EFECTOS EN LA SALUD\n\n" + effect);
                if (!string.IsNullOrWhiteSpace(model.sampleReferences))
                {
                    var references = model.sampleReferences.Split('\n');
                    for (int start = 0; start < references.Length; start += 3)
                        contentPages.Add("MUESTRAS Y FECHAS\n\n" + string.Join("\n", references, start, Mathf.Min(3, references.Length - start)));
                }
                foreach (var source in (model.source ?? "").Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                    contentPages.Add("FUENTES\n\n" + source);
                // Crédito del modelo en una sola línea al final de la última página.
                if (!string.IsNullOrWhiteSpace(model.credits))
                    contentPages[contentPages.Count - 1] += "\n\n" + model.credits;
            }
            pages = contentPages.ToArray();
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
