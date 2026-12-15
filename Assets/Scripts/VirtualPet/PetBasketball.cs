using System;
using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    [DefaultExecutionOrder(10), DisallowMultipleComponent]
    public sealed class PetBasketball : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private PetDribblePose pose;
        [SerializeField] private Image ball;
        [SerializeField] private RectTransform shadow;
        public event Action Bounced;
        private int lastImpact, cycle = -1;
        private bool released;
        private float releaseY, releaseX;

        public void Configure(PetController controller, Image artwork, RectTransform floorShadow)
        {
            if (pet != null) pet.ActivityChanged -= Refresh;
            pet = controller; ball = artwork; shadow = floorShadow;
            if (isActiveAndEnabled && pet != null) pet.ActivityChanged += Refresh;
            Refresh(PetActivity.Idle);
        }
        private void OnEnable()
        {
            if (pet == null) return;
            pet.ActivityChanged -= Refresh;
            pet.ActivityChanged += Refresh;
        }
        private void Start() { Refresh(pet != null ? pet.Activity : PetActivity.Idle); }
        private void Refresh(PetActivity activity)
        {
            lastImpact = 0; cycle = -1; released = false;
            bool active = activity == PetActivity.Play;
            if (ball != null)
            {
                ball.gameObject.SetActive(active);
                ball.rectTransform.localScale = Vector3.one;
                ball.rectTransform.localRotation = Quaternion.identity;
            }
            if (shadow != null) shadow.gameObject.SetActive(active);
        }
        private void LateUpdate()
        {
            if (pet == null || pet.Character == null || ball == null) return;
            bool visible = pose != null && pose.HasHand && pet.Activity == PetActivity.Play
                && (pet.State == PetState.Playing || pet.State == PetState.Happy);
            ball.gameObject.SetActive(visible);
            if (shadow != null) shadow.gameObject.SetActive(visible);
            if (!visible) { lastImpact = pet.DribbleImpactCount; return; }
            RectTransform area = ball.rectTransform.parent as RectTransform;
            if (area == null) return;
            float radius = ball.rectTransform.rect.height * 0.5f;
            float floor = pet.GroundPosition.y + radius;
            float held = Mathf.Max(floor, pose.HandPosition.y - pose.HandHeight * 0.5f - radius + 2f);
            float caught = Mathf.Max(floor, pose.CatchHandPosition.y - pose.CatchHandHeight * 0.5f - radius + 2f);
            float x = pose.HandPosition.x, y = held;
            float phase = pet.DribblePhase;

            if (pet.IsDribbling)
            {
                if (cycle != pet.DribbleCycle)
                { cycle = pet.DribbleCycle; released = false; }
                if (phase >= 0.2f && !released)
                {
                    // Release from the original downward-push pose. Keep this
                    // height fixed during the fall so frame changes cannot jerk it.
                    releaseY = held; releaseX = x; released = true;
                }
                if (phase >= 0.2f && phase < 0.55f)
                {
                    float t = (phase - 0.2f) / 0.35f;
                    y = Mathf.Lerp(releaseY, floor, t * t); x = releaseX;
                }
                else if (phase >= 0.55f)
                {
                    float t = (phase - 0.55f) / 0.45f;
                    y = Mathf.Lerp(floor, caught, 1f - (1f - t) * (1f - t));
                    x = Mathf.Lerp(releaseX, pose.CatchHandPosition.x, Mathf.SmoothStep(0f, 1f, t));
                }
                if (pet.DribbleImpactCount > lastImpact)
                { lastImpact = pet.DribbleImpactCount; Bounced?.Invoke(); }
            }
            else
            {
                // Brief happy reactions hold the ball; the character remains an
                // unchanged original sprite and resumes the same play phase.
                lastImpact = pet.DribbleImpactCount; cycle = -1; released = false;
            }
            x = Mathf.Clamp(x, area.rect.xMin + radius + 8f, area.rect.xMax - radius - 8f);
            ball.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(Mathf.Max(floor, y)));
            if (shadow != null)
            {
                shadow.anchoredPosition = new Vector2(Mathf.Round(x), pet.GroundPosition.y + 2f);
                shadow.localScale = Vector3.one * Mathf.Lerp(1f, 0.65f, Mathf.InverseLerp(floor, caught, y));
            }
        }
        private void OnDisable()
        {
            if (pet != null) pet.ActivityChanged -= Refresh;
            Refresh(PetActivity.Idle);
        }
    }
}
