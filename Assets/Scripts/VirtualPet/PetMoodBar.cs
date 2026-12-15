using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PetMoodBar : MaskableGraphic
    {
        [SerializeField] private PetMood mood;
        private float value = 55f;
        protected override void OnEnable()
        {
            PetUIComponents.EnsureRenderer(gameObject);
            base.OnEnable();
            raycastTarget = false;
            if (mood != null) { mood.Changed += Refresh; Refresh(mood.Value); }
        }
        protected override void OnDisable()
        { if (mood != null) mood.Changed -= Refresh; base.OnDisable(); }
        private void Refresh(float current) { value = current; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            PixelGraphic.Quad(vh, r, new Color(0.26f, 0.18f, 0.16f));
            Rect inside = new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f);
            PixelGraphic.Quad(vh, inside, new Color(0.82f, 0.76f, 0.61f));
            Color tint = value < 30f ? new Color(0.78f, 0.39f, 0.39f)
                : value < 50f ? new Color(0.89f, 0.66f, 0.32f) : new Color(0.56f, 0.65f, 0.39f);
            float width = Mathf.Round(inside.width * Mathf.Clamp01(value / 100f));
            if (width > 0f) PixelGraphic.Quad(vh, new Rect(inside.x, inside.y, width, inside.height), tint);
        }
    }
}
