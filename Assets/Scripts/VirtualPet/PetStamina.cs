using System;
using UnityEngine;

namespace CozyPet
{
    [DefaultExecutionOrder(-80), DisallowMultipleComponent]
    public sealed class PetStamina : MonoBehaviour
    {
        public const float Maximum = 100f;
        [SerializeField] private PetController pet;
        [SerializeField, Min(0f)] private float playDrainPerSecond = 5f;
        [SerializeField, Min(0f)] private float eatRecoveryPerSecond = 1.5f;
        [SerializeField, Min(0f)] private float sleepRecoveryPerSecond = 10f;
        public float Value { get; private set; } = Maximum;
        public float MaxValue => Maximum;
        public event Action<float> Changed;

        private void Awake()
        {
            if (pet == null) pet = GetComponent<PetController>();
            Value = Maximum;
        }
        private void Start() { Changed?.Invoke(Value); }
        private void Update()
        {
            if (pet == null || !pet.isActiveAndEnabled || Time.deltaTime <= 0f) return;
            float rate = 0f;
            switch (pet.Activity)
            {
                case PetActivity.Play: rate = -playDrainPerSecond; break;
                case PetActivity.Eat: rate = eatRecoveryPerSecond; break;
                case PetActivity.Sleep: rate = sleepRecoveryPerSecond; break;
            }
            float next = Value + rate * Time.deltaTime;
            // Finish a normal Play drain exactly at 20, even if this frame's
            // delta time would carry it below the stopping threshold.
            if (pet.Activity == PetActivity.Play && Value > PetController.MinimumActionStamina)
                next = Mathf.Max(PetController.MinimumActionStamina, next);
            SetValue(next);
        }
        public void SetValue(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            float clamped = Mathf.Clamp(value, 0f, Maximum);
            if (Value != clamped)
            {
                Value = clamped;
                Changed?.Invoke(Value);
            }
            // Recheck even when an external assignment keeps the same value.
            if (pet != null)
            {
                pet.StopPlayingIfTired();
                pet.StopSleepingIfRested();
            }
        }
    }
}
