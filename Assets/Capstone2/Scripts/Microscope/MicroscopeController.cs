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
            block.SetColor("_BaseColor", hovering ? new Color(0.25f, 0.85f, 1f) : new Color(0.12f, 0.55f, 0.75f));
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
