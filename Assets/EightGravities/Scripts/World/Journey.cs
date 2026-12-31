using UnityEngine;

namespace EightGravities
{
    /// <summary>Puts the right place on the stage and lets dust fly where there is dust.</summary>
    [DefaultExecutionOrder(-30)]
    public sealed class Journey : MonoBehaviour
    {
        [SerializeField] internal Mission mission;
        [SerializeField] internal Surroundings surroundings;
        [SerializeField] internal Astronaut astronaut;
        [SerializeField] internal TitleShow title;
        [SerializeField] internal ParticleSystem dust;
        [SerializeField] internal Color[] dustInks;
        [SerializeField] internal GameObject[] onlyInWorlds; // scale, ring and curves

        void Awake() => astronaut.Leap = mission.Leap;

        void OnEnable() { mission.Arrived += Show; mission.TookOff += OnTookOff; mission.Landed += OnLanded; }
        void OnDisable() { mission.Arrived -= Show; mission.TookOff -= OnTookOff; mission.Landed -= OnLanded; }

        void Start() => Show();

        void Show()
        {
            switch (mission.Place)
            {
                case Place.Title: surroundings.ShowWorld(title.World); break;
                case Place.World: surroundings.ShowWorld(mission.World); break;
                case Place.Map: surroundings.ShowMap(); break;
                default: surroundings.ShowFinale(); break;
            }
            astronaut.gameObject.SetActive(mission.Place == Place.Title || mission.Place == Place.World);
            foreach (var thing in onlyInWorlds) thing.SetActive(mission.Place == Place.World);
        }

        void Update() => astronaut.Pace = mission.Pace;

        void OnTookOff() => Puff(10);
        void OnLanded() => Puff(26);

        void Puff(int count)
        {
            int world = mission.Place == Place.Title ? title.World : mission.World;
            var main = dust.main;
            main.startColor = dustInks[world];
            main.simulationSpeed = mission.Pace;
            main.gravityModifier = Worlds.Get(world).Gravity / 9.81f * 0.5f;
            dust.transform.position = astronaut.transform.position + Vector3.up * 0.04f;
            dust.Emit(count);
        }
    }
}
