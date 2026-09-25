using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DartGame
{
    /// <summary>
    /// Global URP post-processing: ACES tone mapping, bloom for the lamps and neon, a gentle film look and a
    /// physically based depth of field that focuses on what the player looks at.
    /// </summary>
    public class PostFx : MonoBehaviour
    {
        Volume m_Volume;
        DepthOfField m_Dof;
        ColorAdjustments m_Color;
        float m_Focus = 2.4f;
        float m_TargetFocus = 2.4f;

        public void Build()
        {
            m_Volume = gameObject.AddComponent<Volume>();
            m_Volume.isGlobal = true;
            m_Volume.priority = 50f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Dart PostFx";

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);

            m_Color = profile.Add<ColorAdjustments>(true);
            m_Color.postExposure.Override(0.45f);
            m_Color.contrast.Override(10f);
            m_Color.saturation.Override(6f);

            var white = profile.Add<WhiteBalance>(true);
            white.temperature.Override(4f);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);

            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.1f);
            grain.response.Override(0.85f);

            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.035f);

            m_Dof = profile.Add<DepthOfField>(true);
            m_Dof.mode.Override(DepthOfFieldMode.Bokeh);
            m_Dof.focusDistance.Override(m_Focus);
            m_Dof.aperture.Override(8f);
            m_Dof.focalLength.Override(50f);
            m_Dof.bladeCount.Override(6);

            m_Volume.sharedProfile = profile;
        }

        public void SetDepthOfField(bool on)
        {
            if (m_Dof != null) m_Dof.active = on;
        }

        /// <summary>Focus distance in metres and aperture (f-number); focus is blended smoothly.</summary>
        public void SetFocus(float distance, float aperture = 8f)
        {
            m_TargetFocus = Mathf.Max(0.1f, distance);
            if (m_Dof != null) m_Dof.aperture.Override(Mathf.Clamp(aperture, 1f, 32f));
        }

        public void SetExposure(float ev)
        {
            if (m_Color != null) m_Color.postExposure.Override(ev);
        }

        void Update()
        {
            if (m_Dof == null) return;
            m_Focus = Mathf.Lerp(m_Focus, m_TargetFocus, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            m_Dof.focusDistance.Override(m_Focus);
        }
    }
}
