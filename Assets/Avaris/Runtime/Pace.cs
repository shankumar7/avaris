using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Avaris
{
    /// <summary>
    /// Draws at a lower resolution, in small steps, when a level stays well below its frame rate. A step that brings
    /// nothing is taken back, as then something other than drawing is slow. Choosing another quality starts afresh.
    /// </summary>
    public sealed class Pace : MonoBehaviour
    {
        const float Window = 3f, Step = 0.1f, Smallest = 0.6f;

        /// <summary>Set while a level is being played. Loading and menus say nothing about its speed.</summary>
        public bool Playing;

        UniversalRenderPipelineAsset asset;
        float original, before, time;
        int frames, slowWindows;
        bool settled;

        void Update()
        {
            var current = UniversalRenderPipeline.asset;
            if (current != asset) Take(current);
            if (!Playing || asset == null || settled)
            {
                time = frames = slowWindows = 0;
                return;
            }
            time += Time.unscaledDeltaTime;
            frames++;
            if (time < Window) return;
            Judge(frames / time);
            time = frames = 0;
        }

        void Judge(float rate)
        {
            if (rate >= Application.targetFrameRate * 0.75f)
            {
                slowWindows = 0;
                before = 0f;
                return;
            }
            if (++slowWindows < 2) return; // One hitch is not a slow phone.
            slowWindows = 0;
            if (before > 0f && rate < before * 1.05f)
            {
                asset.renderScale = Mathf.Min(original, asset.renderScale + Step);
                settled = true;
            }
            else if (asset.renderScale - Step < Smallest - 0.01f) settled = true;
            else
            {
                before = rate;
                asset.renderScale -= Step;
            }
            Debug.Log($"Pace: {rate:0} frames per second, now drawing at {asset.renderScale:0.00}");
        }

        void Take(UniversalRenderPipelineAsset next)
        {
            if (asset != null) asset.renderScale = original;
            asset = next;
            original = next != null ? next.renderScale : 1f;
            before = 0f;
            settled = false;
        }

        // In the editor the change would otherwise stay in the project's file.
        void OnDestroy() => Take(null);
    }
}
