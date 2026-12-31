using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EightGravities
{
    /// <summary>
    /// Keeps the picture fluent on slow devices. When most frames take too long, the 3D picture gets a little coarser, in two steps.
    /// The interface stays sharp.
    /// </summary>
    public sealed class Smoothness : MonoBehaviour
    {
        const int Window = 40, Patience = 3;
        const float TooSlow = 1f / 45f;
        static readonly float[] Scales = { 1f, 0.85f, 0.7f };

        readonly float[] frames = new float[Window];
        UniversalRenderPipelineAsset pipeline;
        float scale, waitUntil;
        int edges, filled, slowWindows;

        /// <summary>0 for the full picture.</summary>
        public int Step { get; private set; }

        void Start()
        {
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            enabled = pipeline != null && !Application.isEditor;
            if (pipeline == null) return;
            scale = pipeline.renderScale;
            edges = pipeline.msaaSampleCount;
            waitUntil = Time.unscaledTime + 2f;
        }

        void Update() => Measure(Time.unscaledDeltaTime);

        internal void Measure(float frame)
        {
            // Loading, a hidden tab or a single hiccup say nothing about the device.
            if (Time.unscaledTime < waitUntil || frame > 0.25f) { filled = 0; return; }
            frames[filled++] = frame;
            if (filled < Window) return;
            filled = 0;
            System.Array.Sort(frames);
            slowWindows = frames[Window / 2] > TooSlow ? slowWindows + 1 : 0;
            if (slowWindows < Patience || Step + 1 >= Scales.Length) return;
            slowWindows = 0;
            waitUntil = Time.unscaledTime + 1f;
            Step++;
            pipeline.renderScale = scale * Scales[Step];
            if (Step == 2) pipeline.msaaSampleCount = Mathf.Min(edges, 2);
        }

        void OnDestroy()
        {
            if (pipeline == null || Step == 0) return;
            pipeline.renderScale = scale; // the asset must not keep a value from play mode
            pipeline.msaaSampleCount = edges;
        }
    }
}
