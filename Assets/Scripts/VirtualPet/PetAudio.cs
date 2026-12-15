using UnityEngine;

namespace CozyPet
{
    public sealed class PetAudio : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private PetBasketball basketball;
        [SerializeField] private AudioSource effects, activitySounds, ambience, snoring, music;
        [SerializeField] private AudioSource moodSounds;
        [SerializeField] private AudioClip musicClip;
        [SerializeField] private AudioClip clickClip, birdClip, snoreClip, eatingCue, dribbleCue, studyCue;
        [SerializeField] private AudioClip cryingClip, sadClip, chillingClip, happyClip, excitedClip;
        [SerializeField, Range(0.1f, 1f)] private float dribbleCueSeconds = 0.2f;
        [SerializeField, Range(0.1f, 1f)] private float munchCueSeconds = 0.28f;
        [SerializeField, Range(0.1f, 1f)] private float pageCueSeconds = 0.65f;
        private AudioClip impact, munch, page;
        private PetState lastState;
        private int lastFrame = -1;

        private void Awake()
        {
            // These are short samples of the user's recordings, not synthesized
            // sounds. A full dribbling recording on every bounce would overlap.
            impact = MakeCue(dribbleCue, dribbleCueSeconds, true);
            munch = MakeCue(eatingCue, munchCueSeconds, true);
            page = MakeCue(studyCue, pageCueSeconds, false);
            if (ambience != null && birdClip != null) { ambience.clip = birdClip; ambience.loop = true; ambience.Play(); }
            if (music != null && musicClip != null) { music.clip = musicClip; music.loop = true; music.Play(); }
            if (snoring != null) { snoring.clip = snoreClip; snoring.loop = true; }
            if (moodSounds != null)
            {
                moodSounds.playOnAwake = false;
                moodSounds.loop = true;
                moodSounds.spatialBlend = 0f;
                moodSounds.pitch = 1f;
            }
        }
        private void OnEnable()
        {
            if (pet != null) { pet.ActivityChanged += ActivityChanged; pet.FrameShown += FrameShown; pet.Chewed += Chewed; }
            if (pet != null && pet.Mood != null) pet.Mood.Changed += MoodChanged;
            if (basketball != null) basketball.Bounced += BallBounced;
            RefreshMoodAudio();
        }
        private void Start() { if (pet != null) ActivityChanged(pet.Activity); }
        public void PlayClick() { if (effects != null && clickClip != null) effects.PlayOneShot(clickClip, 0.4f); }
        private void ActivityChanged(PetActivity activity)
        {
            lastFrame = -1;
            if (activitySounds != null) activitySounds.Stop();
            RefreshMoodAudio();
            if (snoring == null) return;
            if (activity == PetActivity.Sleep)
            { if (snoring.clip != null && !snoring.isPlaying) snoring.Play(); }
            else snoring.Stop();
        }
        private void MoodChanged(float value) { RefreshMoodAudio(); }

