using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace CozyPet
{
    public sealed class PetButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler, ISubmitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private RectTransform artwork;
        [SerializeField] private GameObject focusMarker;
        private Vector2 origin;
        private float releaseTime;
        private bool pressed;
        private Button button;
        private Graphic[] graphics = new Graphic[0];
        private bool? wasAvailable;
        private void Awake()
        {
            button = GetComponent<Button>();
            if (artwork != null)
            {
                origin = artwork.anchoredPosition;
                graphics = artwork.GetComponentsInChildren<Graphic>(true);
            }
            RefreshAvailability();
        }
        private bool Available => button == null || button.IsInteractable();
        public void RefreshAvailability()
        {
            bool available = Available;
            if (wasAvailable.HasValue && wasAvailable.Value == available) return;
            wasAvailable = available;
            Color tint = available ? Color.white : Color.black;
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null || button != null && graphic == button.targetGraphic) continue;
                // Locked controls are solid black: hide the original icon until
                // the button becomes available, then restore the same artwork.
                if (graphic.gameObject.name.EndsWith("pixel icon", System.StringComparison.Ordinal))
                    graphic.enabled = available;
                graphic.CrossFadeColor(tint, 0f, true, true);
            }
            if (!available)
            {
                Press(false);
                if (focusMarker != null) focusMarker.SetActive(false);
            }
        }
        public void OnPointerDown(PointerEventData e) { if(e.button==PointerEventData.InputButton.Left && Available) Press(true); }
        public void OnPointerUp(PointerEventData e) { Press(false); }
        public void OnPointerExit(PointerEventData e) { Press(false); }
        public void OnCancel(BaseEventData e) { Press(false); }
        public void Pulse() { if(!Available) return; Press(true); releaseTime=Time.unscaledTime+0.1f; }
        public void OnSubmit(BaseEventData e) { Pulse(); }
        public void OnSelect(BaseEventData e) { if(focusMarker!=null) focusMarker.SetActive(Available); }
        public void OnDeselect(BaseEventData e) { Press(false); if(focusMarker!=null) focusMarker.SetActive(false); }
        private void Update() { RefreshAvailability(); if(pressed && (!Available || releaseTime>0f && Time.unscaledTime>=releaseTime)) Press(false); }
        private void Press(bool value) { pressed=value; releaseTime=0f; if(artwork!=null) artwork.anchoredPosition=origin+(value ? Vector2.down*2f : Vector2.zero); }
        private void OnDisable() { Press(false); }
    }
}
