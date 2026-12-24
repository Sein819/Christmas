using MoreMountains.Feedbacks;
using MoreMountains.FeedbacksForThirdParty;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowVillage
{
    /// <summary>
    /// FEEL의 MMF_Player 모음. 플레이 중 Hierarchy의 "Juice" 아래에서 골라
    /// 인스펙터의 Play 버튼으로 미리 보고 수치를 바꿔볼 수 있다.
    /// </summary>
    public class Juice : MonoBehaviour
    {
        public MMF_Player ShakeGlobe { get; private set; }
        public MMF_Player BigGulp { get; private set; }
        public MMF_Player Memory { get; private set; }
        public MMF_Player Hurt { get; private set; }
        public MMF_Player BossHit { get; private set; }
        public MMF_Player Dash { get; private set; }

        public void Build()
        {
            // 분위기용 볼륨과 분리해서, 연출이 끝나도 분위기 값이 흐트러지지 않는다.
            var g = new GameObject("FeelVolume"); g.transform.SetParent(transform, false); g.SetActive(false);
            var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.profile = p;
            var b = p.Add<Bloom>(); b.intensity.Override(.75f); b.threshold.Override(.95f); b.scatter.Override(.72f); b.tint.Override(new Color(1f, .93f, .84f)); b.highQualityFiltering.Override(true);
            p.Add<ChromaticAberration>().intensity.Override(0f);
            p.Add<LensDistortion>().intensity.Override(0f);
            var vig = p.Add<Vignette>(); vig.intensity.Override(.27f); vig.smoothness.Override(.45f); vig.color.Override(Palette.Ink);
            g.AddComponent<MMBloomShaker_URP>(); g.AddComponent<MMChromaticAberrationShaker_URP>();
            g.AddComponent<MMLensDistortionShaker_URP>(); g.AddComponent<MMVignetteShaker_URP>();
            g.SetActive(true);

            ShakeGlobe = Player("ShakeGlobe"); Lens(ShakeGlobe, .9f, -.42f); Chroma(ShakeGlobe, .7f, .8f); Bloom(ShakeGlobe, .6f, 1.2f);
            BigGulp = Player("BigGulp"); Lens(BigGulp, .35f, .22f); Freeze(BigGulp, .035f);
            Memory = Player("Memory"); Freeze(Memory, .07f); Bloom(Memory, 1.3f, 5f); Chroma(Memory, .6f, .5f); Lens(Memory, .8f, .25f);
            Hurt = Player("Hurt"); Freeze(Hurt, .06f); Chroma(Hurt, .5f, 1f); Vig(Hurt, .7f, .5f, Palette.Red);
            BossHit = Player("BossHit"); Freeze(BossHit, .11f); Bloom(BossHit, .5f, 4f); Lens(BossHit, .6f, -.5f); Chroma(BossHit, .5f, 1f);
            Dash = Player("Dash"); Lens(Dash, .45f, -.2f); Chroma(Dash, .35f, .35f);
        }

        MMF_Player Player(string n)
        {
            var g = new GameObject(n); g.transform.SetParent(transform, false); g.SetActive(false);
            var p = g.AddComponent<MMF_Player>(); p.InitializationMode = MMFeedbacks.InitializationModes.Script;
            g.SetActive(true);
            return p;
        }
        static T Add<T>(MMF_Player p) where T : MMF_Feedback => (T)p.AddFeedback(typeof(T));
        static void Lens(MMF_Player p, float t, float v) { var f = Add<MMF_LensDistortion_URP>(p); f.Duration = t; f.RemapIntensityOne = v; }
        static void Chroma(MMF_Player p, float t, float v) { var f = Add<MMF_ChromaticAberration_URP>(p); f.Duration = t; f.RemapIntensityOne = v; }
        static void Bloom(MMF_Player p, float t, float v) { var f = Add<MMF_Bloom_URP>(p); f.ShakeDuration = t; f.RelativeValues = true; f.RemapIntensityOne = v; }
        static void Vig(MMF_Player p, float t, float v, Color c) { var f = Add<MMF_Vignette_URP>(p); f.Duration = t; f.RelativeIntensity = true; f.RemapIntensityOne = v - .27f; f.InterpolateColor = true; f.TargetColor = c; }
        static void Freeze(MMF_Player p, float t) => Add<MMF_FreezeFrame>(p).FreezeFrameDuration = t;

        void Start() { foreach (var p in GetComponentsInChildren<MMF_Player>()) p.Initialization(); }
    }
}
