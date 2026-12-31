using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static EightGravities.EditorTools.LookKit;

namespace EightGravities.EditorTools
{
    /// <summary>
    /// Builds the whole game with one click: import settings, materials, models, light, interface and references.
    /// Change something here and run "Eight Gravities ▸ Build Scene" again; nothing in the scene is placed by hand.
    /// </summary>
    public static partial class JourneyBuilder
    {
        const string ScenePath = Root + "Scenes/EightGravities.unity";

        /// <summary>The ground lies a little below the top of the pad, which is height zero.</summary>
        const float Ground = -.17f;

        // Everything the parts have to know about each other while the scene is built.
        static Mission mission;
        static Camera cam;
        static Cameraman cameraman;
        static Surroundings surroundings;
        static Astronaut astronaut;
        static GuessRing ring;
        static Curves curves;
        static StarMap map;
        static Finale finale;
        static TitleShow title;
        static Journey journey;
        static Sound sound;

        [MenuItem("Eight Gravities/Build Scene")]
        public static void Build()
        {
            if (Application.isPlaying) { Debug.LogError("Leave play mode before building the scene."); return; }
            if (SceneManager.GetActiveScene().isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { "Materials", "Models", "Settings", "Scenes" })
                if (!AssetDatabase.IsValidFolder(Root + folder)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), folder);

            ImportTextures();
            ImportSounds();
            Fonts();
            Materials();
            MeshKit.Begin(Root + "Models/JourneyParts.asset");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Core();
            Pad();
            Astronaut();
            AllWorlds();
            Map();
            TheFinale();
            Atmosphere();
            Interface();
            Connect();
            string parts = MeshKit.Finish();

            EditorSceneManager.SaveScene(scene, ScenePath);
            ProjectLook();
            AssetDatabase.SaveAssets();
            Debug.Log($"Eight Gravities built: {ScenePath}, {parts}");
        }

        // ------------------------------------------------------------------ helpers

