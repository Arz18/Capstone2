using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Capstone2
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ButtonPressAudio : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        private Button button;
        private void Awake() => button = GetComponent<Button>();

        public void OnPointerDown(PointerEventData eventData)
        {
            // Se reproduce al presionar, antes de que onClick cierre el panel o entre en AR.
            // No depende de listeners que el selector de muestras pueda eliminar.
            if (eventData.button == PointerEventData.InputButton.Left && button.IsActive() && button.IsInteractable())
                InteractionAudio.PlayButton();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (button.IsActive() && button.IsInteractable()) InteractionAudio.PlayButton();
        }
    }
}
