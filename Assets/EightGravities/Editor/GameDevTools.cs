// Editor-only test helpers for driving a game from the Unity CLI (`unity command script eval`).
// Copy to Assets/<Game>/Editor/GameDevTools.cs and rename the namespace. No dependency on the game's own code:
// composite blocks are recognised by component type NAME ("UIComposite", "MathRow"), so add/rename those as needed.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace EightGravities.EditorTools
{
    public static class GameDevTools
    {
        // ------------------------------------------------------------------ game view + play mode

        /// <summary>Selects (adding if needed) a fixed Game view resolution. Screen.width can lag a few frames behind:
        /// poll until it matches before measuring anything.</summary>
        public static bool SetGameViewSize(int width, int height)
        {
            try
            {
                var asm = typeof(UnityEditor.Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = singleton.GetProperty("instance").GetValue(null);
                var groupType = (GameViewSizeGroupType)sizesType.GetProperty("currentGroupType").GetValue(sizes);
                var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { (int)groupType });
                var gType = group.GetType();
                int index = -1;
                int total = (int)gType.GetMethod("GetTotalCount").Invoke(group, null);
                var getSize = gType.GetMethod("GetGameViewSize");
                for (int i = 0; i < total; i++)
                {
                    var s = getSize.Invoke(group, new object[] { i });
                    var st = s.GetType();
                    if ((int)st.GetProperty("width").GetValue(s) == width && (int)st.GetProperty("height").GetValue(s) == height &&
                        st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { index = i; break; }
                }
                if (index < 0)
                {
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var sizeEnum = asm.GetType("UnityEditor.GameViewSizeType");
                    var ctor = sizeType.GetConstructor(new[] { sizeEnum, typeof(int), typeof(int), typeof(string) });
                    var newSize = ctor.Invoke(new object[] { Enum.Parse(sizeEnum, "FixedResolution"), width, height, "QA " + width + "x" + height });
                    gType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    index = (int)gType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
                }
                var gameViewType = asm.GetType("UnityEditor.GameView");
                if (Resources.FindObjectsOfTypeAll(gameViewType).Length == 0) EditorWindow.GetWindow(gameViewType);
                foreach (var w in Resources.FindObjectsOfTypeAll(gameViewType))
                {
                    var prop = gameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (prop != null) prop.SetValue(w, index);
                    else gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        ?.Invoke(w, new object[] { index, null });
                    ((EditorWindow)w).Repaint();
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[QA] Could not set Game view size: " + e.Message);
                return false;
            }
        }

        /// <summary>Faster play-mode entry for tests (no domain reload, so statics survive and the CLI stays connected).
        /// Turn it off again when done.</summary>
        public static void FastPlayMode(bool on)
        {
            EditorSettings.enterPlayModeOptionsEnabled = on;
            EditorSettings.enterPlayModeOptions = on ? EnterPlayModeOptions.DisableDomainReload : EnterPlayModeOptions.None;
        }

        /// <summary>Pauses play mode and steps frames until `seconds` of game time have passed. Works while the Editor
        /// window is in the background (where normal play mode can freeze).</summary>
        public static int Advance(float seconds, float frameDt = 1f / 30f)
        {
            if (!EditorApplication.isPlaying) return 0;
            Time.captureDeltaTime = frameDt;
            EditorApplication.isPaused = true;
            float start = Time.unscaledTime;
            int steps = 0;
            double guard = EditorApplication.timeSinceStartup + 120.0;
            while (Time.unscaledTime - start < seconds && EditorApplication.timeSinceStartup < guard) { EditorApplication.Step(); steps++; }
            return steps;
        }

        static bool pumping;
        static double pumpFrom;
        static float pumpPace = 1f, pumpGame;

        /// <summary>Drives play mode frame by frame from the Editor's own loop. Needed while the screen of the PC is locked: then
        /// the Editor never redraws, and play mode stands still at its first frame.</summary>
        public static void Pump(bool on, float pace = 3f)
        {
            EditorApplication.update -= PumpStep;
            pumping = on;
            // The input system ignores every device while the Editor is paused, and stepping keeps it paused.
            var manager = typeof(UnityEngine.InputSystem.InputSystem).GetField("s_Manager", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null);
            manager?.GetType().GetProperty("runPlayerUpdatesInEditMode", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(manager, on);
            pumpPace = pace;
            pumpFrom = EditorApplication.timeSinceStartup;
            pumpGame = Time.unscaledTime;
            DG.Tweening.DOTween.unscaledTimeScale = on ? pace : 1f; // tweens on real time have to keep up
            if (on) EditorApplication.update += PumpStep;
            else { Time.captureDeltaTime = 0f; if (EditorApplication.isPlaying) EditorApplication.isPaused = false; }
        }

        static void PumpStep()
        {
            if (!pumping || !EditorApplication.isPlaying) return;
            Time.captureDeltaTime = 1f / 30f;
            // Several frames for each turn of the Editor loop, which is slow in the background.
            double until = EditorApplication.timeSinceStartup + .15;
            while (EditorApplication.isPlaying && EditorApplication.timeSinceStartup < until && Time.unscaledTime - pumpGame < (EditorApplication.timeSinceStartup - pumpFrom) * pumpPace) EditorApplication.Step();
        }

        /// <summary>Like Advance, but waits real time after each step too, so tweens on real time (DOTween SetUpdate(true)
        /// measures realtimeSinceStartup) keep pace with game time. Use it for screenshots while the Editor is unfocused.</summary>
        public static int AdvanceReal(float seconds, float frameDt = 1f / 30f)
        {
            if (!EditorApplication.isPlaying) return 0;
            Time.captureDeltaTime = frameDt;
            EditorApplication.isPaused = true;
            float start = Time.unscaledTime;
            int steps = 0;
            double guard = EditorApplication.timeSinceStartup + 180.0;
            while (Time.unscaledTime - start < seconds && EditorApplication.timeSinceStartup < guard)
            {
                float before = Time.unscaledTime;
                EditorApplication.Step();
                steps++;
                int ms = Mathf.Clamp(Mathf.RoundToInt((Time.unscaledTime - before) * 1000f), 1, 50);
                System.Threading.Thread.Sleep(ms);
            }
            return steps;
        }

        // ------------------------------------------------------------------ overlap check

        /// <summary>Layers that are decoration, not content: skipped as blocks but searched inside. Tune per game.</summary>
        public static readonly HashSet<string> Decor = new HashSet<string>
        {
            "Shadow", "Lip", "Glow", "Outline", "Shine", "Face", "Zone", "Dim", "Tint", "Grain", "Blur", "Rays", "Wisps",
            "Flash", "Highlight", "Handle area", "DragLayer", "Scrim", "Fx", "FxText", "Ring", "RingBg", "Wisp", "probe", "Band", "Strike",
        };
        /// <summary>Objects whose insides are not compared (canvases for fx/fader/background, painted characters...).</summary>
        public static readonly HashSet<string> NoRecurse = new HashSet<string> { "Portrait", "Backdrop", "FxCanvas", "TopCanvas", "BackCanvas", "Body" };
        /// <summary>Component type names that mark a multi-part object as ONE block.</summary>
        public static readonly HashSet<string> CompositeTypes = new HashSet<string> { "UIComposite", "MathRow" };
        /// <summary>Blocks allowed past the screen edge (full-bleed strips).</summary>
        public static readonly HashSet<string> MayLeaveScreen = new HashSet<string> { "Safe", "Station", "Summary", "Table", "Cloth", "Frame" };

        /// <summary>Every pair of visible sibling UI blocks that overlap (text measured by glyph bounds), text sticking out of
        /// its rounded (sliced) panel, and blocks leaving the screen.</summary>
        public static string OverlapReport(float minArea = 30f)
        {
            var sb = new StringBuilder();
            int count = 0;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || NoRecurse.Contains(c.name)) continue;
                Check(c.transform, 0, sb, ref count, minArea);
            }
            return $"{Screen.width}x{Screen.height}: {count} issue(s)\n" + sb;
        }

        /// <summary>The same check for a canvas whose layers lie on top of each other: every block of every layer against every
        /// other block, then the inside of each block. If a full-screen page is open, only that page counts.</summary>
        public static string LayerReport(Transform canvas, string[] pages, string[] nested)
        {
            var sb = new StringBuilder();
            int count = 0;
            var blocks = new List<Transform>();
            Transform page = null;
            foreach (Transform layer in canvas) if (Visible(layer) && Array.IndexOf(pages, layer.name) >= 0) page = layer;
            void Take(Transform layer)
            {
                foreach (Transform k in layer)
                {
                    if (!Visible(k) || Decor.Contains(k.name) || k.name == "Shade") continue;
                    if (Array.IndexOf(nested, k.name) >= 0) Take(k); else blocks.Add(k);
                }
            }
            if (page != null) Take(page);
            else foreach (Transform layer in canvas) if (Visible(layer) && Array.IndexOf(pages, layer.name) < 0 && layer.name != "Shutter") Take(layer);
            for (int i = 0; i < blocks.Count; i++)
            {
                var a = Extent(blocks[i]);
                if (a.xMin < -2 || a.yMin < -2 || a.xMax > Screen.width + 2 || a.yMax > Screen.height + 2) { count++; sb.AppendLine($"OFFSCREEN {PathOf(blocks[i])}  {a}"); }
                for (int j = i + 1; j < blocks.Count; j++)
                {
                    var b = Extent(blocks[j]);
                    float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (w > 0f && h > 0f) { count++; sb.AppendLine($"OVERLAP {PathOf(blocks[i])}  x  {PathOf(blocks[j])}  ({w:0}x{h:0})"); }
                }
                Check(blocks[i], 1, sb, ref count, 30f);
            }
            return $"{blocks.Count} blocks, {count} issue(s)\n" + sb;
        }

        static readonly HashSet<string> SoftLayers = new HashSet<string>
        {
            "Shadow", "Glow", "Dim", "Tint", "Grain", "Blur", "Rays", "Wisps", "Wisp", "Scrim", "Flash", "probe", "Fx", "FxText",
        };

        /// <summary>Visible pieces from ANY canvas covering a corner object (e.g. the "EdovuLogo" card), which the sibling
        /// check cannot see because the card lives on its own canvas. Full-screen backgrounds and soft layers are ignored.</summary>
        public static string LogoReport(string objectName = "EdovuLogo", float lipBelow = 8f)
        {
            RectTransform logo = null;
            foreach (var rt in UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rt.name == objectName && rt.gameObject.activeInHierarchy) { logo = rt; break; }
            if (logo == null) return "no logo";
            var lr = WorldRect(logo);
            lr.yMin -= lipBelow * logo.lossyScale.y;
            var sb = new StringBuilder();
            int n = 0;
            float screenArea = (float)Screen.width * Screen.height;
            foreach (var g in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None))
            {
                var t = g.transform;
                if (!g.isActiveAndEnabled || t.IsChildOf(logo) || SoftLayers.Contains(t.name) || g.color.a < 0.05f) continue;
                var root = g.canvas != null ? g.canvas.rootCanvas : null;
                if (root == null || root.name == "BackCanvas" || root.name == "FxCanvas" || root.name == "TopCanvas") continue;
                float a = 1f;
                foreach (var cg in t.GetComponentsInParent<CanvasGroup>()) a *= cg.alpha;
                if (a < 0.05f) continue;
                if (g is TMPro.TMP_Text tx && string.IsNullOrWhiteSpace(tx.text)) continue;
                var r = WorldRect(t);
                if (r.width * r.height > 0.4f * screenArea) continue;
                float w = Mathf.Min(r.xMax, lr.xMax) - Mathf.Max(r.xMin, lr.xMin);
                float h = Mathf.Min(r.yMax, lr.yMax) - Mathf.Max(r.yMin, lr.yMin);
                if (w > 1f && h > 1f) { n++; sb.AppendLine($"  {root.name}: {PathOf(t)} ({w:0}x{h:0})"); }
            }
            return $"{Screen.width}x{Screen.height}: {n} piece(s) on the logo\n" + sb;
        }

        static bool IsComposite(Transform t)
        {
            foreach (var m in t.GetComponents<MonoBehaviour>()) if (m != null && CompositeTypes.Contains(m.GetType().Name)) return true;
            return false;
        }

        static bool Visible(Transform t)
        {
            if (!t.gameObject.activeInHierarchy) return false;
            float a = 1f;
            foreach (var g in t.GetComponentsInParent<CanvasGroup>()) a *= g.alpha;
            if (a < 0.05f) return false;
            var gr = t.GetComponent<UnityEngine.UI.Graphic>();
            if (gr != null && t.childCount == 0 && gr.color.a < 0.05f) return false;
            if (gr is TMPro.TMP_Text tx && string.IsNullOrWhiteSpace(tx.text) && t.childCount == 0) return false;
            var rt = t as RectTransform;
            if (rt == null || rt.rect.width <= 1f || rt.rect.height <= 1f || t.lossyScale.x <= 0.05f) return false;
            if (gr == null && t.childCount > 0)
            {
                foreach (Transform k in t) if (Visible(k)) return true;
                return false;
            }
            return true;
        }

        static Rect WorldRect(Transform t)
        {
            var tmp = t.GetComponent<TMPro.TMP_Text>();
            if (tmp != null && !string.IsNullOrEmpty(tmp.text))
            {
                tmp.ForceMeshUpdate();
                var b = tmp.textBounds;
                if (b.size.x > 0.5f)
                {
                    var p0 = t.TransformPoint(b.min);
                    var p1 = t.TransformPoint(b.max);
                    return Rect.MinMaxRect(Mathf.Min(p0.x, p1.x), Mathf.Min(p0.y, p1.y), Mathf.Max(p0.x, p1.x), Mathf.Max(p0.y, p1.y));
                }
            }
            var c = new Vector3[4];
            ((RectTransform)t).GetWorldCorners(c);
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[1].x, c[2].x, c[3].x), Mathf.Min(c[0].y, c[1].y, c[2].y, c[3].y),
                                   Mathf.Max(c[0].x, c[1].x, c[2].x, c[3].x), Mathf.Max(c[0].y, c[1].y, c[2].y, c[3].y));
        }

        static Rect Extent(Transform t)
        {
            if (t.GetComponent<UnityEngine.UI.Graphic>() != null || t.childCount == 0) return WorldRect(t);
            bool any = false;
            Rect r = default;
            foreach (Transform k in t)
            {
                if (!Visible(k) || (Decor.Contains(k.name) && k.name != "Face")) continue;
                var e = Extent(k);
                r = any ? Rect.MinMaxRect(Mathf.Min(r.xMin, e.xMin), Mathf.Min(r.yMin, e.yMin), Mathf.Max(r.xMax, e.xMax), Mathf.Max(r.yMax, e.yMax)) : e;
                any = true;
            }
            return any ? r : WorldRect(t);
        }

        static string PathOf(Transform t)
        {
            string p = t.name;
            for (var x = t.parent; x != null && x.parent != null; x = x.parent) p = x.name + "/" + p;
            return p;
        }

        static void Check(Transform t, int depth, StringBuilder sb, ref int count, float minArea)
        {
            if (depth > 10) return;
            var kids = new List<Transform>();
            foreach (Transform k in t) if (Visible(k)) kids.Add(k);
            var blocks = kids.FindAll(k => !Decor.Contains(k.name));
            var panel = t.GetComponent<UnityEngine.UI.Image>();
            if (panel != null && panel.type == UnityEngine.UI.Image.Type.Sliced && panel.color.a > 0.05f)
            {
                var pr = WorldRect(t);
                foreach (var b in blocks)
                {
                    if (b.name == "Tail") continue;
                    var e = Extent(b);
                    if (e.xMin < pr.xMin - 2 || e.xMax > pr.xMax + 2 || e.yMin < pr.yMin - 2 || e.yMax > pr.yMax + 2)
                    {
                        count++;
                        sb.AppendLine($"OUTSIDE {PathOf(b)}  sticks out of {t.name} ({Mathf.Max(pr.xMin - e.xMin, e.xMax - pr.xMax, pr.yMin - e.yMin, e.yMax - pr.yMax):0}px)");
                    }
                }
            }
            for (int i = 0; i < blocks.Count; i++)
            {
                var ri = Extent(blocks[i]);
                for (int j = i + 1; j < blocks.Count; j++)
                {
                    var rj = Extent(blocks[j]);
                    float w = Mathf.Min(ri.xMax, rj.xMax) - Mathf.Max(ri.xMin, rj.xMin);
                    float h = Mathf.Min(ri.yMax, rj.yMax) - Mathf.Max(ri.yMin, rj.yMin);
                    if (w > 3f && h > 3f && w * h > minArea)
                    {
                        count++;
                        sb.AppendLine($"OVERLAP {PathOf(blocks[i])}  x  {PathOf(blocks[j])}  ({w:0}x{h:0})");
                    }
                }
                if ((ri.xMin < -2 || ri.yMin < -2 || ri.xMax > Screen.width + 2 || ri.yMax > Screen.height + 2) && !MayLeaveScreen.Contains(blocks[i].name))
                {
                    count++;
                    sb.AppendLine($"OFFSCREEN {PathOf(blocks[i])}  {ri}");
                }
            }
            foreach (var k in kids)
            {
                if (NoRecurse.Contains(k.name) || IsComposite(k)) continue;
                Check(k, depth + 1, sb, ref count, minArea);
            }
        }
    }
}
