using System;
using UnityEngine;

namespace CozyPet
{
    [DefaultExecutionOrder(-70), DisallowMultipleComponent]
    public sealed class PetMood : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField, Range(0f, 100f)] private float startingMood = 55f;
        [SerializeField] private float playPerSecond = 4f;
        [Tooltip("Eating adjustment before passive decay: +2.5 minus 1 decay gives +1.5 mood per second.")]
        [SerializeField] private float eatPerSecond = 2.5f;
        [SerializeField] private float sleepPerSecond = 2f;
        [Tooltip("Study adjustment before passive decay: -0.5 minus 1 decay gives -1.5 mood per second.")]
        [SerializeField] private float studyPerSecond = -0.5f;
        [SerializeField, Min(0f)] private float passiveDecay = 1f;
        public float Value { get; private set; } = 55f;
        public event Action<float> Changed;

        private void Awake()
        {
            if (pet == null) pet = GetComponent<PetController>();
            Value = Mathf.Clamp(startingMood, 0f, 100f);
        }
        private void Start() { Changed?.Invoke(Value); }
        private void Update()
        {
            if (pet == null || !pet.isActiveAndEnabled || Time.deltaTime <= 0f) return;
            float rate = -passiveDecay;
            switch (pet.Activity)
            {
                case PetActivity.Play: rate += playPerSecond; break;
                case PetActivity.Eat: rate += eatPerSecond; break;
                case PetActivity.Sleep: rate += sleepPerSecond; break;
                case PetActivity.Study: rate += studyPerSecond; break;
            }
            SetValue(Value + rate * Time.deltaTime);
        }
        public void SetValue(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            float next = Mathf.Clamp(value, 0f, 100f);
            if (next == Value) return;
            Value = next;
            Changed?.Invoke(Value);
        }
    }
}
