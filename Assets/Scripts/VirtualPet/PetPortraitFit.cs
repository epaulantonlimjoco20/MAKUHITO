using UnityEngine;
namespace CozyPet
{
    [ExecuteAlways]
    public sealed class PetPortraitFit : MonoBehaviour
    {
        [SerializeField] private RectTransform portrait;
        private void LateUpdate()
        {
            if (portrait == null || !(portrait.parent is RectTransform parent)) return;
            portrait.anchorMin = portrait.anchorMax = new Vector2(0.5f, 0.5f);
            portrait.pivot = new Vector2(0.5f, 0.5f);
            Vector2 size = PetPresentation.LayoutSize;
            portrait.sizeDelta = size;
            portrait.anchoredPosition = Vector2.zero;
            float scale = Mathf.Min(parent.rect.width / size.x, parent.rect.height / size.y);
            portrait.localScale = Vector3.one * Mathf.Max(0.01f, scale);
        }
    }
}
