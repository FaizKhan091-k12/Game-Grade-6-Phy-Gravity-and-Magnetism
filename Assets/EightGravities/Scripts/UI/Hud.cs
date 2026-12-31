using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EightGravities
{
    /// <summary>Shows the panels that belong to the present place and connects the buttons.</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Finale finale;
        [SerializeField] internal Sound sound;

        [Header("One group for each place")]
        [SerializeField] internal CanvasGroup worldUi;
        [SerializeField] internal CanvasGroup mapUi, finaleUi, commonUi, help;

        [Header("Always there")]
        [SerializeField] internal Button helpButton;
        [SerializeField] internal Button soundButton, resetButton, closeHelpButton;
        [SerializeField] internal Image soundIcon;
        [SerializeField] internal Sprite soundOn, soundOff;

        [Header("In a world")]
        [SerializeField] internal Button mapButton;
        [SerializeField] internal Button jumpButton, nextButton;
        [SerializeField] internal TextMeshProUGUI worldName, worldGravity, nextNote, nextLabel;
        [SerializeField] internal Image worldDot, nextBack, nextIcon, jumpBack, jumpHighlight, nextHighlight;
        [SerializeField] internal TogglePill slowPill, logTab, mathsTab;
        [SerializeField] internal CanvasGroup logPage, mathsPage;
        [SerializeField] internal TextMeshProUGUI heightSum, timeSum, mathsNote;

        [Header("In the finale")]
        [SerializeField] internal Button finaleMapButton;
        [SerializeField] internal Button togetherButton;
        [SerializeField] internal TogglePill finaleSlowPill;
        [SerializeField] internal Image togetherBack;

        const float Edge = 24f, TopHeight = 92f, DeckHeight = 132f, SideWidth = 400f, CardWidth = 470f;

        RectTransform canvas;

        public bool HelpOpen { get; private set; }
        public bool MathsOpen { get; private set; }

        /// <summary>Set by the hints: the button beats.</summary>
        public bool JumpHighlighted { get; set; }
        public bool NextHighlighted { get; set; }

        /// <summary>The part of the screen without panels, from 0 to 1 in both directions.</summary>
        public Rect FreeArea
        {
            get
            {
                float w = canvas.rect.width, h = canvas.rect.height;
                Rect Free(float left, float right, float top, float bottom) => Rect.MinMaxRect(left / w, bottom / h, 1f - right / w, 1f - top / h);
                float head = Edge + TopHeight + 18f, foot = Edge + DeckHeight + 18f;
                return mission.Place switch
                {
                    Place.World => Free(Edge, Edge + SideWidth + 22f, head + 34f, foot + 8f),
                    Place.Finale => Free(Edge, Edge, head + 20f, foot + 96f),
                    _ => mission.Chosen >= 0 ? Free(Edge, Edge + CardWidth + 20f, head + 20f, 90f) : Free(Edge, Edge, head + 20f, 130f)
                };
            }
        }

        void Awake()
        {
            canvas = (RectTransform)transform;
            foreach (var group in new[] { worldUi, mapUi, finaleUi, commonUi, help, mathsPage }) Hide(group);

            helpButton.onClick.AddListener(ToggleHelp);
            closeHelpButton.onClick.AddListener(ToggleHelp);
            soundButton.onClick.AddListener(ToggleSound);
            resetButton.onClick.AddListener(mission.Restart);
            mapButton.onClick.AddListener(mission.OpenMap);
            finaleMapButton.onClick.AddListener(mission.OpenMap);
            jumpButton.onClick.AddListener(mission.StartJump);
            nextButton.onClick.AddListener(GoOn);
            togetherButton.onClick.AddListener(finale.JumpTogether);
            slowPill.Changed += mission.SetPace;
            finaleSlowPill.Changed += mission.SetPace;
            logTab.Changed += _ => ShowMaths(false);
            mathsTab.Changed += _ => ShowMaths(true);
        }

        void OnEnable() { mission.Departing += OnDeparting; mission.Arrived += OnArrived; mission.PaceChanged += OnPace; mission.PushChanged += WriteMaths; mission.LogChanged += WriteNext; }
        void OnDisable() { mission.Departing -= OnDeparting; mission.Arrived -= OnArrived; mission.PaceChanged -= OnPace; mission.PushChanged -= WriteMaths; mission.LogChanged -= WriteNext; }

        void OnDeparting()
        {
            foreach (var group in new[] { worldUi, mapUi, finaleUi }) group.interactable = false;
            if (HelpOpen) ToggleHelp();
        }

        void OnArrived()
        {
            Show(worldUi, mission.Place == Place.World);
            Show(mapUi, mission.Place == Place.Map);
            Show(finaleUi, mission.Place == Place.Finale);
            Show(commonUi, mission.Place != Place.Title);
            if (mission.Place != Place.World) return;
            var world = Worlds.Get(mission.World);
            worldName.text = world.Name.ToUpperInvariant();
            worldGravity.text = $"Gravity <b><color=#{ColorUtility.ToHtmlStringRGB(world.Accent)}>{world.Gravity:0.00} m/s²";
            worldDot.color = world.Accent;
            WriteMaths();
            WriteNext();
        }

        void OnPace() { slowPill.Show(mission.Pace < 1f); finaleSlowPill.Show(mission.Pace < 1f); }

        // ------------------------------------------------------------------ the button that leads on

        void WriteNext()
        {
            int next = mission.NextOpen;
            nextNote.text = next < 0 ? "All eight are done" : "Next world";
            nextLabel.text = next < 0 ? "FINALE" : Worlds.Get(next).Name.ToUpperInvariant();
        }

        /// <summary>To the next open world, or to the finale.</summary>
        public void GoOn()
        {
            int next = mission.NextOpen;
            if (next < 0) mission.OpenFinale(); else mission.Travel(next);
        }

        public void PressJump() => mission.StartJump();

        void Update()
        {
            float beat = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f), step = Time.unscaledDeltaTime * 4f;
            jumpHighlight.color = Palette.Cream.Alpha(Mathf.MoveTowards(jumpHighlight.color.a, JumpHighlighted ? beat : 0f, step));
            nextHighlight.color = Palette.Cream.Alpha(Mathf.MoveTowards(nextHighlight.color.a, NextHighlighted ? beat : 0f, step));
            bool ready = !mission.Leap.Busy;
            jumpButton.interactable = nextButton.interactable = mapButton.interactable = ready;
            jumpBack.color = Color.Lerp(Palette.Sun, Palette.Line, ready ? 0f : 0.75f);

            // The way on lights up as soon as this world is measured.
            int next = mission.NextOpen;
            bool done = mission.Measured(mission.World) && ready;
            nextBack.color = done ? next < 0 ? Palette.Sun : Worlds.Get(next).Accent : Palette.Dusk;
            nextLabel.color = nextIcon.color = done ? Palette.Night : Palette.Cream;
            nextNote.color = done ? Palette.Night : Palette.Muted;

            togetherButton.interactable = !finale.Running;
            togetherBack.color = Color.Lerp(Palette.Sun, Palette.Line, finale.Running ? 0.75f : 0f);
            finaleMapButton.interactable = !finale.Running;
        }

        // ------------------------------------------------------------------ panels

        public void ToggleHelp()
        {
            HelpOpen = !HelpOpen;
            Show(help, HelpOpen);
        }

        public void ToggleSound()
        {
            sound.SetMuted(!sound.Muted);
            soundIcon.sprite = sound.Muted ? soundOff : soundOn;
            soundIcon.color = sound.Muted ? Palette.Coral : Palette.Cream;
        }

        void ShowMaths(bool maths)
        {
            MathsOpen = maths;
            logTab.Show(!maths);
            mathsTab.Show(maths);
            Show(logPage, !maths);
            Show(mathsPage, maths);
        }

        public void ToggleMaths() => ShowMaths(!MathsOpen);

        void WriteMaths()
        {
            var jump = mission.JumpOn(mission.World);
            string push = $"<color=#FF7B61>{jump.Speed:0.0}</color>", gravity = $"<color=#{ColorUtility.ToHtmlStringRGB(Worlds.Get(mission.World).Accent)}>{jump.Gravity:0.00}</color>";
            heightSum.text = $"{push}² ÷ (2 × {gravity})\n<size=125%>= {jump.Peak:0.00} m";
            timeSum.text = $"2 × {push} ÷ {gravity}\n<size=125%>= {jump.Duration:0.00} s";
            mathsNote.text = $"Gravity takes {gravity} m/s off your speed in every second. At the top nothing is left, and you fall back.\n\n<color=#C3BAD9>Air resistance is left out.";
        }

        // ------------------------------------------------------------------ fades

        internal static void Hide(CanvasGroup group)
        {
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
        }

        internal static void Show(CanvasGroup group, bool visible)
        {
            group.DOKill();
            group.interactable = group.blocksRaycasts = visible;
            group.DOFade(visible ? 1f : 0f, 0.22f).SetUpdate(true).SetLink(group.gameObject);
        }
    }
}
