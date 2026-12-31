using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static EightGravities.EditorTools.LookKit;

namespace EightGravities.EditorTools
{
    /// <summary>The eight places to jump: four with ground, four with a platform above the clouds.</summary>
    public static partial class JourneyBuilder
    {
        static System.Random dice;
        static GameObject platform;
        static float Dice(float a, float b) => Mathf.Lerp(a, b, (float)dice.NextDouble());

        static void AllWorlds()
        {
            var root = Group("Worlds").transform;
            var build = new System.Action<Transform>[] { Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, Neptune };
            surroundings.worlds = new GameObject[8];
            for (int i = 0; i < 8; i++)
            {
                dice = new System.Random(100 + i);
                var world = Group(Worlds.Get(i).Name, root).transform;
                surroundings.worlds[i] = world.gameObject;
                build[i](world);
                Flag(world, Worlds.Get(i).Name + " Ink");
                var alone = new HashSet<Transform>();
                if (platform != null) foreach (var part in platform.GetComponentsInChildren<Transform>()) alone.Add(part);
                foreach (var part in world.GetComponentsInChildren<Transform>()) if (part.name == "Platform") foreach (var inside in part.GetComponentsInChildren<Transform>()) alone.Add(inside);
                MeshKit.Join(world, alone);
            }
            platform = null;
        }

        // ------------------------------------------------------------------ shapes of land

        /// <summary>Soft noise in several sizes, about −1 to 1.</summary>
        static float Fbm(float x, float z, float size, float seed, int octaves = 4)
        {
            float sum = 0f, weight = 1f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += (Mathf.PerlinNoise(x / size + seed * 13.7f + 500f, z / size + seed * 5.3f + 500f) * 2f - 1f) * weight;
                total += weight;
                weight *= .5f; size *= .47f; seed += 3.1f;
            }
            return sum / total * 1.6f;
        }

