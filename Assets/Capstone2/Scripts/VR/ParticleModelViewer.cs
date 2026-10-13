using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    public sealed class ParticleModelViewer : MonoBehaviour
    {
        public Transform displayRoot;
        public GameObject[] technicalModels;
        public Text status;
        private GameObject current;
        private Vector3 initialScale;
        private Quaternion initialRotation;
        private int technicalIndex;
        public bool HasModel => current != null;
        public void ShowSample(SampleData sample)
        {
            Clear();
            if (sample != null && sample.modelCorrespondenceVerified && sample.particleModel != null)
                Show(sample.particleModel, "Representación tridimensional aproximada con fines educativos");
            else if (status != null) status.text = "Correspondencia entre fotografía y modelo 3D pendiente de validar.\nExplora los FBX por separado en el catálogo técnico.";
        }
        public void ShowTechnical(int index)
        {
            if (technicalModels == null || technicalModels.Length == 0) { Clear(); return; }
            technicalIndex = (index % technicalModels.Length + technicalModels.Length) % technicalModels.Length;
            Show(technicalModels[technicalIndex], "Modelo técnico " + (technicalIndex + 1)
                + " · identificación pendiente\nRepresentación tridimensional aproximada con fines educativos\nSin correspondencia científica confirmada con las fotografías");
        }
        private void Show(GameObject prefab, string message)
        {
            Clear();
            if (prefab == null || displayRoot == null) return;
            current = Instantiate(prefab, displayRoot);
            current.transform.localPosition = Vector3.zero;
            var renderers = current.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (largest > 0.0001f) current.transform.localScale *= 0.65f / largest;
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                current.transform.position += displayRoot.position - bounds.center;
            }
            initialScale = displayRoot.localScale;
            initialRotation = displayRoot.localRotation;
            if (status != null) status.text = message;
        }
        public void NextModel() => ShowTechnical(technicalIndex + 1);
        public void RotateLeft() { if (displayRoot != null) displayRoot.Rotate(Vector3.up, -30f, Space.World); }
        public void RotateRight() { if (displayRoot != null) displayRoot.Rotate(Vector3.up, 30f, Space.World); }
        public void Enlarge() => Resize(1.15f);
        public void Shrink() => Resize(1f / 1.15f);
        private void Resize(float factor)
        {
            if (displayRoot == null) return;
            float next = Mathf.Clamp(displayRoot.localScale.x * factor, 0.4f, 1.8f);
            displayRoot.localScale = Vector3.one * next;
        }
        public void ResetView()
        {
            if (displayRoot == null) return;
            displayRoot.localScale = initialScale;
            displayRoot.localRotation = initialRotation;
        }
        public void Clear()
        {
            if (current != null) { current.SetActive(false); Destroy(current); }
            current = null;
            if (displayRoot != null) { displayRoot.localScale = Vector3.one; displayRoot.localRotation = Quaternion.identity; }
        }
    }
}
