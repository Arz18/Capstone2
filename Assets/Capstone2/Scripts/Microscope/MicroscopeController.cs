using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Capstone2
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class MicroscopeController : MonoBehaviour
    {
        public LaboratoryUIManager ui;
        public Renderer feedback;
        private XRSimpleInteractable interaction;
        private MaterialPropertyBlock block;
        private Color restingColor = Color.white;
        private bool hasRestingColor;
        public int ActivationCount { get; private set; }
        private void Awake() { interaction = GetComponent<XRSimpleInteractable>(); block = new MaterialPropertyBlock(); }
        private void OnEnable()
        {
            if (interaction == null) interaction = GetComponent<XRSimpleInteractable>();
            interaction.selectEntered.AddListener(OnSelected);
            interaction.hoverEntered.AddListener(OnHoverEntered);
            interaction.hoverExited.AddListener(OnHoverExited);
        }
        private void OnDisable()
        {
            if (interaction == null) return;
            interaction.selectEntered.RemoveListener(OnSelected);
            interaction.hoverEntered.RemoveListener(OnHoverEntered);
            interaction.hoverExited.RemoveListener(OnHoverExited);
        }
        private void OnSelected(SelectEnterEventArgs args) => Activate();
        private void OnHoverEntered(HoverEnterEventArgs args) => Highlight(true);
        private void OnHoverExited(HoverExitEventArgs args) => Highlight(false);
        private void Highlight(bool hovering)
        {
            if (feedback == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            if (!hasRestingColor)
            {
                var material = feedback.sharedMaterial;
                if (material != null && material.HasProperty("_BaseColor")) restingColor = material.GetColor("_BaseColor");
                hasRestingColor = true;
            }
            feedback.GetPropertyBlock(block);
            block.SetColor("_BaseColor", hovering ? Color.Lerp(restingColor, new Color(0.25f, 0.85f, 1f), 0.3f) : restingColor);
            feedback.SetPropertyBlock(block);
        }
        public void Activate()
        {
            if (ui == null) { Debug.LogWarning("Microscopio sin interfaz asignada.", this); return; }
            ActivationCount++;
            ui.OpenSelector();
        }
    }
}
