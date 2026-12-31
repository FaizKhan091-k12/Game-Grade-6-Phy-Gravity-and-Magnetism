using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EightGravities
{
    public enum Dial { Push, Guess }

    /// <summary>One labelled slider with − and + buttons. Holding a button keeps stepping.</summary>
    public sealed class SliderControl : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Dial dial;
        [SerializeField] internal Slider slider;
        [SerializeField] internal TextMeshProUGUI value;
        [SerializeField] internal Button minus, plus;
        [SerializeField] internal Image highlight;
        [SerializeField] internal CanvasGroup group;

        const float HoldDelay = 0.35f, HoldInterval = 0.06f;

        int held;
        float nextStep;
        bool syncing;

        /// <summary>Lets the hints point at this control.</summary>
        public bool Highlighted { get; set; }

        float Current => dial == Dial.Push ? mission.Push : mission.Ring;
        float StepSize => dial == Dial.Push ? Mission.PushStep : 0.01f;

        void Set(float wanted) { if (dial == Dial.Push) mission.SetPush(wanted); else mission.SetRing(wanted); }

        void Awake()
        {
            (slider.minValue, slider.maxValue) = dial == Dial.Push ? (Mission.PushRange.x, Mission.PushRange.y) : (0f, Mission.RingTop);
            slider.onValueChanged.AddListener(OnSlider);
            Hold(minus, -1);
            Hold(plus, +1);
        }

        void OnEnable() { mission.PushChanged += Sync; mission.RingChanged += Sync; Sync(); }
        void OnDisable() { mission.PushChanged -= Sync; mission.RingChanged -= Sync; held = 0; }

        void OnSlider(float raw)
        {
            if (syncing) return;
            float before = Current;
            Set(raw);
            if (!Mathf.Approximately(before, Current)) Sound.Tick(slider.normalizedValue);
            Sync();
        }

        void Sync()
        {
            syncing = true;
            slider.value = Current;
            syncing = false;
            minus.interactable = Current > slider.minValue + 0.001f;
            plus.interactable = Current < slider.maxValue - 0.001f;
            value.text = dial == Dial.Push ? $"{Current:0.0}<size=62%> m/s" : $"{Current:0.00}<size=62%> m";
        }

        void Hold(Button button, int direction)
        {
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            Add(trigger, EventTriggerType.PointerDown, () =>
            {
                if (!button.IsInteractable()) return;
                held = direction;
                nextStep = Time.unscaledTime + HoldDelay;
                Step(direction);
            });
            Add(trigger, EventTriggerType.PointerUp, () => held = 0);
            Add(trigger, EventTriggerType.PointerExit, () => held = 0);
        }

        static void Add(EventTrigger trigger, EventTriggerType type, System.Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        void Step(int direction)
        {
            float before = Current;
            Set(Current + direction * StepSize);
            if (!Mathf.Approximately(before, Current)) Sound.Tick(slider.normalizedValue);
        }

        void Update()
        {
            if (held != 0 && Time.unscaledTime >= nextStep) { nextStep = Time.unscaledTime + HoldInterval; Step(held); }
            bool usable = !mission.Leap.Busy;
            group.interactable = usable;
            group.alpha = Mathf.MoveTowards(group.alpha, usable ? 1f : 0.45f, Time.unscaledDeltaTime * 4f);
            float alpha = Highlighted ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
            highlight.color = Palette.Sun.Alpha(Mathf.MoveTowards(highlight.color.a, alpha, Time.unscaledDeltaTime * 4f));
        }
    }
}
