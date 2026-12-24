using System.Collections;
using MoreMountains.Feedbacks;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace SnowVillage
{
    public enum Phase { Title, Intro, Collect, Return, Boss, Restore, Outro }

    /// <summary>게임 진행의 유일한 주인. 씬에는 이 컴포넌트 하나만 있으면 된다.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => I = null;

        public float lookSpeed = .12f;
        public float shakeCooldown = 3.5f;

        public Phase Phase { get; private set; } = Phase.Title;
        public bool Paused { get; private set; }
        public bool WorldLive => !Paused && (Phase == Phase.Collect || Phase == Phase.Return || Phase == Phase.Boss);
        public World World { get; private set; }
        public Snowball Ball { get; private set; }
        public Hud Hud { get; private set; }
        public Atmosphere Air { get; private set; }
        public Juice Fx { get; private set; }
        public Camera Cam { get; private set; }
        public int StageIndex { get; private set; }
        public Vector3 CameraForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        public float ShakeCharge => 1f - Mathf.Clamp01(shakeWait / shakeCooldown);

        const string SaveKey = "SnowVillage.Unlocked";
        InputAction move, look, shake, dash, pause;
        CinemachineCamera vcam; CinemachineOrbitalFollow orbit; CinemachineRotationComposer aim; CinemachineImpulseSource impulse;
        MMTimeManager time;
        Transform titleTarget;
        Light sun;
        ParticleSystem burst, confetti;
        Boss boss;
        float yaw, pitch = 22f, shakeWait, bossRadius;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 120;
            BuildInput(); BuildCamera(); BuildLook();
            time = new GameObject("MMTimeManager").AddComponent<MMTimeManager>();
            time.UpdateMaximumDeltaTime = false;
            Sfx.Init(gameObject);
            Hud = new GameObject("HUD").AddComponent<Hud>(); Hud.Build();
        }

        void Start()
        {
            Hud.FadeInstant(1); LoadWorld(Mathf.Min(PlayerPrefs.GetInt(SaveKey, 0), Stages.All.Length - 1)); ShowTitle();
        }

        void BuildInput()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            look = new InputAction("Look", InputActionType.Value);
            look.AddBinding("<Mouse>/delta");
            look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=14,y=14)");
            shake = new InputAction("Shake", InputActionType.Button, "<Keyboard>/space"); shake.AddBinding("<Gamepad>/buttonSouth");
            dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift"); dash.AddBinding("<Gamepad>/buttonWest");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"); pause.AddBinding("<Gamepad>/start");
            shake.performed += _ => { if (Hud.CardOpen) Hud.PressPrimary(); else Shake(); };
            dash.performed += _ => { if (WorldLive) Ball.Dash(); };
            pause.performed += _ => { if (Paused) SetPaused(false); else if (WorldLive) SetPaused(true); };
        }
        void OnEnable() { move.Enable(); look.Enable(); shake.Enable(); dash.Enable(); pause.Enable(); }
        void OnDisable() { move.Disable(); look.Disable(); shake.Disable(); dash.Disable(); pause.Disable(); }
        void OnDestroy() { move.Dispose(); look.Dispose(); shake.Dispose(); dash.Dispose(); pause.Dispose(); Time.timeScale = 1f; }

        void BuildCamera()
        {
            var g = new GameObject("Main Camera") { tag = "MainCamera" };
            Cam = g.AddComponent<Camera>(); Cam.clearFlags = CameraClearFlags.SolidColor; Cam.farClipPlane = 600; Cam.nearClipPlane = .2f;
            g.AddComponent<AudioListener>();
            var data = g.GetComponent<UniversalAdditionalCameraData>(); if (!data) data = g.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            g.AddComponent<CinemachineBrain>();

            titleTarget = new GameObject("TitleTarget").transform; titleTarget.position = new Vector3(0, 10, 0);
            var v = new GameObject("CM Orbit");
            vcam = v.AddComponent<CinemachineCamera>(); vcam.Lens.FieldOfView = 52; vcam.Lens.FarClipPlane = 600; vcam.Lens.NearClipPlane = .2f;
            orbit = v.AddComponent<CinemachineOrbitalFollow>();
            orbit.TrackerSettings.BindingMode = BindingMode.WorldSpace;
            orbit.TrackerSettings.PositionDamping = Vector3.one * .25f;
            orbit.VerticalAxis.Range = new Vector2(5, 80);
            aim = v.AddComponent<CinemachineRotationComposer>(); aim.Damping = Vector2.one * .15f;
            var listen = v.AddComponent<CinemachineImpulseListener>();
            listen.ApplyAfter = CinemachineCore.Stage.Noise; listen.ChannelMask = 1; listen.Gain = 1; listen.UseCameraSpace = true;
            listen.ReactionSettings.AmplitudeGain = .6f; listen.ReactionSettings.FrequencyGain = 1; listen.ReactionSettings.Duration = .4f;
            impulse = v.AddComponent<CinemachineImpulseSource>();
            impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
            impulse.ImpulseDefinition.ImpulseDuration = .35f;
        }

        void BuildLook()
        {
            sun = new GameObject("Moon").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sun.intensity = 1.05f; sun.transform.rotation = Quaternion.Euler(42, -38, 0);
            Air = new GameObject("Atmosphere").AddComponent<Atmosphere>(); Air.Build(Cam, sun);
            Fx = new GameObject("Juice").AddComponent<Juice>(); Fx.Build();

            burst = Kit.Particles(transform, "ShakeBurst", Kit.Mat(Palette.Snow), .3f, 3.2f, 14f, .8f);
            var bs = burst.shape; bs.shapeType = ParticleSystemShapeType.Box; bs.scale = new Vector3(80, 80, .5f); burst.transform.rotation = Quaternion.Euler(-90, 0, 0);
            confetti = Kit.Particles(transform, "Confetti", Kit.Glow(Palette.Gold, 2f), .3f, 2f, 15f, 1.2f);
            var cs = confetti.shape; cs.shapeType = ParticleSystemShapeType.Cone; cs.angle = 35; confetti.transform.rotation = Quaternion.Euler(-90, 0, 0);
        }

        // ---------- 스테이지 ----------
        void LoadWorld(int index)
        {
            StopAllCoroutines();
            if (boss) Destroy(boss.gameObject);
            if (World != null) World.Destroy();
            StageIndex = index;
            var s = Stages.All[index];
            World = new World(s);
            Ball = new GameObject("Snowball").AddComponent<Snowball>();
            Ball.transform.SetParent(World.Root, false); Ball.Build(); Ball.Place(World.Start);
            Air.Warmth = 0; Air.Dread = 0; Air.SetStage(s, Ball.transform);
            World.LightTree(0); Hud.SetBoss(""); shakeWait = 0;
        }

        public void ShowTitle()
        {
            Phase = Phase.Title; UnpauseTime();
            Ball.Freeze(true); Hud.ShowPlay(false); Hud.Fade(0); World.LightTree(1); Air.Warmth = 1; Air.SetStage(World.Info, Ball.transform); Air.Miniature = true;
            Follow(titleTarget); RenderSettings.fog = false; Hud.CardSide(true); aim.Composition.ScreenPosition = new Vector2(.21f, .02f); Sfx.MusicMood(1f, .4f);
            int open = Mathf.Min(PlayerPrefs.GetInt(SaveKey, 0), Stages.All.Length - 1);
            var b = new System.Collections.Generic.List<(string, System.Action)>();
            for (int i = open; i >= 0; i--) { int k = i; b.Add(((i + 1) + "번 스노우볼", () => Go(k))); }
            Hud.Card("흔들흔들 눈마을", "할머니의 잊힌 크리스마스를 되찾는\n작은 눈덩이 이야기\n\nWASD 구르기  ·  마우스 둘러보기\nSpace 스노우볼 흔들기  ·  Shift 돌진", b.ToArray());
        }

        void Go(int stage) => StartCoroutine(Transition(() => { LoadWorld(stage); ShowIntro(); }));

        IEnumerator Transition(System.Action act)
        {
            Hud.HideCard(); Hud.Fade(1);
            yield return new WaitForSecondsRealtime(.4f);
            act();
        }

        void ShowIntro()
        {
            var s = Stages.All[StageIndex];
            Phase = Phase.Intro; UnpauseTime(); Ball.Freeze(true);
            RenderSettings.fog = true; Air.Miniature = false; yaw = 0; pitch = 22; orbit.Radius = 9f; aim.Composition.ScreenPosition = Vector2.zero; Hud.CardSide(false); Follow(Ball.transform); Hud.Fade(0); Hud.ShowPlay(false);
            Hud.Card(s.title, s.intro, ("다음", () => Hud.Card("이렇게 해요", s.rule, ("굴러가기!", Begin))));
        }

        void Begin()
        {
            Hud.HideCard(); Hud.ShowPlay(true); Ball.Freeze(false); Phase = Phase.Collect; Sfx.MusicMood(1f, .3f);
            Hud.SetGoal("반짝이는 기억 조각 3개를 품으세요"); Hud.SetSlots(World.Info.memories, World);
        }

        public void OnAbsorb(Item it)
        {
            Hud.PopSize();
            foreach (var f in World.Fragments)
                if (!f.absorbed && f.support == it) { f.support = null; f.Toss(Vector3.up * 6f); }
            if (it.fragment < 0) return;
            int n = 0; foreach (var f in World.Fragments) if (f.absorbed) n++;
            Hud.SetSlots(World.Info.memories, World); World.LightTree(n * .2f); Air.Warmth = n * .22f; Air.Flash(1f);
            Sfx.Play("sting"); Confetti(Ball.transform.position, 30); Fx.Memory.PlayFeedbacks();
            if (n == 3) { Phase = Phase.Return; Hud.SetGoal("기억을 다 모았어요!\n광장의 큰 트리로 돌아가세요"); }
        }

        void StartBoss()
        {
            Phase = Phase.Boss; bossRadius = Mathf.Max(Ball.Radius, 1.4f);
            var dir = -Ball.transform.position; dir.y = 0; dir = dir.sqrMagnitude < 1 ? Vector3.forward : dir.normalized;
            boss = new GameObject("Boss").AddComponent<Boss>();
            boss.transform.SetPositionAndRotation(dir * 15f, Quaternion.LookRotation(-dir));
            boss.Build(Ball.Radius, World.Info.bossHp);
            Hud.HideSlots(); Hud.SetGoal("망각의 제설차가 나타났다!\n눈이 빨개지면 Space로 뒤집고,\n뒤집힌 틈에 들이받으세요");
            Hud.Float("부아아앙!!", boss.transform.position + Vector3.up * 5, Palette.Orange, 60);
            Air.Dread = 1; Sfx.Play("horn", .8f); Sfx.MusicMood(1.35f, .34f); Kick(1f);
        }

        public void BallShattered() => StartCoroutine(Reform());
        IEnumerator Reform()
        {
            Hud.Float("산산조각! 다시 뭉치는 중…", Ball.transform.position + Vector3.up * 2, Palette.Snow, 46);
            yield return new WaitForSeconds(.9f);
            if (Phase != Phase.Boss) yield break;
            Ball.SetRadius(bossRadius); Ball.Place(boss.transform.position.normalized * -20f + Vector3.up * (bossRadius + 1f));
        }

        public void BossDefeated() { boss = null; StartCoroutine(Restore()); }

        IEnumerator Restore()
        {
            Phase = Phase.Restore; Air.Dread = 0; Air.Warmth = 1; Hud.SetBoss(""); Hud.SetGoal("기억이 제자리로 돌아가요"); Sfx.MusicMood(1f, .5f);
            yield return new WaitForSeconds(1.2f);
            Ball.Freeze(true);
            var items = Ball.ReleaseAll();
            foreach (var it in Item.All) if (!it.absorbed && (it.transform.position - it.HomePos).sqrMagnitude > .5f) { it.OnAbsorbed(); items.Add(it); }
            var from = new Vector3[items.Count]; var rot = new Quaternion[items.Count]; var sc = new Vector3[items.Count];
            for (int i = 0; i < items.Count; i++) { from[i] = items[i].transform.position; rot[i] = items[i].transform.rotation; sc[i] = items[i].transform.localScale; }
            float r0 = Ball.Radius; int landed = 0;
            for (float t = 0; t < 4.2f; t += Time.deltaTime)
            {
                Ball.SetRadius(Mathf.Lerp(r0, .8f, t / 3f));
                Ball.transform.position = new Vector3(Ball.transform.position.x, Ball.Radius, Ball.transform.position.z);
                int done = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    float k = Mathf.Clamp01((t - 1.8f * i / items.Count) / 2.2f);
                    if (k >= 1) done++;
                    float e = 1 - (1 - k) * (1 - k) * (1 - k); var tr = items[i].transform;
                    tr.position = Vector3.Lerp(from[i], items[i].HomePos, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9f;
                    tr.rotation = Quaternion.Slerp(rot[i], items[i].HomeRot, e);
                    tr.localScale = Vector3.Lerp(sc[i], items[i].HomeScale, e);
                }
                if (done > landed + 4) { landed = done; Sfx.Play("pop", .8f + .8f * done / items.Count); }
                World.LightTree(.6f + .4f * t / 4.2f);
                yaw += Time.deltaTime * 14f;
                yield return null;
            }
            World.LightTree(1); Air.Flash(1.2f); Fx.Memory.PlayFeedbacks(); Sfx.Play("sting"); Kick(.6f);
            for (int i = 0; i < 4; i++) { Confetti(Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 6f + Vector3.up * 4, 50); yield return new WaitForSeconds(.3f); }
            yield return new WaitForSeconds(1f);

            Phase = Phase.Outro; Hud.ShowPlay(false);
            bool last = StageIndex >= Stages.All.Length - 1;
            PlayerPrefs.SetInt(SaveKey, Mathf.Max(PlayerPrefs.GetInt(SaveKey, 0), Mathf.Min(StageIndex + 1, Stages.All.Length - 1))); PlayerPrefs.Save();
            var s = Stages.All[StageIndex]; int next = StageIndex + 1;
            if (!last) Hud.Card("되찾은 기억", s.outro, ("다음 스노우볼", () => Go(next)), ("처음으로", ToTitle));
            else Hud.Card("되찾은 기억", s.outro, ("계속", () => Hud.Card("다음 스노우볼은 아직 얼어 있어요", "여기까지가 첫 번째 버전이에요.\n\n플레이해 줘서 고마워요.\n메리 크리스마스!", ("처음으로", ToTitle))));
        }

        void ToTitle() => StartCoroutine(Transition(() => { LoadWorld(StageIndex); ShowTitle(); }));

        // ---------- 흔들기 ----------
        public void Shake()
        {
            if (!WorldLive || shakeWait > 0) return;
            shakeWait = shakeCooldown;
            Kick(2f); Fx.ShakeGlobe.PlayFeedbacks(); Sfx.Play("shake"); burst.transform.position = Vector3.up * .5f; burst.Emit(500);
            Ball.Launch(Ball.Velocity + Vector3.up * 5.5f);
            int cries = 0;
            for (int i = Item.All.Count - 1; i >= 0; i--)
            {
                var it = Item.All[i];
                if (it.absorbed || !it.canToss || it.need > 1.3f) continue;
                var v = Random.insideUnitSphere * 3f + Vector3.up * Random.Range(6f, 10f);
                if (it.support) { var d = -it.support.transform.position; d.y = 0; v = d.normalized * 8f + Vector3.up * 5f; it.support = null; }
                it.Toss(v);
                if (it.walker && cries < 3 && (it.transform.position - Ball.transform.position).sqrMagnitude < 500f) { cries++; Hud.Float(it.fragment >= 0 ? "히이잉?!" : "또 흔들었어?!", it.transform.position + Vector3.up * 2.5f, Palette.Cream, 28); }
            }
            foreach (var h in World.Heaters) h.off = 7f;
            if (Item.All.Count < 260)
                for (int i = 0; i < 8; i++)
                {
                    var o = Random.insideUnitCircle.normalized * Random.Range(4f, 14f); var p = Ball.transform.position + new Vector3(o.x, 0, o.y); p.y = 0;
                    p = Vector3.ClampMagnitude(p, World.Radius - 3f);
                    if (p.magnitude < 5f) p = p.normalized * 6f;
                    var c = World.Candy(p); c.SetHome(); c.transform.position = p + Vector3.up * Random.Range(9f, 14f); c.Toss(Vector3.down * 2f);
                }
            if (boss) boss.TryFlip();
        }

        public void Kick(float force) => impulse.GenerateImpulseWithVelocity(new Vector3(Random.Range(-.5f, .5f), -1f, 0) * force * (.5f + (Ball ? Ball.Radius * .25f : 0)));
        public void Confetti(Vector3 p, int n) { confetti.transform.position = p; confetti.Emit(n); }

        public bool Target(out Vector3 p)
        {
            p = Vector3.zero;
            if (Phase == Phase.Return) return true;
            if (Phase == Phase.Boss) { if (!boss) return false; p = boss.transform.position; return true; }
            if (Phase != Phase.Collect) return false;
            float best = float.MaxValue;
            foreach (var f in World.Fragments)
            {
                if (f.absorbed) continue;
                float d = (f.transform.position - Ball.transform.position).sqrMagnitude;
                if (d < best) { best = d; p = f.transform.position; }
            }
            return best < float.MaxValue;
        }

        void SetPaused(bool on)
        {
            Paused = on; time.NormalTimeScale = on ? 0 : 1;
            if (on) Hud.Card("잠깐 멈춤", World.Info.rule, ("계속하기", () => SetPaused(false)), ("이 스노우볼 다시", () => Go(StageIndex)), ("처음으로", ToTitle));
            else Hud.HideCard();
        }
        void UnpauseTime() { Paused = false; time.NormalTimeScale = 1; }

        void Follow(Transform t) { vcam.Follow = t; vcam.PreviousStateIsValid = false; }

        void Update()
        {
            bool live = WorldLive;
            bool locked = live && !Hud.CardOpen;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked;
            float dt = Time.deltaTime;
            if (Ball) Ball.Move = live ? move.ReadValue<Vector2>() : Vector2.zero;
            if (live)
            {
                var l = look.ReadValue<Vector2>() * lookSpeed;
                yaw += l.x; pitch = Mathf.Clamp(pitch - l.y, 10, 70);
                shakeWait -= dt;
                World.Tick(Ball, dt);
                if (Phase == Phase.Return)
                {
                    var f = Ball.transform.position; f.y = 0;
                    if (f.magnitude < 9f + Ball.Radius) StartBoss();
                }
                if (boss) Hud.SetBoss("망각의 제설차  " + new string('■', boss.Hp) + new string('□', Mathf.Max(0, World.Info.bossHp - boss.Hp)));
            }
            bool title = Phase == Phase.Title;
            if (title) { yaw += Time.unscaledDeltaTime * 5f; }
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            float want = title ? 150f : Phase == Phase.Restore || Phase == Phase.Outro ? 30f : 5.5f + Ball.Radius * 5f;
            orbit.Radius = title ? want : Mathf.Lerp(Mathf.Min(orbit.Radius, 60f), want, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            orbit.HorizontalAxis.Value = yaw; orbit.VerticalAxis.Value = title ? 14f : pitch;
            aim.TargetOffset = title ? Vector3.zero : Vector3.up * (Ball.Radius * .9f);
        }
    }
}
