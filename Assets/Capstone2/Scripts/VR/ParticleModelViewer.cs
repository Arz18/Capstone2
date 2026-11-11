using System;
using UnityEngine;
using UnityEngine.UI;

namespace Capstone2
{
    [Serializable]
    public sealed class ParticleModelEntry
    {
        public GameObject prefab;
        public string displayName;
        [TextArea] public string description;
        [TextArea] public string source;
        [TextArea] public string credits;
        [TextArea] public string healthEffects;
        [TextArea] public string sampleReferences;
    }

    public sealed class ParticleModelViewer : MonoBehaviour
    {
        public Transform displayRoot;
        [Min(0.1f)] public float displaySize = 0.65f;
        public ParticleModelEntry[] catalog;
        public EducationalInfoPanel information;
        public Text status;
        [Tooltip("Opcional: cámara de magnificación que hace agarrable la partícula y reproduce el efecto de aumento.")]
        public MagnificationChamber chamber;
        private GameObject current;
        private int technicalIndex;
        private Quaternion restRotation;
        public bool HasModel => current != null;

        private void Awake()
        {
            if (displayRoot != null) restRotation = displayRoot.localRotation;
        }

        public void ShowTechnical(int index)
        {
            if (catalog == null || catalog.Length == 0) { Clear(); return; }
            int nextIndex = (index % catalog.Length + catalog.Length) % catalog.Length;
            bool changedModel = current != null && nextIndex != technicalIndex;
            Clear();
            technicalIndex = nextIndex;
            var entry = catalog[technicalIndex];
            if (status != null) status.text = entry != null ? entry.displayName : "Modelo no disponible";
            if (information != null) information.ShowModel(entry);
            if (entry == null || entry.prefab == null || displayRoot == null) return;

            // El pivote gira; el desplazamiento de centrado del FBX se conserva como hijo.
            current = Instantiate(entry.prefab, displayRoot);
            current.transform.localPosition = Vector3.zero;
            var renderers = current.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (largest > 0.0001f) current.transform.localScale *= displaySize / largest;
            bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            current.transform.position += displayRoot.position - bounds.center;
            if (chamber != null) current = chamber.Present(current);
            if (changedModel) InteractionAudio.PlayModelChange();
        }

        public void Open() => ShowTechnical(technicalIndex);
        public void NextModel() => ShowTechnical(technicalIndex + 1);
        public void PreviousModel() => ShowTechnical(technicalIndex - 1);

        public void Clear()
        {
            if (current != null) { current.SetActive(false); Destroy(current); }
            current = null;
            if (displayRoot != null) displayRoot.localRotation = restRotation;
        }
    }
}
