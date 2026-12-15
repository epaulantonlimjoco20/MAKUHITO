using System;
using UnityEngine;
using UnityEngine.UI;

namespace CozyPet
{
    // Idle is an automatic fallback, not a player-facing activity button.
    public enum PetActivity { Idle, Play, Eat, Sleep, Study }
    public enum PetState { Idle, Happy, Sad, Crying, Eating, Playing, Studying, Sleeping }

    [Serializable]
    public sealed class PetAnimation
    {
        public PetState state;
        public Sprite[] frames;
        [Min(0.05f)] public float frameDuration = 0.3f;
        public float displayHeight = 180f;
        public Vector2 displayOffset;
        public bool loop = true;
    }

    [DefaultExecutionOrder(-50), DisallowMultipleComponent]
    public sealed class PetController : MonoBehaviour
    {
        [SerializeField] private Image character;
        [SerializeField] private PetStamina stamina;
        [SerializeField] private PetMood mood;
        [SerializeField] private PetAnimation[] animations;
        [SerializeField, Min(0.3f)] private float dribbleSeconds = 0.55f;
        [SerializeField, Min(0.25f)] private float chewSeconds = 0.5f;
        public const float MinimumActionStamina = 20f;
        public const float SleepUnlockStamina = 20f;
        public Image Character => character;
        public PetStamina Stamina => stamina;
        public PetMood Mood => mood;
        public float DribbleClock { get; private set; }
        public bool IsDribbling => Activity == PetActivity.Play && State == PetState.Playing;
        public float DribblePhase => Mathf.Repeat(DribbleClock / dribbleSeconds, 1f);
        public int DribbleCycle => Mathf.FloorToInt(DribbleClock / dribbleSeconds);
        public int DribbleImpactCount => Mathf.FloorToInt(DribbleClock / dribbleSeconds + 0.45f);
        public Sprite DribbleCatchSprite
        {
            get
            {
                PetAnimation playing = FindAnimation(PetState.Playing);
                return playing != null ? playing.frames[Mathf.Min(1, playing.frames.Length - 1)]
                    : character != null ? character.sprite : null;
            }
        }
        public string EmotionName
        {
            get
            {
                switch (MoodBand())
                {
                    case 0: return "CRYING";
                    case 1: return "SAD";
                    case 2: return "CALM";
                    case 3: return "HAPPY";
                    default: return "EXCITED";
                }
            }
        }
        public Vector2 GroundPosition => anchor;
        public PetActivity Activity { get; private set; } = PetActivity.Idle;
        public PetState State { get; private set; } = PetState.Idle;
        public float ActivityElapsed => activityTime;
        public event Action<PetActivity> ActivityChanged;
        public event Action<PetState> StateChanged;
        public event Action<PetState, int> FrameShown;
        public event Action Chewed;
        public event Action<string> Feedback;

        private readonly int[] frames = new int[8];
        private readonly float[] frameTimes = new float[8];
        private Vector2 anchor;
        private float activityTime, reactionTime;
        private bool reacting;
        private int lastChew = -1;
        private int moodBand;

        private void Awake()
        {
            if (character == null) character = GetComponent<Image>();
            if (stamina == null) stamina = GetComponent<PetStamina>();
            if (mood == null) mood = GetComponent<PetMood>();
            if (character == null || stamina == null)
            {
                Debug.LogWarning("Assign the pet Image and PetStamina component.", this);
                enabled = false;
                return;
            }
            // Expressions are artwork, never an input-blocking overlay.
            character.raycastTarget = false;
            anchor = character.rectTransform.anchoredPosition;
            moodBand = MoodBand();
            ShowFrame();
        }

        private void OnEnable() { if (mood != null) mood.Changed += MoodChanged; }
        private void OnDisable() { if (mood != null) mood.Changed -= MoodChanged; }
        private void Start() { SetState(ActivityState()); ActivityChanged?.Invoke(Activity); }

        public bool CanSelect(PetActivity activity)
        {
            if (!enabled || stamina == null || (int)activity < 0 || (int)activity > 4) return false;
            if (activity == PetActivity.Play) return stamina.Value > MinimumActionStamina;
            if (activity == PetActivity.Study)
                return stamina.Value >= MinimumActionStamina;
            if (activity == PetActivity.Sleep) return stamina.Value <= SleepUnlockStamina;
            // No emotion, including Crying, locks the controls.
            return true;
        }

