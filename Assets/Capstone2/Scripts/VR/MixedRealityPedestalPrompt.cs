using UnityEngine;
using UnityEngine.EventSystems;

namespace Capstone2
{
    // XRUIInputModule dispatches these pointer events for the controller rays, too.
    public sealed class MixedRealityPedestalPrompt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public const string PromptText = "Presiona para ver las particulas a tu alrededor.";
        public GameObject prompt;

        private void OnEnable() => Hide();
        private void OnDisable() => Hide();
        public void OnPointerEnter(PointerEventData eventData) { if (prompt != null) prompt.SetActive(true); }
        public void OnPointerExit(PointerEventData eventData) => Hide();
        private void Hide() { if (prompt != null) prompt.SetActive(false); }
    }
}
