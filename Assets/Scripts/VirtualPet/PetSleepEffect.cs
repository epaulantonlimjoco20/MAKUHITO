using UnityEngine;

namespace CozyPet
{
    public sealed class PetSleepEffect : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private RectTransform[] symbols = new RectTransform[0];
        private Vector2[] origins;
        private float elapsed;
        private void Awake()
        {
            origins = new Vector2[symbols.Length];
            for (int i = 0; i < symbols.Length; i++) if (symbols[i] != null) origins[i] = symbols[i].anchoredPosition;
        }
        private void OnEnable() { if (pet != null) pet.ActivityChanged += Refresh; }
        private void Start() { if (pet != null) Refresh(pet.Activity); }
        private void Refresh(PetActivity activity)
        {
            elapsed = 0f;
            foreach (RectTransform symbol in symbols) if (symbol != null) symbol.gameObject.SetActive(activity == PetActivity.Sleep);
        }
        private void Update()
        {
            if (pet == null || pet.Activity != PetActivity.Sleep) return;
            elapsed += Time.deltaTime;
            for (int i = 0; i < symbols.Length; i++)
                if (symbols[i] != null) symbols[i].anchoredPosition = origins[i] + new Vector2(Mathf.Round(Mathf.Sin(elapsed * 1.6f - i) * 3f), Mathf.Round(Mathf.Sin(elapsed * 1.8f - i * 1.1f) * 5f));
        }
        private void OnDisable() { if (pet != null) pet.ActivityChanged -= Refresh; }
    }
}