        static GameObject Group(string name, Transform parent = null, Vector3 position = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        static GameObject Part(string name, Transform parent, Mesh mesh, string material, Vector3 position = default, Vector3 euler = default, bool shadow = true)
        {
            var go = Group(name, parent, position, euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = M(material);
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        static Mesh Box(float x, float y, float z, float radius = .03f) => MeshKit.RoundedBox(new Vector3(x, y, z), radius);

        /// <summary>A plain cylinder with softened edges, standing on its origin.</summary>
        static Mesh Rod(float radius, float height, float bevel = .02f, int segments = 24) =>
            MeshKit.Lathe($"Rod {radius:0.###}x{height:0.###} b{bevel:0.###} s{segments}", segments,
                V(0, 0), V(radius - bevel, 0), V(radius, bevel), V(radius, height - bevel), V(radius - bevel, height), V(0, height));

        static Mesh Ring(float inner, float outer, float height, float bevel = .01f, int segments = 32) =>
            MeshKit.Lathe($"Ring {inner:0.###}-{outer:0.###}x{height:0.###} b{bevel:0.###}", segments,
                V(outer - bevel, 0), V(outer, bevel), V(outer, height - bevel), V(outer - bevel, height), V(inner + bevel, height), V(inner, height - bevel), V(inner, bevel), V(inner + bevel, 0), V(outer - bevel, 0));

        static Mesh Ball(float radius, int segments = 24, float stretch = 1f)
        {
            int rings = segments / 2;
            var profile = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = -Mathf.PI * .5f + Mathf.PI * i / rings;
                profile[i] = V(Mathf.Max(0f, Mathf.Cos(a) * radius), Mathf.Sin(a) * radius * stretch);
            }
            return MeshKit.Lathe($"Ball {radius:0.###} s{segments} t{stretch:0.##}", segments, profile);
        }

        /// <summary>A limb: round at both ends, hanging down from its origin.</summary>
        static Mesh Limb(float top, float bottom, float length, int segments = 18)
        {
            var profile = new List<Vector2>();
            for (int i = 0; i <= 5; i++) { float a = -Mathf.PI * .5f + i / 5f * Mathf.PI * .5f; profile.Add(V(Mathf.Max(0f, Mathf.Cos(a)) * bottom, -length + Mathf.Sin(a) * bottom)); }
            for (int i = 0; i <= 5; i++) { float a = i / 5f * Mathf.PI * .5f; profile.Add(V(Mathf.Max(0f, Mathf.Cos(a)) * top, Mathf.Sin(a) * top)); }
            return MeshKit.Lathe($"Limb {top:0.###}-{bottom:0.###}x{length:0.###}", segments, profile.ToArray());
        }

        static Mesh Circle(string name, float radius, float thick, int segments = 56)
        {
            var path = new List<Vector3>();
            for (int i = 0; i < segments; i++) { float a = i / (float)segments * Mathf.PI * 2f; path.Add(V(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius)); }
            return MeshKit.Tube(name, path, thick, 10, true);
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static TextMeshPro Print(string name, Transform parent, Vector3 position, string text, TMP_FontAsset font, float size, Color color, float width, float height, Vector3 euler = default)
        {
            var label = Group(name, parent, position, euler).AddComponent<TextMeshPro>();
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = V(width, height);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = text;
            return label;
        }

        // ------------------------------------------------------------------ systems

        static void Core()
        {
            var root = Group("Journey");
            mission = root.AddComponent<Mission>();
            title = root.AddComponent<TitleShow>();
            title.mission = mission;
            journey = root.AddComponent<Journey>();
            journey.mission = mission;
            journey.title = title;
            surroundings = root.AddComponent<Surroundings>();
            journey.surroundings = title.surroundings = surroundings;

            var camera = Group("Camera", null, V(0f, 1.4f, -9f));
            camera.tag = "MainCamera";
            cam = camera.AddComponent<Camera>();
            cam.fieldOfView = 30f;
            cam.nearClipPlane = .3f;
            cam.farClipPlane = 4500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.allowHDR = true;
            camera.AddComponent<AudioListener>();
            cameraman = camera.AddComponent<Cameraman>();
            cameraman.mission = mission;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None; // MSAA does it, and keeps the thin lines crisp
            data.dithering = true;
            camera.AddComponent<Smoothness>();

            var audio = Group("Sound", root.transform);
            sound = audio.AddComponent<Sound>();
            sound.mission = mission;
            sound.surroundings = surroundings;
            AudioSource Source(string name, AudioClip clip)
            {
                var source = Group(name, audio.transform).AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = clip != null;
                source.clip = clip;
                source.volume = clip != null ? 0f : 1f;
                source.spatialBlend = 0f;
                return source;
            }
            sound.effects = Source("Effects", null);
            sound.notes = Source("Notes", null);
            sound.music = Source("Music", Clip("music"));
            sound.wind = Source("Wind", Clip("wind"));
            sound.voice = Source("Tone of the jump", Clip("tone"));
            sound.bend = Clip("bend"); sound.push = Clip("push"); sound.land = Clip("land"); sound.travel = Clip("travel"); sound.chime = Clip("chime");
            sound.tick = Clip("tick"); sound.click = Clip("click"); sound.step = Clip("step"); sound.complete = Clip("complete");
        }

        /// <summary>References that can only be set when everything exists.</summary>
        static void Connect()
        {
            cameraman.hud = hud;
            cameraman.map = map;
            sound.finale = finale;
            var input = mission.gameObject.AddComponent<JourneyInput>();
            input.mission = mission; input.cameraman = cameraman; input.ring = ring; input.map = map; input.finale = finale; input.hud = hud;
            surroundings.ShowWorld(title.order[0]);
        }

        // ------------------------------------------------------------------ the pad with scale, ring and time rail

        static void Pad()
        {
            var pad = Group("Pad").transform;
            surroundings.pad = pad.gameObject;
            var fixedParts = Group("Fixed parts", pad).transform;
            Part("Base", fixedParts, MeshKit.Lathe("Pad base", 72, V(1.72f, Ground - .25f), V(1.66f, Ground + .05f), V(1.56f, Ground + .07f), V(1.54f, -.05f), V(1.50f, -.012f), V(0f, -.012f)), "Pad Side");
            Part("Lights", fixedParts, Ring(1.535f, 1.565f, .035f, .01f, 72), "Pad Light", V(0, -.10f, 0), default, false);
            var top = MeshKit.Surface("Pad top", 2, 72, (a, b) => { float r = a * 1.5f, w = b * Mathf.PI * 2f; return V(Mathf.Sin(w) * r, 0f, Mathf.Cos(w) * r); });
            // The picture lies flat on the pad, the boots in it point to the viewer's right like the astronaut.
            var uv = new Vector2[top.vertexCount];
            var places = top.vertices;
            for (int i = 0; i < uv.Length; i++) uv[i] = V(.5f + places[i].x / 3f, .5f + places[i].z / 3f);
            top.uv = uv;
            Part("Top", fixedParts, top, "Pad Top", V(0, 0f, 0), default, false);

            // Height scale: 2.5 metres, zero at the top of the pad.
            var pole = Group("Scale", pad, V(-1.05f, 0f, .02f)).transform;
            Part("Board", pole, Box(.40f, 2.62f, .06f, .02f), "Night Enamel", V(0, 1.29f, .035f));
            Part("Picture", pole, MeshKit.Quad(), "Scale", V(0, 1.25f, 0f), default, false).transform.localScale = V(.36f, 2.5f, 1f);
            Part("Cap", pole, Box(.46f, .07f, .12f, .02f), "Yellow", V(0, 2.62f, .035f));

            // The guess: a hoop around the jumper that slides on the scale.
            var guess = Group("Guess ring", pad).transform;
            ring = guess.gameObject.AddComponent<GuessRing>();
            ring.mission = mission;
            ring.radius = .78f;
            var carriage = Group("Carriage", guess).transform;
            ring.carriage = carriage;
            ring.hoop = Part("Hoop", carriage, Circle("Hoop", .78f, .026f), "Hoop").GetComponent<MeshRenderer>();
            Part("Arm", carriage, Box(.20f, .035f, .05f, .012f), "Yellow", V(-.88f, 0, 0));
            Part("Slider", carriage, Box(.50f, .045f, .16f, .015f), "Yellow", V(-1.05f, 0, .02f));
            var grip = Group("Grip", carriage, V(-1.44f, 0f, 0f)).transform;
            ring.grip = grip;
            Part("Stem", carriage, Rod(.022f, .18f, .005f, 10), "Night Enamel", V(-1.27f, 0, 0), V(0, 0, 90f));
            Part("Knob", grip, Ball(.105f, 24), "Yellow");
            foreach (int s in new[] { -1, 1 }) Part("Arrow", grip, MeshKit.Lathe("Arrow", 20, V(.062f, 0f), V(0f, .085f)), "Yellow", V(0, s * .135f, 0), V(s > 0 ? 0 : 180f, 0, 0));

            // Time runs to the right, 1.45 metres for each second.
            var rail = Group("Time rail", pad).transform;
            const float from = Curves.Start, seconds = 2.2f, length = seconds * Curves.MetresPerSecond;
            Part("Beam", rail, Box(length + .1f, .045f, .07f, .012f), "Night Enamel", V(from + length * .5f, -.0245f, 0));
            for (int i = 0; i <= 4; i++)
            {
                float x = from + i * .5f * Curves.MetresPerSecond;
                Part("Post", rail, Box(.05f, .34f, .05f, .01f), "Night Enamel", V(x, Ground, 0));
                Part("Mark", rail, Box(.028f, .05f, .10f, .006f), "Yellow", V(x, -.02f, -.004f));
                var board = Group("Board", rail, V(x, -.10f, -.10f), V(24f, 0, 0)).transform;
                Part("Plate", board, Box(.36f, .15f, .02f, .009f), "Night Enamel");
                Print("Time", board, V(0, 0, -.0115f), i == 0 ? "0 s" : i * .5f + " s", Bold, 1.05f, Palette.Cream, .36f, .15f);
            }

            curves = Group("Curves", pad).AddComponent<Curves>();
            curves.mission = mission;
            curves.lines = new MeshFilter[Worlds.Count];
            curves.views = new MeshRenderer[Worlds.Count];
            for (int i = 0; i < Worlds.Count; i++)
            {
                var line = Group(Worlds.Get(i).Name, curves.transform, V(0, 0, -.001f * i));
                curves.lines[i] = line.AddComponent<MeshFilter>();
                curves.views[i] = line.AddComponent<MeshRenderer>();
                curves.views[i].sharedMaterial = M("Curve");
                curves.views[i].shadowCastingMode = ShadowCastingMode.Off;
                curves.views[i].enabled = false;
            }
            curves.rider = Part("Rider", curves.transform, Ball(.062f, 20), "Rider", default, default, false).transform;
            var peak = Part("Peak line", curves.transform, MeshKit.Line("Unit line", new List<Vector3> { Vector3.zero, Vector3.right }), "Peak Line", default, default, false);
            curves.peakLine = peak.GetComponent<MeshRenderer>();
            journey.onlyInWorlds = new[] { pole.gameObject, guess.gameObject, rail.gameObject, curves.gameObject };

            Rocket(Group("Rocket", pad, V(-9.6f, Ground, 17f), V(0, 24f, 0)).transform);

            // Dust under the boots.
            var dust = Group("Dust", pad).AddComponent<ParticleSystem>();
            var main = dust.main;
            main.playOnAwake = false; main.loop = false; main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 2.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(.12f, .34f);
            var emission = dust.emission; emission.enabled = false;
            var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 76f; shape.radius = .22f; shape.rotation = V(-90f, 0, 0);
            var drag = dust.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = .10f; drag.limit = .25f;
            var size = dust.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, .45f, 1, 1.35f));
            var fade = dust.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(.75f, 0f), new GradientAlphaKey(.45f, .4f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var look = dust.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = M("Dust");
            look.shadowCastingMode = ShadowCastingMode.Off;
            journey.dust = dust;
            journey.dustInks = System.Array.ConvertAll(new[] { "#CDB9A0", "#E79A5A", "#D9E8B0", "#E8895A", "#FFE6C4", "#FFF0C0", "#E2FBF6", "#C4D8FF" }, Hex);

            MeshKit.Join(fixedParts, new HashSet<Transform>());
            MeshKit.Join(carriage, new HashSet<Transform> { ring.hoop.transform, grip });
            MeshKit.Join(rail, new HashSet<Transform>());
        }

        static void Rocket(Transform root)
        {
            Part("Hull", root, MeshKit.Lathe("Hull", 40, V(.55f, 1.15f), V(.82f, 1.35f), V(1.12f, 2.6f), V(1.18f, 3.9f), V(1.05f, 5.4f), V(.80f, 6.7f)), "Suit");
            Part("Nose", root, MeshKit.Lathe("Nose", 40, V(.83f, 6.68f), V(.80f, 6.76f), V(.52f, 7.8f), V(.24f, 8.6f), V(.05f, 9.1f), V(.04f, 9.8f), V(0f, 9.82f)), "Yellow");
            Part("Band", root, MeshKit.Lathe("Hull band", 40, V(1.135f, 2.55f), V(1.17f, 2.6f), V(1.205f, 3.1f), V(1.17f, 3.15f)), "Yellow");
            Part("Bell", root, MeshKit.Lathe("Bell", 32, V(.70f, .55f), V(.52f, .95f), V(.56f, 1.2f)), "Night Enamel");
            for (int i = 0; i < 3; i++)
            {
                var side = Group("Fin", root, default, V(0, 30f + i * 120f, 0)).transform;
                Part("Blade", side, Box(.10f, 1.9f, 1.0f, .045f), "Yellow", V(0, 1.55f, 1.25f), V(-22f, 0, 0));
                Part("Foot", side, Rod(.07f, 1.2f, .02f, 12), "Night Enamel", V(0, 0f, 1.62f));
                Part("Shoe", side, Rod(.26f, .08f, .03f, 20), "Night Enamel", V(0, 0f, 1.62f));
            }
            var window = Group("Window", root, V(0, 4.75f, 0), V(0, 180f, 0)).transform;
            Part("Frame", window, Ring(.26f, .38f, .10f, .03f), "Night Enamel", V(0, 0, 1.07f), V(84f, 0, 0));
            Part("Pane", window, Rod(.27f, .05f, .01f), "Visor", V(0, 0, 1.08f), V(84f, 0, 0));
            MeshKit.Join(root, new HashSet<Transform>());
        }

        // ------------------------------------------------------------------ the astronaut

        static void Astronaut()
        {
            var root = Group("Astronaut", null, default, V(0, 146f, 0)).transform;
            astronaut = root.gameObject.AddComponent<Astronaut>();
            journey.astronaut = astronaut;
            const float thigh = EightGravities.Astronaut.Thigh, shin = EightGravities.Astronaut.Shin, ankle = EightGravities.Astronaut.Ankle, hip = EightGravities.Astronaut.HipWidth;

            var pelvis = Group("Pelvis", root, V(0, EightGravities.Astronaut.HipHeight, 0)).transform;
            astronaut.pelvis = pelvis;
            Part("Hips", pelvis, MeshKit.Lathe("Hips", 28, V(0f, -.15f), V(.12f, -.13f), V(.20f, -.05f), V(.225f, .03f), V(.215f, .11f)), "Suit");
            Part("Belt", pelvis, Ring(.19f, .236f, .05f, .015f), "Yellow", V(0, .055f, 0));

            var torso = Group("Torso", pelvis, V(0, .07f, 0)).transform;
            astronaut.torso = torso;
            Part("Chest", torso, MeshKit.Lathe("Chest", 32, V(.205f, .0f), V(.225f, .08f), V(.255f, .20f), V(.262f, .32f), V(.235f, .42f), V(.17f, .49f), V(.12f, .51f)), "Suit").transform.localScale = V(1.06f, 1f, .92f);
            Part("Collar", torso, Ring(.13f, .205f, .07f, .025f), "Suit Grey", V(0, .465f, 0));
            Part("Panel", torso, Box(.24f, .17f, .10f, .03f), "Night Enamel", V(0, .245f, .215f), V(-4f, 0, 0));
            Part("Button", torso, Rod(.022f, .02f, .006f, 14), "Yellow", V(-.065f, .275f, .262f), V(86f, 0, 0));
            Part("Button", torso, Rod(.022f, .02f, .006f, 14), "Coral", V(0f, .275f, .262f), V(86f, 0, 0));
            Part("Dial", torso, Box(.15f, .035f, .02f, .008f), "Pad Light", V(0f, .215f, .266f), V(-4f, 0, 0), false);
            Part("Backpack", torso, Box(.44f, .52f, .22f, .075f), "Suit Grey", V(0, .27f, -.29f));
            Part("Backpack stripe", torso, Box(.45f, .06f, .23f, .025f), "Yellow", V(0, .39f, -.29f));
            Part("Aerial", torso, Rod(.009f, .34f, .003f, 8), "Night Enamel", V(.16f, .52f, -.30f));
            Part("Aerial tip", torso, Ball(.028f, 14), "Coral", V(.16f, .87f, -.30f));
            foreach (int s in new[] { -1, 1 })
            {
                var hose = new List<Vector3>();
                for (int i = 0; i <= 14; i++) { float t = i / 14f; hose.Add(Vector3.Lerp(V(s * .11f, .20f, .25f), V(s * .19f, .30f, -.22f), t) + V(s * .16f * Mathf.Sin(t * Mathf.PI), -.07f * Mathf.Sin(t * Mathf.PI), .02f)); }
                Part("Hose", torso, MeshKit.Tube("Hose " + s, hose, .02f, 10), "Suit Grey");
            }

            var head = Group("Head", torso, V(0, .50f, 0)).transform;
            astronaut.head = head;
            Part("Helmet", head, Ball(.262f, 40), "Suit", V(0, .235f, 0));
            Mesh Visor(string name, float radius, float wide, float up, float down) => MeshKit.Surface(name, 26, 18, (a, b) =>
            {
                // A window with round corners, bent around the helmet.
                float x = a * 2f - 1f, y = b * 2f - 1f, squeeze = Mathf.Sqrt(1f - .42f * y * y), squeezeY = Mathf.Sqrt(1f - .42f * x * x);
                float turn = x * squeeze * wide * Mathf.Deg2Rad, pitch = Mathf.Lerp(-down, up, .5f + .5f * y * squeezeY) * Mathf.Deg2Rad;
                return V(Mathf.Sin(turn) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(turn) * Mathf.Cos(pitch)) * radius;
            }, Vector3.forward);
            Part("Frame", head, Visor("Visor frame", .269f, 80f, 48f, 42f), "Yellow", V(0, .235f, 0));
            Part("Visor", head, Visor("Visor glass", .279f, 70f, 39f, 33f), "Visor", V(0, .235f, 0), default, false);
            foreach (int s in new[] { -1, 1 }) Part("Ear", head, Rod(.075f, .05f, .018f), "Suit Grey", V(s * .245f, .235f, -.02f), V(0, 0, s * -90f));

            astronaut.thighs = new Transform[2]; astronaut.shins = new Transform[2]; astronaut.boots = new Transform[2]; astronaut.arms = new Transform[2]; astronaut.forearms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var t = astronaut.thighs[i] = Group("Thigh " + i, pelvis, V(s * hip, 0, 0)).transform;
                Part("Cloth", t, Limb(.125f, .108f, thigh), "Suit");
                var k = astronaut.shins[i] = Group("Shin " + i, t, V(0, -thigh, 0)).transform;
                Part("Cloth", k, Limb(.106f, .112f, shin), "Suit");
                Part("Knee", k, Ball(.085f, 20, 1.15f), "Suit Grey", V(0, -.01f, .055f));
                Part("Band", k, Ring(.09f, .124f, .045f, .014f), "Yellow", V(0, -.245f, 0));
                var b = astronaut.boots[i] = Group("Boot " + i, k, V(0, -shin, 0)).transform;
                Part("Shaft", b, Rod(.122f, .13f, .03f), "Suit Grey", V(0, -.055f, 0));
                Part("Shoe", b, Box(.215f, .125f, .35f, .058f), "Suit Grey", V(0, -ankle + .075f, .052f));
                Part("Sole", b, Box(.225f, .045f, .365f, .02f), "Night Enamel", V(0, -ankle + .0225f, .052f));

                var a = astronaut.arms[i] = Group("Arm " + i, torso, V(s * .275f, .385f, 0)).transform;
                Part("Shoulder", a, Ball(.108f, 22), "Suit");
                Part("Cloth", a, Limb(.094f, .082f, .245f), "Suit");
                Part("Stripe", a, Ring(.07f, .101f, .035f, .012f), "Yellow", V(0, -.135f, 0));
                var f = astronaut.forearms[i] = Group("Forearm " + i, a, V(0, -.245f, 0)).transform;
                Part("Cloth", f, Limb(.082f, .078f, .20f), "Suit");
                Part("Cuff", f, Ring(.06f, .096f, .045f, .014f), "Suit Grey", V(0, -.225f, 0));
                Part("Glove", f, Ball(.082f, 20, 1.15f), "Suit Grey", V(0, -.285f, .008f));
                Part("Thumb", f, Ball(.034f, 12, 1.5f), "Suit Grey", V(-s * .03f, -.265f, .075f), V(-30f, 0, 0));
            }

            var alone = new HashSet<Transform> { pelvis, torso, head };
            foreach (var set in new[] { astronaut.thighs, astronaut.shins, astronaut.boots, astronaut.arms, astronaut.forearms }) alone.UnionWith(set);
            MeshKit.Join(root, alone);
            // Stands properly in the Editor too.
            astronaut.Leap = new Leap();
            astronaut.Apply(0f);
            astronaut.Leap = null;
        }

        // ------------------------------------------------------------------ the map

        static void Map()
        {
            var root = Group("Map").transform;
            surroundings.map = root.gameObject;
            map = root.gameObject.AddComponent<StarMap>();
            map.mission = mission;
            Vector3 sun = V(-14.4f, 0f, 0f);
            Part("Sun", root, Ball(6.4f, 96), "Big Sun", sun, default, false);
            var halo = Part("Glow", root, MeshKit.Quad(), "Sun Glow", sun + Vector3.forward * 5f, default, false);
            halo.transform.localScale = V(31f, 31f, 1f);

            float[] radii = { .40f, .60f, .66f, .48f, 1.62f, 1.18f, .94f, .92f };
            Vector2[] places = { V(-6.3f, 1.5f), V(-4.95f, -1.75f), V(-3.1f, 1.35f), V(-1.45f, -1.5f), V(1.55f, .75f), V(5.65f, -1.0f), V(9.15f, 1.35f), V(12.0f, -1.45f) };
            float[] tilts = { 2f, 6f, 23f, 25f, 4f, 24f, 84f, 28f };
            string[] pictures = { "mercury", "venus", "earth", "mars", "jupiter", "saturn", "uranus", "neptune" };
            map.radii = radii;
            map.planets = new Transform[8]; map.balls = new Transform[8]; map.orbits = new Renderer[8];
            for (int i = 0; i < 8; i++)
            {
                string name = Worlds.Get(i).Name;
                var planet = Group(name, root, V(places[i].x, places[i].y, 0f)).transform;
                map.planets[i] = planet;
                var axis = Group("Axis", planet, default, V(-14f, 0, tilts[i])).transform;
                map.balls[i] = Part("Ball", axis, Ball(1f, 64), name + " Ball", default, default, false).transform;
                map.balls[i].localScale = Vector3.one * radii[i];
                if (i == 5) Part("Rings", axis, MeshKit.Disc("Saturn rings", 1.18f, 2.25f, 128), "Saturn Rings", default, default, false).transform.localScale = Vector3.one * radii[i];
                if (i == 6) Part("Rings", axis, MeshKit.Disc("Uranus rings", 1.35f, 1.95f, 128), "Uranus Rings", default, default, false).transform.localScale = Vector3.one * radii[i];

                float away = Vector2.Distance(places[i], sun);
                var path = new List<Vector3>();
                for (int k = 0; k < 220; k++) { float a = k / 220f * Mathf.PI * 2f; path.Add(V(Mathf.Cos(a) * away, Mathf.Sin(a) * away, 0f)); }
                map.orbits[i] = Part("Orbit " + name, root, MeshKit.Line("Orbit " + name, path, true), "Orbit", sun + Vector3.forward * .4f, default, false).GetComponent<MeshRenderer>();
            }

            // The asteroids between Mars and Jupiter.
            var random = new System.Random(5);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var stones = new List<Matrix4x4>();
            for (int i = 0; i < 260; i++)
            {
                float a = R(-46f, 46f) * Mathf.Deg2Rad, away = 14.55f + (R(-1f, 1f) + R(-1f, 1f)) * .24f;
                stones.Add(Matrix4x4.TRS(V(Mathf.Cos(a) * away, Mathf.Sin(a) * away, R(-.3f, .5f)), Quaternion.Euler(R(0, 360), R(0, 360), 0), Vector3.one * R(.03f, .10f)));
            }
            Part("Asteroids", root, MeshKit.Many("Asteroids", MeshKit.Rock("Asteroid", 3, .5f, .8f, 0), stones), "Asteroid", sun, default, false);
        }

        // ------------------------------------------------------------------ the finale

        static void TheFinale()
        {
            var root = Group("Finale").transform;
            surroundings.finale = root.gameObject;
            finale = root.gameObject.AddComponent<Finale>();
            finale.mission = mission;
            finale.jumpers = new Astronaut[8];
            finale.stands = new Transform[8];
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * 2.35f, back = Mathf.Abs(i - 3.5f) * .0f;
                string name = Worlds.Get(i).Name;
                var stand = Group(name, root, V(x, 0f, back)).transform;
                finale.stands[i] = stand;
                Part("Top", stand, Rod(.86f, .10f, .03f, 56), "Suit", V(0, -.10f, 0));
                Part("Light", stand, Ring(.84f, .885f, .035f, .01f, 56), name + " Ink", V(0, -.075f, 0), default, false);
                Part("Column", stand, MeshKit.Lathe("Column", 56, V(.80f, -9f), V(.80f, -.10f)), name + " Ink", default, default, false);
                var ball = Part("Planet", stand, Ball(1f, 64), name + " Ball", V(0, 5.15f, 0f), i == 6 ? V(-14f, 0f, 84f) : i == 5 ? V(-24f, 0f, 14f) : V(-10f, 0f, 12f), false).transform;
                ball.localScale = Vector3.one * .78f;
                if (i == 5) Part("Rings", ball, MeshKit.Disc("Saturn rings", 1.18f, 2.25f, 128), "Saturn Rings", default, default, false).transform.localScale = Vector3.one * .82f;

                var jumper = Object.Instantiate(astronaut.gameObject, stand);
                jumper.name = "Astronaut";
                jumper.transform.localPosition = Vector3.zero;
                finale.jumpers[i] = jumper.GetComponent<Astronaut>();
            }
        }
    }
}
