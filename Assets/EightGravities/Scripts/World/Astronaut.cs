using UnityEngine;

namespace EightGravities
{
    /// <summary>
    /// Moves the limbs of the astronaut by calculation, not by a recorded animation. Hips and boots follow the leap exactly,
    /// so the boots are always as high as the numbers say, whatever the gravity. Arms, back and head follow softly.
    /// </summary>
    public sealed class Astronaut : MonoBehaviour
    {
        // Lengths of the model in metres, shared with the builder.
        internal const float Thigh = 0.35f, Shin = 0.35f, Ankle = 0.13f, HipWidth = 0.135f, HipHeight = 0.80f, Toe = 0.17f;

        [SerializeField] internal Transform pelvis, torso, head;
        [Tooltip("Left, right")]
        [SerializeField] internal Transform[] thighs, shins, boots, arms, forearms;

        struct Pose { public float Lean, Swing, Spread, Elbow, Nod, Twist; }

        Pose now;
        float clock, breath, landedHard;
        bool started;

        public Leap Leap { get; set; }
        public float Pace { get; set; } = 1f;

        /// <summary>Middle of the helmet, for labels.</summary>
        public Vector3 Top => head.position + Vector3.up * 0.55f * transform.lossyScale.y;
        public Vector3 Soles => transform.position + Vector3.up * (Leap?.Height ?? 0f) * transform.lossyScale.y;

        void OnEnable() { clock = Random.value * 10f; started = false; }

        void LateUpdate()
        {
            if (Leap == null) return;
            float step = Time.deltaTime * Pace;
            clock += step;
            Apply(step);
        }

        internal void Apply(float step)
        {
            float t = Leap.Time, height = Leap.Height, drop, toes = 0f;
            float idle = Mathf.Sin(clock * 1.7f);
            var pose = new Pose { Lean = 2f + idle * 0.8f, Swing = 4f + idle * 3f, Spread = 15f + idle * 1.5f, Elbow = 24f, Nod = 2f * Mathf.Sin(clock * 0.6f), Twist = 9f * Mathf.Sin(clock * 0.37f) };
            float follow = 7f;

            switch (Leap.Now)
            {
                case Leap.Stage.Bend:
                    float bend = Mathf.SmoothStep(0f, 1f, t / Leap.BendTime);
                    drop = Leap.Depth * bend;
                    pose = new Pose { Lean = 24f, Swing = -52f, Spread = 18f, Elbow = 22f, Nod = -22f };
                    follow = 11f;
                    break;
                case Leap.Stage.Push:
                    float pull = Leap.Jump.Speed * Leap.Jump.Speed / (2f * Leap.Depth);
                    drop = Leap.Depth - 0.5f * pull * t * t;
                    toes = 38f * Mathf.InverseLerp(0.45f, 1f, t / Leap.PushTime);
                    pose = new Pose { Lean = 4f, Swing = 128f, Spread = 16f, Elbow = 14f, Nod = -16f };
                    follow = 22f;
                    break;
                case Leap.Stage.Air:
                    float share = Mathf.Clamp01(t / Leap.Jump.Duration), floating = Mathf.Clamp01(Leap.Jump.Duration / 1.6f);
                    float mid = Mathf.Sin(share * Mathf.PI);
                    drop = 0.11f * mid * floating;
                    toes = Mathf.Lerp(38f, 4f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, share)));
                    // Up with the arms, then they drift out to the sides and come down for the landing.
                    pose = new Pose { Lean = Mathf.Lerp(-3f, 9f, share), Swing = Mathf.Lerp(140f, 42f, Mathf.SmoothStep(0f, 1f, share)), Spread = 22f + 52f * mid * floating, Elbow = 16f + 14f * mid, Nod = Mathf.Lerp(-14f, 20f, share), Twist = 6f * mid * floating };
                    follow = Mathf.Lerp(16f, 6f, floating);
                    break;
                case Leap.Stage.Land:
                    // The hips arrive with the landing speed and are caught by the knees.
                    float v = Leap.Jump.Speed, k = v / (0.27f * 2.71828f);
                    drop = v * t * Mathf.Exp(-k * t);
                    float still = Mathf.SmoothStep(0f, 1f, t / Leap.LandTime);
                    pose.Lean = Mathf.Lerp(21f, pose.Lean, still); pose.Swing = Mathf.Lerp(46f, pose.Swing, still); pose.Spread = Mathf.Lerp(38f, pose.Spread, still); pose.Nod = Mathf.Lerp(8f, pose.Nod, still);
                    follow = 14f;
                    break;
                default:
                    drop = 0.014f + 0.008f * idle;
                    break;
            }

            float mix = started ? 1f - Mathf.Exp(-follow * step) : 1f;
            started = true;
            now.Lean = Mathf.Lerp(now.Lean, pose.Lean, mix); now.Swing = Mathf.Lerp(now.Swing, pose.Swing, mix); now.Spread = Mathf.Lerp(now.Spread, pose.Spread, mix);
            now.Elbow = Mathf.Lerp(now.Elbow, pose.Elbow, mix); now.Nod = Mathf.Lerp(now.Nod, pose.Nod, mix); now.Twist = Mathf.Lerp(now.Twist, pose.Twist, mix);

            // The toes point down, but their tips stay at the height of the jump: that is what is measured.
            float point = toes * Mathf.Deg2Rad, lift = Ankle * Mathf.Cos(point) + Toe * Mathf.Sin(point);
            float hips = Mathf.Min(height + HipHeight - drop, height + lift + Thigh + Shin - 0.004f);
            pelvis.localPosition = new Vector3(0f, hips, 0f);
            torso.localRotation = Quaternion.Euler(now.Lean, now.Twist * 0.5f, 0f);
            head.localRotation = Quaternion.Euler(now.Nod - now.Lean * 0.5f, now.Twist, 0f);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Leg(i, side, new Vector2(i == 0 ? -0.035f : 0.045f, height + lift - hips), toes);
                arms[i].localRotation = Quaternion.Euler(0f, 0f, side * now.Spread) * Quaternion.Euler(-now.Swing - (i == 0 ? 3f : -3f), 0f, 0f);
                forearms[i].localRotation = Quaternion.Euler(-now.Elbow, 0f, 0f);
            }
        }

        /// <summary>Bends hip and knee so that the ankle lies at the given place (forward, up) below the hip.</summary>
        void Leg(int i, float side, Vector2 ankle, float toes)
        {
            float reach = Mathf.Clamp(ankle.magnitude, 0.2f, Thigh + Shin - 0.0005f);
            float swing = Mathf.Atan2(ankle.x, -ankle.y) * Mathf.Rad2Deg;
            float hip = Mathf.Acos(Mathf.Clamp((Thigh * Thigh + reach * reach - Shin * Shin) / (2f * Thigh * reach), -1f, 1f)) * Mathf.Rad2Deg;
            float knee = Mathf.Acos(Mathf.Clamp((Shin * Shin + reach * reach - Thigh * Thigh) / (2f * Shin * reach), -1f, 1f)) * Mathf.Rad2Deg;
            float outward = side * (3f + hip * 0.22f);
            thighs[i].localRotation = Quaternion.Euler(0f, outward, 0f) * Quaternion.Euler(-(swing + hip), 0f, 0f);
            shins[i].localRotation = Quaternion.Euler(hip + knee, 0f, 0f);
            boots[i].localRotation = Quaternion.Euler(toes - knee + swing, 0f, 0f);
        }
    }
}