        private void RefreshMoodAudio()
        {
            if (moodSounds == null) return;
            AudioClip clip = null;
            // Mood expressions during an action must never add mood audio.
            // CALM uses the user's Chilling recording, matching the mood label.
            if (pet != null && pet.isActiveAndEnabled && pet.Activity == PetActivity.Idle)
            {
                switch (pet.EmotionName)
                {
                    case "CRYING": clip = cryingClip; break;
                    case "SAD": clip = sadClip; break;
                    case "CALM": clip = chillingClip; break;
                    case "HAPPY": clip = happyClip; break;
                    case "EXCITED": clip = excitedClip; break;
                }
            }
            // Continuous mood updates and sprite frames preserve playback phase.
            // A changed mood or an action selection replaces/stops the loop.
            if (moodSounds.clip == clip) return;
            moodSounds.Stop();
            moodSounds.clip = clip;
            if (clip == null) return;
            moodSounds.loop = true;
            moodSounds.Play();
            if (Time.timeScale <= 0f) moodSounds.Pause();
        }
        private void FrameShown(PetState state, int frame)
        {
            if (pet == null || Time.timeScale <= 0f || lastState == state && lastFrame == frame) return;
            lastState = state; lastFrame = frame;
            if (pet.Activity == PetActivity.Study && state == PetState.Studying)
                Cue(page, 0.75f);
        }
        private void Chewed()
        { if (pet != null && pet.Activity == PetActivity.Eat && pet.State == PetState.Eating && Time.timeScale > 0f) Cue(munch, 0.8f); }
        private void BallBounced()
        { if (pet != null && pet.IsDribbling && Time.timeScale > 0f) Cue(impact, 0.85f); }
        private void Cue(AudioClip clip, float volume)
        {
            // An earlier tail must never suppress a new visible impact or chew.
            // Replace it rather than stacking multiple copies of the recording.
            if (activitySounds == null || clip == null) return;
            activitySounds.Stop();
            activitySounds.pitch = 1f;
            activitySounds.PlayOneShot(clip, volume);
        }
        private static AudioClip MakeCue(AudioClip recording, float seconds, bool transient)
        {
            if (recording == null || recording.samples <= 0 || recording.channels <= 0) return null;
            if (recording.length <= seconds) return recording;
            if (recording.loadState != AudioDataLoadState.Loaded || recording.samples > 10000000) return recording;
            float[] samples = new float[recording.samples * recording.channels];
            if (!recording.GetData(samples, 0)) return recording;
            // Locate the first clear attack in 10 ms windows, keeping a short lead-in.
            int window = Mathf.Max(1, recording.frequency / 100);
            int count = (recording.samples + window - 1) / window;
            float[] energies = new float[count];
            float peak = 0f;
            for (int block = 0; block < count; block++)
            {
                int first = block * window * recording.channels;
                int end = Mathf.Min(samples.Length, first + window * recording.channels);
                float energy = 0f;
                for (int i = first; i < end; i++) energy += samples[i] * samples[i];
                energies[block] = energy / Mathf.Max(1, end - first);
                peak = Mathf.Max(peak, energies[block]);
            }
            int attack = 0;
            if (peak > 0.000001f)
            {
                if (transient)
                {
                    // Pick a distinct short attack, rather than a loud sustained
                    // passage or a quiet opening that sounds delayed at contact.
                    float strongestRise = -1f;
                    for (int block = 0; block < count; block++)
                    {
                        if (block * window + Mathf.RoundToInt(recording.frequency * seconds) > recording.samples) break;
                        if (energies[block] < peak * 0.2f) continue;
                        float previous = block > 0 ? energies[block - 1] : 0f;
                        float rise = energies[block] - previous;
                        if (rise > strongestRise) { strongestRise = rise; attack = block; }
                    }
                }
                else while (attack < count - 1 && energies[attack] < peak * 0.35f) attack++;
            }
            int start = Mathf.Max(0, attack * window - Mathf.RoundToInt(recording.frequency * 0.005f));
            int frames = Mathf.Min(recording.samples - start, Mathf.RoundToInt(recording.frequency * seconds));
            float[] cue = new float[frames * recording.channels];
            System.Array.Copy(samples, start * recording.channels, cue, 0, cue.Length);
            // Tiny boundary fades prevent clicks without changing the recorded effect.
            int fade = Mathf.Min(frames / 2, Mathf.Max(1, recording.frequency / 200));
            for (int i = 0; i < fade; i++)
                for (int channel = 0; channel < recording.channels; channel++)
                {
                    float gain = i / (float)fade;
                    cue[i * recording.channels + channel] *= gain;
                    cue[(frames - i - 1) * recording.channels + channel] *= gain;
                }
            AudioClip result = AudioClip.Create(recording.name + " cue", frames, recording.channels, recording.frequency, false);
            result.SetData(cue, 0); return result;
        }
        private void Update()
        {
            bool paused = Time.timeScale <= 0f;
            PauseSource(activitySounds, paused); PauseSource(effects, paused);
            PauseSource(moodSounds, paused);
            PauseSource(ambience, paused); PauseSource(music, paused);
            if (snoring != null)
            {
                if (paused) snoring.Pause();
                else if (pet != null && pet.Activity == PetActivity.Sleep) snoring.UnPause();
            }
        }
        private static void PauseSource(AudioSource source, bool paused)
        { if (source == null) return; if (paused) source.Pause(); else source.UnPause(); }
        private void OnDisable()
        {
            if (pet != null) { pet.ActivityChanged -= ActivityChanged; pet.FrameShown -= FrameShown; pet.Chewed -= Chewed; }
            if (pet != null && pet.Mood != null) pet.Mood.Changed -= MoodChanged;
            if (basketball != null) basketball.Bounced -= BallBounced;
            if (activitySounds != null) activitySounds.Stop();
            if (moodSounds != null) { moodSounds.Stop(); moodSounds.clip = null; }
            if (snoring != null) snoring.Stop();
            if (ambience != null) ambience.Stop();
            if (music != null) music.Stop();
        }
        private void OnDestroy()
        {
            if (impact != null && impact != dribbleCue) Destroy(impact);
            if (munch != null && munch != eatingCue) Destroy(munch);
            if (page != null && page != studyCue) Destroy(page);
        }
    }
}
