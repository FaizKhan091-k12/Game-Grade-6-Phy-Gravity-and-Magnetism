using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static EightGravities.EditorTools.LookKit;

namespace EightGravities.EditorTools
{
    /// <summary>Materials, light, picture settings and project settings.</summary>
    public static partial class JourneyBuilder
    {
        static void Materials()
        {
            Own("Sky", "Sky");

            // Things that go everywhere.
            Poster("Suit", "#FFFBF2", "#9A93C2", .25f, .45f);
            Poster("Suit Grey", "#D5D1E0", "#6D6796", .2f, .35f);
            Poster("Yellow", "#FFCF3A", "#C77A2A", .45f, .3f);
            Poster("Coral", "#FF6F52", "#A83A45", .4f, .3f);
            Poster("Night Enamel", "#3A3260", "#1E1938", .45f, .4f);
            Poster("Pad Side", "#37305C", "#1C1735", .3f, .3f);
            Poster("Pad Top", "#FFFFFF", "#9C95C4", .15f, .15f, "World/pad.png");
            Poster("Scale", "#FFFFFF", "#DAD4EC", 0f, 0f, "World/scale.png");
            Poster("Deck", "#A79FCC", "#5C548C", .1f, .2f);
            Poster("Deck Line", "#7F77AC", "#4A4277", 0f, 0f);
            Poster("Deck Dark", "#6A6296", "#37305C", .2f, .3f);
            Glowing("Pad Light", "#FFE07A", "#FFE07A", Hex("#FFC93A") * 1.1f);
            Glowing("Hoop", "#FFCF3A", "#D98A28", Color.black);
            Glowing("Rider", "#FFFFFF", "#FFFFFF", Color.white * .8f);
            Poster("Visor", "#40301E", "#2A2030", .9f, .5f).SetFloat("_Mirror", .82f);
            Thread("Curve", Color.white, 8f);
            Thread("Orbit", Palette.Muted.Alpha(.3f), 2.5f);
            Thread("Peak Line", Palette.Cream, 3f, .09f, .55f);
            Dust("Dust", "UI/blob.png");

            // Ground, stones and clouds of each world.
            Soil("Mercury Soil", "#C9B49C", "#4A4358", "#8F7F78", .75f, .035f, 1.1f);
            Poster("Mercury Rock", "#BBA591", "#3F394E", 0f, .15f);
            Soil("Venus Soil", "#D97A3A", "#7E3038", "#B4502F", .8f, .05f, .8f);
            Poster("Venus Rock", "#B95B33", "#5E2531", 0f, .2f);
            Glowing("Lava", "#FF7A2A", "#FF5A1E", Hex("#FF5A14") * 1.6f);
            Soil("Earth Grass", "#8FD067", "#3E8F74", "#6DBB5C", .8f, .06f, .35f);
            Soil("Earth Hills", "#79BE7C", "#3F8C86", "#5FAA78", .8f, .012f, .3f);
            Soil("Earth Mountains", "#B7CBE6", "#6E8FC4", "#E6EEF8", .5f, .006f, .9f);
            Poster("Pine", "#4FA368", "#1F5E5E", 0f, .2f);
            Poster("Trunk", "#8A5A43", "#4A3346");
            Poster("Earth Tuft", "#79C25A", "#3B8A66", 0f, 0f);
            Poster("Earth Rock", "#C9CCD2", "#6F7FA0", 0f, .2f);
            Poster("Earth Cloud", "#FFFFFF", "#D3E5F4", 0f, .2f);
            Poster("Flower", "#FFFDF0", "#F3E3A8", 0f, 0f);
            Soil("Mars Soil", "#E67A45", "#84364A", "#C95A36", .8f, .04f, .7f);
            Poster("Mars Rock", "#D2643C", "#712D45", 0f, .22f);
            Poster("Mars Moon", "#E8C3A4", "#9C6A66", 0f, 0f);
            Poster("Asteroid", "#C9B8C8", "#4A4068");

            Clouds("Jupiter Clouds", "#FFE9CC", "#E3A279", "#9A5548", V(.0034f, .28f), .0030f, .16f, V(240f, 520f), 210f, 1f, "#D2553A");
            Poster("Jupiter Tower", "#FFE4C4", "#C07F78", 0f, .3f);
            Clouds("Saturn Clouds", "#FFF1C4", "#EBC47E", "#B98755", V(.0030f, .22f), .0026f, .10f, V(0, 0), 60f, 0f, "#FFFFFF");
            Poster("Saturn Tower", "#FFF0C2", "#C99C78", 0f, .3f);
            Clouds("Uranus Clouds", "#E6FFF8", "#A6E6E4", "#5DB3C2", V(.0024f, .30f), .0020f, .06f, V(0, 0), 60f, 0f, "#FFFFFF");
            Poster("Uranus Tower", "#E9FFFA", "#83C6D2", 0f, .3f);
            Clouds("Neptune Clouds", "#9CC2FF", "#4470E0", "#1C3793", V(.0032f, .20f), .0072f, .15f, V(-260f, 620f), 190f, 1f, "#101F66");
            Poster("Neptune Tower", "#A9CBFF", "#3E5FC4", 0f, .3f);
            Glowing("Neptune Streak", "#FFFFFF", "#CFE0FF", Color.white * .10f);

            foreach (var name in new[] { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" })
            {
                int i = System.Array.FindIndex(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, k => Worlds.Get(k).Name == name);
                Color accent = Worlds.Get(i).Accent;
                var ink = Poster(name + " Ink", "#FFFFFF", "#FFFFFF", .1f, .25f, null, true);
                ink.SetColor("_Lit", accent);
                Color.RGBToHSV(accent, out float h, out float s, out float v);
                ink.SetColor("_Shade", Color.HSVToRGB(Mathf.Repeat(h - .04f, 1f), Mathf.Clamp01(s * 1.15f + .1f), v * .70f));
                var ball = Own(name + " Ball", "Planet");
                ball.SetTexture("_Map", Tex("Planets/" + name.ToLowerInvariant() + ".png"));
                ball.SetColor("_Day", name == "Mercury" ? Hex("#FFF0DC") * 1.25f : name == "Neptune" || name == "Earth" ? Color.white * 1.3f : Color.white * 1.12f);
                ball.SetColor("_Night", Hex("#3A3266"));
                ball.SetColor("_Air", accent.Alpha(name == "Mercury" ? .25f : .9f));
                ball.SetVector("_From", V(-1f, .32f, -.62f));
                ball.SetFloat("_Veil", 0f);
            }

            void Far(string name, string map, string day, string night, float veil, Vector3 from)
            {
                var m = Own(name, "Planet");
                m.SetTexture("_Map", Tex("Planets/" + map + ".png"));
                m.SetColor("_Day", Hex(day) * 1.2f);
                m.SetColor("_Night", Hex(night));
                m.SetColor("_Air", Color.white.Alpha(.12f));
                m.SetVector("_From", from);
                m.SetFloat("_Veil", veil);
            }
            Far("Day Moon", "moon", "#FFFFFF", "#8FB9DC", .55f, V(.9f, .5f, -.35f));
            Far("Io", "venus", "#FFE9A8", "#4A2C4C", .10f, V(.9f, .3f, -.5f));
            Far("Europa", "moon", "#FFF4E6", "#4A3A5C", .12f, V(.9f, .3f, -.5f));
            Far("Ganymede", "mercury", "#E9D9C9", "#4A3A5C", .15f, V(.9f, .3f, -.5f));
            Far("Titan", "venus", "#FFD79A", "#5A4260", .12f, V(.9f, .3f, -.5f));
            Far("Triton", "moon", "#FFE3DA", "#20306E", .06f, V(.9f, .3f, -.5f));

            void Rings(string name, string ink, string dark, float strength, float lines, float thin, float low, float soft)
            {
                var m = Own(name, "Rings");
                m.SetColor("_Ink", Hex(ink)); m.SetColor("_Dark", Hex(dark));
                m.SetFloat("_Strength", strength); m.SetFloat("_Lines", lines); m.SetFloat("_Thin", thin);
                m.SetVector("_Low", new Vector4(low, soft, 0, 0));
            }
            Rings("Saturn Rings", "#FFEBC0", "#B98D6E", .95f, 26f, 0f, -1000f, 1f);
            Rings("Uranus Rings", "#E6FFFC", "#8FD8DC", .6f, 20f, 1f, -1000f, 1f);
            Rings("Sky Rings", "#FFFFFF", "#9C6B74", 1f, 44f, 0f, -40f, 160f);
            Rings("Sky Thin Rings", "#FFFFFF", "#A6E3E6", .95f, 30f, 1f, -40f, 160f);

            var sun = Own("Big Sun", "Sun");
            sun.SetColor("_Core", Hex("#FFE27A") * 1.7f);
            sun.SetColor("_Edge", Hex("#FF6A1E") * 1.25f);
            sun.SetTexture("_Noise", Tex("World/noise.png"));
            Dust("Sun Glow", "UI/glow.png").SetColor("_BaseColor", new Color(1f, .52f, .20f, .62f));
            M("Sun Glow").renderQueue = (int)RenderQueue.Transparent - 80;
        }

        static void Clouds(string name, string high, string middle, string deep, Vector2 size, float speed, float swirl, Vector2 storm, float stormSize, float stormStrength, string stormInk)
        {
            var m = Own(name, "Clouds");
            m.SetColor("_High", Hex(high)); m.SetColor("_Middle", Hex(middle)); m.SetColor("_Deep", Hex(deep));
            m.SetTexture("_Noise", Tex("World/noise.png"));
            m.SetVector("_Flow", new Vector4(size.x, size.y, speed, swirl));
            m.SetVector("_Storm", new Vector4(storm.x, storm.y, stormSize, stormStrength));
            m.SetColor("_StormInk", Hex(stormInk));
        }

        // ------------------------------------------------------------------ light and air

        static Air Sky(string zenith, string middle, string horizon, string below, string sun, string light, string shadow, Vector2 sunTurn, Vector2 lightTurn, float size, float glow, float glowSize, float middleHeight, float stars, float bands, float fade, float most, float wind) => new Air
        {
            zenith = Hex(zenith), middle = Hex(middle), horizon = Hex(horizon), below = Hex(below), sun = Hex(sun), light = Hex(light), shadow = Hex(shadow), sunTurn = sunTurn, lightTurn = lightTurn,
            sunSize = size, sunGlow = glow, glowSize = glowSize, middleHeight = middleHeight, stars = stars, bands = bands, fade = fade, fadeMost = most, wind = wind, exposure = 1f
        };

        static void Atmosphere()
        {
            surroundings.airs = new[]
            {
                Sky("#05050C", "#0C0B18", "#241E30", "#17131F", "#FFF1CC", "#FFF0D8", "#C6BCEB", V(17f, 6.4f), V(108f, 30f), 2.1f, .42f, 46f, .25f, 1f, 0f, .0011f, .7f, 0f),
                Sky("#C9662A", "#F0A03C", "#FFE3A0", "#D98A3E", "#FFF2B8", "#FFE4AE", "#F0A58A", V(15f, 7f), V(112f, 42f), 0f, .40f, 5f, .30f, 0f, .30f, .0085f, 1f, .5f),
                Sky("#2A74CC", "#6DB6EE", "#EAF7F1", "#B7DDD2", "#FFF6D8", "#FFF7E2", "#C4DCF2", V(66f, 40f), V(116f, 42f), 1.6f, .28f, 26f, .34f, 0f, 0f, .0022f, .92f, .5f),
                Sky("#7A4238", "#CE8656", "#FAD6A6", "#B9693F", "#DCEEFF", "#FFE9CC", "#E3A7A6", V(20f, 5f), V(110f, 34f), 1.0f, .50f, 16f, .40f, .12f, 0f, .0027f, .95f, .35f),
                Sky("#34203F", "#B06A5C", "#FFDDB2", "#E8AE82", "#FFF0D0", "#FFF1DA", "#DDB0BE", V(21f, 6.5f), V(112f, 38f), .5f, .36f, 12f, .38f, .30f, .28f, .0019f, .95f, .8f),
                Sky("#2A2654", "#A97F72", "#FFEDBC", "#E2BA7C", "#FFF6D6", "#FFF5DC", "#D9BCCB", V(20f, 5f), V(110f, 38f), .45f, .34f, 12f, .42f, .55f, .16f, .0017f, .95f, .7f),
                Sky("#0D3B58", "#48B0C2", "#E2FAF1", "#93D8D8", "#F6FFFA", "#F6FFFB", "#B6DCE8", V(20f, 6f), V(112f, 38f), .3f, .28f, 14f, .40f, .40f, .10f, .0018f, .95f, .6f),
                Sky("#060B2E", "#2143B4", "#A2CDFF", "#3C62CC", "#EAF4FF", "#EEF4FF", "#B4C2F4", V(5f, 7f), V(112f, 38f), .22f, .30f, 16f, .36f, .85f, .20f, .0018f, .95f, 1f)
            };
            surroundings.mapAir = Sky("#0B091C", "#120E28", "#1C1538", "#0B091C", "#000000", "#FFF2DC", "#A79CDC", V(-75f, 10f), V(-68f, 14f), 0f, 0f, 10f, .5f, 1f, 0f, 0f, 0f, 0f);
            surroundings.finaleAir = Sky("#0B0920", "#1D1545", "#54327E", "#120D2C", "#000000", "#FFF6E6", "#C2B6F2", V(-60f, 20f), V(150f, 42f), 0f, 0f, 10f, .34f, 1f, 0f, .004f, .0f, 0f);
            surroundings.mapAir.starsAround = surroundings.finaleAir.starsAround = true;

            var lights = Group("Light").transform;
            var key = Group("Sun", lights).AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = Color.white;
            key.intensity = 1f; // the inks decide how bright things are, the light only decides where the shade falls
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 1f;
            key.shadowBias = .04f;
            key.shadowNormalBias = .25f;
            surroundings.sun = key;

            RenderSettings.sun = key;
            RenderSettings.skybox = M("Sky");
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#8A84B0");
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = false;

            string profilePath = Root + "Settings/JourneyVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }
            T Effect<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T known)) return known;
                var effect = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.None); // a poster keeps its inks
            var bloom = Effect<Bloom>();
            bloom.threshold.Override(1.02f);
            bloom.intensity.Override(.55f);
            bloom.scatter.Override(.62f);
            bloom.maxIterations.Override(5);
            var vignette = Effect<Vignette>();
            vignette.color.Override(Palette.Night);
            vignette.intensity.Override(.20f);
            vignette.smoothness.Override(.6f);
            var colour = Effect<ColorAdjustments>();
            colour.postExposure.Override(0f);
            colour.contrast.Override(4f);
            colour.saturation.Override(6f);
            // The rest of the picture settings must not depend on what the project uses elsewhere.
            Effect<MotionBlur>().intensity.Override(0f);
            Effect<FilmGrain>().intensity.Override(0f);
            Effect<ChromaticAberration>().intensity.Override(0f);
            Effect<LensDistortion>().intensity.Override(0f);
            Effect<DepthOfField>().mode.Override(DepthOfFieldMode.Off);
            Effect<WhiteBalance>().temperature.Override(0f);
            EditorUtility.SetDirty(profile);
            var volume = Group("Picture", lights).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ project settings

        /// <summary>Own pipeline asset, and the new scene is the one that gets built.</summary>
        static void ProjectLook()
        {
            string rendererPath = Root + "Settings/JourneyRenderer.asset", pipelinePath = Root + "Settings/JourneyPipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_SupportsHDR").boolValue = true;
            so.FindProperty("m_MSAA").intValue = 4;
            so.FindProperty("m_RenderScale").floatValue = 1f;
            so.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 0;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_SoftShadowQuality").intValue = 2;
            so.FindProperty("m_ShadowDistance").floatValue = 30f;
            so.FindProperty("m_ShadowCascadeCount").intValue = 1;
            so.FindProperty("m_RequireDepthTexture").boolValue = false;
            so.FindProperty("m_RequireOpaqueTexture").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            }
            QualitySettings.SetQualityLevel(level, true);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Eight Gravities";
            PlayerSettings.SplashScreen.show = false; // the loading page leads straight into the game
            if (AssetDatabase.IsValidFolder("Assets/WebGLTemplates/EightGravities")) PlayerSettings.WebGL.template = "PROJECT:EightGravities";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // opens on every host, also without its help
            PlayerSettings.runInBackground = true;
        }
    }
}
