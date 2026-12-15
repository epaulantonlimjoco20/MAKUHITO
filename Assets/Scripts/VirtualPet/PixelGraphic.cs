using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    public enum PixelShape { Panel, Circle, IdleIcon, PlayIcon, EatIcon, SleepIcon, Backdrop, Bowl, BookIcon }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelGraphic : MaskableGraphic
    {
        [SerializeField] private PixelShape shape;
        [SerializeField] private Color outline = new Color(0.25f, 0.16f, 0.12f);
        [SerializeField] private float border = 4f;
        public void Configure(PixelShape kind,Color tint,float edge=2f) { shape=kind; color=tint; border=edge; raycastTarget=false; SetVerticesDirty(); }
        protected override void OnEnable() { PetUIComponents.EnsureRenderer(gameObject); base.OnEnable(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r = rectTransform.rect;
            if (shape == PixelShape.Backdrop) { DrawBackdrop(vh, r); return; }
            if (shape == PixelShape.Circle)
            {
                if (border > 0f) Circle(vh, r, outline);
                Circle(vh, new Rect(r.x + border, r.y + border, r.width - border * 2, r.height - border * 2), color); return;
            }
            if (shape == PixelShape.Panel)
            {
                Panel(vh, r, outline, 8); Panel(vh, new Rect(r.x + border, r.y + border, r.width - border * 2, r.height - border * 2), color, 4); return;
            }
            float sx = r.width / 16f, sy = r.height / 16f;
            void Box(float x, float y, float w, float h, Color c) { Quad(vh, new Rect(r.x + x * sx, r.y + y * sy, w * sx, h * sy), c); }
            Color dark = outline;
            if (shape == PixelShape.IdleIcon)
            {
                Box(2, 2, 12, 2, dark); Box(4, 4, 8, 2, dark); Box(6, 6, 4, 4, dark); Box(5, 10, 6, 2, dark); Box(6, 12, 4, 2, dark);
                Box(7, 8, 2, 3, color);
            }
            else if (shape == PixelShape.PlayIcon)
            {
                Box(5, 1, 6, 14, dark); Box(3, 3, 10, 10, dark); Box(1, 5, 14, 6, dark);
                Box(5, 3, 6, 10, color); Box(3, 5, 10, 6, color); Box(7, 3, 2, 10, dark); Box(3, 7, 10, 2, dark);
            }
            else if (shape == PixelShape.EatIcon || shape == PixelShape.Bowl)
            {
                Box(1, 7, 14, 2, dark); Box(2, 3, 12, 4, dark); Box(4, 1, 8, 2, dark); Box(3, 4, 10, 3, color);
                Box(4, 10, 2, 4, dark); Box(9, 11, 2, 4, dark);
            }
            else if (shape == PixelShape.BookIcon)
            {
                // An open book matching the other built-in pixel icons.
                Box(1, 2, 14, 11, dark); Box(0, 3, 16, 8, dark);
                Box(1, 1, 6, 2, color); Box(9, 1, 6, 2, color);
                Color page = new Color(0.98f, 0.92f, 0.76f);
                Box(2, 4, 5, 8, page); Box(9, 4, 5, 8, page);
                Box(7, 3, 2, 9, color);
                Box(3, 9, 3, 1, dark); Box(3, 7, 3, 1, dark); Box(3, 5, 2, 1, dark);
                Box(10, 9, 3, 1, dark); Box(10, 7, 3, 1, dark); Box(10, 5, 2, 1, dark);
            }
            else if (shape == PixelShape.SleepIcon)
            {
                Box(4, 2, 8, 12, dark); Box(2, 4, 12, 8, dark); Box(4, 4, 8, 8, color);
                // A dark crescent cutout, with no bright square in the Sleep icon.
                Box(8, 8, 7, 7, dark); Box(11, 2, 2, 2, dark);
            }
        }
        public static void Quad(VertexHelper vh, Rect r, Color c)
        {
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMin, 0f), c, Vector2.zero); vh.AddVert(new Vector3(r.xMin, r.yMax, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax, 0f), c, Vector2.zero); vh.AddVert(new Vector3(r.xMax, r.yMin, 0f), c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start + 2, start + 3, start);
        }
        private static void Panel(VertexHelper vh, Rect r, Color c, float corner)
        {
            corner = Mathf.Min(corner, Mathf.Min(r.width, r.height) * 0.25f);
            Quad(vh, new Rect(r.x + corner, r.y, r.width - corner * 2, r.height), c);
            Quad(vh, new Rect(r.x, r.y + corner, r.width, r.height - corner * 2), c);
        }
        private static void Circle(VertexHelper vh, Rect r, Color c)
        {
            float radius = r.height * 0.5f;
            if (radius <= 0f || r.width <= 0f) return;
            float step = r.height < 20f ? 2f : 4f;
            for (float y = -radius; y < radius; y += step)
            {
                float normalizedY = (y + step * 0.5f) / radius;
                float half = Mathf.Floor(r.width * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - normalizedY * normalizedY)) / step) * step;
                if (half > 0f) Quad(vh, new Rect(r.center.x - half, r.center.y + y, half * 2f, Mathf.Min(step, radius - y)), c);
            }
        }
        private void DrawBackdrop(VertexHelper vh, Rect r)
        {
            Color sky = new Color(0.76f, 0.87f, 0.81f), moss = new Color(0.45f, 0.59f, 0.34f), grass = new Color(0.63f, 0.72f, 0.43f);
            Color cream = new Color(0.99f, 0.94f, 0.79f), wood = new Color(0.66f, 0.43f, 0.27f);
            void B(float x, float y, float w, float h, Color c)
            { Quad(vh, new Rect(r.x + x * r.width / 512f, r.y + y * r.height / 768f,
                w * r.width / 512f, h * r.height / 768f), c); }
            B(0, 0, 512, 768, sky);
            B(28, 530, 120, 16, cream); B(48, 546, 76, 12, cream); B(370, 566, 110, 16, cream); B(394, 582, 56, 12, cream);
            for (int x = 0; x < 512; x += 16)
            {
                float hill = 286 + Mathf.Round((Mathf.Sin(x * 0.012f) * 42 + Mathf.Cos(x * 0.029f) * 14) / 8) * 8;
                B(x, 184, 16, hill - 184, moss);
            }
            B(0, 0, 512, 276, grass); B(0, 250, 512, 8, new Color(0.73f, 0.79f, 0.49f));
            B(0, 292, 512, 8, wood); B(0, 318, 512, 8, wood);
            for (int x = 12; x < 512; x += 48) { B(x, 274, 12, 72, outline); B(x + 3, 274, 6, 68, wood); }
            // Small barn, orchard trees and flat stepped shadows frame the pet.
            B(32, 280, 92, 66, new Color(0.76f, 0.4f, 0.29f)); B(24, 342, 108, 8, outline); B(32, 350, 92, 8, outline);
            B(42, 358, 72, 8, outline); B(54, 366, 48, 8, outline); B(62, 280, 28, 44, wood); B(70, 280, 12, 36, outline);
            for (int x = 380; x <= 452; x += 72)
            {
                B(x + 20, 280, 12, 94, wood); B(x, 348, 52, 48, moss); B(x + 8, 340, 36, 64, moss);
                B(x + 12, 360, 8, 8, new Color(0.83f, 0.45f, 0.28f));
            }
            for (int i = 0; i < 35; i++)
            {
                int x = (i * 73 + 22) % 500, y = 160 + (i * 37) % 94;
                B(x, y, 4, 8, moss); B(x + 4, y, 4, 4, moss);
                if (i % 4 == 0) { B(x, y + 8, 4, 4, cream); B(x + 4, y + 8, 4, 4, new Color(0.88f, 0.64f, 0.33f)); }
            }
        }
    }
}
