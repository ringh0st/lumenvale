using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lumenvale
{
    /// <summary>
    /// The mood of the scene in one place: swamp dusk, warm golden sun, mist, and the glow (bloom).
    /// Change the numbers here to change how the whole game feels.
    /// </summary>
    public static class SceneLook
    {
        public static readonly Color Sky = new Color(0.04f, 0.10f, 0.11f);

        public static void ApplyEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 32f;
            RenderSettings.fogEndDistance = 80f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.46f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.30f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.16f, 0.14f);
        }

        public static void SetUpCamera(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Sky;
            camera.orthographic = false;
            camera.fieldOfView = 30f;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 200f;
            camera.allowHDR = true;

            // Bloom and the other screen effects only show when this is switched on.
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            if (data) data.renderPostProcessing = true;
        }

        public static void SetUpSun(Light sun)
        {
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.84f, 0.66f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            sun.transform.rotation = Quaternion.Euler(44f, -32f, 0f);
        }

        /// <summary>Adds the glow and colour effects. Made at runtime so there is no asset to lose.</summary>
        public static Volume CreatePostEffects(Transform parent)
        {
            var go = new GameObject("Post Effects");
            go.transform.SetParent(parent, false);

            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Lumenvale Look";

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.intensity.value = 1.1f;
            bloom.scatter.value = 0.72f;
            bloom.tint.value = new Color(1f, 0.93f, 0.82f);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;

            var colors = profile.Add<ColorAdjustments>(true);
            colors.postExposure.value = 0.1f;
            colors.contrast.value = 8f;
            colors.saturation.value = 12f;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.3f;
            vignette.smoothness.value = 0.55f;
            vignette.color.value = new Color(0.02f, 0.03f, 0.08f);

            volume.sharedProfile = profile;
            return volume;
        }
    }
}
