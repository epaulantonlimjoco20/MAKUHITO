using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CozyPet
{
    // Tiny embedded bitmap font: no font download or text-atlas dependency.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelLabel : MaskableGraphic
    {
        [SerializeField] private string text = "";
        [SerializeField] private float pixelSize = 3f;
        [SerializeField] private TMP_Text clearLabel;
        public string Text => text;
        public void ConfigurePixelText(string value, float size, Color tint)
        {
            if (clearLabel != null) clearLabel.gameObject.SetActive(false);
            clearLabel = null;
            text = value; pixelSize = size; color = tint; raycastTarget = false;
            SetVerticesDirty();
        }
        public void UseTextMeshPro(TMP_Text label) { clearLabel = label; if (label != null) label.text = text; SetVerticesDirty(); }
        public void ConfigureReadableText(string value, float size, Color tint, TMP_FontAsset font)
        {
            if (font == null) { ConfigurePixelText(value, Mathf.Max(2f, size / 8f), tint); return; }
            if (clearLabel == null) clearLabel = GetComponentInChildren<TMP_Text>(true);
            if (clearLabel == null)
            {
                var child = new GameObject("Readable text", typeof(RectTransform), typeof(CanvasRenderer));
                child.transform.SetParent(transform, false);
                clearLabel = child.AddComponent<TextMeshProUGUI>();
            }
            clearLabel.gameObject.SetActive(true);
            clearLabel.rectTransform.anchorMin = Vector2.zero;
            clearLabel.rectTransform.anchorMax = Vector2.one;
            clearLabel.rectTransform.offsetMin = clearLabel.rectTransform.offsetMax = Vector2.zero;
            clearLabel.rectTransform.localScale = Vector3.one;
            clearLabel.font = font;
            clearLabel.fontSharedMaterial = font.material;
            clearLabel.fontSize = size;
            clearLabel.fontStyle = FontStyles.Normal;
            clearLabel.enableAutoSizing = false;
            clearLabel.textWrappingMode = TextWrappingModes.NoWrap;
            clearLabel.overflowMode = TextOverflowModes.Overflow;
            clearLabel.alignment = TextAlignmentOptions.Center;
            clearLabel.margin = Vector4.zero;
            clearLabel.color = tint;
            clearLabel.raycastTarget = false;
            text = value; color = tint; raycastTarget = false;
            clearLabel.text = value;
            SetVerticesDirty();
        }
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            {'A',"01110/10001/10001/11111/10001/10001/10001"}, {'B',"11110/10001/10001/11110/10001/10001/11110"},
            {'C',"01111/10000/10000/10000/10000/10000/01111"}, {'D',"11110/10001/10001/10001/10001/10001/11110"},
            {'E',"11111/10000/10000/11110/10000/10000/11111"}, {'F',"11111/10000/10000/11110/10000/10000/10000"},
            {'G',"01111/10000/10000/10111/10001/10001/01111"}, {'H',"10001/10001/10001/11111/10001/10001/10001"},
            {'I',"11111/00100/00100/00100/00100/00100/11111"}, {'J',"00111/00010/00010/00010/10010/10010/01100"},
            {'K',"10001/10010/10100/11000/10100/10010/10001"}, {'L',"10000/10000/10000/10000/10000/10000/11111"},
            {'M',"10001/11011/10101/10101/10001/10001/10001"}, {'N',"10001/11001/10101/10011/10001/10001/10001"},
            {'O',"01110/10001/10001/10001/10001/10001/01110"}, {'P',"11110/10001/10001/11110/10000/10000/10000"},
            {'Q',"01110/10001/10001/10001/10101/10010/01101"}, {'R',"11110/10001/10001/11110/10100/10010/10001"},
            {'S',"01111/10000/10000/01110/00001/00001/11110"}, {'T',"11111/00100/00100/00100/00100/00100/00100"},
            {'U',"10001/10001/10001/10001/10001/10001/01110"}, {'V',"10001/10001/10001/10001/10001/01010/00100"},
            {'W',"10001/10001/10001/10101/10101/11011/10001"}, {'X',"10001/10001/01010/00100/01010/10001/10001"},
            {'Y',"10001/10001/01010/00100/00100/00100/00100"}, {'Z',"11111/00001/00010/00100/01000/10000/11111"},
            {'0',"01110/10001/10011/10101/11001/10001/01110"}, {'1',"00100/01100/00100/00100/00100/00100/01110"},
            {'2',"01110/10001/00001/00010/00100/01000/11111"}, {'3',"11110/00001/00001/01110/00001/00001/11110"},
            {'4',"00010/00110/01010/10010/11111/00010/00010"}, {'5',"11111/10000/10000/11110/00001/00001/11110"},
            {'6',"01110/10000/10000/11110/10001/10001/01110"}, {'7',"11111/00001/00010/00100/01000/01000/01000"},
            {'8',"01110/10001/10001/01110/10001/10001/01110"}, {'9',"01110/10001/10001/01111/00001/00001/01110"},
            {'/',"00001/00001/00010/00100/01000/10000/10000"}, {'\'',"00100/00100/00000/00000/00000/00000/00000"},
            {'-',"00000/00000/00000/11111/00000/00000/00000"}, {'.',"00000/00000/00000/00000/00000/00110/00110"}
        };
        public void SetText(string value) { if (text == value) return; text = value; if (clearLabel != null) { if (clearLabel.text != value) clearLabel.text = value; } else SetVerticesDirty(); }
        protected override void OnEnable() { PetUIComponents.EnsureRenderer(gameObject); base.OnEnable(); if (clearLabel != null) clearLabel.text = text; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (clearLabel != null || string.IsNullOrEmpty(text)) return;
            Rect r = rectTransform.rect;
            float p = Mathf.Min(pixelSize, r.width / Mathf.Max(1f, text.Length * 6 - 1));
            float left = r.center.x - (text.Length * 6 - 1) * p / 2;
            float top = r.center.y + 7 * p / 2;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Glyphs.TryGetValue(char.ToUpperInvariant(text[i]), out string glyph)) continue;
                int cell = 0;
                foreach (char bit in glyph)
                {
                    if (bit == '/') continue;
                    if (bit == '1') PixelGraphic.Quad(vh, new Rect(left + (i * 6 + cell % 5) * p, top - (cell / 5 + 1) * p, p, p), color);
                    cell++;
                }
            }
        }
    }
}