        static float Step(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>A round land with small steps near the pad and wide ones far away. Flat where the pad and the time rail are.</summary>
        static Mesh Land(string name, System.Func<float, float, float> height) => MeshKit.Surface(name, 168, 84, (a, b) =>
        {
            float w = a * Mathf.PI * 2f, r = 900f * (Mathf.Exp(5.2f * b) - 1f) / (Mathf.Exp(5.2f) - 1f), x = Mathf.Sin(w) * r, z = Mathf.Cos(w) * r;
            return V(x, Ground + height(x, z) * Step(6.5f, 24f, r), z);
        });

        /// <summary>Mountains on an arc around the land: a wandering crest with spurs.</summary>
        static Mesh Ridge(string name, float near, float depth, float height, float size, float seed, float gaps, float sharp = 1f)
        {
            float Crest(float x, float y, float s, float q) { float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x / s + q, y / s + q * 1.7f) * 2f - 1f); return n * n; }
            return MeshKit.Surface(name, 360, 14, (a, b) =>
            {
                float angle = Mathf.Lerp(-150f, 150f, a) * Mathf.Deg2Rad, r = near + depth * b, x = (a - .5f) * 5.24f * near, z = b * depth;
                float crest = .6f + (Mathf.PerlinNoise(x / (size * 1.3f) + seed, seed) - .5f) * .36f;
                float slope = Mathf.Clamp01(1f - Mathf.Abs(b - crest) / (b < crest ? crest : 1.02f - crest));
                float broad = Step(gaps, gaps + .42f, Mathf.PerlinNoise(x / (size * 2.6f) + seed, seed * 2f));
                float tops = .6f + .4f * Mathf.PerlinNoise(x / (size * .55f) + seed * 3f, z / size);
                float spurs = (Crest(x, z * .3f, size * .36f, seed + 5f) * .3f + Crest(x, z * .42f, size * .17f, seed + 9f) * .13f) * sharp;
                float y = height * broad * (Mathf.Pow(slope, 1.2f) * tops + spurs * Mathf.Sin(Mathf.Clamp01(slope * 1.15f) * Mathf.PI * .62f) - .04f);
                return V(Mathf.Sin(angle) * r, y - 2f, Mathf.Cos(angle) * r);
            });
        }

        /// <summary>A table mountain with steps in its walls.</summary>
        static Mesh Mesa(string name, int seed, float slimness)
        {
            Vector2[] profile = { V(1.35f, 0f), V(1.0f, .16f), V(.80f, .30f), V(.76f, .52f), V(.69f, .56f), V(.65f, .84f), V(.60f, .97f), V(.52f, 1f), V(0f, 1.01f) };
            return MeshKit.Surface(name, 44, profile.Length - 1, (a, b) =>
            {
                float at = b * (profile.Length - 1);
                int i = Mathf.Min((int)at, profile.Length - 2);
                Vector2 p = Vector2.Lerp(profile[i], profile[i + 1], at - i);
                float w = a * Mathf.PI * 2f, n = Mathf.PerlinNoise(Mathf.Sin(w) * 1.5f + seed * 3.7f + 20f, Mathf.Cos(w) * 1.5f + 20f) + .35f * Mathf.PerlinNoise(Mathf.Sin(w) * 4.5f + seed + 40f, Mathf.Cos(w) * 4.5f + 40f);
                float r = p.x * (.55f + .68f * n) * slimness;
                return V(Mathf.Sin(w) * r, p.y, Mathf.Cos(w) * r);
            });
        }

        static float Crater(float x, float z, float cx, float cz, float radius, float depth)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / radius;
            if (d > 2f) return 0f;
            float rim = Mathf.Exp(-(d - 1f) * (d - 1f) / .045f) * depth * .42f;
            return rim - (d < 1f ? (1f - d * d * d) * depth : 0f);
        }

        /// <summary>Stones all around, but none on the time rail and none between the pad and the viewer.</summary>
        static void Stones(Transform parent, string material, int count, float nearest, float furthest, float small, float large, System.Func<float, float, float> height, float rough = .34f, float flat = .75f, int detail = 1)
        {
            for (int kind = 0; kind < 3; kind++)
            {
                var places = new List<Matrix4x4>();
                while (places.Count < count / 3)
                {
                    float w = Dice(0f, Mathf.PI * 2f), r = nearest * Mathf.Pow(furthest / nearest, Dice(0f, 1f)), x = Mathf.Sin(w) * r, z = Mathf.Cos(w) * r;
                    if (z < 1.5f && r < 15f || x > -.5f && x < 7f && Mathf.Abs(z) < 2f || new Vector2(x + 9.6f, z - 17f).magnitude < 3.5f) continue;
                    float size = Mathf.Lerp(small, large, Mathf.Pow(Dice(0f, 1f), 3f)) * Mathf.Lerp(1f, 2.6f, Mathf.InverseLerp(10f, furthest, r));
                    places.Add(Matrix4x4.TRS(V(x, Ground + height(x, z) * Step(6.5f, 24f, r) - size * .05f, z), Quaternion.Euler(Dice(-8f, 8f), Dice(0f, 360f), Dice(-8f, 8f)), V(size * Dice(.85f, 1.3f), size, size * Dice(.85f, 1.2f))));
                }
                string name = $"{parent.name} stones {material} {kind} d{detail}";
                Part("Stones", parent, MeshKit.Many(name, MeshKit.Rock($"Rock {kind} r{rough:0.##} f{flat:0.##} d{detail}", 11 + kind, rough, flat, detail), places), material);
            }
        }

        static void Flag(Transform world, string ink)
        {
            var flag = Group("Flag", world, V(-3.1f, Ground, 3.4f), V(0, 12f, 0)).transform;
            Part("Pole", flag, Rod(.028f, 3.0f, .008f, 12), "Suit");
            Part("Bar", flag, Rod(.016f, 1.12f, .004f, 10), "Suit", V(0, 2.93f, 0), V(0, 0, -90f), false);
            Part("Cloth", flag, MeshKit.Surface("Flag cloth", 14, 6, (a, b) => V(.03f + a * 1.08f, 2.22f + b * .70f, Mathf.Sin(a * 7f) * .022f * (1f - b * .7f)), Vector3.back), ink, default, default, false);
            Part("Knob", flag, Ball(.05f, 14), "Yellow", V(0, 3.03f, 0), default, false);
        }

        static Transform Moon(Transform world, string name, string material, float turn, float up, float away, float radius, Vector3 euler = default)
        {
            var place = Quaternion.Euler(-up, turn, 0f) * Vector3.forward * away;
            var ball = Part(name, world, Ball(1f, 48), material, place, euler, false).transform;
            ball.localScale = Vector3.one * radius;
            return ball;
        }

        // ------------------------------------------------------------------ worlds with ground

        static void Mercury(Transform world)
        {
            (float x, float z, float r, float d)[] craters = { (-13f, 26f, 8f, 2.0f), (19f, 34f, 11f, 2.8f), (4f, 62f, 17f, 4.2f), (-42f, 66f, 22f, 5f), (52f, 88f, 27f, 6f), (-85f, 130f, 40f, 9f), (25f, 150f, 36f, 8f), (110f, 170f, 50f, 11f), (-28f, 12f, 6f, 1.4f), (31f, 9f, 8f, 1.8f), (-20f, -26f, 12f, 3f), (28f, -30f, 14f, 3f), (-60f, 8f, 18f, 4f), (70f, 20f, 20f, 4.5f) };
            float Height(float x, float z)
            {
                float h = Fbm(x, z, 60f, 1.3f) * 1.4f + Fbm(x, z, 9f, 4f, 3) * .16f;
                foreach (var c in craters) h += Crater(x, z, c.x, c.z, c.r, c.d);
                return h;
            }
            Part("Land", world, Land("Mercury land", Height), "Mercury Soil");
            Part("Far ridge", world, Ridge("Mercury ridge", 330f, 260f, 34f, 210f, 2.3f, .18f), "Mercury Soil", default, default, false);
            Part("Near ridge", world, Ridge("Mercury hills", 170f, 110f, 9f, 120f, 7.7f, .34f), "Mercury Soil", default, default, false);
            Stones(world, "Mercury Rock", 108, 7f, 120f, .10f, 1.1f, Height, .42f);
            Stones(world, "Mercury Rock", 90, 6.6f, 22f, .04f, .16f, Height, .42f, .75f, 0);
        }

        static void Venus(Transform world)
        {
            // Plates of old lava: steps between flat pieces.
            float Height(float x, float z)
            {
                float n = Fbm(x, z, 26f, 2.2f, 3), plates = Mathf.Round(n * 5f) / 5f;
                return Mathf.Lerp(n, plates, .8f) * 1.7f + Fbm(x, z, 140f, 6f, 2) * 5f + Fbm(x, z, 5f, 9f, 2) * .07f;
            }
            Part("Land", world, Land("Venus land", Height), "Venus Soil");
            Part("Ridge", world, Ridge("Venus ridge", 230f, 170f, 15f, 160f, 5.1f, .30f, .5f), "Venus Soil", default, default, false);
            Vector2[] cone = { V(1.6f, 0f), V(1.0f, .22f), V(.55f, .58f), V(.27f, .92f), V(.21f, 1f), V(.17f, .97f), V(.12f, .82f) };
            foreach (var (x, z, w, h) in new[] { (-22f, 160f, 34f, 21f), (62f, 210f, 46f, 27f), (26f, 330f, 60f, 32f) })
            {
                var volcano = Group("Volcano", world, V(x, -4f, z)).transform;
                volcano.localScale = V(w, h, w);
                Part("Cone", volcano, MeshKit.Surface("Volcano", 56, cone.Length - 1, (a, b) =>
                {
                    float at = b * (cone.Length - 1); int i = Mathf.Min((int)at, cone.Length - 2);
                    Vector2 p = Vector2.Lerp(cone[i], cone[i + 1], at - i);
                    float t = a * Mathf.PI * 2f, r = p.x * (.9f + .2f * Mathf.PerlinNoise(Mathf.Sin(t) * 3f + 9f, Mathf.Cos(t) * 3f + 9f + p.y));
                    return V(Mathf.Sin(t) * r, p.y, Mathf.Cos(t) * r);
                }), "Venus Rock", default, default, false);
                Part("Fire", volcano, MeshKit.Disc("Crater fire", 0f, .16f, 28), "Lava", V(0, .93f, 0), default, false);
                for (int k = 0; k < 3; k++)
                {
                    float turn = 150f + k * 34f + x;
                    var path = new List<Vector3>();
                    for (int i = 0; i <= 14; i++)
                    {
                        float t = i / 14f, y = Mathf.Lerp(.96f, .24f, t), r = Mathf.Lerp(.235f, 1.0f, Mathf.Pow(t, 1.35f)) + .015f, q = (turn + Mathf.Sin(t * 5f + k) * 7f) * Mathf.Deg2Rad;
                        path.Add(V(Mathf.Sin(q) * r, y, Mathf.Cos(q) * r));
                    }
                    Part("Stream", volcano, MeshKit.Tube($"Lava stream {x} {k}", path, .014f, 6), "Lava", default, default, false);
                }
            }
            Stones(world, "Venus Rock", 90, 7f, 90f, .12f, 1.2f, Height, .25f, .5f);
            Stones(world, "Venus Rock", 60, 6.6f, 20f, .05f, .2f, Height, .25f, .5f, 0);
        }

        static void Earth(Transform world)
        {
            float Height(float x, float z) => Fbm(x, z, 95f, 1.1f, 3) * 3.6f + Fbm(x, z, 24f, 3.2f, 2) * .8f + Mathf.Max(0f, new Vector2(x, z).magnitude - 90f) * .012f;
            Part("Land", world, Land("Earth land", Height), "Earth Grass");
            Part("Hills", world, Ridge("Earth hills", 260f, 220f, 20f, 240f, 4.4f, .12f, .35f), "Earth Hills", default, default, false);
            Part("Mountains", world, Ridge("Earth mountains", 520f, 300f, 62f, 300f, 8.8f, .14f), "Earth Mountains", default, default, false);

            var pine = new List<Matrix4x4>(); var trunk = new List<Matrix4x4>();
            for (int i = 0; i < 230; i++)
            {
                float w = Dice(0f, Mathf.PI * 2f), r = 17f * Mathf.Pow(12f, Dice(0f, 1f)), x = Mathf.Sin(w) * r, z = Mathf.Cos(w) * r;
                if (Mathf.PerlinNoise(x / 34f + 7f, z / 34f + 3f) < .47f && r < 120f || z < 6f && r < 30f || new Vector2(x + 9.6f, z - 17f).magnitude < 4.5f || r < 34f && Mathf.Abs(x - 5f) < 9f) continue;
                float size = Dice(2.6f, 5.2f);
                var at = Matrix4x4.TRS(V(x, Ground + Height(x, z) * Step(6.5f, 24f, r) - .1f, z), Quaternion.Euler(0, Dice(0f, 360f), 0), V(size * Dice(.85f, 1.1f), size, size));
                pine.Add(at); trunk.Add(at);
            }
            Part("Pines", world, MeshKit.Many("Pines", MeshKit.Lathe("Pine", 9, V(.27f, .16f), V(.10f, .50f), V(.21f, .47f), V(.07f, .76f), V(.14f, .73f), V(0f, 1.05f)), pine), "Pine");
            Part("Trunks", world, MeshKit.Many("Trunks", MeshKit.Lathe("Trunk", 7, V(.04f, -.04f), V(.03f, .2f)), trunk), "Trunk");
            Stones(world, "Earth Rock", 30, 8f, 60f, .12f, .7f, Height, .3f, .6f);

            // Tufts and flowers near the pad.
            var tufts = new List<Matrix4x4>(); var flowers = new List<Matrix4x4>();
            for (int i = 0; i < 520; i++)
            {
                float w = Dice(0f, Mathf.PI * 2f), r = Dice(2.4f, 24f), x = Mathf.Sin(w) * r, z = Mathf.Cos(w) * r;
                if (z < -2.5f && r < 9f || x > 1.2f && x < 6f && Mathf.Abs(z) < .5f) continue;
                float y = Ground + Height(x, z) * Step(6.5f, 24f, r);
                if (i % 4 == 0) flowers.Add(Matrix4x4.TRS(V(x, y + Dice(.07f, .15f), z), Quaternion.identity, Vector3.one * Dice(.03f, .05f)));
                else tufts.Add(Matrix4x4.TRS(V(x, y - .02f, z), Quaternion.Euler(Dice(-12f, 12f), Dice(0f, 360f), Dice(-12f, 12f)), Vector3.one * Dice(.10f, .22f)));
            }
            var blades = new List<Matrix4x4>();
            for (int i = 0; i < 6; i++) blades.Add(Matrix4x4.TRS(V(Mathf.Sin(i * 1.05f) * .10f, 0f, Mathf.Cos(i * 1.05f) * .10f), Quaternion.Euler(Mathf.Cos(i * 1.05f) * 26f, 0f, -Mathf.Sin(i * 1.05f) * 26f), V(1f, i % 2 == 0 ? 1f : .72f, 1f)));
            Part("Tufts", world, MeshKit.Many("Tufts", MeshKit.Many("Tuft", MeshKit.Lathe("Blade", 4, V(.07f, 0f), V(.05f, .5f), V(0f, 1f)), blades), tufts), "Earth Tuft", default, default, false);
            Part("Flowers", world, MeshKit.Many("Flowers", Ball(1f, 8), flowers), "Flower", default, default, false);
            Clouds(world, "Earth clouds", "Earth Cloud", 15, 230f, 620f, 62f, 180f, 30f);
            Moon(world, "Moon", "Day Moon", 17f, 6.6f, 2400f, 78f, V(0, 120f, 0));
        }

        static void Mars(Transform world)
        {
            float Height(float x, float z)
            {
                float dunes = Mathf.Abs(Mathf.Sin((x * .8f + z * .5f + Fbm(x, z, 40f, 2f, 2) * 16f) * .085f));
                return Fbm(x, z, 80f, 1.9f, 3) * 2.6f + (1f - dunes) * .9f + Fbm(x, z, 6f, 5f, 2) * .08f + Crater(x, z, 24f, 46f, 13f, 3f);
            }
            Part("Land", world, Land("Mars land", Height), "Mars Soil");
            foreach (var (x, z, w, h, k) in new[] { (-30f, 130f, 22f, 17f, 1), (-78f, 170f, 34f, 26f, 2), (56f, 160f, 19f, 20f, 3), (96f, 200f, 36f, 27f, 4), (12f, 260f, 27f, 25f, 5), (-150f, 110f, 34f, 26f, 6), (150f, 130f, 36f, 26f, 7) })
                Part("Mesa", world, Mesa("Mesa " + k, k, 1f), "Mars Rock", V(x, -3f, z), V(0, k * 50f, 0), false).transform.localScale = V(w, h, w);
            Part("Ridge", world, Ridge("Mars ridge", 380f, 260f, 27f, 260f, 3.6f, .20f, .7f), "Mars Rock", default, default, false);
            Stones(world, "Mars Rock", 120, 7f, 110f, .09f, .95f, Height);
            Stones(world, "Mars Rock", 90, 6.4f, 22f, .04f, .15f, Height, .34f, .75f, 0);
            Part("Phobos", world, MeshKit.Rock("Phobos", 21, .5f, .8f, 2), "Mars Moon", Quaternion.Euler(-6.6f, 11f, 0) * Vector3.forward * 1500f, V(20f, 60f, 0), false).transform.localScale = Vector3.one * 58f;
            Part("Deimos", world, MeshKit.Rock("Deimos", 8, .4f, .8f, 2), "Mars Moon", Quaternion.Euler(-7.6f, 2f, 0) * Vector3.forward * 1500f, V(0f, 10f, 0), false).transform.localScale = Vector3.one * 17f;
        }

        // ------------------------------------------------------------------ worlds without ground

        /// <summary>The floating platform, with a second one for the rocket.</summary>
        static void Platform(Transform world)
        {
            // The same on all four, so it is made once.
            if (platform != null) { Object.Instantiate(platform, world).name = "Platform"; return; }
            var root = Group("Platform", world).transform;
            void Deck(Vector3 at, float radius, bool rails)
            {
                var deck = Group("Deck", root, at).transform;
                Part("Plate", deck, MeshKit.Lathe($"Deck {radius}", 96, V(radius - .5f, -.95f), V(radius, -.62f), V(radius, -.10f), V(radius - .10f, 0f), V(0f, 0f)), "Deck");
                foreach (float r in new[] { .42f, .74f }) if (rails) Part("Seam", deck, Ring(radius * r - .035f, radius * r + .035f, .012f, .003f, 96), "Deck Line", V(0, -.002f, 0), default, false);
                for (int i = 0; i < 12 && rails; i++) { float a = i * 30f * Mathf.Deg2Rad, r = radius * .72f; Part("Seam", deck, Box(.06f, .012f, radius * .56f, .003f), "Deck Line", V(Mathf.Sin(a) * r, .002f, Mathf.Cos(a) * r), V(0, i * 30f, 0), false); }
                Part("Edge", deck, Ring(radius - .02f, radius + .05f, .14f, .03f, 96), "Yellow", V(0, -.42f, 0));
                Part("Bowl", deck, MeshKit.Lathe($"Bowl {radius}", 64, V(.5f, -2.5f), V(radius * .34f, -2.2f), V(radius * .72f, -1.35f), V(radius - .5f, -.94f)), "Deck Dark");
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + .5f) / 6f * Mathf.PI * 2f;
                    var engine = Group("Engine", deck, V(Mathf.Cos(a) * radius * .78f, -1.2f, Mathf.Sin(a) * radius * .78f)).transform;
                    Part("Pod", engine, MeshKit.Lathe("Pod", 24, V(.30f, -.75f), V(.40f, -.35f), V(.34f, .1f)), "Night Enamel");
                    Part("Flame", engine, MeshKit.Lathe("Pod light", 20, V(0f, -.95f), V(.22f, -.76f), V(.28f, -.70f)), "Pad Light", default, default, false);
                }
                if (!rails) return;
                // Railing around the back half only, so that nothing stands in the way.
                var top = new List<Vector3>(); var middle = new List<Vector3>();
                for (int i = 0; i <= 48; i++)
                {
                    float a = Mathf.Lerp(-8f, 188f, i / 48f) * Mathf.Deg2Rad, r = radius - .22f;
                    top.Add(V(Mathf.Cos(a) * r, .95f, Mathf.Sin(a) * r)); middle.Add(V(Mathf.Cos(a) * r, .52f, Mathf.Sin(a) * r));
                    if (i % 6 != 0) continue;
                    Part("Post", deck, Rod(.035f, .97f, .01f, 12), "Suit", V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
                    Part("Lamp", deck, Ball(.075f, 14), "Pad Light", V(Mathf.Cos(a) * r, 1.02f, Mathf.Sin(a) * r), default, false);
                }
                Part("Rail", deck, MeshKit.Tube("Rail top", top, .026f, 8), "Suit");
                Part("Rail", deck, MeshKit.Tube("Rail middle", middle, .018f, 8), "Suit");
            }
            Deck(V(1.2f, Ground, 1.2f), 6.6f, true);
            Deck(V(-9.6f, Ground, 17f), 3.4f, false);
            // The bridge between them.
            Vector3 from = V(-2.2f, Ground - .08f, 6.7f), to = V(-7.9f, Ground - .08f, 14.2f);
            Part("Bridge", root, Box(.9f, .12f, (to - from).magnitude + .6f, .03f), "Deck", (from + to) * .5f, Quaternion.LookRotation(to - from).eulerAngles);
            MeshKit.Join(root, new HashSet<Transform>());
            platform = root.gameObject;
        }

        /// <summary>Cloud tops far below the platform, higher and higher towards the horizon.</summary>
        static void CloudDeck(Transform world, string material, float depth, float height, float seed, float stretch)
        {
            Part("Cloud deck", world, MeshKit.Surface(world.name + " deck", 170, 80, (a, b) =>
            {
                float w = a * Mathf.PI * 2f, r = 1500f * (Mathf.Exp(4.2f * b) - 1f) / (Mathf.Exp(4.2f) - 1f), x = Mathf.Sin(w) * r, z = Mathf.Cos(w) * r;
                float n = Fbm(x * stretch, z, 210f, seed, 2), puffs = Mathf.Sqrt(Mathf.Abs(Fbm(x * stretch, z, 95f, seed + 2f, 2)) + .02f);
                return V(x, -depth + (n * .40f + puffs * .60f) * height * Step(20f, 260f, r), z);
            }), material, default, default, false);
        }

        /// <summary>Clouds made of balls, with a flat underside.</summary>
        static void Clouds(Transform world, string name, string material, int count, float nearest, float furthest, float low, float high, float size)
        {
            var balls = new List<Matrix4x4>();
            for (int i = 0; i < count; i++)
            {
                float w = Mathf.Lerp(-75f, 75f, (i + Dice(0f, 1f)) / count) * Mathf.Deg2Rad, r = Dice(nearest, furthest), y = Dice(low, high) * Mathf.Lerp(.7f, 1f, r / furthest), s = size * Dice(.6f, 1.25f) * r / nearest;
                var centre = V(Mathf.Sin(w) * r, y, Mathf.Cos(w) * r);
                var across = Quaternion.Euler(0, w * Mathf.Rad2Deg, 0) * Vector3.right;
                int puffs = 7;
                for (int k = 0; k < puffs; k++)
                {
                    float t = k / (puffs - 1f) * 2f - 1f, q = s * (.24f + .30f * (1f - t * t)) * Dice(.8f, 1.2f);
                    balls.Add(Matrix4x4.TRS(centre + across * (t * s) + Vector3.up * (q * .5f), Quaternion.identity, V(q * 1.25f, q * .82f, q)));
                }
            }
            Part("Clouds", world, MeshKit.Many(name, Ball(1f, 16), balls), material, default, default, false);
        }

        static void Jupiter(Transform world)
        {
            Platform(world);
            CloudDeck(world, "Jupiter Clouds", 34f, 46f, 1.7f, .35f);
            Clouds(world, "Jupiter towers", "Jupiter Tower", 13, 380f, 900f, -26f, 4f, 58f);
            Moon(world, "Io", "Io", 1f, 6.4f, 2000f, 62f);
            Moon(world, "Europa", "Europa", 8f, 7.9f, 2200f, 34f);
            Moon(world, "Ganymede", "Ganymede", 13f, 5.2f, 2400f, 26f);
        }

        static void Saturn(Transform world)
        {
            Platform(world);
            CloudDeck(world, "Saturn Clouds", 30f, 38f, 4.1f, .30f);
            Clouds(world, "Saturn towers", "Saturn Tower", 10, 420f, 950f, -24f, 0f, 56f);
            // From high above the cloud tops the rings stand in the sky as an arch.
            Part("Rings", world, MeshKit.Disc("Sky rings", 900f, 1560f, 200), "Sky Rings", Quaternion.Euler(5.5f, 15f, 0f) * Vector3.forward * 2300f, (Quaternion.Euler(0f, 15f, 0f) * Quaternion.Euler(0f, 0f, 9f) * Quaternion.Euler(-25f, 0f, 0f)).eulerAngles, false);
            Moon(world, "Titan", "Titan", -3f, 6.4f, 2100f, 42f);
            Moon(world, "Rhea", "Europa", 4f, 8f, 2300f, 15f);
        }

        static void Uranus(Transform world)
        {
            Platform(world);
            CloudDeck(world, "Uranus Clouds", 30f, 26f, 6.3f, .45f);
            Clouds(world, "Uranus towers", "Uranus Tower", 8, 460f, 950f, -24f, -6f, 48f);
            Part("Rings", world, MeshKit.Disc("Sky rings", 900f, 1560f, 200), "Sky Thin Rings", Quaternion.Euler(-1f, 13f, 0f) * Vector3.forward * 2300f, (Quaternion.Euler(0f, 13f, 0f) * Quaternion.Euler(0f, 0f, 74f) * Quaternion.Euler(-15f, 0f, 0f)).eulerAngles, false);
            Moon(world, "Titania", "Europa", 1f, 6.8f, 2200f, 30f);
        }

        static void Neptune(Transform world)
        {
            Platform(world);
            CloudDeck(world, "Neptune Clouds", 32f, 44f, 8.8f, .25f);
            Clouds(world, "Neptune towers", "Neptune Tower", 12, 400f, 900f, -26f, 2f, 54f);
            Moon(world, "Triton", "Triton", 15f, 6.2f, 2100f, 66f, V(0, 40f, 0));
            // Long white streaks: the wind here is faster than anywhere else.
            var streaks = new List<Matrix4x4>();
            for (int i = 0; i < 26; i++)
            {
                float turn = Dice(-75f, 75f) * Mathf.Deg2Rad, r = Dice(420f, 1300f), size = r * Dice(.05f, .13f);
                streaks.Add(Matrix4x4.TRS(V(Mathf.Sin(turn) * r, r * Dice(.05f, .20f), Mathf.Cos(turn) * r), Quaternion.Euler(0, turn * Mathf.Rad2Deg, Dice(-3f, 3f)), V(size * 2.4f, size * .035f, size * .12f)));
            }
            Part("Streaks", world, MeshKit.Many("Neptune streaks", Ball(1f, 14), streaks), "Neptune Streak", default, default, false);
        }
    }
}
