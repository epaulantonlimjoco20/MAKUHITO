using UnityEngine;

namespace CozyPet
{
    // Food and bites are part of the new character frames. These crumbs mark the bite.
    public sealed class PetEatingEffect : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private GameObject[] crumbs = new GameObject[0];
        private float crumbTime;
        private void OnEnable()
        {
            if (pet != null) { pet.ActivityChanged += Refresh; pet.FrameShown += ShowBite; }
        }
        private void Start() { HideCrumbs(); }
        private void Refresh(PetActivity activity) { crumbTime = 0f; HideCrumbs(); }
        private void ShowBite(PetState state, int frame)
        {
            if (pet == null || pet.Activity != PetActivity.Eat || state != PetState.Eating || frame != 2) return;
            crumbTime = 0.3f;
            foreach (GameObject crumb in crumbs) if (crumb != null) crumb.SetActive(true);
        }
        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            crumbTime = Mathf.Max(0f, crumbTime - Time.deltaTime);
            if (crumbTime <= 0f) HideCrumbs();
        }
        private void HideCrumbs() { foreach (GameObject crumb in crumbs) if (crumb != null) crumb.SetActive(false); }
        private void OnDisable()
        {
            if (pet != null) { pet.ActivityChanged -= Refresh; pet.FrameShown -= ShowBite; }
            HideCrumbs();
        }
    }
}
