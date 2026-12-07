using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Watermelon
{
    // Lowers frame rate and render resolution on weak mobile devices so a low-end tablet stays responsive
    public static class LowEndDeviceProfile
    {
        private const int LOW_END_MEMORY_MB = 4000;
        private const int LOW_END_FRAME_RATE = 30;
        private const float LOW_END_RENDER_SCALE = 0.8f;

        public static bool IsLowEnd { get; private set; }

        public static void Apply()
        {
#if UNITY_WEBGL
            IsLowEnd = false;
            return;
#else
            IsLowEnd = Application.isMobilePlatform && SystemInfo.systemMemorySize < LOW_END_MEMORY_MB;

            if (!IsLowEnd)
            {
                return;
            }

            Application.targetFrameRate = LOW_END_FRAME_RATE;

#if !UNITY_EDITOR
            // Changing the pipeline asset inside the editor would modify the project asset itself
            UniversalRenderPipelineAsset pipelineAsset = UniversalRenderPipeline.asset;

            if (pipelineAsset != null)
            {
                pipelineAsset.renderScale = Mathf.Min(pipelineAsset.renderScale, LOW_END_RENDER_SCALE);
            }
#endif
#endif
        }
    }
}
