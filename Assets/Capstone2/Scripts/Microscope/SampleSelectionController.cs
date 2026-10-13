using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    public sealed class SampleSelectionController : MonoBehaviour
    {
        public SampleRepository repository;
        public Button[] sampleButtons;
        public Text pageLabel;
        public MicroscopeImageViewer images;
        public EducationalInfoPanel information;
        public LaboratoryUIManager ui;
        public ParticleModelViewer models;
        public SampleData Selected { get; private set; }
        private int page;
        public int PageCount => repository == null || sampleButtons == null || sampleButtons.Length == 0
            ? 1 : Mathf.Max(1, Mathf.CeilToInt((float)repository.Samples.Count / sampleButtons.Length));

        private void Start() => Refresh();
        public void NextPage() { page = (page + 1) % PageCount; Refresh(); }
        public void PreviousPage() { page = (page + PageCount - 1) % PageCount; Refresh(); }
        public void ResetPage() { page = 0; Refresh(); }
        public void Refresh()
        {
            if (sampleButtons == null) return;
            for (int i = 0; i < sampleButtons.Length; i++)
            {
                var button = sampleButtons[i];
                if (button == null) continue;
                button.onClick.RemoveAllListeners();
                int index = page * sampleButtons.Length + i;
                var sample = repository != null && index < repository.Samples.Count ? repository.Samples[index] : null;
                button.gameObject.SetActive(sample != null);
                if (sample == null) continue;
                var text = button.GetComponentInChildren<Text>();
                if (text != null) text.text = sample.displayName + "  ·  " + sample.id
                    + "\n" + (sample.HasImageSource ? "Imagen local / identificación pendiente" : "Imagen pendiente de incorporar");
                // Captura del índice de esta muestra, independiente del número de página.
                button.onClick.AddListener(() => Select(index));
            }
            if (pageLabel != null) pageLabel.text = "Página " + (page + 1) + " / " + PageCount;
        }
        public void Select(int index)
        {
            if (repository == null || index < 0 || index >= repository.Samples.Count) return;
            Selected = repository.Samples[index];
            if (Selected == null) return;
            if (ui != null) ui.OpenObservation();
            if (images != null) images.Show(Selected);
            if (information != null) information.Show(Selected);
            if (models != null) models.ShowSample(Selected);
        }
    }
}
