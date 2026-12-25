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
        [Range(0, 1), Tooltip("0 = 잊힌 겨울, 1 = 되찾은 크리스마스")] public float Warmth;
        [Range(0, 1), Tooltip("보스전의 불길함")] public float Dread;
        public Volume volume; public Light sun; public Camera cam; public Material skyMaterial;
        public ParticleSystem snowfall, glitter, swirl;
        /// <summary>할머니의 방에서 아침 해를 더 세게.</summary>
        [System.NonSerialized] public float SunPower = 1f;
        Quaternion moon;
        public void Moonlight() { SunPower = 1f; sun.transform.rotation = moon; }

        float warm, dread, flash, storm, cold; bool title = true;
        ColorAdjustments color; WhiteBalance white; SplitToning split; DepthOfField dof; FilmGrain grain;
        Material sky; StageInfo stage; Transform player;

        public void Begin()
        {
            var p = volume.profile;
            p.TryGet(out color); p.TryGet(out white); p.TryGet(out split); p.TryGet(out dof); p.TryGet(out grain);
            moon = sun.transform.rotation; sky = new Material(skyMaterial); RenderSettings.skybox = sky;
        }
        public void SetStage(StageInfo s, Transform ball, bool isTitle)
        {
            stage = s; player = ball; title = isTitle; sun.color = s.sun;
            sky.SetColor("_Top", s.sky * .45f); sky.SetColor("_AuroraA", s.aurora); sky.SetColor("_AuroraB", s.ambient); sky.SetColor("_Glow", Palette.Orange);
            RenderSettings.fog = !isTitle; storm = 0; cold = 0; if (!isTitle) { warm = Warmth; dread = 0; }
            var em = glitter.emission; em.enabled = !isTitle;
        }
        /// <summary>기억을 찾은 순간의 번쩍임.</summary>
        public void Flash(float amount) => flash = Mathf.Max(flash, amount);
        /// <summary>크게 흔든 뒤 유리 속 물이 소용돌이친다.</summary>
        public void Storm() { storm = 1f; swirl.transform.position = Vector3.up * .5f; swirl.Emit(900); }
        public void Cold(bool on) => cold = Mathf.MoveTowards(cold, on ? 1f : 0f, Time.deltaTime * 2.5f);

        void LateUpdate()
        {
            if (stage == null || sky == null) return;
            float dt = Time.unscaledDeltaTime;
            warm = Mathf.MoveTowards(warm, Warmth, dt * .35f); dread = Mathf.MoveTowards(dread, Dread, dt * .8f); flash = Mathf.MoveTowards(flash, 0, dt * 2.2f); storm = Mathf.MoveTowards(storm, 0, dt * .16f);

            color.saturation.Override(Mathf.Lerp(-44, 16, warm) - dread * 10 - cold * 30); color.contrast.Override(Mathf.Lerp(4, 12, warm) + dread * 10);
            color.postExposure.Override(Mathf.Lerp(.12f, .32f, warm) + flash * 1.1f + storm * .12f - dread * .1f);
            color.colorFilter.Override(Color.Lerp(Color.Lerp(Color.white, new Color(1f, .8f, .78f), dread * .6f), new Color(.72f, .88f, 1f), cold * .7f));
            white.temperature.Override(Mathf.Lerp(-26, 14, warm) + dread * 10 - cold * 25); white.tint.Override(dread * 14);
            split.highlights.Override(Color.Lerp(new Color(.45f, .52f, .62f), new Color(.68f, .54f, .36f), warm));
            grain.intensity.Override(Mathf.Lerp(.3f, .1f, warm));

            float dist = player ? Vector3.Distance(cam.transform.position, player.position) : 20f;
            dof.active = !title; dof.gaussianStart.Override(dist + 18f); dof.gaussianEnd.Override(dist + 110f);

            var horizon = Color.Lerp(stage.sky * 1.15f, Color.Lerp(stage.sky, Palette.Orange, .22f) * 1.35f, warm);
            horizon = Color.Lerp(horizon, new Color(.32f, .1f, .14f), dread * .7f);
            sky.SetColor("_Horizon", horizon); sky.SetFloat("_Warm", Mathf.Clamp01(warm * (1 - dread * .8f) + storm * .5f));
            float thick = storm * .5f;
            RenderSettings.fogColor = Color.Lerp(horizon, stage.ambient, thick * .4f); RenderSettings.fogStartDistance = Mathf.Lerp(24, 46, warm) * (1 - thick * .7f); RenderSettings.fogEndDistance = Mathf.Lerp(190, 320, warm) * (1 - thick * .5f);
            var amb = Color.Lerp(stage.ambient, stage.ambient + new Color(.1f, .05f, 0), warm);
            RenderSettings.ambientSkyColor = amb; RenderSettings.ambientEquatorColor = amb * .72f; RenderSettings.ambientGroundColor = Color.Lerp(amb, Palette.Wood, .5f) * .55f;
            sun.intensity = Mathf.Lerp(.8f, 1.15f, warm) * SunPower;
            var em = snowfall.emission; em.rateOverTime = title ? 60f : 150f + storm * 500f;
            if (player && !title) glitter.transform.position = new Vector3(player.position.x, .06f, player.position.z);
        }
    }
}
