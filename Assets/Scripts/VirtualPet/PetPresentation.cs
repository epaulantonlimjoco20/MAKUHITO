using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    // Repositions existing objects. The same layout is also saved in SampleScene.
    [DefaultExecutionOrder(-200), DisallowMultipleComponent]
    public sealed class PetPresentation : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite basketballCourt, bedroom, kitchen, library, basketball, garden;
        private static readonly Color Ink = new Color(0.28f, 0.19f, 0.14f);
        private static readonly Color Cream = new Color(0.98f, 0.92f, 0.76f);
        private static readonly Color Moss = new Color(0.43f, 0.61f, 0.32f);
        public static Vector2 LayoutSize
        {
            get
            {
#if UNITY_STANDALONE || UNITY_EDITOR
                return new Vector2(1366f, 768f);
#else
                return new Vector2(512f, 768f);
#endif
            }
        }
        private void Awake() { ApplyLayout(); }

        public void ApplyLayout()
        {
            RectTransform root = transform.Find("512x768 Portrait") as RectTransform;
            if (root == null) return;
            PetController pet = root.GetComponentInChildren<PetController>(true);
            PetUI ui = root.GetComponentInChildren<PetUI>(true);
            Canvas canvas = GetComponent<Canvas>();
            if (pet == null || ui == null || canvas == null) return;
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = LayoutSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            canvas.pixelPerfect = true;
            Place(root, Vector2.zero, LayoutSize);
            foreach (string name in new[] { "Interface paper", "Header subtitle", "Care badge", "Subtitle",
                "Mood", "Mood panel", "Activity heading",
                "Activity caption", "Keyboard hint", "IDLE Button", "IDLE active selection ring",
                "Happy emotion button", "Sad emotion button", "Crying emotion button" })
                Active(root, name, false);
            foreach (string name in new[] { "Cozy farm", "Left sign rope", "Right sign rope", "Wooden title sign",
                "Title inset", "Title", "Stamina panel", "Stamina title", "Stamina number", "Stamina bar",
                "Mood heading", "Mood name", "Mood bar", "Controls panel", "Current activity", "Activity plaque" })
                Active(root, name, true);

            Place(Find(root, "Cozy farm"), Vector2.zero, new Vector2(512f, 768f));
            Find(root, "Cozy farm")?.SetAsFirstSibling();
            Place(Find(root, "Left sign rope"), new Vector2(-130f, 366f), new Vector2(8f, 36f));
            Place(Find(root, "Right sign rope"), new Vector2(130f, 366f), new Vector2(8f, 36f));
            Place(Find(root, "Wooden title sign"), new Vector2(0f, 330f), new Vector2(356f, 60f));
            Place(Find(root, "Title inset"), new Vector2(0f, 330f), new Vector2(336f, 42f));
            Label(root, "Title", "MAKUHITO", new Vector2(0f, 330f), new Vector2(320f, 30f), 3f);
            Place(Find(root, "Stamina panel"), new Vector2(0f, 234f), new Vector2(410f, 112f));
            Label(root, "Stamina title", "STAMINA", new Vector2(-100f, 269f), new Vector2(160f, 20f), 2f);
            Label(root, "Stamina number", "100/100", new Vector2(125f, 269f), new Vector2(128f, 20f), 2f);
            Place(Find(root, "Stamina bar"), new Vector2(0f, 246f), new Vector2(366f, 20f));
            Label(root, "Mood heading", "MOOD", new Vector2(-138f, 219f), new Vector2(90f, 20f), 2f);
            Label(root, "Mood name", "CALM 55.00/100", new Vector2(60f, 219f), new Vector2(244f, 20f), 2f);
            Place(Find(root, "Mood bar"), new Vector2(0f, 195f), new Vector2(366f, 18f));
            Place(Find(root, "Controls panel"), new Vector2(0f, -281f), new Vector2(460f, 166f));
            RectTransform plaque = Find(root, "Activity plaque");
            Place(plaque, new Vector2(0f, -216f), new Vector2(210f, 34f));
            Label(root, "Current activity", "FEELING CALM", plaque != null ? Vector2.zero : new Vector2(0f, -216f), new Vector2(196f, 20f), 2f);

            RectTransform stage = Find(root, "Pet World");
            if (stage == null) return;
            Place(stage, new Vector2(0f, -10f), new Vector2(512f, 348f));
            stage.SetSiblingIndex(1);
            RawImage current = Find(transform, "Current environment")?.GetComponent<RawImage>();
            RawImage previous = Find(transform, "Previous environment")?.GetComponent<RawImage>();
            foreach (RawImage image in new[] { previous, current })
            {
                if (image == null) continue;
                // Rooms belong behind the whole canvas, outside the pet's clip mask.
                image.rectTransform.SetParent(transform, false);
                Place(image.rectTransform, Vector2.zero, new Vector2(512f, 768f));
                image.raycastTarget = false;
                image.texture = null; image.color = Color.clear;
            }
            if (previous != null) previous.rectTransform.SetAsFirstSibling();
            if (current != null) current.rectTransform.SetSiblingIndex(1);
            PetBackgroundManager manager = stage.GetComponent<PetBackgroundManager>();
            RectTransform backdrop = transform as RectTransform;
            RectTransform neutral = Find(root, "Cozy farm");
            if (manager != null) manager.Configure(pet, backdrop, current, previous, basketballCourt, bedroom, kitchen, library, garden,
                neutral != null ? neutral.gameObject : null);
            RectTransform character = pet.GetComponent<RectTransform>();
            Place(character, new Vector2(0f, -134f), new Vector2(200f, 180f), new Vector2(0.5f, 0f));
            pet.ResetPose(new Vector2(0f, -134f));
            RectTransform shadow = Find(root, "Pet shadow");
            Place(shadow, new Vector2(0f, -134f), new Vector2(110f, 12f));
            shadow?.SetSiblingIndex(2);
            stage.GetComponent<PetStageLayout>()?.Configure(pet, stage, shadow);
            Image ball = Find(root, "Basketball")?.GetComponent<Image>();
            RectTransform ballShadow = Find(root, "Ball shadow");
            if (ball != null)
            {
                ball.sprite = basketball; ball.color = Color.white; ball.preserveAspect = true; ball.raycastTarget = false;
                Place(ball.rectTransform, new Vector2(60f, -106f), new Vector2(24f, 24f));
                ball.rectTransform.SetAsLastSibling(); ball.gameObject.SetActive(false);
            }
            Place(ballShadow, new Vector2(60f, -132f), new Vector2(22f, 6f));
            if (ballShadow != null) { ballShadow.SetSiblingIndex(3); ballShadow.gameObject.SetActive(false); }
            stage.GetComponent<PetBasketball>()?.Configure(pet, ball, ballShadow);
            for (int i = 1; i <= 3; i++)
            {
                RectTransform symbol = Find(root, "Sleep Z " + i);
                if (symbol == null) continue;
                Place(symbol, new Vector2(55f + i * 18f, 56f + i * 18f), new Vector2(30f, 30f));
                symbol.GetComponent<PixelLabel>()?.ConfigurePixelText("Z", i + 1, Ink);
                symbol.gameObject.SetActive(false);
            }
            for (int i = 1; i <= 3; i++)
            {
                RectTransform crumb = Find(root, "Snack crumb " + i);
                Place(crumb, new Vector2(-12f + i * 8f, -78f - i * 4f), new Vector2(4f, 4f));
                if (crumb != null) crumb.gameObject.SetActive(false);
            }

            string[] names = { "PLAY", "EAT", "SLEEP", "STUDY" };
            PixelShape[] icons = { PixelShape.PlayIcon, PixelShape.EatIcon, PixelShape.SleepIcon, PixelShape.BookIcon };
            Button[] controls = new Button[4];
            GameObject[] rings = new GameObject[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform buttonRect = Find(root, names[i] + " Button");
                if (buttonRect == null) continue;
                Place(buttonRect, new Vector2(-162f + i * 108f, -275f), new Vector2(76f, 76f));
                buttonRect.gameObject.SetActive(true);
                Button button = controls[i] = buttonRect.GetComponent<Button>();
                RectTransform artwork = Find(root, names[i] + " artwork");
                Place(artwork, Vector2.zero, new Vector2(76f, 76f));
                PixelGraphic panel = artwork != null ? artwork.GetComponent<PixelGraphic>() : null;
                if (panel != null) panel.Configure(PixelShape.Circle, Cream, 4f);
                if (button != null)
                {
                    button.transition = Selectable.Transition.ColorTint; button.targetGraphic = panel;
                    ColorBlock colors = ColorBlock.defaultColorBlock;
                    colors.highlightedColor = new Color(1f, 0.98f, 0.9f);
                    colors.pressedColor = new Color(0.76f, 0.72f, 0.62f);
                    colors.selectedColor = Color.white;
                    colors.disabledColor = Color.black;
                    colors.fadeDuration = 0.1f; button.colors = colors;
                }
                Image hit = buttonRect.GetComponent<Image>();
                if (hit != null) { hit.color = Color.clear; hit.raycastTarget = true; }
                RectTransform icon = Find(root, names[i] + " pixel icon");
                Place(icon, Vector2.zero, new Vector2(32f, 32f));
                icon?.GetComponent<PixelGraphic>()?.Configure(icons[i], i == 0 ? new Color(0.95f, 0.55f, 0.2f) : Moss);
                Label(root, names[i] + " caption", names[i], new Vector2(0f, -62f), new Vector2(86f, 20f), 2f);
                RectTransform ring = Find(root, names[i] + " active selection ring");
                if (ring != null)
                {
                    Place(ring, Vector2.zero, new Vector2(88f, 88f)); ring.SetAsFirstSibling();
                    ring.GetComponent<PixelGraphic>()?.Configure(PixelShape.Circle, Moss, 2f);
                    rings[i] = ring.gameObject; rings[i].SetActive(false);
                }
                RectTransform focus = Find(root, names[i] + " keyboard focus");
                Place(focus, new Vector2(0f, -48f), new Vector2(24f, 2f));
                if (focus != null) focus.gameObject.SetActive(false);
                Active(root, names[i] + " requirement", false);
                foreach (Animator animator in buttonRect.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
            }
            for (int i = 0; i < controls.Length; i++)
            {
                if (controls[i] == null) continue;
                Navigation navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft = controls[(i + 3) % 4], selectOnRight = controls[(i + 1) % 4],
                    selectOnUp = controls[(i + 3) % 4], selectOnDown = controls[(i + 1) % 4] };
                controls[i].navigation = navigation;
            }
            RectTransform feedbackRect = Find(root, "Action feedback");
            Place(feedbackRect, new Vector2(0f, -372f), new Vector2(468f, 20f));
            TMP_Text feedback = feedbackRect != null ? feedbackRect.GetComponent<TMP_Text>() : null;
            if (feedback != null)
            {
                if (font != null) feedback.font = font;
                feedback.fontSize = 18f; feedback.color = Ink;
                feedback.textWrappingMode = TextWrappingModes.NoWrap;
                feedback.overflowMode = TextOverflowModes.Overflow;
                feedback.alignment = TextAlignmentOptions.Center; feedback.raycastTarget = false;
                feedback.text = "ARROWS TO MOVE / ENTER TO SELECT";
            }
            ApplyLandscape(root, stage, controls);
            ui.Configure(controls, rings, feedback);
            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
            {
                PetUIComponents.EnsureRenderer(graphic.gameObject);
                if (graphic.GetComponent<Button>() == null) graphic.raycastTarget = false;
            }
        }

        private void ApplyLandscape(RectTransform root, RectTransform stage, Button[] controls)
        {
            bool landscape = LayoutSize.x > LayoutSize.y;
            if (landscape)
            {
                Place(Find(root, "Cozy farm"), Vector2.zero, LayoutSize);
                Place(stage, new Vector2(0f, -10f), new Vector2(LayoutSize.x, 348f));
                Place(Find(root, "Stamina panel"), new Vector2(0f, 234f), new Vector2(900f, 112f));
                Place(Find(root, "Stamina title"), new Vector2(-320f, 255f), new Vector2(160f, 20f));
                Place(Find(root, "Stamina number"), new Vector2(-95f, 255f), new Vector2(128f, 20f));
                Place(Find(root, "Stamina bar"), new Vector2(-220f, 218f), new Vector2(366f, 20f));
                Place(Find(root, "Mood heading"), new Vector2(82f, 255f), new Vector2(90f, 20f));
                Place(Find(root, "Mood name"), new Vector2(280f, 255f), new Vector2(244f, 20f));
                Place(Find(root, "Mood bar"), new Vector2(220f, 218f), new Vector2(366f, 18f));
                Place(Find(root, "Controls panel"), new Vector2(0f, -279f), new Vector2(900f, 190f));
                Place(Find(root, "Activity plaque"), new Vector2(0f, -202f), new Vector2(230f, 34f));
                Place(Find(root, "Current activity"), Vector2.zero, new Vector2(218f, 26f));
                Place(Find(root, "Action feedback"), new Vector2(0f, -354f), new Vector2(820f, 26f));
            }
            string[] keys = { "P", "E", "L", "T" };
            for (int i = 0; i < controls.Length; i++)
            {
                if (controls[i] == null) continue;
                RectTransform button = controls[i].transform as RectTransform;
                if (landscape) Place(button, new Vector2(-300f + i * 200f, -266f), new Vector2(76f, 76f));
                // Outside the artwork so locked buttons retain a readable shortcut.
                Transform existing = button.Find("Hotkey badge");
                RectTransform badge = existing as RectTransform;
                if (badge == null)
                {
                    badge = new GameObject("Hotkey badge", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
                    badge.SetParent(button, false);
                }
                Place(badge, landscape ? new Vector2(60f, 0f) : new Vector2(43f, 25f), new Vector2(34f, 34f));
                badge.SetAsLastSibling();
                PetUIComponents.GetOrAdd<PixelGraphic>(badge.gameObject).Configure(PixelShape.Panel, Cream, 2f);
                RectTransform letter = badge.Find("Key letter") as RectTransform;
                if (letter == null)
                {
                    letter = new GameObject("Key letter", typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
                    letter.SetParent(badge, false);
                }
                Place(letter, Vector2.zero, new Vector2(28f, 28f));
                PetUIComponents.GetOrAdd<PixelLabel>(letter.gameObject).ConfigureReadableText(keys[i], 22f, Ink, font);
            }
        }

        private static RectTransform Find(Transform root, string name)
        { return root.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(t => t.name == name); }
        private static void Active(Transform root, string name, bool active)
        { RectTransform rect = Find(root, name); if (rect != null) rect.gameObject.SetActive(active); }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        { Place(rect, position, size, new Vector2(0.5f, 0.5f)); }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 pivot)
        {
            if (rect == null) return;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot; rect.anchoredPosition = position;
            rect.sizeDelta = size; rect.localScale = Vector3.one;
        }
        private void Label(Transform root, string name, string value, Vector2 position, Vector2 size, float pixels)
        {
            RectTransform rect = Find(root, name);
            Place(rect, position, size);
            float textSize = pixels >= 3f ? 30f : name.EndsWith(" caption") ? 22f : 20f;
            if (rect != null) rect.GetComponent<PixelLabel>()?.ConfigureReadableText(value, textSize, Ink, font);
        }
    }
}
