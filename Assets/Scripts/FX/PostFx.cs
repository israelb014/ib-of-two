using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IBOfTwo
{
    /// Global post-processing: grade per mission (desaturated, contrasty, the original's look), bloom, vignette,
    /// plus overkill / slow-motion / downed overlays. Mobile keeps only the cheap parts.
    public class PostFx : MonoBehaviour
    {
        public static PostFx I;
        Volume vol;
        Bloom bloom; ColorAdjustments color; Vignette vignette; Tonemapping tone; WhiteBalance wb; ChromaticAberration ca; LiftGammaGain lgg; FilmGrain grain;
        float baseSat, baseContrast, baseExposure, baseVig;
        Color baseFilter = Color.white;

        public static void Ensure()
        {
            if (I != null) return;
            var go = new GameObject("PostFx"); DontDestroyOnLoad(go);
            I = go.AddComponent<PostFx>();
            I.Build();
        }

        void Build()
        {
            vol = gameObject.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.profile = p;
            tone = p.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
            bloom = p.Add<Bloom>(true); bloom.intensity.Override(0.55f); bloom.threshold.Override(1.05f); bloom.scatter.Override(0.65f);
            color = p.Add<ColorAdjustments>(true);
            vignette = p.Add<Vignette>(true); vignette.intensity.Override(0.28f); vignette.smoothness.Override(0.45f);
            wb = p.Add<WhiteBalance>(true);
            ca = p.Add<ChromaticAberration>(true); ca.intensity.Override(0f);
            lgg = p.Add<LiftGammaGain>(true);
            grain = p.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Medium1); grain.intensity.Override(0.12f);
            Grade(-5, 18, -10, 0.15f, 0.28f, Color.white);
            ApplyQuality();
        }

        public void ApplyQuality()
        {
            bool high = QualitySettings.GetQualityLevel() >= 1;
            bloom.active = high; ca.active = high; grain.active = high; lgg.active = high;
        }

        /// saturation, contrast, temperature, exposure, vignette, colour filter
        public void Grade(float sat, float contrast, float temp, float exposure, float vig, Color filter, float tint = 0)
        {
            baseSat = sat; baseContrast = contrast; baseExposure = exposure; baseVig = vig; baseFilter = filter;
            color.saturation.Override(sat); color.contrast.Override(contrast); color.postExposure.Override(exposure); color.colorFilter.Override(filter);
            wb.temperature.Override(temp); wb.tint.Override(tint);
            vignette.intensity.Override(vig);
        }

        void Update()
        {
            var p = Soldier.Players[0];
            float sat = baseSat, vig = baseVig, caI = 0f, exp = baseExposure;
            Color vcol = Color.black;
            if (Aggro.OverkillActive) { sat += 25; caI = 0.35f; vcol = new Color(0.5f, 0.2f, 0f); vig += 0.12f; exp += 0.15f; }
            else if (App.SlowMo < 0.99f) { sat -= 25; caI = 0.25f; vig += 0.1f; }
            if (p != null && Mission.Current != null)
            {
                if (p.IsDowned) { sat -= 60; vig += 0.25f; vcol = new Color(0.35f, 0, 0); }
                else if (p.playerIndex >= 0 && Aggro.IsGhost(p.playerIndex)) { sat -= 18; vcol = new Color(0.05f, 0.12f, 0.2f); vig += 0.06f; }
                else if (p.playerIndex >= 0 && Aggro.IsPeak(p.playerIndex)) { vcol = new Color(0.3f, 0.02f, 0f); vig += 0.08f; }
            }
            float dt = Time.unscaledDeltaTime * 4f;
            color.saturation.Override(Mathf.Lerp(color.saturation.value, sat, dt));
            color.postExposure.Override(Mathf.Lerp(color.postExposure.value, exp, dt));
            vignette.intensity.Override(Mathf.Lerp(vignette.intensity.value, vig, dt));
            vignette.color.Override(Color.Lerp(vignette.color.value, vcol, dt));
            ca.intensity.Override(Mathf.Lerp(ca.intensity.value, caI, dt));
        }
    }
}