        public void SelectActivity(PetActivity activity) { TrySelectActivity(activity); }

        public void StopPlayingIfTired()
        {
            if (Activity == PetActivity.Play && stamina != null && stamina.Value <= MinimumActionStamina)
                TrySelectActivity(PetActivity.Idle);
        }

        public void StopSleepingIfRested()
        {
            if (Activity == PetActivity.Sleep && stamina != null && stamina.Value >= PetStamina.Maximum)
                TrySelectActivity(PetActivity.Idle);
        }

        public bool CanActivate(PetActivity activity)
        {
            if (!enabled || stamina == null || (int)activity < 1 || (int)activity > 4) return false;
            // A running activity can always be stopped. Stamina restrictions
            // apply to starting it, not to releasing its selected toggle.
            return Activity == activity || CanSelect(activity);
        }

        public bool TryToggleActivity(PetActivity activity)
        {
            if ((int)activity < 1 || (int)activity > 4) return false;
            return TrySelectActivity(Activity == activity ? PetActivity.Idle : activity);
        }

        public bool TrySelectActivity(PetActivity activity)
        {
            if (!enabled || character == null || stamina == null || Time.timeScale <= 0f) return false;
            // State-setting calls remain idempotent. Button clicks use the
            // separate toggle method so gameplay state changes cannot toggle off.
            if (Activity == activity) return false;
            if (!CanSelect(activity))
            {
                Feedback?.Invoke(activity == PetActivity.Sleep
                    ? "SLEEP UNLOCKS AT 20 STAMINA OR LESS"
                    : activity == PetActivity.Play ? "PLAY NEEDS MORE THAN 20 STAMINA"
                    : "NEEDS 20 STAMINA - EAT OR SLEEP");
                return false;
            }
            Activity = activity;
            activityTime = reactionTime = DribbleClock = 0f;
            reacting = false;
            lastChew = -1;
            PetState state = ActivityState();
            PetAnimation selectedClip = FindAnimation(state);
            frames[(int)state] = state == PetState.Playing && selectedClip != null && selectedClip.frames.Length > 1 ? 1 : 0;
            frameTimes[(int)state] = 0f;
            character.rectTransform.anchoredPosition = anchor;
            // All location, selection, audio and props follow this one event.
            ActivityChanged?.Invoke(Activity);
            SetState(state);
            // PLAY begins immediately even while crying; its mood recovery is
            // independent of the displayed expression. Do not queue Crying again.
            return true;
        }

        private PetState ActivityState()
        {
            switch (Activity)
            {
                case PetActivity.Play: return PetState.Playing;
                case PetActivity.Eat: return PetState.Eating;
                case PetActivity.Sleep: return PetState.Sleeping;
                case PetActivity.Study: return PetState.Studying;
                default: return MoodState();
            }
        }

        // Continuous values use integer-style bands: [0,30), [30,50),
        // [50,60), [60,90), [90,100]. Exactly 50 is calm.
        private int MoodBand()
        {
            if (mood == null) return 2;
            return mood.Value < 30f ? 0 : mood.Value < 50f ? 1
                : mood.Value < 60f ? 2 : mood.Value < 90f ? 3 : 4;
        }
        private PetState MoodState()
        {
            switch (MoodBand())
            {
                case 0: return PetState.Crying;
                case 1: return PetState.Sad;
                case 2: return PetState.Idle;
                case 3: return PetState.Happy;
                default: return PetState.Playing; // Existing Excited frames.
            }
        }
        private void MoodChanged(float value)
        {
            int next = MoodBand();
            if (next == moodBand) return;
            moodBand = next;
            // The mood label updates during an action, but reactions cannot
            // interrupt it. Resting displays the new emotion immediately.
            if (Activity == PetActivity.Idle)
            {
                reacting = false;
                reactionTime = 0f;
                SetState(ActivityState());
            }
            else if (Activity == PetActivity.Play) ShowFrame();
        }

