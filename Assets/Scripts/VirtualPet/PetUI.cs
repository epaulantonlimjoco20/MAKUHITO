using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CozyPet
{
    [DefaultExecutionOrder(-30), DisallowMultipleComponent]
    public sealed class PetUI : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private PetAudio audioPlayer;
        [SerializeField] private PixelLabel activityLabel;
        [SerializeField] private PixelLabel moodLabel;
        [SerializeField] private TMP_Text feedbackLabel;
        [SerializeField] private Button[] buttons = new Button[4];
        [SerializeField] private GameObject[] selectionRings = new GameObject[4];
        [SerializeField] private InputSystemUIInputModule inputModule;
        [SerializeField] private InputActionAsset inputActions;
        private static readonly PetActivity[] Activities = { PetActivity.Play, PetActivity.Eat, PetActivity.Sleep, PetActivity.Study };
        private static readonly Key[] Hotkeys = { Key.P, Key.E, Key.L, Key.T };
        private readonly List<InputActionReference> references = new List<InputActionReference>();
        private InputActionAsset liveActions;
        private UnityEngine.Events.UnityAction[] handlers;
        private float feedbackUntil;
        public Button[] Buttons => buttons;

        public void Configure(Button[] controls, GameObject[] rings, TMP_Text feedback)
        { buttons = controls; selectionRings = rings; feedbackLabel = feedback; }

        private void Awake()
        {
            // Keep this project's native Input System pointer, touch and navigation bindings.
            if (inputModule != null && inputActions != null)
            {
                liveActions = Instantiate(inputActions);
                InputAction submit = liveActions.FindAction("UI/Submit", false);
                if (submit != null)
                {
                    bool enter = false, numpad = false;
                    foreach (InputBinding binding in submit.bindings)
                    {
                        enter |= binding.path == "<Keyboard>/enter";
                        numpad |= binding.path == "<Keyboard>/numpadEnter";
                    }
                    if (!enter) submit.AddBinding("<Keyboard>/enter");
                    if (!numpad) submit.AddBinding("<Keyboard>/numpadEnter");
                }
                inputModule.actionsAsset = liveActions;
                inputModule.move = Reference("UI/Navigate");
                inputModule.submit = Reference("UI/Submit");
                inputModule.cancel = Reference("UI/Cancel");
                inputModule.point = Reference("UI/Point");
                inputModule.leftClick = Reference("UI/Click");
                inputModule.scrollWheel = Reference("UI/ScrollWheel");
            }
            handlers = new UnityEngine.Events.UnityAction[buttons.Length];
            for (int i = 0; i < Mathf.Min(buttons.Length, Activities.Length); i++)
            {
                int index = i;
                handlers[i] = () => Activate(Activities[index]);
                if (buttons[i] != null) buttons[i].onClick.AddListener(handlers[i]);
            }
        }

        private InputActionReference Reference(string path)
        {
            InputAction action = liveActions.FindAction(path, false);
            if (action == null) return null;
            InputActionReference reference = InputActionReference.Create(action);
            references.Add(reference);
            return reference;
        }

        private void OnEnable()
        {
            if (pet == null) return;
            pet.ActivityChanged += Refresh;
            pet.StateChanged += StateChanged;
            pet.Feedback += Feedback;
            if (pet.Stamina != null) pet.Stamina.Changed += StaminaChanged;
            if (pet.Mood != null) pet.Mood.Changed += MoodChanged;
        }

        private void Start()
        {
            if (pet != null) Refresh(pet.Activity);
            if (EventSystem.current != null && buttons.Length > 0 && buttons[0] != null)
                EventSystem.current.SetSelectedGameObject(buttons[0].gameObject);
        }

        public void Activate(PetActivity activity)
        {
            if (pet == null || (int)activity < 1 || (int)activity > 4 || Time.timeScale <= 0f) return;
            if (audioPlayer != null) audioPlayer.PlayClick();
            pet.TryToggleActivity(activity);
        }

        private void HandleHotkeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Application.isFocused || Time.timeScale <= 0f) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null) return;
            for (int i = 0; i < Hotkeys.Length; i++)
            {
                if (!keyboard[Hotkeys[i]].wasPressedThisFrame) continue;
                Activate(Activities[i]);
                if (i >= buttons.Length || buttons[i] == null || !buttons[i].IsInteractable()) continue;
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(buttons[i].gameObject);
                buttons[i].GetComponent<PetButtonFeedback>()?.Pulse();
            }
        }

        private void StaminaChanged(float value) { if (pet != null) Refresh(pet.Activity); }
        private void StateChanged(PetState state) { RefreshMood(); }
        private void MoodChanged(float value) { RefreshMood(); }
        private void RefreshMood()
        {
            RefreshActivityLabel();
            if (pet != null && pet.Mood != null && moodLabel != null)
                moodLabel.SetText(pet.EmotionName + " " + pet.Mood.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "/100");
        }
        private void RefreshActivityLabel()
        {
            if (pet == null || activityLabel == null) return;
            string status;
            switch (pet.Activity)
            {
                case PetActivity.Play: status = "PLAYING"; break;
                case PetActivity.Eat: status = "EATING"; break;
                case PetActivity.Sleep: status = "SLEEPING"; break;
                case PetActivity.Study: status = "STUDYING"; break;
                default:
                    status = pet.EmotionName == "CRYING" ? "CRYING" : "FEELING " + pet.EmotionName;
                    break;
            }
            activityLabel.SetText(status);
        }
        private void Refresh(PetActivity activity)
        {
            if (pet == null) return;
            RefreshMood();
            for (int i = 0; i < Mathf.Min(buttons.Length, Activities.Length); i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].interactable = pet.CanActivate(Activities[i]);
                    buttons[i].GetComponent<PetButtonFeedback>()?.RefreshAvailability();
                }
                if (i < selectionRings.Length && selectionRings[i] != null)
                    selectionRings[i].SetActive(activity == Activities[i]);
            }
            RefreshNavigation();
        }

        private void RefreshNavigation()
        {
            // Keyboard navigation skips locked controls, including a locked Sleep.
            int count = Mathf.Min(buttons.Length, Activities.Length);
            for (int i = 0; i < count; i++)
            {
                if (buttons[i] == null) continue;
                Button left = null, right = null;
                for (int offset = 1; offset < count; offset++)
                {
                    Button candidate = buttons[(i + offset) % count];
                    if (right == null && candidate != null && candidate.IsInteractable()) right = candidate;
                    candidate = buttons[(i - offset + count) % count];
                    if (left == null && candidate != null && candidate.IsInteractable()) left = candidate;
                }
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
                    selectOnUp = left, selectOnDown = right
                };
            }
        }

        private void Feedback(string message)
        {
            feedbackUntil = Time.unscaledTime + 2.5f;
            if (feedbackLabel != null) feedbackLabel.text = message;
        }

        private void Update()
        {
            HandleHotkeys();
            if (pet == null || feedbackLabel == null || Time.unscaledTime < feedbackUntil) return;
            string hint = pet.Activity != PetActivity.Idle ? "PRESS SELECTED BUTTON TO STOP"
                : pet.Stamina != null && pet.Stamina.Value < PetController.MinimumActionStamina
                ? "PLAY / STUDY NEED 20 STAMINA"
                : pet.Stamina != null && pet.Stamina.Value <= PetController.SleepUnlockStamina
                    ? "SLEEP AVAILABLE - LOW ENERGY"
                    : "SLEEP LOCKED ABOVE 20 STAMINA";
            if (feedbackLabel.text != hint) feedbackLabel.text = hint;
        }

        private void OnDisable()
        {
            if (pet == null) return;
            pet.ActivityChanged -= Refresh;
            pet.StateChanged -= StateChanged;
            pet.Feedback -= Feedback;
            if (pet.Stamina != null) pet.Stamina.Changed -= StaminaChanged;
            if (pet.Mood != null) pet.Mood.Changed -= MoodChanged;
        }

        private void OnDestroy()
        {
            for (int i = 0; handlers != null && i < Mathf.Min(buttons.Length, handlers.Length); i++)
                if (buttons[i] != null && handlers[i] != null) buttons[i].onClick.RemoveListener(handlers[i]);
            if (inputModule != null && liveActions != null && inputModule.actionsAsset == liveActions)
                inputModule.UnassignActions();
            foreach (InputActionReference reference in references) if (reference != null) Destroy(reference);
            if (liveActions != null) Destroy(liveActions);
        }
    }
}
