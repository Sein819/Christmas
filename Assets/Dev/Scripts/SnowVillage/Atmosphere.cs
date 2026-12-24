using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SnowVillage
{
    /// <summary>
    /// 이야기에 맞춰 화면의 온도를 바꾼다. 기억을 잃은 마을은 색이 바래 있고,
    /// 기억을 되찾을수록 채도, 온기, 창문 불빛, 오로라가 돌아온다.
    /// </summary>
    public class Atmosphere : MonoBehaviour
    {
        /// <summary>0 = 잊힌 겨울, 1 = 되찾은 크리스마스.</summary>
        public float Warmth;
        /// <summary>보스전의 불길함.</summary>
        public float Dread;
        public bool Miniature;

        float warm, dread, flash;
        ColorAdjustments color; WhiteBalance white; SplitToning split; DepthOfField dof; FilmGrain grain;
        Light sun; Camera cam; Material sky; StageInfo stage;
        ParticleSystem snowfall, glitter; Transform player;

        public void Build(Camera camera, Light moon)
        {
            cam = camera; sun = moon;
            var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.profile = p;
            p.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            color = p.Add<ColorAdjustments>(); white = p.Add<WhiteBalance>();
            split = p.Add<SplitToning>(); split.shadows.Override(new Color(.36f, .44f, .7f)); split.balance.Override(-15);
            dof = p.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianMaxRadius.Override(1.1f); dof.highQualitySampling.Override(true);
            grain = p.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1);

            sky = new Material(Resources.Load<Material>("SV_Sky"));
            RenderSettings.skybox = sky;
            cam.clearFlags = CameraClearFlags.Skybox;

            snowfall = Kit.Particles(transform, "Snowfall", Kit.Mat(Palette.Snow), .15f, 9f, 3.2f, 0f);
            snowfall.transform.SetPositionAndRotation(Vector3.up * 28, Quaternion.Euler(90, 0, 0));
            var sh = snowfall.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(100, 100, 1);
            var em = snowfall.emission; em.rateOverTime = 170;
            var noise = snowfall.noise; noise.enabled = true; noise.strength = .7f; noise.frequency = .15f;
            snowfall.Play();

            // 눈밭에서 반짝이는 결정
            glitter = Kit.Particles(transform, "Glitter", Kit.Glow(Palette.Cream, 3f), .07f, 1.4f, .05f, 0f);
            var gs = glitter.shape; gs.shapeType = ParticleSystemShapeType.Box; gs.scale = new Vector3(46, .1f, 46);
            var ge = glitter.emission; ge.rateOverTime = 130;
            var size = glitter.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.5f, 1), new Keyframe(1, 0)));
            glitter.Play();
        }

        public void SetStage(StageInfo s, Transform ball)
        {
            stage = s; player = ball; sun.color = s.sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fogMode = FogMode.Linear;
            sky.SetColor("_Top", s.sky * .45f); sky.SetColor("_AuroraA", s.aurora); sky.SetColor("_AuroraB", s.ambient);
            sky.SetColor("_Glow", Palette.Orange);
            warm = Warmth; dread = 0;
        }

        /// <summary>기억을 찾은 순간의 번쩍임.</summary>
        public void Flash(float amount) => flash = Mathf.Max(flash, amount);

        void LateUpdate()
        {
            if (stage == null) return;
            float dt = Time.unscaledDeltaTime;
            warm = Mathf.MoveTowards(warm, Warmth, dt * .35f); dread = Mathf.MoveTowards(dread, Dread, dt * .8f); flash = Mathf.MoveTowards(flash, 0, dt * 2.2f);

            color.saturation.Override(Mathf.Lerp(-48, 16, warm) - dread * 12); color.contrast.Override(Mathf.Lerp(4, 12, warm) + dread * 10);
            color.postExposure.Override(Mathf.Lerp(.1f, .35f, warm) + flash * 1.1f - dread * .12f);
            color.colorFilter.Override(Color.Lerp(Color.white, new Color(1f, .8f, .78f), dread * .6f));
            white.temperature.Override(Mathf.Lerp(-26, 14, warm) + dread * 10); white.tint.Override(dread * 14);
            split.highlights.Override(Color.Lerp(new Color(.45f, .52f, .62f), new Color(.68f, .54f, .36f), warm));
            grain.intensity.Override(Mathf.Lerp(.32f, .1f, warm));

            float dist = player ? Vector3.Distance(cam.transform.position, player.position) : 20f;
            dof.active = !Miniature;
            dof.gaussianStart.Override(dist + 16f); dof.gaussianEnd.Override(dist + 75f);

            var horizon = Color.Lerp(stage.sky * 1.15f, Color.Lerp(stage.sky, Palette.Orange, .22f) * 1.35f, warm);
            horizon = Color.Lerp(horizon, new Color(.32f, .1f, .14f), dread * .7f);
            sky.SetColor("_Horizon", horizon); sky.SetFloat("_Warm", warm * (1 - dread * .8f));
            RenderSettings.fogColor = horizon; RenderSettings.fogStartDistance = Mathf.Lerp(18, 42, warm); RenderSettings.fogEndDistance = Mathf.Lerp(150, 260, warm);
            var amb = Color.Lerp(stage.ambient, stage.ambient + new Color(.1f, .05f, 0), warm);
            RenderSettings.ambientSkyColor = amb; RenderSettings.ambientEquatorColor = amb * .72f;
            RenderSettings.ambientGroundColor = Color.Lerp(amb, Palette.Wood, .5f) * .55f;
            sun.intensity = Mathf.Lerp(.8f, 1.15f, warm);
            if (player) glitter.transform.position = new Vector3(player.position.x, .06f, player.position.z);
        }
    }
}
