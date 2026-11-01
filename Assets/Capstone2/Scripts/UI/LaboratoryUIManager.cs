using UnityEngine;

namespace Capstone2
{
    public sealed class LaboratoryUIManager : MonoBehaviour
    {
        public GameObject selectorPanel;
        public GameObject observationPanel;
        public GameObject technicalModelPanel;
        public SampleSelectionController selection;
        public ParticleModelViewer models;
        public bool IsOpen => (selectorPanel != null && selectorPanel.activeSelf)
            || (observationPanel != null && observationPanel.activeSelf)
            || (technicalModelPanel != null && technicalModelPanel.activeSelf);

        private void Start() => OpenTechnicalModels();
        public void OpenSelector()
        {
            SetMicroscopePanels(true, false);
            if (selection != null && selection.images != null) selection.images.Clear();
            if (selection != null) selection.Refresh();
        }
        public void OpenObservation() => SetMicroscopePanels(false, true);
        public void OpenTechnicalModels()
        {
            if (technicalModelPanel != null) technicalModelPanel.SetActive(true);
            if (models != null) models.Open();
        }
        public void CloseMicroscope()
        {
            SetMicroscopePanels(false, false);
            if (selection != null && selection.images != null) selection.images.Clear();
        }
        private void SetMicroscopePanels(bool selector, bool observation)
        {
            if (selectorPanel != null) selectorPanel.SetActive(selector);
            if (observationPanel != null) observationPanel.SetActive(observation);
        }
    }
}
