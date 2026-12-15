using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    [ExecuteAlways, DefaultExecutionOrder(20), DisallowMultipleComponent]
    public sealed class PetBackgroundManager : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RawImage currentImage, previousImage;
        [SerializeField] private GameObject neutralBackground;
        [SerializeField] private Sprite basketballCourt, bedroom, kitchen, library, garden;
        [SerializeField, Range(0f, 0.2f)] private float transitionSeconds = 0.12f;
        private float fade;

        public void Configure(PetController controller, RectTransform area,
            RawImage front, RawImage back, Sprite court, Sprite room, Sprite foodRoom, Sprite books, Sprite outside,
            GameObject neutral = null)
        {
            if (pet != null) pet.ActivityChanged -= Change;
            pet = controller; viewport = area;
            currentImage = front; previousImage = back;
            basketballCourt = court; bedroom = room; kitchen = foodRoom; library = books; garden = outside;
            if (neutral != null) neutralBackground = neutral;
            if (!Application.IsPlaying(gameObject)) { RefreshGardenPreview(); return; }
            if (isActiveAndEnabled && pet != null) pet.ActivityChanged += Change;
            if (pet != null) Change(pet.Activity);
        }
        private void OnEnable()
        {
            if (!Application.IsPlaying(gameObject)) { RefreshGardenPreview(); return; }
            if (pet == null) return;
            pet.ActivityChanged -= Change;
            pet.ActivityChanged += Change;
        }
        private void Start()
        {
            if (!Application.IsPlaying(gameObject)) { RefreshGardenPreview(); return; }
            if (pet != null) Change(pet.Activity);
        }

        private void RefreshGardenPreview()
        {
            if (!gameObject.scene.IsValid() || !gameObject.scene.isLoaded || currentImage == null) return;
#if UNITY_EDITOR
            // A scene already open during script reload may not have picked up
            // the newly serialized garden reference yet.
            if (garden == null) garden = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Sprites/Backgrounds/Background_OutsideHouse.png");
#endif
            if (garden == null) return;
            if (neutralBackground != null && neutralBackground.activeSelf) neutralBackground.SetActive(false);
            currentImage.texture = garden.texture;
            currentImage.color = Color.white;
            if (previousImage != null) previousImage.color = Color.clear;
            Fit(currentImage); Fit(previousImage);
        }
        private void Change(PetActivity activity)
        {
            Sprite sprite;
            switch (activity)
            {
                case PetActivity.Play: sprite = basketballCourt; break;
                case PetActivity.Sleep: sprite = bedroom; break;
                case PetActivity.Eat: sprite = kitchen; break;
                case PetActivity.Study: sprite = library; break;
                default: sprite = garden; break;
            }
            if (currentImage == null || sprite == null) return;
            if (neutralBackground != null) neutralBackground.SetActive(false);
            if (currentImage.texture == sprite.texture) return;
            if (previousImage != null)
            {
                previousImage.texture = currentImage.texture;
                previousImage.color = currentImage.texture != null ? Color.white : Color.clear;
            }
            currentImage.texture = sprite.texture;
            bool hasPrevious = previousImage != null && previousImage.texture != null;
            fade = hasPrevious ? 0f : transitionSeconds;
            currentImage.color = hasPrevious ? Color.clear : Color.white;
            Fit(currentImage); Fit(previousImage);
        }
        private void LateUpdate()
        {
            if (!Application.IsPlaying(gameObject)) { RefreshGardenPreview(); return; }
            fade += Time.deltaTime;
            float amount = transitionSeconds <= 0f ? 1f : Mathf.Clamp01(fade / transitionSeconds);
            if (currentImage != null && currentImage.texture != null)
                currentImage.color = new Color(1f, 1f, 1f, amount);
            if (previousImage != null)
                previousImage.color = new Color(1f, 1f, 1f, previousImage.texture != null ? 1f - amount : 0f);
            Fit(currentImage); Fit(previousImage);
        }
        private void Fit(RawImage image)
        {
            if (image == null || viewport == null) return;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            Rect area = viewport.rect;
#if UNITY_EDITOR
            // The desktop UI stays landscape even when the Game view is set to
            // a portrait device. Keep its edit preview aligned with that UI,
            // instead of magnifying a small section of the garden behind it.
            if (!Application.IsPlaying(gameObject) && area.height > area.width &&
                transform.parent is RectTransform layout && layout.parent == viewport &&
                layout.rect.width > layout.rect.height)
            {
                Vector2 center = viewport.InverseTransformPoint(layout.position);
                Vector2 size = Vector2.Scale(layout.rect.size,
                    new Vector2(Mathf.Abs(layout.localScale.x), Mathf.Abs(layout.localScale.y)));
                area = new Rect(center - size * 0.5f, size);
            }
#endif
            image.rectTransform.anchoredPosition = area.center;
            image.rectTransform.sizeDelta = area.size;
            image.raycastTarget = false;
            image.maskable = false;

            // Cover the viewport with the actual wide artwork. Sampling stays
            // inside the texture, avoiding the old repeated edge-color bands.
            if (image.texture == null) { image.uvRect = new Rect(0f, 0f, 1f, 1f); return; }
            image.uvRect = CoverUV(area.size, new Vector2(image.texture.width, image.texture.height));
        }

        public static Rect CoverUV(Vector2 view, Vector2 texture)
        {
            if (view.x <= 0f || view.y <= 0f || texture.x <= 0f || texture.y <= 0f)
                return new Rect(0f, 0f, 1f, 1f);
            float viewAspect = view.x / view.y;
            float textureAspect = texture.x / texture.y;
            float width = Mathf.Min(1f, viewAspect / textureAspect);
            float height = Mathf.Min(1f, textureAspect / viewAspect);
            return new Rect((1f - width) * 0.5f, (1f - height) * 0.5f, width, height);
        }
        private void OnDisable() { if (pet != null) pet.ActivityChanged -= Change; }
    }
}
