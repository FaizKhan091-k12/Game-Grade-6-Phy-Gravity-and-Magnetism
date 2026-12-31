using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;

namespace EightGravities.EditorTools
{
    /// <summary>Import settings, materials and fonts.</summary>
    static class LookKit
    {
        public const string Root = "Assets/EightGravities/";
        const string Characters = " !\"#%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz|~°²·×÷–—‘’“”…−→";

        /// <summary>Words, bold words, wide headings and wide numbers.</summary>
        public static TMP_FontAsset Body, Bold, Head, Wide;

        // ------------------------------------------------------------------ import settings

        public static void ImportTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { Root + "Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                string before = EditorJsonUtility.ToJson(importer);
                if (path.Contains("/UI/") || path.Contains("/Icons/"))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = path.Contains("/Icons/");
                    importer.alphaIsTransparency = true;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.spriteBorder = file == "ui_round" || file == "ui_outline" ? Vector4.one * 24f : file == "ui_pill" ? Vector4.one * 47f : file == "ui_shadow" ? Vector4.one * 90f : Vector4.zero;
                }
                else
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = file != "noise";
                    importer.maxTextureSize = file == "noise" ? 512 : 1024;
                    importer.anisoLevel = file == "noise" || file == "pad" ? 6 : 2;
                    importer.textureCompression = file == "noise" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                    importer.wrapMode = file == "scale" || file == "pad" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                }
                if (EditorJsonUtility.ToJson(importer) != before) importer.SaveAndReimport();
            }
        }

        public static void ImportSounds()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                bool music = path.Contains("music");
                var settings = importer.defaultSampleSettings;
                var load = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (importer.forceToMono == !music && settings.loadType == load && Mathf.Approximately(settings.quality, .6f)) continue;
                importer.forceToMono = !music;
                settings.loadType = load;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .6f;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        public static Texture Tex(string file) => Need<Texture>("Art/" + file);
        public static Sprite Ui(string name) => Need<Sprite>("Art/UI/" + name + ".png");
        public static Sprite Icon(string name) => Need<Sprite>("Art/Icons/ic_" + name + ".png");
        public static AudioClip Clip(string name) => Need<AudioClip>("Audio/" + name + ".wav");
        public static Color Hex(string hex) => Palette.Hex(hex);

        static T Need<T>(string file) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Root + file);
            if (asset == null) throw new System.IO.FileNotFoundException(Root + file);
            return asset;
        }

        // ------------------------------------------------------------------ materials

        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        public static Material M(string name) => materials[name];

        /// <summary>A fresh material with one of the own shaders; the asset is kept, so that nothing loses its reference.</summary>
        public static Material Own(string name, string shader)
        {
            string path = Root + "Materials/" + name + ".mat";
            var kind = shader.Contains("/") ? Shader.Find(shader) : Shader.Find("Eight Gravities/" + shader);
            if (kind == null) throw new System.InvalidOperationException("No shader " + shader);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(kind) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else material.shader = kind;
            materials[name] = material;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Two inks: one in the sun, one in the shade.</summary>
        public static Material Poster(string name, string lit, string shade, float gloss = 0f, float rim = .3f, string map = null, bool bothSides = false)
        {
            var m = Own(name, "Poster");
            m.SetColor("_Lit", Hex(lit));
            m.SetColor("_Shade", Hex(shade));
            m.SetColor("_Rim", new Color(1f, 1f, 1f, rim));
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Mirror", 0f);
            m.SetColor("_Glow", Color.black);
            m.SetTexture("_Map", map != null ? Tex(map) : null);
            m.SetFloat("_Ground", 0f);
            m.DisableKeyword("_GROUND");
            m.SetFloat("_Cull", bothSides ? 0f : 2f);
            return m;
        }

        public static Material Soil(string name, string lit, string shade, string second, float mix, float size, float relief)
        {
            var m = Poster(name, lit, shade, 0f, .12f);
            m.SetFloat("_Ground", 1f);
            m.EnableKeyword("_GROUND");
            m.SetTexture("_Noise", Tex("World/noise.png"));
            Color ink = Hex(second); ink.a = mix;
            m.SetColor("_Second", ink);
            m.SetVector("_Grain", new Vector4(size, relief, 0f, 0f));
            return m;
        }

        public static Material Glowing(string name, string lit, string shade, Color glow)
        {
            var m = Poster(name, lit, shade);
            m.SetColor("_Glow", glow);
            return m;
        }

        public static Material Thread(string name, Color ink, float width, float dash = 0f, float share = .5f)
        {
            var m = Own(name, "Thread");
            m.SetColor("_Ink", ink);
            m.SetFloat("_Width", width);
            m.SetVector("_Dash", new Vector4(dash, share, 0f, 0f));
            m.SetFloat("_Until", 100000f);
            return m;
        }

        public static Material Dust(string name, string map)
        {
            var m = Own(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", Tex(map));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        // ------------------------------------------------------------------ fonts

        public static void Fonts()
        {
            Bold = Font("Figtree-Bold");
            Body = Font("Figtree-Medium");
            Head = Font("Unbounded-ExtraBold");
            Wide = Font("Unbounded-SemiBold");
            Body.fontWeightTable[7].regularTypeface = Bold;
            foreach (var font in new[] { Head, Wide, Body }) { font.fallbackFontAssetTable = new List<TMP_FontAsset> { Bold }; EditorUtility.SetDirty(font); }
        }

        static TMP_FontAsset Font(string file)
        {
            string path = Root + "Fonts/" + file + " SDF.asset";
            var known = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (known != null) return known;

            var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/" + file + ".ttf");
            var font = TMP_FontAsset.CreateFontAsset(source, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            font.name = file + " SDF";
            font.TryAddCharacters(Characters, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log($"{file}: no glyph for '{missing}', the fallback fills in");
            AssetDatabase.CreateAsset(font, path);
            font.material.name = file + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures.Where(a => a != null))
            {
                atlas.name = file + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, font);
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(font);
            return font;
        }
    }
}
