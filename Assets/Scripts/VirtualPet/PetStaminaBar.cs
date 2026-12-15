using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PetStaminaBar : MaskableGraphic
    {
        [SerializeField] private PetStamina stamina;
        [SerializeField] private PixelLabel numericLabel;
        [SerializeField] private Color normal = new Color(0.43f, 0.61f, 0.32f);
        [SerializeField] private Color low = new Color(0.87f, 0.65f, 0.26f);
        private float value = PetStamina.Maximum;
        protected override void OnEnable() { PetUIComponents.EnsureRenderer(gameObject); base.OnEnable(); if (stamina != null) { stamina.Changed += Refresh; Refresh(stamina.Value); } }
        protected override void OnDisable() { if (stamina != null) stamina.Changed -= Refresh; base.OnDisable(); }
        private void Refresh(float current)
        {
            value = current; SetVerticesDirty();
            // Never display 20 while the real value is below the 20-point lock.
            if (numericLabel != null) numericLabel.SetText(Mathf.FloorToInt(value) + "/100");
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            PixelGraphic.Quad(vh, r, new Color(0.28f, 0.19f, 0.14f));
            Rect inside = new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8);
            PixelGraphic.Quad(vh, inside, new Color(0.82f, 0.77f, 0.61f));
            float width = Mathf.Round(inside.width * Mathf.Clamp01(value / (stamina != null ? stamina.MaxValue : PetStamina.Maximum)));
            if (width > 0) PixelGraphic.Quad(vh, new Rect(inside.x, inside.y, width, inside.height), value <= 25f ? low : normal);
        }
    }
}
