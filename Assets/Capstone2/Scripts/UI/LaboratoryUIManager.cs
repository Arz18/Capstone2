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

        public void OpenSelector()
        {
            SetPanels(true, false, false);
            if (models != null) models.Clear();
            if (selection != null && selection.images != null) selection.images.Clear();
            if (selection != null) selection.Refresh();
        }
        public void OpenObservation() => SetPanels(false, true, false);
        public void OpenTechnicalModels()
        {
            SetPanels(false, false, true);
            if (models != null) models.ShowTechnical(0);
        }
        public void Close()
        {
            SetPanels(false, false, false);
            if (models != null) models.Clear();
            if (selection != null && selection.images != null) selection.images.Clear();
        }
        private void SetPanels(bool selector, bool observation, bool technical)
        {
            if (selectorPanel != null) selectorPanel.SetActive(selector);
            if (observationPanel != null) observationPanel.SetActive(observation);
            if (technicalModelPanel != null) technicalModelPanel.SetActive(technical);
        }
    }
}
