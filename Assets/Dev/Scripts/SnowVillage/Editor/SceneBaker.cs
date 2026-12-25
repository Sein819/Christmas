using System.Collections.Generic;
using System.IO;
using System.Linq;
using MoreMountains.Feedbacks;
using MoreMountains.FeedbacksForThirdParty;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SnowVillage.EditorTools.Kit;

namespace SnowVillage.EditorTools
{
    /// <summary>프리팹을 굽고, 씬에 창가와 스노우볼, 할머니의 방, 카메라, 화면을 모두 배치한다.</summary>
    public static partial class SceneBaker
    {
        public const string ScenePath = "Assets/Scenes/SnowVillage.unity"; const float R = 50f, Spacing = 150f, BaseY = -76f;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static System.Random rnd; static float Rand(float a = 0, float b = 1) => a + (float)rnd.NextDouble() * (b - a);
        static T Pick<T>(IList<T> l) => l[rnd.Next(l.Count)];

        public static void BakeAll()
        {
            Begin(); UiBaker.ImportSprites(); Materials(); VillageFactory.Build(); AssetDatabase.SaveAssets();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); MeshLibrary("SceneMeshes");
            var assets = Assets(); var game = new GameObject("Game").AddComponent<Game>(); game.assets = assets;
            Look(game); Player(game); Cameras(game); FeelRig(game); StoryRig(game);
            var shelf = Go("Shelf (창가)"); game.shelf = shelf.transform; Sill(shelf.transform); var shell = GlobeShell(); game.spacing = Spacing; game.stages = new StageMap[4];
            for (int i = 0; i < 3; i++) game.stages[i] = Stage(i, shelf.transform, shell);
            game.stages[3] = EmptyGlobe(shelf.transform, shell); MeshLibrary("RoomMeshes"); game.roomSource = Grandroom();
            game.hud = UiBaker.Build(null); game.gameObject.AddComponent<ClearView>().game = game;
            EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets();
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList(); list.Insert(0, new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray();
        }

