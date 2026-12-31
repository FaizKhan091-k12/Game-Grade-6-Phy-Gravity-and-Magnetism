using UnityEngine;

namespace EightGravities
{
    /// <summary>All sounds. Everything passes through one mute switch, which is on again at every start, so nobody finds a silent game.</summary>
    public sealed class Sound : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Surroundings surroundings;
        [SerializeField] internal Finale finale;
        [SerializeField] internal AudioSource effects, notes, music, wind, voice;
        [SerializeField] internal AudioClip bend, push, land, travel, chime, tick, click, step, complete;
        [SerializeField, Range(0f, 1f)] internal float musicVolume = 0.36f, windVolume = 0.16f;

        // The landings of the finale play a scale: the strongest gravity first and lowest, the weakest last and highest.
        static readonly float[] Scale = { 1f, 9f / 8f, 5f / 4f, 3f / 2f, 5f / 3f, 2f, 9f / 4f, 5f / 2f };

        /// <summary>Leaves room for the finale, where eight landings, the music and the fanfare come together.</summary>
        const float Loudest = 0.85f;

        static Sound instance;
        float lastTick;
        int landings;

        public bool Muted { get; private set; }

        void Awake() { instance = this; SetMuted(false); }

        void OnEnable()
        {
            mission.JumpBegan += OnBend; mission.TookOff += OnTookOff; mission.Landed += OnLanded; mission.Departing += OnDeparting;
            finale.Began += OnTogether; finale.TookOff += OnTookOff; finale.Landed += OnNote; finale.Finished += OnFinished;
        }

        void OnDisable()
        {
            mission.JumpBegan -= OnBend; mission.TookOff -= OnTookOff; mission.Landed -= OnLanded; mission.Departing -= OnDeparting;
            finale.Began -= OnTogether; finale.TookOff -= OnTookOff; finale.Landed -= OnNote; finale.Finished -= OnFinished;
        }

        // The loops begin with the title screen. A browser keeps them back until the first click, tap or key anywhere.
        void Start() { music.Play(); wind.Play(); voice.Play(); }

        bool Quiet => mission.Place == Place.Title; // the title jumps without noise, only the music plays

        void OnBend() => Play(bend, 0.3f);
        void OnTookOff() { if (!Quiet) Play(push, 0.55f, Mathf.Lerp(0.88f, 1.14f, Mathf.InverseLerp(Mission.PushRange.x, Mission.PushRange.y, mission.Push))); }
        void OnLanded() { if (!Quiet) Play(land, 0.6f); }
        void OnDeparting() => Play(travel, 0.5f);
        void OnTogether() { landings = 0; Play(bend, 0.35f); }
        void OnNote(int _) { Play(land, 0.22f, 1.1f); notes.pitch = Scale[Mathf.Min(landings++, Scale.Length - 1)]; notes.PlayOneShot(chime, 0.36f); }
        void OnFinished() => Play(complete, 0.45f);

        void Update()
        {
            float fade = Time.deltaTime * 0.25f;
            music.volume = Mathf.MoveTowards(music.volume, musicVolume, fade);
            float blow = mission.Place == Place.World ? surroundings.Now.wind : 0f;
            wind.volume = Mathf.MoveTowards(wind.volume, windVolume * blow, fade);
            wind.pitch = Mathf.MoveTowards(wind.pitch, 0.7f + 0.6f * blow, fade);

            // A soft tone rises and falls with the jump.
            var leap = mission.Leap;
            bool air = mission.Place == Place.World && leap.Now == Leap.Stage.Air;
            voice.volume = Mathf.MoveTowards(voice.volume, air ? 0.13f : 0f, Time.deltaTime * (air ? 0.8f : 1.6f));
            if (air) voice.pitch = 0.75f + 0.62f * leap.Height;
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            AudioListener.volume = muted ? 0f : Loudest;
        }

        public static void Click() { if (instance != null) Play(instance.click, 0.4f); }
        public static void Step() { if (instance != null) Play(instance.step, 0.45f); }

        /// <summary>Soft ratchet while a slider or the ring moves; the pitch follows the value.</summary>
        public static void Tick(float position)
        {
            if (instance == null || Time.unscaledTime - instance.lastTick < 0.045f) return;
            instance.lastTick = Time.unscaledTime;
            Play(instance.tick, 0.2f, 0.8f + 0.5f * position);
        }

        static void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            if (instance == null || clip == null) return;
            instance.effects.pitch = pitch;
            instance.effects.PlayOneShot(clip, volume);
        }
    }
}