        // Reactions change only the sprite state; they never change the selected room.
        public void ShowReaction(PetState emotion, float seconds)
        {
            if (Activity != PetActivity.Idle || reacting) return;
            if (emotion != MoodState() || emotion == PetState.Idle) return;
            if (FindExactAnimation(emotion) == null) return;
            reacting = true;
            reactionTime = Mathf.Max(0.1f, seconds);
            frames[(int)emotion] = 0;
            frameTimes[(int)emotion] = 0f;
            SetState(emotion);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || character == null || stamina == null) return;
            activityTime += dt;
            StopPlayingIfTired();
            StopSleepingIfRested();
            if (IsDribbling)
                DribbleClock += dt * Mathf.Lerp(0.8f, 1f, stamina.Value / PetStamina.Maximum);
            if (reacting)
            {
                reactionTime -= dt;
                if (reactionTime <= 0f)
                {
                    reacting = false; SetState(ActivityState());
                }
            }
            if (!reacting && Activity == PetActivity.Idle && State != ActivityState()) SetState(ActivityState());

            PetAnimation clip = FindAnimation(State);
            if (clip == null) return;
            int index = (int)State;
            if (Activity == PetActivity.Play && State == PetState.Playing && clip.frames.Length > 1)
            {
                // Existing poses: raised hand, downward push, follow-through.
                // The ball uses these same phase boundaries; no mesh warp is used.
                float phase = DribblePhase;
                int next = clip.frames.Length >= 3
                    ? (phase < 0.2f || phase >= 0.8f ? 1 : phase < 0.55f ? 0 : 2)
                    : Mathf.FloorToInt(phase * clip.frames.Length);
                if (frames[index] != next) { frames[index] = next; ShowFrame(); }
            }
            else
            {
                float duration = Mathf.Max(0.05f, clip.frameDuration);
                frameTimes[index] += dt;
                int steps = Mathf.FloorToInt(frameTimes[index] / duration);
                if (steps > 0)
                {
                    frameTimes[index] -= steps * duration;
                    // Eating repeats until toggled off, even if an older prefab
                    // still has the original one-shot clip setting.
                    frames[index] = (clip.loop || State == PetState.Eating) ? (frames[index] + steps) % clip.frames.Length
                        : Mathf.Min(frames[index] + steps, clip.frames.Length - 1);
                    ShowFrame();
                }
            }
            float bob = Activity == PetActivity.Play
                ? -Mathf.Sin(DribblePhase * Mathf.PI) * 3f
                : Mathf.Sin(activityTime * (Activity == PetActivity.Sleep ? 1.8f : 2f)) * 1.5f;
            // The existing third eating pose is chewing. Each small downward
            // chew movement and its sound share this clock, including the first bite.
            if (Activity == PetActivity.Eat && State == PetState.Eating && frames[index] == 2)
            {
                float chewClock = frameTimes[index] / Mathf.Max(0.25f, chewSeconds);
                int chew = Mathf.FloorToInt(chewClock);
                if (chew != lastChew) { lastChew = chew; Chewed?.Invoke(); }
                bob = -Mathf.Cos(Mathf.Repeat(chewClock, 1f) * Mathf.PI * 2f) * 2f;
            }
            else lastChew = -1;
            character.rectTransform.anchoredPosition = anchor + clip.displayOffset + new Vector2(0f, Mathf.Round(bob));
        }

        private void SetState(PetState state)
        {
            bool changed = State != state;
            State = state;
            ShowFrame();
            if (changed) StateChanged?.Invoke(State);
        }

        private PetAnimation FindExactAnimation(PetState state)
        {
            if (animations == null) return null;
            foreach (PetAnimation clip in animations)
                if (clip != null && clip.state == state && clip.frames != null && clip.frames.Length > 0) return clip;
            return null;
        }

        private PetAnimation FindAnimation(PetState state)
        {
            // Playing keeps its mechanics and ball clock, while its original
            // character frames reflect mood. Excited artwork is only used at 90+.
            PetState artwork = state == PetState.Playing && Activity == PetActivity.Play ? MoodState() : state;
            return FindExactAnimation(artwork) ?? FindExactAnimation(PetState.Idle);
        }

        private void ShowFrame()
        {
            PetAnimation clip = FindAnimation(State);
            if (character == null || clip == null) return;
            int frame = frames[(int)State] % clip.frames.Length;
            Sprite sprite = clip.frames[frame];
            if (sprite == null) return;
            character.sprite = sprite;
            character.preserveAspect = true;
            float height = clip.displayHeight > 0f ? clip.displayHeight : 180f;
            character.rectTransform.sizeDelta = new Vector2(sprite.rect.width / sprite.rect.height * height, height);
            FrameShown?.Invoke(State, frame);
        }

        public void ResetPose(Vector2 position)
        { anchor = position; if (character != null) character.rectTransform.anchoredPosition = anchor; }
    }
}