        static GameAssets Assets()
        {
            const string p = Dev + "GameAssets.asset"; var a = AssetDatabase.LoadAssetAtPath<GameAssets>(p); if (!a) { a = ScriptableObject.CreateInstance<GameAssets>(); AssetDatabase.CreateAsset(a, p); }
            a.candies = VillageFactory.Candies; a.gifts = VillageFactory.Gifts; a.imp = VillageFactory.P["FrostImp"]; a.projectile = VillageFactory.P["Projectile"]; a.puddle = VillageFactory.P["FirePuddle"]; a.snowman = VillageFactory.P["Snowman"]; a.iceShell = VillageFactory.P["IceShell"];
            a.texts = AssetDatabase.LoadAssetAtPath<TextAsset>(Dev + "Localization/Texts.csv"); a.clips = AssetDatabase.FindAssets("t:AudioClip", new[] { Dev + "Audio" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray(); EditorUtility.SetDirty(a); return a;
        }

        // ---------- 빛과 하늘 ----------
        static T Keep<T>(string path, System.Func<T> make) where T : Object { AssetDatabase.DeleteAsset(path); var o = make(); AssetDatabase.CreateAsset(o, path); return o; }
        static void Look(Game g)
        {
            var root = Go("Atmosphere"); var air = root.AddComponent<Atmosphere>(); g.air = air;
            var sun = Go("Moon", root.transform).AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.intensity = 1.05f; sun.color = C("#FFE3BE"); sun.transform.rotation = Quaternion.Euler(42, -38, 0); air.sun = sun; RenderSettings.sun = sun;
            var v = Go("Mood Volume", root.transform).AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; air.volume = v; Folder(Dev + "Settings"); var p = Profile("Mood"); v.sharedProfile = p;
            Comp<Tonemapping>(p).mode.Override(TonemappingMode.ACES); Comp<ColorAdjustments>(p).saturation.Override(10); Comp<WhiteBalance>(p).temperature.Override(5); var sp = Comp<SplitToning>(p); sp.shadows.Override(new Color(.36f, .44f, .7f)); sp.highlights.Override(new Color(.68f, .54f, .36f)); sp.balance.Override(-15); var d = Comp<DepthOfField>(p); d.mode.Override(DepthOfFieldMode.Gaussian); d.gaussianStart.Override(400); d.gaussianEnd.Override(600); d.gaussianMaxRadius.Override(1f); var gr = Comp<FilmGrain>(p); gr.type.Override(FilmGrainLookup.Thin1); gr.intensity.Override(.12f);
            air.skyMaterial = AssetDatabase.LoadAssetAtPath<Material>(Dev + "Materials/Resources/SV_Sky.mat"); RenderSettings.skybox = air.skyMaterial;
            air.snowfall = Particles(root.transform, "Snowfall", PSnow, .17f, 10f, 3f, 0f, 4000); Shape(air.snowfall, ParticleSystemShapeType.Box, 1, V(92, 92, 1), V(90, 0, 0)); air.snowfall.transform.localPosition = V(0, 30, 0); var m = air.snowfall.main; m.playOnAwake = true; var no = air.snowfall.noise; no.enabled = true; no.strength = .8f; no.frequency = .14f; var em = air.snowfall.emission; em.rateOverTime = 150;
            air.glitter = Particles(root.transform, "Glitter", PGold, .07f, 1.4f, .05f, 0f, 400); Shape(air.glitter, ParticleSystemShapeType.Box, 1, V(46, .1f, 46), Vector3.zero); m = air.glitter.main; m.playOnAwake = true; em = air.glitter.emission; em.rateOverTime = 120; var so = air.glitter.sizeOverLifetime; so.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.5f, 1), new Keyframe(1, 0)));
            // 흔든 뒤 유리 속 물살을 따라 도는 눈
            air.swirl = Particles(root.transform, "Swirl", PSnow, .24f, 6f, 11f, .02f, 2500); Shape(air.swirl, ParticleSystemShapeType.Box, 1, V(84, 84, .5f), V(-90, 0, 0)); var vel = air.swirl.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World; vel.orbitalX = 0; vel.orbitalZ = 0; vel.orbitalY = .55f; vel.radial = -.35f; vel.x = vel.y = vel.z = 0; var lim = air.swirl.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 5f; lim.dampen = .06f; no = air.swirl.noise; no.enabled = true; no.strength = 1.1f; no.frequency = .1f; m = air.swirl.main; m.simulationSpace = ParticleSystemSimulationSpace.Local;

            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = C("#8296C8"); RenderSettings.ambientEquatorColor = C("#6A7AA8"); RenderSettings.ambientGroundColor = C("#5A5468"); RenderSettings.fog = false; RenderSettings.fogMode = FogMode.Linear;
            // 은빛 받침대에 비칠 풍경 (은 세공품처럼 밝고 어두운 띠가 번갈아)
            var cube = Keep(Dev + "Settings/SilverReflection.asset", () =>
            {
                var t = new Cubemap(128, TextureFormat.RGBAHalf, true); var faces = new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
                foreach (var f in faces) { var px = new Color[128 * 128]; for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float a = (x + .5f) / 64f - 1, b = (y + .5f) / 64f - 1; var n = f == CubemapFace.PositiveX ? V(1, -b, -a) : f == CubemapFace.NegativeX ? V(-1, -b, a) : f == CubemapFace.PositiveY ? V(a, 1, b) : f == CubemapFace.NegativeY ? V(a, -1, -b) : f == CubemapFace.PositiveZ ? V(a, -b, 1) : V(-a, -b, -1); n.Normalize(); px[y * 128 + x] = Studio(n); } t.SetPixels(px, f); }
                t.Apply(true); return t;
            });
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube; RenderSettings.reflectionIntensity = 1f;
        }
        static Color Studio(Vector3 n)
        {
            float az = Mathf.Atan2(n.x, -n.z) * Mathf.Rad2Deg; var up = Color.Lerp(C("#5C6C92"), C("#DCE9FF"), Mathf.Clamp01(n.y * 1.3f + .15f)); var c = n.y > -.04f ? up : Color.Lerp(C("#20283F"), C("#7C5A44"), Mathf.Clamp01(-n.y * 1.4f));
            float S(float c0, float w) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.DeltaAngle(az, c0)) / w); float strip = Mathf.SmoothStep(0, 1, S(-62, 17) * 2.4f) * 2.4f + Mathf.SmoothStep(0, 1, S(38, 11) * 2.4f) * 1.8f + Mathf.SmoothStep(0, 1, S(118, 24) * 2f) * 1.2f; if (Mathf.Abs(n.y) < .8f) c += new Color(1f, .97f, .92f) * strip * .62f; float dark = Mathf.SmoothStep(0, 1, S(-22, 13) * 2) * .7f + Mathf.SmoothStep(0, 1, S(74, 10) * 2) * .6f; c *= 1f - dark * (n.y > .75f ? 0f : 1f); c.a = 1; return c;
        }
        static VolumeProfile Profile(string n) => Keep(Dev + "Settings/" + n + "Profile.asset", ScriptableObject.CreateInstance<VolumeProfile>);
        static T Comp<T>(VolumeProfile p) where T : VolumeComponent { var c = p.Add<T>(); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }

        // ---------- 눈덩이 ----------
        static void Player(Game g)
        {
            var o = Go("Snowball", null, V(0, .6f, -15)); var b = o.AddComponent<Snowball>(); g.ball = b; b.sphere = o.AddComponent<SphereCollider>(); b.sphere.radius = .5f;
            b.sphere.sharedMaterial = Keep(Dev + "Settings/Slick.asset", () => new PhysicsMaterial("Slick") { dynamicFriction = 0, staticFriction = 0, bounciness = .1f, frictionCombine = PhysicsMaterialCombine.Minimum });
            b.rb = o.AddComponent<Rigidbody>(); b.rb.freezeRotation = true; b.rb.mass = 50; b.rb.interpolation = RigidbodyInterpolation.Interpolate; b.rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            b.visual = Go("Visual", o.transform).transform; b.spin = Go("Spin", b.visual).transform; var s = new Sculpt().Ball(Sw.Snow, Vector3.zero, V(1, 1, 1), default, 32); foreach (float x in new[] { -.16f, .16f }) s.Ball(Sw.Ink, V(x, .12f, .45f), .11f, 9).Ball(Sw.Pink, V(x * 1.6f, -.02f, .43f), V(.12f, .07f, .06f), default, 8); s.Cone(Sw.Orange, V(0, .02f, .45f), .065f, .34f, V(90, 0, 0), 8); for (int i = 0; i < 5; i++) { float a = (i - 2) * .32f; s.Ball(Sw.Ink, V(Mathf.Sin(a) * .2f, -.1f - Mathf.Cos(a) * .06f, .455f), .035f, 6); } b.shell = Kit.Mesh("Shell", b.spin, s, Village).transform;
            b.powder = Particles(null, "Powder", PSnow, .22f, .7f, 3.5f, 1f, 800); Shape(b.powder, ParticleSystemShapeType.Hemisphere, .3f, Vector3.one, V(-90, 0, 0)); var m = b.powder.main; m.playOnAwake = true;
            g.time = Go("MMTimeManager").AddComponent<MMTimeManager>(); g.time.UpdateMaximumDeltaTime = false;
            g.snowBurst = Fx("SnowBurst", PSnow, .3f, 1.6f, 11, .9f, 1.2f); g.iceBurst = Fx("IceBurst", PIce, .26f, 1.2f, 11, 1.1f, .5f); g.confetti = Fx("Confetti", PGold, .28f, 2f, 15, 1.2f, .3f); g.sparkle = Fx("Sparkle", PGold, .13f, .7f, 1.2f, -.1f, .4f);
            var ar = Go("ShakeArrow"); Kit.Mesh("Arrow", ar.transform, new Sculpt().Cone(Sw.GGold, V(0, .1f, .2f), .85f, 1.7f, V(90, 45, 0), 4).Box(Sw.GGold, V(0, .1f, -.5f), V(.55f, .12f, 1.5f)), Village, default, false).transform.localScale = V(1, .4f, 1); g.aimArrow = ar.transform; ar.SetActive(false);
        }
        static ParticleSystem Fx(string n, Material m, float size, float life, float speed, float grav, float rad) { var p = Particles(null, n, m, size, life, speed, grav, 700); Shape(p, ParticleSystemShapeType.Cone, rad, Vector3.one, V(-90, 0, 0)); var s = p.shape; s.angle = 38; return p; }

        static void Cameras(Game g)
        {
            var o = Go("Main Camera"); o.tag = "MainCamera"; g.cam = o.AddComponent<Camera>(); g.air.cam = g.cam; g.cam.farClipPlane = 900; g.cam.nearClipPlane = .2f; g.cam.fieldOfView = 52; o.AddComponent<AudioListener>(); var d = g.cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; o.AddComponent<CinemachineBrain>(); o.transform.position = V(0, 20, -212);
            g.titleTarget = Go("TitleTarget", null, V(0, 2, 0)).transform; var v = Go("CM Orbit"); g.vcam = v.AddComponent<CinemachineCamera>(); g.vcam.Lens.FieldOfView = 52; g.vcam.Lens.FarClipPlane = 900; g.vcam.Lens.NearClipPlane = .2f; g.vcam.Follow = g.titleTarget;
            g.orbit = v.AddComponent<CinemachineOrbitalFollow>(); g.orbit.TrackerSettings.BindingMode = BindingMode.WorldSpace; g.orbit.TrackerSettings.PositionDamping = Vector3.one * .25f; g.orbit.VerticalAxis.Range = new Vector2(-10, 80); g.orbit.VerticalAxis.Value = 5; g.orbit.Radius = 212; g.aim = v.AddComponent<CinemachineRotationComposer>(); g.aim.Damping = Vector2.one * .15f;
            var l = v.AddComponent<CinemachineImpulseListener>(); l.ApplyAfter = CinemachineCore.Stage.Noise; l.ChannelMask = 1; l.Gain = 1; l.UseCameraSpace = true; l.ReactionSettings.AmplitudeGain = .6f; l.ReactionSettings.FrequencyGain = 1; l.ReactionSettings.Duration = .4f;
            g.impulse = v.AddComponent<CinemachineImpulseSource>(); g.impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform; g.impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble; g.impulse.ImpulseDefinition.ImpulseDuration = .38f;
        }

        // ---------- FEEL ----------
        static T Add<T>(MMF_Player p) where T : MMF_Feedback => (T)p.AddFeedback(typeof(T));
        static void Lens(MMF_Player p, float t, float v) { var f = Add<MMF_LensDistortion_URP>(p); f.Duration = t; f.RemapIntensityOne = v; }
        static void Chroma(MMF_Player p, float t, float v) { var f = Add<MMF_ChromaticAberration_URP>(p); f.Duration = t; f.RemapIntensityOne = v; }
        static void Blm(MMF_Player p, float t, float v) { var f = Add<MMF_Bloom_URP>(p); f.ShakeDuration = t; f.RelativeValues = true; f.RemapIntensityOne = v; }
        static void Vig(MMF_Player p, float t, float v, Color c) { var f = Add<MMF_Vignette_URP>(p); f.Duration = t; f.RelativeIntensity = true; f.RemapIntensityOne = v; f.InterpolateColor = true; f.TargetColor = c; }
        static void Freeze(MMF_Player p, float t) => Add<MMF_FreezeFrame>(p).FreezeFrameDuration = t;
        static void FeelRig(Game g)
        {
            var root = Go("Juice (FEEL)"); var j = root.AddComponent<Juice>(); g.fx = j; var vo = Go("Feel Volume", root.transform); var v = vo.AddComponent<Volume>(); v.isGlobal = true; v.priority = 20; var p = Profile("Feel"); v.sharedProfile = p;
            var b = Comp<Bloom>(p); b.intensity.Override(1f); b.threshold.Override(.95f); b.scatter.Override(.72f); b.tint.Override(new Color(1f, .93f, .84f)); Comp<ChromaticAberration>(p).intensity.Override(0); Comp<LensDistortion>(p).intensity.Override(0); var vg = Comp<Vignette>(p); vg.intensity.Override(.27f); vg.smoothness.Override(.45f); vg.color.Override(Palette.Ink);
            vo.AddComponent<MMBloomShaker_URP>(); vo.AddComponent<MMChromaticAberrationShaker_URP>(); vo.AddComponent<MMLensDistortionShaker_URP>(); vo.AddComponent<MMVignetteShaker_URP>();
            MMF_Player P(string n) => Go(n, root.transform).AddComponent<MMF_Player>();
            j.ShakeGlobe = P("ShakeGlobe"); Lens(j.ShakeGlobe, 1f, -.45f); Chroma(j.ShakeGlobe, .8f, .9f); Blm(j.ShakeGlobe, .8f, 1.6f); j.Tap = P("Tap"); Lens(j.Tap, .3f, -.16f); Chroma(j.Tap, .25f, .3f); j.BigGulp = P("BigGulp"); Lens(j.BigGulp, .35f, .22f); Freeze(j.BigGulp, .035f); j.Catch = P("Catch"); Blm(j.Catch, .25f, .8f); Lens(j.Catch, .2f, .07f);
            j.Memory = P("Memory"); Freeze(j.Memory, .07f); Blm(j.Memory, 1.3f, 4f); Chroma(j.Memory, .6f, .5f); Lens(j.Memory, .8f, .25f); j.Hurt = P("Hurt"); Freeze(j.Hurt, .06f); Chroma(j.Hurt, .5f, 1f); Vig(j.Hurt, .7f, .23f, Palette.Red); j.BossHit = P("BossHit"); Freeze(j.BossHit, .11f); Blm(j.BossHit, .5f, 3.5f); Lens(j.BossHit, .6f, -.5f); Chroma(j.BossHit, .5f, 1f); j.Dash = P("Dash"); Lens(j.Dash, .45f, -.2f); Chroma(j.Dash, .35f, .35f);
        }

        // ---------- 컷신 ----------
        static void StoryRig(Game g)
        {
            var o = Go("Story (컷신)"); var t = o.AddComponent<Story>(); g.story = t; t.brain = g.cam.GetComponent<CinemachineBrain>();
            var v = Go("CM Story", o.transform); t.cam = v.AddComponent<CinemachineCamera>(); t.cam.Lens.FieldOfView = 46; t.cam.Lens.FarClipPlane = 900; t.cam.Lens.NearClipPlane = .2f; t.cam.Priority = -1; var l = v.AddComponent<CinemachineImpulseListener>(); l.ApplyAfter = CinemachineCore.Stage.Noise; l.ChannelMask = 1; l.Gain = .7f; l.UseCameraSpace = true; l.ReactionSettings.Duration = .4f; l.ReactionSettings.AmplitudeGain = .4f; l.ReactionSettings.FrequencyGain = 1;
            t.glow = Lamp(o.transform, V(0, 2, 0), new Color(1f, .76f, .42f), 0, 14); t.sky = Lamp(o.transform, V(0, 34, 12), new Color(1f, .8f, .52f), 0, 90);
            t.motes = Particles(o.transform, "Motes", PGold, .09f, 1.6f, .25f, -.03f, 300);
            t.halo = Kit.Mesh("Halo", o.transform, Kit.Save(new Sculpt().Disc(Sw.Snow, Vector3.zero, .5f, 48), "HaloDisc"), Halo, V(0, 62, 74), false).transform; t.halo.gameObject.SetActive(false);
            t.figures = new Renderer[4]; string[] nm = { "Memory_Seven", "Memory_Twelve", "Memory_Twenty", "Memory_Grandma" }; for (int i = 0; i < 4; i++) { var f = Kit.Mesh(nm[i], o.transform, Kit.Save(Someone(i), nm[i]), Ghost, default, false); t.figures[i] = f.GetComponent<Renderer>(); f.SetActive(false); }
            var big = Kit.Mesh("Giant (유리 너머)", o.transform, Kit.Save(Someone(3), "Memory_Giant"), Ghost, V(0, 2, 86), false); big.transform.localScale = Vector3.one * 54; big.transform.localRotation = Quaternion.Euler(-10, 180, 0); t.giant = big.GetComponent<Renderer>(); big.SetActive(false);
        }
        /// <summary>노란빛 형체. 0 일곱 살, 1 열두 살, 2 스무 살, 3 할머니. 옷과 머리 윤곽만 있고 얼굴은 없다.</summary>
        static Sculpt Someone(int age)
        {
            float[] tall = { 1.12f, 1.38f, 1.62f, 1.5f }, head = { .36f, .34f, .31f, .33f }; float h = tall[age], hd = head[age], neck = h - hd, hip = neck * .5f, w = .15f + neck * .05f; const Sw c = Sw.Cream; var s = new Sculpt(); bool old = age == 3; float hx = 0, hz = old ? .07f : 0;
            // 외투 자락, 몸, 어깨
            s.Cyl(c, V(0, old ? hip * .75f : hip * .95f, 0), w * (old ? 1.95f : 1.65f), w * .95f, hip * (old ? 1.5f : .9f), default, 20).Ball(c, V(0, hip + (neck - hip) * .45f, hz * .4f), V(w * 2f, (neck - hip) * 1.25f, w * 1.6f), default, 18).Ball(c, V(0, neck - .05f, hz * .7f), V(w * 2.3f, .22f, w * 1.5f), default, 16).Cyl(c, V(0, neck, hz * .9f), .07f, .06f, .16f, default, 10).Ball(c, V(hx, neck + hd * .5f, hz), V(hd * .92f, hd, hd * .95f), default, 20);
            if (!old) foreach (float x in new[] { -1f, 1f }) s.Cyl(c, V(x * w * .55f, hip * .35f, 0), .06f, .07f, hip * .7f, default, 10).Ball(c, V(x * w * .55f, .05f, .04f), V(.14f, .1f, .24f), default, 10);
            // 팔
            foreach (float x in new[] { -1f, 1f }) { var a = V(x * w * 1f, neck - .07f, hz * .6f); var b = old ? V(x * w * 1.6f, hip + .18f, .1f) : V(x * w * 2.1f, hip + .13f, .04f); var d = old ? V(x * w * .55f, hip + .08f, .26f) : V(x * w * 2.7f, hip - .03f, .12f); s.Tube(c, new[] { a, b, d }, .062f, 9).Ball(c, d, .13f, 10).Ball(c, a, .15f, 10).Ball(c, b, .125f, 10); }
            float top = neck + hd;
            if (age == 0) { s.Ball(c, V(0, top - hd * .2f, -.01f), V(hd * 1.08f, hd * .72f, hd * 1.08f), default, 18).Ball(c, V(0, top + .13f, -.02f), .14f, 12); foreach (float x in new[] { -1f, 1f }) s.Tube(c, new[] { V(x * hd * .46f, neck + hd * .45f, -.03f), V(x * hd * .72f, neck + .06f, -.03f), V(x * hd * .74f, neck - .12f, 0) }, .055f, 8).Ball(c, V(x * hd * .75f, neck - .15f, 0), .12f, 10); }
            else if (age == 1) { s.Ball(c, V(0, top - hd * .22f, -.02f), V(hd * 1.08f, hd * .7f, hd * 1.1f), default, 18).Ball(c, V(-hd * .52f, neck + hd * .5f, 0), .15f, 12).Ball(c, V(hd * .52f, neck + hd * .5f, 0), .15f, 12).Tube(c, new[] { V(0, neck + hd * .7f, -hd * .45f), V(0, neck + hd * .35f, -hd * .85f), V(0, neck - .16f, -hd * .75f) }, .075f, 9).Ring(c, V(0, neck - .01f, 0), .14f, .055f, default, 16).Tube(c, new[] { V(.08f, neck, .1f), V(.12f, neck - .3f, .17f) }, .055f, 7); }
            else if (age == 2) { s.Ball(c, V(0, top - hd * .42f, -.035f), V(hd * 1.12f, hd * 1.05f, hd * 1.08f), default, 18).Ball(c, V(0, neck + .02f, -.09f), V(hd * 1.1f, .5f, .2f), default, 16).Ring(c, V(0, neck - .02f, 0), .13f, .06f, default, 16); }
            else { s.Ball(c, V(0, top - hd * .38f, hz - .035f), V(hd * 1.12f, hd * .98f, hd * 1.08f), default, 18).Ball(c, V(0, top + .035f, hz - .07f), .19f, 14).Ball(c, V(0, neck - .1f, hz * .5f), V(w * 2.75f, .42f, w * 2.05f), default, 18); foreach (float x in new[] { -1f, 1f }) s.Ball(c, V(x * w * .6f, neck - .3f, .12f), V(.17f, .5f, .1f), V(0, 0, x * 14), 10); }
            return s;
        }

        // ---------- 스노우볼 유리와 은 받침대 ----------
        static Mesh glassMesh;
        static GameObject GlobeShell()
        {
            const float hc = 30f; float S = Mathf.Sqrt(R * R + hc * hc) + .6f; var g = Go("GlobeShell"); var t = g.transform; float neck = -13.5f, nr = Mathf.Sqrt(S * S - (neck - hc) * (neck - hc));
            // 눈이 담긴 바닥 (유리 안쪽을 따라 둥글게)
            var bowl = new List<Vector2>(); for (int i = 0; i <= 8; i++) { float y = Mathf.Lerp(-.35f, neck, i / 8f); bowl.Add(new Vector2(Mathf.Sqrt((S - .7f) * (S - .7f) - (y - hc) * (y - hc)), y)); } var sn = new Sculpt().Lathe(Sw.Snow, bowl.ToArray(), 72, true); rnd = new System.Random(3);
            for (int i = 0; i < 46; i++) { float a = i / 46f * Mathf.PI * 2, s = Rand(4, 7.5f); sn.Ball(i % 4 == 0 ? Sw.SnowShade : Sw.Snow, V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R - 1.6f), V(s, s * .42f, s), default, 14); } Kit.Mesh("SnowBowl", t, sn, Village);
            // 은 받침대: 위에서 아래로 윤곽선
            var pr = new[] { (nr - 3, neck + 3.5f), (nr + 1.6f, neck + 3.4f), (nr + 2.6f, neck + 2.2f), (nr + 2.6f, neck + .6f), (nr + 1.2f, neck - .4f), (nr + 1.2f, neck - 1.6f), (nr + 2.2f, neck - 2.4f), (nr + 2.2f, neck - 3.6f), (nr + .4f, neck - 4.8f), (nr + 1.2f, neck - 6f), (nr + 5.6f, -58f), (nr + 6.8f, -59.5f), (nr + 6.8f, -61.5f), (nr + 5.6f, -62.6f), (nr + 5.6f, -64f), (nr + 8.6f, -66f), (nr + 9.6f, -68.4f), (nr + 9.6f, -73.4f), (nr + 8.4f, BaseY), (0f, BaseY) }.Select(q => new Vector2(q.Item1, q.Item2)).ToArray(); Kit.Mesh("SilverBase", t, new Sculpt().Lathe(Sw.Steel, pr, 96), Silver);
            // 돋을새김: 별, 방울꽃 덩굴, 구슬 띠
            float Rad(float y) => Mathf.Lerp(nr + 1.2f, nr + 5.6f, Mathf.InverseLerp(neck - 6f, -58f, y)); Vector3 On(float deg, float y, float o = .25f) { float a = deg * Mathf.Deg2Rad, r = Rad(y) + o; return V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r); }
            var rel = new Sculpt(); var gold = new Sculpt(); const int n = 8; float mid = -39f;
            for (int i = 0; i < n; i++)
            {
                float d = i * 360f / n; Star(rel, On, d, mid + 3f, 5.4f);
                gold.Ball(Sw.Gold, On(d, mid + 3f, .7f), V(2.4f, 2.4f, 2.4f), default, 14);
                foreach (int s in new[] { -1, 1 })
                {   // 별 사이를 잇는 덩굴
                    var vine = new List<Vector3>(); for (int k = 0; k <= 26; k++) { float u = k / 26f; vine.Add(On(d + s * Mathf.Lerp(8.5f, 22.5f, u), mid + 4.5f - 13f * Mathf.Sin(u * Mathf.PI * .5f))); } rel.Tube(Sw.Steel, vine, .55f, 7);
                    var cu = new List<Vector3>(); for (int k = 0; k <= 24; k++) { float u = k / 24f, a = u * Mathf.PI * 2.7f, r = 4.2f * (1 - u * .8f); cu.Add(On(d + s * (15.5f + Mathf.Cos(a) * r * 1.28f), mid + 6.5f + Mathf.Sin(a) * r)); } rel.Tube(Sw.Steel, cu, .42f, 6); rel.Ball(Sw.Steel, On(d + s * 15.5f, mid + 6.5f, .4f), 1.5f, 10);
                    foreach (var (q, h) in new[] { (11.5f, -10f), (18f, -9f) }) rel.Ball(Sw.Steel, On(d + s * q, mid + h + 1, .2f), V(1.5f, 2.6f, 1.2f), V(0, -d - s * q, s * 28), 9);
                }
                gold.Ball(Sw.Gold, On(d + 22.5f, mid - 9.5f, .5f), V(1.9f, 1.9f, 1.9f), default, 12);
            }
            for (int i = 0; i < 72; i++) { float a = i * 5 * Mathf.Deg2Rad; rel.Ball(Sw.Steel, V(Mathf.Sin(a) * (nr + 2.4f), neck - 3f, Mathf.Cos(a) * (nr + 2.4f)), 1.25f, 8); rel.Ball(Sw.Steel, V(Mathf.Sin(a) * (nr + 9.6f), -70.9f, Mathf.Cos(a) * (nr + 9.6f)), V(2.4f, 2.4f, 2.4f), default, 8); }
            Kit.Mesh("SilverRelief", t, rel, Silver); Kit.Mesh("GoldBeads", t, gold, Trim); Kit.Mesh("GoldRim", t, new Sculpt().Ring(Sw.Gold, V(0, neck + 3.2f, 0), nr + 1.3f, .7f, default, 90).Ring(Sw.Gold, V(0, -60.5f, 0), nr + 7f, .6f, default, 90), Trim);
            var sph = glassMesh = Kit.Save(new Sculpt().Ball(Sw.Snow, Vector3.zero, V(2, 2, 2), default, 72), "GlassSphere"); foreach (bool o in new[] { true, false }) { var m = Kit.Mesh(o ? "Glass" : "GlassInside", t, sph, o ? GlassOut : GlassIn, V(0, hc, 0), false); m.transform.localScale = Vector3.one * (o ? S : S - .3f); }
            return Prefab(g, "Globe");
        }
        static void Star(Sculpt s, System.Func<float, float, float, Vector3> on, float deg, float y, float r)
        {   // 여섯 갈래 별꽃
            for (int k = 0; k < 6; k++) { float a = k * 60 * Mathf.Deg2Rad; Vector3 P(float q, float side) { float x = Mathf.Sin(a) * q + Mathf.Cos(a) * side, yy = Mathf.Cos(a) * q - Mathf.Sin(a) * side; return on(deg + x * 1.27f, y + yy, .3f); } s.Tube(Sw.Steel, new[] { P(1.4f, 0), P(r, 0) }, .5f, 6).Ball(Sw.Steel, P(r + .4f, 0), 1.5f, 9); s.Tube(Sw.Steel, new[] { P(r * .55f, 0), P(r * .86f, r * .26f) }, .34f, 6).Tube(Sw.Steel, new[] { P(r * .55f, 0), P(r * .86f, -r * .26f) }, .34f, 6); }
        }

        // ---------- 할머니의 창가 ----------
        static void Sill(Transform shelf)
        {
            var g = Go("Windowsill", shelf); var t = g.transform; var s = new Sculpt(); float y = BaseY - 5; rnd = new System.Random(9);
            for (int i = 0; i < 4; i++) s.Box(i % 2 == 0 ? Sw.Wood : Sw.Cocoa, V(225, y, -66 + i * 52), V(910, 10, 51.4f), default, 1.2f); s.Box(Sw.WoodDark, V(225, y - 12, -94), V(920, 16, 6), default, 1.5f);
            for (int i = 0; i <= 6; i++) s.Box(Sw.Cream, V(-225 + i * 150, 90, 122), V(i == 0 || i == 6 ? 22 : 9, 345, 11), default, 1.4f); foreach (float yy in new[] { -72f, 40f, 150f, 258f }) s.Box(Sw.Cream, V(225, yy, 122), V(922, yy < -70 || yy > 200 ? 20 : 8, 11), default, 1.4f);
            for (int i = 0; i < 31; i++) s.Ball(Sw.Snow, V(-215 + i * 29.5f, -62 + Rand(-2, 3), 131), V(Rand(38, 60), Rand(14, 34), 20)); for (int i = 0; i < 6; i++) foreach (int k in new[] { -1, 1 }) for (int q = 0; q < 3; q++) { float x = -225 + i * 150 + (k < 0 ? 9 + q * 9 : 141 - q * 9); s.Ball(Sw.Snow, V(x, 47 + (3 - q) * 2.2f, 129), V(20, 14 - q * 3, 8)); }
            // 커튼
            foreach (int k in new[] { -1, 1 }) { float x0 = k < 0 ? -205 : 655; for (int i = 0; i < 9; i++) { float u = i / 8f; var p = new List<Vector3>(); for (int q = 0; q <= 8; q++) { float w = q / 8f, pinch = 1f - .72f * Mathf.Exp(-Mathf.Pow((w - .62f) / .16f, 2)); p.Add(V(x0 - k * (u * 62 * pinch), 262 - w * 335, 104 + (i % 2) * 7)); } s.Tube(i % 2 == 0 ? Sw.Red : Sw.Brick, p, 7.6f, 8); } s.Ring(Sw.Gold, V(x0 - k * 10, 55, 107), 15, 3.4f, V(0, 0, 0), 20).Ball(Sw.Gold, V(x0 - k * 10, 40, 96), 9); }
            s.Cyl(Sw.Gold, V(225, 266, 106), 3.6f, 3.6f, 940, V(0, 0, 90), 12).Ball(Sw.Gold, V(-250, 266, 106), 15).Ball(Sw.Gold, V(700, 266, 106), 15);
            // 창틀 위 화환 줄과 전구
            var gar = new List<Vector3>(); for (int i = 0; i <= 108; i++) { float x = -210 + i * 8f; gar.Add(V(x, 158 - Mathf.Abs(Mathf.Sin((x + 225) / 150f * Mathf.PI)) * 26, 111)); } s.Tube(Sw.Pine, gar, 3.4f, 7); var bulbs = new Sculpt(); Sw[] bc = { Sw.GRed, Sw.GGold, Sw.GBlue, Sw.GGreen }; for (int i = 0; i < gar.Count; i++) { for (int k = 0; k < 4; k++) s.Cone(k % 2 == 0 ? Sw.Green : Sw.Pine, gar[i], 1.8f, 8.5f, V(Rand(0, 360), Rand(0, 360), Rand(0, 360)), 4); if (i % 4 == 2) bulbs.Ball(bc[i / 4 % 4], gar[i] + V(0, -5, -4), V(5, 7, 5), default, 10); }
            // 책, 찻잔, 초, 액자
            float top = BaseY; void Books(float x, float z, float yaw) { Sw[] c = { Sw.Pine, Sw.Red, Sw.Blue, Sw.Plum }; float h = top; for (int i = 0; i < 4; i++) { float th = 7 + i % 2 * 3, w = 62 - i * 5; s.M = Matrix4x4.TRS(V(x, h + th * .5f, z), Quaternion.Euler(0, yaw + i * 9 - 12, 0), Vector3.one); s.Box(Sw.Cream, V(1.4f, 0, 0), V(w - 2, th - 2, 41), default, .3f).Box(c[i], V(0, th * .5f - .7f, 0), V(w, 1.5f, 44), default, .5f).Box(c[i], V(0, -th * .5f + .7f, 0), V(w, 1.5f, 44), default, .5f).Box(c[i], V(-w * .5f + .6f, 0, 0), V(1.8f, th, 44), default, .6f).Box(Sw.Gold, V(-w * .5f - .1f, 0, 10), V(1, th * .8f, 2)).Box(Sw.Gold, V(-w * .5f - .1f, 0, -10), V(1, th * .8f, 2)); h += th; } s.M = Matrix4x4.identity; }
            Books(78, 60, 10); Books(228, 66, -16); Books(528, 58, 12);
            void Candle(float x, float z, float h) { s.Cyl(Sw.Gold, V(x, top + 2, z), 15, 13, 4, default, 24).Cyl(Sw.Gold, V(x, top + 7, z), 8, 8, 8, default, 18).Cyl(Sw.Cream, V(x, top + 9 + h * .5f, z), 6.4f, 5.8f, h, default, 18).Ball(Sw.Cream, V(x + 4, top + h * .8f, z - 4), V(3, 12, 3)).Cyl(Sw.Ink, V(x, top + h + 10, z), .5f, .5f, 4, default, 6).Ring(Sw.Pine, V(x, top + 7, z), 13, 3, default, 20); for (int i = 0; i < 6; i++) s.Ball(Sw.Red, V(x + Mathf.Cos(i) * 13, top + 10, z + Mathf.Sin(i) * 13), 3.4f, 8); bulbs.Ball(Sw.GGold, V(x, top + h + 16, z), V(5, 11, 5), default, 12).Ball(Sw.GCream, V(x, top + h + 14, z), V(3, 6, 3)); Lamp(t, V(x, top + h + 16, z - 6), new Color(1f, .7f, .36f), 130, 2600); }
            Candle(76, -34, 46); Candle(-78, -20, 62); Candle(378, -22, 54);
            s.Cyl(Sw.Red, V(224, top + 13, -44), 13, 15, 26, default, 26).Cyl(Sw.Cocoa, V(224, top + 25.6f, -44), 13.4f, 13.4f, 1.4f, default, 26).Ring(Sw.Red, V(224, top + 26, -44), 14.4f, 1.3f, default, 26).Ring(Sw.Red, V(240, top + 14, -48), 8, 2, V(90, -14, 0), 18).Box(Sw.Cream, V(220, top + 28, -46), V(7, 6, 7), V(10, 30, 6), 1.5f).Box(Sw.Cream, V(228, top + 28, -41), V(7, 6, 7), V(-8, 60, 9), 1.5f).Ring(Sw.Cream, V(224, top + 12, -44), 14.3f, .9f, default, 26);
            s.M = Matrix4x4.TRS(V(-92, top + 30, 52), Quaternion.Euler(-12, -22, 0), Vector3.one); s.Box(Sw.Gold, Vector3.zero, V(48, 60, 4), default, 1.5f).Box(Sw.Cream, V(0, 0, -1.6f), V(39, 51, 2)).Box(Sw.Ice, V(0, 3, -2.4f), V(30, 34, 1), default, .2f).Ball(Sw.Snow, V(5, -5, -3), V(11, 11, 2)).Ball(Sw.Snow, V(5, 4, -3), V(8, 8, 2)).Cone(Sw.Green, V(-7, -10, -3), 6, 12, default, 6).Cone(Sw.Green, V(-7, -3, -3), 4.6f, 10, default, 6).Ball(Sw.Gold, V(-7, 8, -3), 2.4f, 7); s.M = Matrix4x4.identity;
            foreach (var (x, z) in new[] { (100f, -66f), (-66f, -64f), (232f, 4f), (362f, -66f) }) { s.Ball(Sw.Cocoa, V(x, top + 5, z), V(9, 11, 9)); for (int i = 0; i < 26; i++) { float a = i * 2.4f, u = i / 26f; s.Cone(Sw.WoodDark, V(x + Mathf.Cos(a) * 3.6f * Mathf.Sin(u * 2.8f + .3f), top + 1 + u * 9, z + Mathf.Sin(a) * 3.6f * Mathf.Sin(u * 2.8f + .3f)), 1.6f, 3.4f, V(Mathf.Sin(a) * 75, 0, -Mathf.Cos(a) * 75), 4); } }
            Kit.Mesh("Sill_Mesh", t, s, Village); Kit.Mesh("Sill_Lights", t, bulbs, Village, default, false);
        }

        // ---------- 스테이지 배치 ----------
        static readonly List<Vector4> used = new List<Vector4>(); static StageMap map; static Transform box; static float lakeR; static Vector3 lakeC;
        static bool Spot(float r, float min, float max, bool avoidLake, out Vector3 p)
        {
            for (int i = 0; i < 90; i++)
            {
                float a = Rand(0, Mathf.PI * 2), d = Mathf.Sqrt(Mathf.Lerp(min * min, max * max, Rand())); p = V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d); if (avoidLake && lakeR > 0 && (p - lakeC).magnitude < lakeR + r) continue;
                var q = p; if (used.Any(u => u.w > 0 ? Mathf.Abs(new Vector2(q.x - u.x, q.z - u.y).magnitude - u.w) < u.z + r : new Vector2(q.x - u.x, q.z - u.y).magnitude < u.z + r)) continue; used.Add(new Vector4(p.x, p.z, r, 0)); return true;
            }
            p = default; return false;
        }
        static Transform Group(string n) => Go(n, box).transform;
        static GameObject Put(string n, Transform g, Vector3 p, float yaw = -1) => Place(VillageFactory.P[n], g, p, yaw < 0 ? Rand(0, 360) : yaw);
        static float Face(Vector3 p) => Quaternion.LookRotation(-new Vector3(p.x, 0, p.z)).eulerAngles.y;
        static void Block(float x, float z, float r) => used.Add(new Vector4(x, z, r, 0));

        static StageMap Stage(int i, Transform shelf, GameObject shell)
        {
            rnd = new System.Random(new[] { 11, 23, 37 }[i]); used.Clear(); lakeR = 0; string[] names = { "Stage 1 - 일곱 살의 첫 선물", "Stage 2 - 열두 살의 얼음 호수", "Stage 3 - 스무 살, 도시의 밤" };
            var root = Go(names[i], shelf, V(i * Spacing, 0, 0)); map = root.AddComponent<StageMap>(); map.radius = R; Info(i, map.info); map.shell = Place(shell, root.transform, Vector3.zero, i * 15).transform; box = map.contents = Go("Contents (마을)", root.transform).transform; map.spawn = Go("Spawn", root.transform, V(0, .6f, -15)).transform;
            var gr = Go("Ground", root.transform); var bc = gr.AddComponent<BoxCollider>(); bc.center = V(0, -2, 0); bc.size = V(R * 3, 4, R * 3);
            // 서리
            var fr = Go("Frost", root.transform); map.frost = fr.AddComponent<Frost>(); if (!wallMesh) { var cyl = new Sculpt(); wallMesh = Kit.Save(cyl.Lathe(Sw.Snow, new[] { new Vector2(1, 1), new Vector2(1, .5f), new Vector2(1, 0) }, 96, true), "FrostWall"); iceDisc = Kit.Save(new Sculpt().Disc(Sw.Snow, V(0, .09f, 0), R + 1, 96), "FrostDisc"); groundDisc = Kit.Save(new Sculpt { planarUv = true, planarSize = R }.Disc(Sw.Snow, Vector3.zero, R, 128), "GroundDisc"); }
            map.frost.wall = Kit.Mesh("Wall", fr.transform, wallMesh, FrostWall, default, false).transform; map.frost.wall.localScale = V(60, 9, 60); map.frost.wall.gameObject.SetActive(false); map.frost.ground = Kit.Mesh("Ground", fr.transform, iceDisc, FrostGround, default, false).GetComponent<Renderer>(); map.frost.ground.gameObject.SetActive(false);
            map.tree = Put("BigTree", box, Vector3.zero, 0).GetComponent<BigTree>(); Block(0, 0, 8); Block(0, -15, 4.5f); map.keeper = Put("LampKeeper", box, V(-6.2f, 0, -8.4f), 158).transform; Block(-6.2f, -8.4f, 1.6f);
            paths.Clear(); if (i == 0) Stage1(); else if (i == 1) Stage2(); else Stage3(); Filler(i);
            Kit.Mesh("GroundMesh", gr.transform, groundDisc, Lit("M_Ground_" + (i + 1), Color.white, .16f, 0, Paint(i))).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "Ground_" + (i + 1) + ".png"); var ov = Kit.Mesh("Tracks", gr.transform, groundDisc, Kit.Custom("M_Tracks_" + (i + 1), "SnowVillage/Snow Tracks", m => { m.SetTexture("_Mask", mask); m.SetFloat("_Size", R); }), default, false); ov.transform.localPosition = V(0, .03f, 0);
            map.tracks = ov.AddComponent<SnowTracks>(); map.tracks.overlay = ov.GetComponent<Renderer>(); map.tracks.overlay.shadowCastingMode = ShadowCastingMode.Off; map.tracks.stamp = Tracks; map.tracks.size = R;
            if (!pillar) pillar = Kit.Save(new Sculpt().Cyl(Sw.Snow, V(0, 26, 0), .55f, .3f, 52, default, 14), "Pillar"); for (int k = 0; k < 3; k++) { map.pillars[k] = Kit.Mesh("Pillar_" + (k + 1), root.transform, pillar, Beam, default, false); map.pillars[k].SetActive(false); map.fragments[k].fragment = k; }
            map.info.bossPrefab = VillageFactory.P["Boss" + (i + 1)]; return map;
        }
        static Mesh wallMesh, iceDisc, groundDisc, pillar;

        static Item Frag(int k, string memory, Vector3 p, Transform parent = null) { var it = Put(memory, parent ? parent : box, p, 0).GetComponent<Item>(); it.fragment = k; map.fragments[k] = it; return it; }
        static Item Carrier(int k, string animal, string memory, Vector3 p, float need, float walk, float flee, Vector3 back, string cry)
        {
            var g = Put(animal, box, p); var bc = g.AddComponent<BoxCollider>(); bc.center = V(0, .9f, 0); bc.size = V(.9f, 1.8f, 1.4f); var it = g.AddComponent<Item>(); it.need = need; it.col = bc; it.cry = cry; var w = g.AddComponent<Walker>(); w.walkSpeed = walk; w.fleeSpeed = flee; w.fleeRange = 9; w.hop = .2f;
            var f = Frag(k, memory, back, g.transform); f.support = it; f.transform.localScale = Vector3.one * .8f; return it;
        }
        static void Stage1()
        {
            used.Add(new Vector4(0, 0, 2.6f, 27f)); var hs = Group("Buildings"); var line = new List<GameObject>(); Put("Church", hs, V(-13, 0, 37), Face(V(-13, 0, 37))); Block(-13, 37, 6.5f); paths.Add((V(-13, 0, 32), V(0, 0, 6)));
            string[] n = { "House_Cream", "House_Red", "House_Blue", "House_Brick" }; for (int i = 0; i < 9; i++) if (Spot(4.4f, i < 4 ? 14 : 34, i < 4 ? 20 : 43, false, out var p)) { line.Add(Put(n[i % 4], hs, p, Face(p) + Rand(-12, 12))); paths.Add((p * .82f, p.normalized * 6)); }
            // 기찻길
            var rail = new Sculpt(); foreach (float r in new[] { 26.4f, 27.6f }) rail.Ring(Sw.Steel, V(0, .1f, 0), r, .09f, default, 90); for (int i = 0; i < 100; i++) { float a = i * 3.6f; rail.Box(Sw.WoodDark, Quaternion.Euler(0, a, 0) * V(0, .04f, 27), V(.34f, .08f, 1.9f), V(0, a, 0), .02f); } Kit.Mesh("Railway", box, rail, Village, default, false);
            var tr = Put("ToyTrain", box, Vector3.zero, 0).GetComponent<ToyTrain>(); for (int i = 0; i < 4; i++) { float a = -i * 3.6f / 27f; tr.cars[i].transform.localPosition = V(Mathf.Sin(a), 0, Mathf.Cos(a)) * 27; tr.cars[i].transform.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90, 0); }
            var roof = line[2]; var f0 = Frag(0, "Memory_Mitten", roof.transform.localPosition + V(0, 6.2f, 0)); f0.support = roof.GetComponent<Item>();
            var f1 = Frag(1, "Memory_MusicBox", V(0, 2.1f, 0), tr.cars[3].transform); f1.canToss = false; f1.support = tr.cars[3]; tr.cargo = f1;
            Spot(2, 34, 42, false, out var d); Carrier(2, "Reindeer", "Memory_Sled", d, 1.05f, 3f, 10.5f, V(0, 1.35f, -.15f), "히이잉!"); var md = Group("Mounds"); for (int i = 0; i < 2; i++) if (Spot(3f, 32, 44, false, out var p)) Put("SnowMound", md, p);
        }
        static void Stage2()
        {
            lakeC = map.lakeCenter = V(0, 0, 28.5f); lakeR = map.lakeRadius = 18f; Kit.Mesh("LakeIce", box, new Sculpt().Disc(Sw.Ice, V(0, .02f, 0), 18, 80), Ice, lakeC, false); var sh = new Sculpt(); for (int i = 0; i < 44; i++) { float a = i / 44f * Mathf.PI * 2; if (i % 11 == 5) continue; sh.Ball(Sw.Snow, V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 18.3f, V(Rand(2, 3.4f), Rand(.3f, .7f), Rand(2, 3.4f)), default, 10); } Kit.Mesh("Shore", box, sh, Village, lakeC);
            var ig = Group("ThinIce (금 간 얼음)"); for (int i = 0; i < 8; i++) { float a = i * 45 + 10; Put("ThinIce", ig, lakeC + Quaternion.Euler(0, a, 0) * Vector3.forward * 9.3f); } for (int i = 0; i < 3; i++) Put("ThinIce", ig, lakeC + Quaternion.Euler(0, i * 120 + 40, 0) * Vector3.forward * 15.4f).transform.localScale = Vector3.one * .62f; foreach (Transform q in ig) if (q.localScale.x < .9f) q.GetComponent<ThinIce>().size = 2.1f;
            var hs = Group("Buildings"); string[] n = { "House_Blue", "House_Cream", "House_Brick", "House_Red" }; for (int i = 0; i < 9; i++) if (Spot(4.4f, 15, 43, true, out var p)) { var toLake = Quaternion.LookRotation(lakeC - p).eulerAngles.y; Put(n[i % 4], hs, p, (i % 2 == 0 ? Face(p) : toLake) + Rand(-10, 10)); paths.Add((p * .85f, p.normalized * 6)); } paths.Add((V(0, 0, 11), V(0, 0, 6)));
            var f0 = Frag(0, "Memory_Skate", lakeC); f0.canToss = false; f0.casing = Kit.Mesh("IceCube", f0.transform, new Sculpt().Box(Sw.Ice, V(0, .95f, 0), V(1.9f, 1.9f, 1.9f), V(0, 20, 0), .16f), IceCube); var cb = (BoxCollider)f0.col; cb.center = V(0, .95f, 0); cb.size = Vector3.one * 1.9f;
            var md = Group("Mounds (눈더미)"); int hid = 3; for (int i = 0; i < 6; i++) if (Spot(3.1f, 18, 44, true, out var p)) { var m = Put("SnowMound", md, p).GetComponent<Mound>(); if (i == hid) { var f1 = Frag(1, "Memory_StarButton", p + V(0, .5f, 0)); m.content = f1; } }
            Carrier(2, "Skater", "Memory_Scarf", lakeC + V(-12, 0, -6), .95f, 5f, 12.5f, V(0, 1.55f, 0), "내 목도리~!"); var w = map.fragments[2].support.GetComponent<Walker>(); w.roamCenter = lakeC; w.roamRadius = 15.5f; w.hop = .03f; w.fleeRange = 7;
            var sk = Group("Skaters"); for (int i = 0; i < 4; i++) { var g = Put("Skater", sk, lakeC + Quaternion.Euler(0, i * 90 + 30, 0) * V(0, 0, 12.5f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, .8f, 0); c.size = V(.6f, 1.6f, .6f); var it = g.AddComponent<Item>(); it.need = .6f; it.col = c; it.cry = "빙글빙글~"; it.kind = "아이"; var wk = g.AddComponent<Walker>(); wk.walkSpeed = 4.5f; wk.fleeSpeed = 8f; wk.roamCenter = lakeC; wk.roamRadius = 16; wk.hop = .03f; }
        }
        static void Stage3()
        {
            var hs = Group("Buildings"); string[] n = { "Town_Teal", "Town_Plum", "Town_Brick" }; Put("ClockTower", hs, V(0, 0, 18), 180); Block(0, 18, 4.5f); paths.Add((V(0, 0, 14), V(0, 0, 6)));
            foreach (var (r, cnt, off) in new[] { (22f, 7, 12f), (41f, 13, 0f) }) for (int i = 0; i < cnt; i++) { float a = off + i * 360f / cnt; if (r < 30 && (Mathf.Abs(Mathf.DeltaAngle(a, 0)) < 26 || Mathf.Abs(Mathf.DeltaAngle(a, 180)) < 24)) continue; var p = Quaternion.Euler(0, a, 0) * V(0, 0, r); if (i == 4 && r > 30) continue; Put(n[(i + (r > 30 ? 1 : 0)) % 3], hs, p, Face(p)); Block(p.x, p.z, 4.2f); }
            for (int i = 0; i < 48; i++) { float a = i * 7.5f, b = a + 7.5f; paths.Add((Quaternion.Euler(0, a, 0) * V(0, 0, 32), Quaternion.Euler(0, b, 0) * V(0, 0, 32))); } for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, i * 90 + 42, 0); paths.Add((q * V(0, 0, 6), q * V(0, 0, 32))); }
            // 난로에 둘러싸인 봉투
            var core = Quaternion.Euler(0, 4 * 360f / 13, 0) * V(0, 0, 35.5f); var st = Group("Stoves (난로)"); Block(core.x, core.z, 8.5f); var f0 = Frag(0, "Memory_Envelope", core); f0.canToss = false; for (int i = 0; i < 4; i++) { var q = core + Quaternion.Euler(0, i * 90 + 30, 0) * V(0, 0, 5.6f); if (q.magnitude > 45) q = q.normalized * 45; Put("Stove", st, q, 0).GetComponent<Stove>().period = 3.4f + i * .5f; }
            for (int i = 0; i < 8; i++) if (Spot(3.4f, 13, 38, false, out var p)) Put("Stove", st, p, Face(p));
            var ba = Put("Balloon", box, V(0, 9, 0), 0).GetComponent<Balloon>(); ba.center = Vector3.zero; ba.transform.localPosition = V(17, 9, 0); var f1 = Frag(1, "Memory_Ticket", V(0, -.9f, 0), ba.transform); f1.canToss = false; ba.cargo = f1;
            Spot(1.5f, 28, 36, false, out var d); Carrier(2, "ThiefCat", "Memory_Photo", d, .9f, 4f, 11.5f, V(0, .95f, -.1f), "야옹!");
            var tm = Group("Trams"); foreach (float a in new[] { 60f, 205f }) { var p = Quaternion.Euler(0, a, 0) * V(0, 0, 32); Put("Tram", tm, p, a + 90); Block(p.x, p.z, 3); }
        }
        static void Filler(int i)
        {
            var na = Group("Trees"); var pr = Group("Props"); var pe = Group("Villagers"); var sm = Group("Small (작은 물건)"); int[] trees = { 20, 26, 9 }, people = { 10, 7, 16 };
            for (int k = 0; k < (i == 2 ? 12 : 7); k++) if (Spot(1.1f, 9.5f, i == 2 ? 30 : 40, true, out var p)) Put(k < 4 ? "StreetLamp" : "StreetLamp_NoLight", pr, p); for (int k = 0; k < trees[i]; k++) if (Spot(1.9f, 12, 46, true, out var p)) Put("Pine_" + (rnd.Next(3) + 1), na, p);
            string[] big = i == 2 ? new[] { "MarketStall", "PosterPillar", "PosterPillar", "Cart", "MarketStall", "Cart" } : new[] { "Well", "Cart", "MarketStall", "Cart", "MarketStall" }; foreach (var b in big) if (Spot(2.1f, 10, 40, true, out var p)) Put(b, pr, p, Face(p) + Rand(-30, 30));
            string[] mid = { "Barrel", "Crate", "Mailbox", "Sled", "Firewood", "Snowman", "Bench", "Snowman", "Barrel", "Crate", "Bench", "Fence" }; for (int k = 0; k < 30; k++) if (Spot(1.1f, 9, 45, k % 3 != 0, out var p)) Put(mid[k % mid.Length], pr, p);
            for (int k = 0; k < people[i]; k++) if (Spot(1, 9, 42, true, out var p)) Place(Pick(VillageFactory.People), pe, p, Rand(0, 360));
            for (int k = 0; k < 20; k++) { float a = (196 + k * 8.4f) * Mathf.Deg2Rad, d = 11.2f + Mathf.Sin(k * .9f) * 1.5f; Place(VillageFactory.Candies[k % 5], sm, V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d), Rand(0, 360)); }
            for (int k = 0; k < 34; k++) if (Spot(.6f, 9, 45, false, out var p)) Place(Pick(VillageFactory.Gifts), sm, p, Rand(0, 360)); for (int k = 0; k < 46; k++) if (Spot(.35f, 8, 46, false, out var p)) Place(Pick(VillageFactory.Candies), sm, p, Rand(0, 360));
        }

        // ---------- 바닥 그림 ----------
        static readonly List<(Vector3, Vector3)> paths = new List<(Vector3, Vector3)>();
        static Texture2D Paint(int i)
        {
            const int N = 1024; var t = new Texture2D(N, N, TextureFormat.RGBA32, false); var px = new Color[N * N]; Color snow = C(new[] { "#EEF3FB", "#EAF3FB", "#E6E8F6" }[i]), blue = C(new[] { "#C6D6EE", "#BFD9EE", "#B9BFE0" }[i]), path = C(new[] { "#CFC6BE", "#C6CCD2", "#9C98AE" }[i]), edge = C("#A9BBD8");
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                var p = new Vector2((x + .5f) / N * 2 - 1, (y + .5f) / N * 2 - 1) * R; float r = p.magnitude; float n = Mathf.PerlinNoise(p.x * .09f + 7, p.y * .09f + 3) * .6f + Mathf.PerlinNoise(p.x * .32f + 1, p.y * .32f + 9) * .4f, f = Mathf.PerlinNoise(p.x * 1.7f + 40, p.y * 1.7f + 20); var c = Color.Lerp(snow, blue, Mathf.SmoothStep(.38f, .78f, n) * .75f);
                float d = 99; foreach (var (a, b) in paths) { var A = new Vector2(a.x, a.z); var B = new Vector2(b.x, b.z); var ab = B - A; float u = Mathf.Clamp01(Vector2.Dot(p - A, ab) / Mathf.Max(.01f, ab.sqrMagnitude)); d = Mathf.Min(d, (p - A - ab * u).magnitude); } d = Mathf.Min(d, r - 6.8f); float w = (i == 2 ? 1.9f : 1.25f) + (f - .5f) * .9f; float k = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(w - .35f, w + .35f, d));
                if (k > 0) { var pc = path * (.94f + f * .12f); if (r < 7.2f) { float ring = Mathf.Repeat(r, 1.15f), an = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Max(1, Mathf.Floor(r / 1.15f)) * 6 / (Mathf.PI * 2) + Mathf.Floor(r / 1.15f) * .5f, 1); if (ring < .1f || an < .06f) pc = Color.Lerp(pc, snow, .7f); } else if (i == 2) { float bx = Mathf.Repeat(p.x + Mathf.Floor(p.y) * .5f, 1), by = Mathf.Repeat(p.y, 1); if (bx < .09f || by < .09f) pc = Color.Lerp(pc, blue, .6f); } c = Color.Lerp(c, pc, k * .85f); }
                float rim = Mathf.SmoothStep(1, 0, Mathf.Abs(d - w - .3f) / .5f); c = Color.Lerp(c, edge, rim * .25f); c.a = 1 - k;   // 알파 = 눈이 덮인 정도. 자국은 여기에만 남는다
                if (map.lakeRadius > 0 && (p - new Vector2(map.lakeCenter.x, map.lakeCenter.z)).magnitude < map.lakeRadius + .2f) c.a = 0; px[y * N + x] = c;
            }
            t.SetPixels(px); return SaveTexture(t, TexDir + "Ground_" + (i + 1) + ".png", false);
        }

        // ---------- 글 ----------
        static Wish W(string t, WishKind k, int n, string item, string ask, string how) => new Wish { text = t, kind = k, count = n, item = item, ask = ask, how = how };
        static void Info(int i, StageInfo s)
        {
            string[][] icon = { new[] { "mitten", "musicbox", "sled" }, new[] { "skate", "button", "scarf" }, new[] { "envelope", "ticket", "photo" } }; for (int k = 0; k < 3; k++) s.icons[k] = UiBaker.S("icon_mem_" + icon[i][k]); s.music = "music_" + (i + 1);
            if (i == 0)
            {
                s.title = "일곱 살의 첫 선물"; s.year = "첫 번째 스노우볼"; s.introLines = new[] { "창가에 놓인 작은 스노우볼 하나.", "그 안의 마을은 언제부턴가 조금씩 얼어붙고 있었어요.", "\"…여기가 어디였더라.\"", "\"소중한 날이었는데… 도무지 기억이 안 나는구나.\"", "흩어진 기억들은 얼음 속에 잠들어 버렸고,", "마을에는 작은 눈덩이 하나만 남았어요.", "눈덩이는 왠지 그 목소리를 알 것 같았어요." };
                s.rule = "작은 것부터 품으면 커져요.\n\nSpace를 톡: 뛰어오르며 주변을 띄워요.\nSpace를 꾹: 방향을 정해 온 마을을 뒤흔들어요.\n꾹 누른 채 우클릭하거나 Shift를 누르면 취소돼요.\n공중에 뜬 물건은 훨씬 커도 낚아챌 수 있고,\n연달아 낚아채면 더 크게 자라요.\n\n바깥에서 다가오는 서리도 크게 흔들면 물러나요!"; s.outroLines = new[] { "\"맞아… 그해엔 장갑이 빨간색이었지.\"", "\"그날 밤, 마당에 작은 눈사람을 하나 만들었단다.\"", "\"이름도 지어 줬는데… 뭐였더라.\"", "눈덩이는 대답하고 싶었지만, 목소리는 유리 너머로 멀어졌어요." };
                s.memories = new[] { "빨간 장갑", "태엽 오르골", "나무 썰매" }; s.hints = new[] { "지붕 위에 있어요. 꾹 눌러 크게 흔들어요", "기차 끝 칸에 실려 있어요. 흔들어 탈선!", "순록이 물고 달아나요. 흔들어 넘어뜨려요" }; s.frostSpeed = .46f; s.impMax = 4; s.impEvery = 8.5f; s.bossHp = 6; s.wishes = new[] { W("트리에 걸 방울 장식을 모아 줘", WishKind.Collect, 10, "장식", "방울 장식을 모아 오렴. 그 빛이면 얼어붙은 기억 하나를 녹일 수 있단다.", "바닥에 놓인 빨갛고 파란 방울이에요.\n굴러가서 닿기만 하면 돼요."), W("흔들어서 공중에 뜬 물건 낚아채기", WishKind.Catch, 12, "", "이번엔 하늘에 뜬 것이 필요하단다. 마을을 크게 흔들어 보렴.", "Space를 꾹 눌렀다 떼면 모두 떠올라요.\n떨어지기 전에 부딪혀 낚아채요."), W("장난꾸러기 서리 요정 깨뜨리기", WishKind.Imps, 5, "", "서리 요정들이 마지막 불씨를 훔쳐 갔구나. 되찾아 와 주겠니?", "돌진(Shift)으로 들이받거나, 흔들어 띄운 뒤 낚아채요.\n500cm보다 커지면 그냥 밟아도 돼요.") }; s.bossName = "태엽 제설차"; s.bossHint = "돌진할 때 눈이 빨개져요. 그때 크게 흔들면 뒤집혀요.\n뒤집힌 틈에 들이받아요!"; s.sky = C("#1D2B52"); s.sun = C("#FFE3BE"); s.ambient = C("#6A80B8"); s.aurora = C("#46E0A8");
            }
            else if (i == 1)
            {
                s.title = "열두 살의 얼음 호수"; s.year = "두 번째 스노우볼"; s.introLines = new[] { "두 번째 스노우볼에는 꽁꽁 언 호수가 있어요.", "열두 살의 겨울, 누군가 혼자 스케이트를 타러 왔대요.", "비틀, 그리고 쿵.", "\"넘어질 때마다 누가 손을 잡아 줬는데… 참 차가운 손이었어.\"", "\"그게 누구였을까.\"", "눈덩이는 괜히 제 몸을 내려다보았어요." }; s.rule = "얼음 위에서는 멈추기 어려워요.\n\n금 간 얼음은 무거울수록 빨리 깨지고,\n빠지면 품은 것을 잔뜩 잃어요.\n돌진(Shift)으로 단숨에 지나가거나,\n꾹 흔들어 구멍을 다시 얼려요.\n\n수상한 눈더미도 흔들어 보세요."; s.outroLines = new[] { "\"손을 잡아 준 게 누구였더라.\"", "\"장갑도 안 꼈는데, 손이 참 차가웠어.\"", "\"그래도 하나도 안 무서웠지.\"", "눈덩이는 얼음 위에 남은 온기를 가만히 바라보았어요." };
                s.memories = new[] { "스케이트 한 짝", "별 모양 단추", "젖은 목도리" }; s.hints = new[] { "호수 한가운데 얼음 속. 커져서 깨뜨려요", "눈더미 여섯 개 중 하나에 묻혀 있어요", "스케이트 타는 아이가 두르고 있어요" }; s.frostSpeed = .46f; s.impMax = 5; s.impEvery = 7.5f; s.bossHp = 6; s.wishes = new[] { W("눈 속에 묻힌 선물 상자 찾기", WishKind.Collect, 14, "선물", "아이들이 눈 속에 선물을 잃어버렸단다. 찾아 주겠니?", "크게 흔들면 눈더미 속 선물도 튀어나와요."), W("얼음 위 스케이트 타는 아이 태우기", WishKind.Collect, 3, "아이", "날이 저물었는데 아이들이 집에 갈 생각을 안 하는구나.", "재빠르게 도망가요. 흔들어 띄운 뒤 태우면 쉬워요."), W("돌진으로 금 간 얼음 건너기", WishKind.Cross, 4, "", "마지막 기억은 얼음길 너머에 있단다. 금 간 얼음을 단숨에 건너 보이렴.", "금 간 얼음 바로 앞에서 돌진(Shift)!\n깨지기 전에 끝까지 건너야 해요.") }; s.bossName = "얼음 밑 대왕 물고기"; s.bossHint = "톡 뛰어 숨구멍을 두 번 내려찍으면 꽁꽁 얼어요.\n언 구멍은 다시 뚫리지 않아요. 여섯 개를 모두 얼려요!"; s.sky = C("#1C4460"); s.sun = C("#E4F1FF"); s.ambient = C("#7FAFC8"); s.aurora = C("#5AD8FF");
            }
            else
            {
                s.title = "스무 살, 도시의 밤"; s.year = "세 번째 스노우볼"; s.introLines = new[] { "세 번째 스노우볼은 불빛 가득한 도시예요.", "스무 살, 처음으로 혼자 보내는 크리스마스.", "창밖에는 눈이 왔고… 똑, 똑.", "\"누가 창문을 두드렸는데, 그게 누구였더라.\"", "기억은 난로와 열기구 사이로 흩어졌어요.", "눈덩이는 이번엔 꼭 대답하고 싶었어요." }; s.rule = "난로의 열기는 커졌다 작아졌다 해요.\n안에 있으면 빠르게 녹고 물건이 떨어져요.\n\n톡 치면 가까운 난로가 잠깐,\n꾹 흔들면 도시의 모든 난로가 꺼져요.\n\n하늘의 열기구도 눈이 쌓이면 내려앉아요."; s.outroLines = new[] { "\"창문을 열었더니 아무도 없고,\"", "\"창틀에 작은 눈덩이 하나가 있었어.\"", "\"…얘, 혹시 너였니?\"", "눈덩이는 온 힘을 다해 폴짝폴짝 뛰었어요." };
                s.memories = new[] { "첫 월급봉투", "낡은 전차표", "반쪽 사진" }; s.hints = new[] { "난로 네 개가 지키고 있어요. 불을 꺼요", "열기구에 매달려 있어요. 흔들어 내려요", "도둑고양이가 물고 달아나요" }; s.frostSpeed = .88f; s.impMax = 8; s.impEvery = 4.2f; s.bossHp = 6; s.wishes = new[] { W("거리의 가로등 뽑아 모으기", WishKind.Collect, 8, "가로등", "등불이 모자라구나. 거리의 가로등을 모아 주겠니?", "땅에 박혀 있어요. 150cm보다 커진 뒤\n크게 흔들면 뽑혀서 떠올라요."), W("뜨거운 난로를 뽑아 삼키기", WishKind.Collect, 6, "난로", "난로가 기억을 다 녹여 버리겠어. 통째로 삼켜 주렴.", "220cm보다 커진 뒤 크게 흔들면\n불이 꺼지고 뽑혀요. 떠 있을 때 낚아채요."), W("건물을 통째로 삼키기", WishKind.Collect, 10, "건물", "마지막 얼음은 아주 두껍단다. 건물만큼 커다란 온기가 필요해.", "510cm보다 커진 뒤 크게 흔들면\n건물도 뽑혀요. 연달아 낚아채며 몸집을 키워요.") }; s.bossName = "심술난 난로 대왕"; s.bossHint = "입을 벌리면 Space를 꾹 눌러 겨누고, 떼서 던져 먹여요.\n삼켜 둔 건물이나 가로등처럼 무거울수록 크게 체해요!"; s.sky = C("#1A1838"); s.sun = C("#C9CCFF"); s.ambient = C("#6B5F9C"); s.aurora = C("#FF7AB8");
            }
        }
    }
}
