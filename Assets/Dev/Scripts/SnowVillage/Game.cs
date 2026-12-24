using System.Collections;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SnowVillage
{
    public enum Phase { Title, Intro, Collect, Boss, Restore, Outro, Over }

    /// <summary>게임 진행의 유일한 주인. 맵, 화면, 카메라는 모두 씬에 놓여 있고 여기서는 연결해서 진행만 시킨다.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => I = null;

        [Header("창가에 놓인 스노우볼들")]
        public Transform shelf; public StageMap[] stages; public float spacing = 150f;
        [Header("연결")]
        public GameAssets assets; public Snowball ball; public Hud hud; public Atmosphere air; public Juice fx; public Camera cam;
        public CinemachineCamera vcam; public CinemachineOrbitalFollow orbit; public CinemachineRotationComposer aim; public CinemachineImpulseSource impulse;
        public MMTimeManager time; public Transform titleTarget, aimArrow; public ParticleSystem snowBurst, iceBurst, confetti, sparkle;
        [Header("조작")]
        public float lookSpeed = .12f;
        [Header("흔들기")]
        [Tooltip("이만큼 누르고 있으면 대흔들기가 된다(초)")] public float bigHold = .45f;
        public float tapCost = .3f, maxEnergy = 3f, idleEnergy = .03f, comboTime = 2.6f;
        [Header("목숨")]
        public int startCarrots = 3;

        public Phase Phase { get; private set; } = Phase.Title;
        public bool Paused { get; private set; }
        public bool WorldLive => !Paused && (Phase == Phase.Collect || Phase == Phase.Boss);
        public StageMap Map { get; private set; }
        public Snowball Ball => ball; public Hud Hud => hud; public Atmosphere Air => air; public Juice Fx => fx; public Camera Cam => cam;
        public int StageIndex { get; private set; }
        public float Energy { get; private set; }
        public int Combo { get; private set; }
        public int Carrots { get; private set; }
        public float Charge { get; private set; }
        public Boss Boss { get; private set; }
        public Vector3 CameraForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        public bool Has(Perk p) => Perks.Has(p);

        InputAction move, look, shake, dash, pause; bool charging; float tapWait, comboLeft, yaw, pitch = 22f, supply, sparkWait, safeRadius, runTime; int bestCombo, lost, banked, titleIndex, wish, wishCount; bool wishing; float titleX;
        Vector2 lastMove;

        void Awake()
        {
            I = this; Application.targetFrameRate = 120; BuildInput(); Loc.Load(assets.texts); Sfx.Init(gameObject, assets.clips); air.Begin();
        }
        void Start()
        {
            hud.Begin(); hud.FadeInstant(1); titleIndex = Mathf.Min(Save.Unlocked, stages.Length - 1); titleX = titleIndex * spacing; ShowTitle();
        }

        // ---------- 입력 ----------
        void BuildInput()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            look = new InputAction("Look", InputActionType.Value); look.AddBinding("<Mouse>/delta"); look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=14,y=14)");
            shake = new InputAction("Shake", InputActionType.Button, "<Keyboard>/space"); shake.AddBinding("<Gamepad>/buttonSouth");
            dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift"); dash.AddBinding("<Gamepad>/buttonWest");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape"); pause.AddBinding("<Gamepad>/start");
            shake.started += _ => PressShake(); shake.canceled += _ => ReleaseShake();
            dash.performed += _ => { if (WorldLive && !charging) ball.Dash(); };
            pause.performed += _ => { if (hud.SettingsOpen) hud.ShowSettings(false); else if (Phase == Phase.Title) hud.ShowSettings(true); else if (Paused) SetPaused(false); else if (WorldLive) SetPaused(true); };
        }
        void OnEnable() { move.Enable(); look.Enable(); shake.Enable(); dash.Enable(); pause.Enable(); }
        void OnDisable() { move.Disable(); look.Disable(); shake.Disable(); dash.Disable(); pause.Disable(); }
        void OnDestroy() { move.Dispose(); look.Dispose(); shake.Dispose(); dash.Dispose(); pause.Dispose(); Time.timeScale = 1f; }

        // ---------- 제목 ----------
        public void ShowTitle()
        {
            Phase = Phase.Title; Unpause(); StopAllCoroutines(); ClearMap();
            shelf.position = Vector3.zero;
            for (int i = 0; i < stages.Length; i++) { stages[i].gameObject.SetActive(true); stages[i].contents.gameObject.SetActive(true); stages[i].SetWarmth(Save.GetStars(i) != 0 ? 1f : i <= Save.Unlocked ? .4f : 0f); }
            ball.gameObject.SetActive(false); hud.HideCard(); hud.ShowPlay(false); hud.Fade(0); air.Dread = 0; Sfx.Music("music_title", .45f);
            vcam.Follow = titleTarget; vcam.PreviousStateIsValid = false; aim.Composition.ScreenPosition = new Vector2(0, .015f);
            hud.ShowTitle(true); RefreshTitle();
        }
        public void RefreshTitle()
        {
            bool locked = titleIndex > Save.Unlocked; var s = stages[titleIndex].info;
            hud.SetTitle(s.year, locked ? "아직 얼어 있는 기억" : s.title, Save.GetStars(titleIndex), locked, titleIndex > 0, titleIndex < stages.Length - 1);
            air.Warmth = Save.GetStars(titleIndex) != 0 ? 1f : locked ? .35f : .8f; air.SetStage(s, null, true);
        }
        public void TitleMove(int d)
        {
            int n = Mathf.Clamp(titleIndex + d, 0, stages.Length - 1); if (Phase != Phase.Title || n == titleIndex || hud.SettingsOpen) return;
            titleIndex = n; Sfx.Play("tap", 1.1f); RefreshTitle();
        }
        public void TitleStart()
        {
            if (Phase != Phase.Title || hud.SettingsOpen) return;
            if (titleIndex > Save.Unlocked) { Sfx.Play("bonk", 1.4f, .4f); Kick(.3f); return; }
            Sfx.Play("sting"); Go(titleIndex);
        }
        void Go(int stage) => StartCoroutine(Transition(() => { LoadStage(stage); ShowIntro(); }));
        IEnumerator Transition(System.Action act) { hud.HideCard(); hud.Fade(1); yield return new WaitForSecondsRealtime(.45f); act(); }

        // ---------- 스테이지 ----------
        void ClearMap() { ball.ResetBall(Vector3.up, .5f); if (Map) { Map.gameObject.SetActive(false); Destroy(Map.gameObject); Map = null; } Boss = null; }
        public void LoadStage(int index)
        {
            StopAllCoroutines(); ClearMap(); StageIndex = index;
            // 고른 스노우볼이 원점에 오도록 선반을 밀고, 원본 대신 복제본으로 논다.
            shelf.position = Vector3.left * (index * spacing);
            for (int i = 0; i < stages.Length; i++) { stages[i].gameObject.SetActive(i != index); stages[i].contents.gameObject.SetActive(false); }
            stages[index].contents.gameObject.SetActive(true);
            Map = Instantiate(stages[index], Vector3.zero, Quaternion.identity); Map.name = "Playing - " + stages[index].name; Map.gameObject.SetActive(true);
            stages[index].contents.gameObject.SetActive(false);
            Physics.SyncTransforms();
            ball.gameObject.SetActive(true); ball.ResetBall(Map.spawn.position, .5f); Map.Begin(ball); Map.frost.Begin(); Map.SetWarmth(0);
            air.Warmth = 0; air.Dread = 0; air.SetStage(Map.info, ball.transform, false);
            Energy = 1f; Combo = 0; bestCombo = 0; lost = 0; banked = 0; wish = 0; wishCount = 0; wishing = true; runTime = 0; tapWait = 0; charging = false; Charge = 0;
            Carrots = startCarrots + (Has(Perk.Carrot) ? 1 : 0); hud.SetCarrots(Carrots, Carrots); hud.SetBoss(null, 0, 0); hud.SetCombo(0, 0); hud.SetFrost(0);
        }
        void ShowIntro()
        {
            var s = Map.info; Phase = Phase.Intro; Unpause(); ball.Freeze(true); hud.ShowTitle(false); hud.ShowPlay(false); hud.Fade(0);
            yaw = 0; pitch = 20; orbit.Radius = 9f; aim.Composition.ScreenPosition = Vector2.zero; vcam.Follow = ball.transform; vcam.PreviousStateIsValid = false; Sfx.Music(s.music, .32f);
            hud.Card(s.title, s.intro, ("다음", () => hud.Card("이렇게 해요", s.rule, ("굴러가기!", Begin))));
        }
        void Begin() { hud.HideCard(); hud.ShowPlay(true); ball.Freeze(false); Phase = Phase.Collect; ball.Protect(1.5f); RefreshGoal(); }

        void RefreshGoal()
        {
            var st = new int[3]; string hint = null; int carry = 0; string tail = banked < 3 ? "" : null;
            for (int i = 0; i < 3; i++)
            {
                st[i] = Map.Banked[i] ? 2 : Map.fragments[i].Absorbed ? 1 : 0; if (st[i] == 1) carry++;
                if (st[i] == 0 && hint == null && Map.Awake_[i]) hint = Loc.T(Map.info.memories[i]) + (ball.Radius < Map.fragments[i].need ? Loc.F(" ({0}까지 커지면 품어요)", Hud.Cm(Map.fragments[i].need)) : "") + ": " + Loc.T(Map.info.hints[i]);
            }
            hud.SetSlots(st, Map.info.icons);
            if (Phase == Phase.Boss) return;
            if (wishing) { var w = Map.info.wishes[wish]; hud.SetGoal(Loc.F("마을의 소원 {0}/3", wish + 1) + "\n" + Loc.T(w.text) + "  " + Mathf.Min(wishCount, w.count) + "/" + w.count + (w.kind == WishKind.Size ? "cm" : "")); }
            else hud.SetGoal(carry > 0 ? "기억을 품었어요!\n떨어뜨리기 전에 광장의 트리로!" : hint ?? tail ?? "");
        }

        // ---------- 소원 ----------
        void Count(WishKind kind, string item, int value, bool set = false)
        {
            if (!wishing || Phase != Phase.Collect) return; var w = Map.info.wishes[wish]; if (w.kind != kind || kind == WishKind.Collect && w.item != item) return;
            int before = wishCount; wishCount = set ? Mathf.Max(wishCount, value) : wishCount + value; if (wishCount == before) return;
            if (wishCount < w.count) { RefreshGoal(); return; }
            wishing = false; Map.Wake(wish); var mp = Map.fragments[wish].transform.position; mp.y = 0; Map.frost.Push(Mathf.Max(6f, mp.magnitude + 9f - Map.frost.Radius)); Sfx.Play("bank", 1.15f); air.Flash(.6f); fx.Memory.PlayFeedbacks(); hud.Banner(Loc.F("{0} 깨어남!", Loc.T(Map.info.memories[wish]))); AddEnergy(.4f); RefreshGoal();
        }
        public void OnImpBroken() => Count(WishKind.Imps, null, 1);

        // ---------- 품기와 콤보 ----------
        public void Absorb(Item it)
        {
            bool air = it.Airborne && !it.consumed || it.consumed; float need = it.need; bool frag = it.fragment >= 0; string cry = it.cry; var at = ball.Pos + Vector3.up * (ball.Radius + .6f);
            foreach (var o in Map.Items) if (o && !o.Absorbed && o.support == it) o.Toss(Vector3.up * 6f);
            float bonus = 1f; if (it.consumed) OnImpBroken(); else Count(WishKind.Collect, it.kind, 1);
            if (air && !frag)
            {
                Combo++; comboLeft = comboTime; if (!it.consumed) Count(WishKind.Catch, null, 1); Count(WishKind.Combo, null, Combo, true); bestCombo = Mathf.Max(bestCombo, Combo); bonus = 1f + Mathf.Min(Combo, 10) * .15f;
                int[] scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 }; Sfx.Play("catch", Mathf.Pow(2f, scale[Mathf.Min(Combo - 1, 10)] / 12f) * .8f, .5f, 0f);
                fx.Catch.PlayFeedbacks(); hud.SetCombo(Combo, 1f); sparkle.transform.position = ball.Pos; sparkle.Emit(10);
                if (Combo % 5 == 0) { hud.Float(Loc.F("{0}연속 낚아채기!", Combo), at + Vector3.up, Palette.Gold, 52); Sfx.Play("sting", 1.2f, .4f); AddEnergy(.15f); }
            }
            else Sfx.Play("pop", Mathf.Clamp(1.6f - need * .4f, .5f, 1.6f), .6f);
            ball.Attach(it, bonus); Count(WishKind.Size, null, Mathf.RoundToInt(ball.Radius * 200f), true); if (!wishing) RefreshGoal(); AddEnergy((.012f + Mathf.Min(need, 2f) * .028f) * (air ? 1.4f : 1f));
            hud.PopSize();
            if (cry.Length > 0) hud.Float(cry, at, Palette.Cream, need > 1f ? 40 : 30);
            if (need > 1.1f && need < 40f) { Kick(.4f); fx.BigGulp.PlayFeedbacks(); }
            if (!frag) return;
            Sfx.Play("sting"); fx.Memory.PlayFeedbacks(); air_flash(); Confetti(ball.Pos, 30); hud.Float(Map.info.memories[it.fragment] + "!", at + Vector3.up, Palette.Gold, 56); RefreshGoal();
        }
        void air_flash() => air.Flash(.9f);
        public void OnFragmentDropped(Item it) { hud.Float(Loc.F("앗, {0}! 떨어뜨렸어요", Loc.T(Map.info.memories[it.fragment])), ball.Pos + Vector3.up * 3f, Palette.Red, 40); RefreshGoal(); }
        public void AddEnergy(float v) { if (v > 0 && Has(Perk.Glitter)) v *= 1.4f; Energy = Mathf.Clamp(Energy + v, 0, maxEnergy); }
        public void BreakCombo() { Combo = 0; hud.SetCombo(0, 0); }

        // ---------- 흔들기 ----------
        public void PressShake()
        {
            if (hud.SettingsOpen) return;
            if (Phase == Phase.Title) { TitleStart(); return; }
            if (hud.CardOpen) { hud.PressPrimary(); return; }
            if (!WorldLive) return;
            charging = true; Charge = 0;
        }
        public void ReleaseShake()
        {
            if (!charging) return;
            charging = false; time.NormalTimeScale = Paused ? 0 : 1; float c = Charge; Charge = 0; aimArrow.gameObject.SetActive(false);
            if (!WorldLive) return;
            if (c >= bigHold && Energy >= 1f) BigShake(ShakeDir()); else Tap();
        }
        Vector3 ShakeDir() { var d = ball.WishDir(); return d.sqrMagnitude > .1f ? d.normalized : Vector3.zero; }

        public void Tap()
        {
            if (tapWait > 0) return;
            if (Energy < tapCost) { hud.Warn("눈가루가 부족해요. 물건을 품어 모아요"); Sfx.Play("click", .6f); return; }
            Energy -= tapCost; tapWait = .55f; Kick(.7f); fx.Tap.PlayFeedbacks(); Sfx.Play("tap");
            ball.Launch(new Vector3(ball.Velocity.x, 9f, ball.Velocity.z)); snowBurst.transform.position = ball.Flat; snowBurst.Emit(50); Map.Tap(8f + ball.Radius * 1.5f);
        }
        public void BigShake(Vector3 dir)
        {
            Energy -= 1f; tapWait = .8f; Kick(2.4f, dir); fx.ShakeGlobe.PlayFeedbacks(); Sfx.Play("bigshake", 1f, .9f); Sfx.Duck(.12f); air.Storm();
            ball.Launch(ball.Velocity * .5f + dir * 5f + Vector3.up * 9f); ball.Protect(.6f); Map.BigShake(dir);
            int n = 6 + Mathf.RoundToInt(ball.Radius * 2f);
            if (Loose(false) < 230) for (int i = 0; i < n; i++) Rain(i % 4 == 0 ? assets.gifts : assets.candies, 5f, 15f);
            MMTimeScaleEvent.Trigger(MMTimeScaleMethods.For, .4f, .45f, true, 8f, false);
            int cries = 0; string[] say = { "또 흔들었어?!", "으아아악!", "멀미 나!", "꽉 잡아!" };
            foreach (var it in Map.Items) if (it && cries < 3 && !it.Absorbed && it.need < .9f && it.GetComponent<Walker>() && (it.transform.position - ball.Pos).sqrMagnitude < 400f) hud.Float(say[Random.Range(0, say.Length)], it.transform.position + Vector3.up * (2f + cries++), Palette.Cream, 28);
        }
        /// <summary>아직 품지 않은 물건의 수. inside면 서리 안쪽의 품을 수 있는 것만 센다.</summary>
        int Loose(bool inside)
        {
            int n = 0; foreach (var it in Map.Items) if (it && !it.Absorbed && it.gameObject.activeInHierarchy && (!inside || it.need < ball.Radius && it.fragment < 0 && !Map.frost.Covers(it.transform.position))) n++; return n;
        }
        void Rain(GameObject[] from, float near, float far)
        {
            var o = Random.insideUnitCircle.normalized * Random.Range(near, far); var p = ball.Flat + new Vector3(o.x, 0, o.y); p = Vector3.ClampMagnitude(p, Mathf.Min(Map.radius, Map.frost.Radius) - 4f); if (p.magnitude < 5f) p = p.normalized * 6f + Vector3.right * .1f;
            Map.Spawn(from[Random.Range(0, from.Length)], p + Vector3.up * Random.Range(11f, 17f), Vector3.down * 2f);
        }

        // ---------- 트리에 기억 되돌리기 ----------
        void TryBank()
        {
            if (Phase != Phase.Collect || ball.Flat.magnitude > 8.5f + ball.Radius) return;
            for (var f = ball.TakeFragment(); f; f = ball.TakeFragment())
            {
                f.transform.SetParent(Map.contents, true); Map.Banked[f.fragment] = true; banked++; StartCoroutine(FlyToTree(f, banked));
                Map.frost.Push(8f); AddEnergy(.5f); wish = banked; wishCount = 0; wishing = banked < 3; Map.SetWarmth(banked * .22f); air.Warmth = banked * .22f; air.Flash(1f); Sfx.Play("bank"); fx.Memory.PlayFeedbacks();
                hud.Float(Loc.F("{0}, 제자리로!", Loc.T(Map.info.memories[f.fragment])), Vector3.up * 6f, Palette.Gold, 52);
            }
            RefreshGoal();
            if (banked >= 3) StartCoroutine(BossSoon());
        }
        IEnumerator FlyToTree(Item f, int n)
        {
            var a = f.transform.position; var s = f.transform.localScale; float ang = n * 2.1f; var b = new Vector3(Mathf.Cos(ang) * 1.9f, 4.4f + n * 1.6f, Mathf.Sin(ang) * 1.9f);
            for (float t = 0; t < 1f && f; t += Time.deltaTime / 1.1f) { float e = 1 - (1 - t) * (1 - t); f.transform.position = Vector3.Lerp(a, b, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 3f; f.transform.localScale = s; f.transform.Rotate(0, 400f * Time.deltaTime, 0); yield return null; }
            Confetti(b, 25);
        }
        IEnumerator BossSoon()
        {
            hud.SetGoal("기억이 다 모였어요…\n그런데 땅이 울려요?"); yield return new WaitForSeconds(2f);
            if (Phase == Phase.Collect) StartBoss();
        }
        public void StartBoss()
        {
            Phase = Phase.Boss; var s = Map.info; hud.HideSlots(); hud.SetGoal(s.bossHint); air.Dread = 1; Sfx.Play("roar"); Sfx.Music("music_boss", .36f); Kick(1.2f);
            Map.frost.Push(20f); Map.frost.Floor = 24f; Map.frost.SpeedScale = 1.4f; safeRadius = Mathf.Max(.9f, ball.Radius * .7f); Energy = Mathf.Max(Energy, 1.5f); supply = 4f;
            var d = -ball.Flat; d = d.sqrMagnitude < 1f ? Vector3.forward : d.normalized;
            Boss = Instantiate(s.bossPrefab, d * 16f, Quaternion.LookRotation(-d), Map.transform).GetComponent<Boss>(); Map.Add(Boss); Boss.Enter(s.bossHp, ball.Radius);
            hud.Banner(s.bossName);
        }
        public void BossDefeated() { StartCoroutine(Restore()); }

        // ---------- 실패 ----------
        public void LoseCarrot(string why)
        {
            if (!WorldLive) return;
            Carrots--; lost++; hud.SetCarrots(Carrots, startCarrots + (Has(Perk.Carrot) ? 1 : 0)); snowBurst.transform.position = ball.Pos; snowBurst.Emit(200); BreakCombo();
            if (Carrots <= 0) { GameOver(why); return; }
            ball.Spill(99, true);
            float r = Phase == Phase.Boss ? safeRadius : Mathf.Max(.6f, .5f + banked * .15f); var p = Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * 7f;
            if (Boss) { p = -Boss.transform.position; p.y = 0; p = p.normalized * 9f; }
            ball.SetRadius(r); ball.Place(p + Vector3.up * (r + 2f)); ball.Protect(3f); AddEnergy(.5f);
            hud.Float(Loc.F("{0}! 당근 {1}개 남음", Loc.T(why), Carrots), p + Vector3.up * 4f, Palette.Red, 46); Sfx.Play("gameover", 1.3f, .5f); fx.Hurt.PlayFeedbacks(); RefreshGoal();
        }
        public void GameOver(string why)
        {
            if (!WorldLive) return;
            Phase = Phase.Over; ball.Freeze(true); Sfx.Play("gameover"); Sfx.Music("music_title", .2f); Quiet(); air.Dread = 0; air.Warmth = 0; hud.ShowPlay(false); int k = StageIndex;
            hud.Card("다시 하얗게…", Loc.F("{0}.\n\n하지만 괜찮아요.\n스노우볼은 몇 번이고 다시 흔들 수 있으니까요.", Loc.T(why)), ("다시 도전", () => Go(k)), ("창가로", ToTitle));
        }
        void Quiet() { Sfx.Loop("frost_loop", 0); hud.SetCold(false); time.NormalTimeScale = 1; aimArrow.gameObject.SetActive(false); charging = false; }

        // ---------- 복원 ----------
        IEnumerator Restore()
        {
            Phase = Phase.Restore; Quiet(); hud.SetBoss(null, 0, 0); hud.SetGoal("기억이 제자리로 돌아가요"); Sfx.Play("victory"); Sfx.Music("music_title", .5f); air.Dread = 0; air.Warmth = 1; Map.frost.Floor = 60f;
            foreach (var i in Map.Imps) if (i) i.Shatter();
            foreach (var p in Map.GetComponentsInChildren<Projectile>()) Destroy(p.gameObject);
            for (float t = 0; t < 1.3f; t += Time.deltaTime) { Map.frost.Tick(Time.deltaTime, ball); hud.SetCold(false); yield return null; }
            ball.Freeze(true); titleTarget.position = Vector3.up * 5f; vcam.Follow = titleTarget; pitch = 24f; var items = ball.ReleaseAll();
            foreach (var it in Map.Items) if (it && !it.Absorbed && it.fragment < 0 && it.gameObject.activeInHierarchy && (it.transform.position - it.HomePos).sqrMagnitude > .5f) { it.Absorb(); items.Add(it); }
            int c = items.Count; var from = new Vector3[c]; var rot = new Quaternion[c]; var sc = new Vector3[c];
            for (int i = 0; i < c; i++) { from[i] = items[i].transform.position; rot[i] = items[i].transform.rotation; sc[i] = items[i].transform.localScale; }
            float r0 = ball.Radius; int landed = 0;
            for (float t = 0; t < 4.2f; t += Time.deltaTime)
            {
                ball.SetRadius(Mathf.Lerp(r0, .8f, t / 3f)); ball.transform.position = new Vector3(ball.Pos.x, ball.Radius, ball.Pos.z); int done = 0;
                for (int i = 0; i < c; i++)
                {
                    if (!items[i]) continue;
                    float k = Mathf.Clamp01((t - 1.8f * i / c) / 2.2f); if (k >= 1) done++; float e = 1 - (1 - k) * (1 - k) * (1 - k); var tr = items[i].transform;
                    var home = items[i].HomePos; home.y = Mathf.Min(home.y, 6f) * (home.y > 10f ? 0 : 1);
                    tr.position = Vector3.Lerp(from[i], home, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 9f; tr.rotation = Quaternion.Slerp(rot[i], items[i].HomeRot, e); tr.localScale = Vector3.Lerp(sc[i], items[i].HomeScale, e);
                }
                if (done > landed + 4) { landed = done; Sfx.Play("pop", .8f + .8f * done / c, .4f); }
                Map.SetWarmth(.66f + .34f * t / 4.2f); yaw += Time.deltaTime * 14f; yield return null;
            }
            Map.SetWarmth(1); air.Flash(1.2f); fx.Memory.PlayFeedbacks(); Sfx.Play("bank"); Kick(.6f);
            for (int i = 0; i < 4; i++) { Confetti(Quaternion.Euler(0, i * 90, 0) * Vector3.forward * 6f + Vector3.up * 4, 50); yield return new WaitForSeconds(.3f); }
            yield return new WaitForSeconds(.8f);

            Phase = Phase.Outro; hud.ShowPlay(false); int stars = 1 | (lost == 0 ? 2 : 0) | (bestCombo >= 10 ? 4 : 0);
            Save.AddStars(StageIndex, stars); Save.Unlocked = Mathf.Max(Save.Unlocked, Mathf.Min(StageIndex + 1, stages.Length - 1)); PlayerPrefs.Save();
            var span = System.TimeSpan.FromSeconds(runTime); string rec = Loc.F("{0}분 {1}초   ·   최고 {2}연속", (int)span.TotalMinutes, span.Seconds, bestCombo);
            hud.Result("되찾은 기억", Map.info.outro, stars, new[] { "기억 복원", "당근 지키기", "10연속 낚아채기" }, rec, ("계속", AfterResult));
        }
        void AfterResult()
        {
            var left = new List<Perk>(); foreach (Perk p in System.Enum.GetValues(typeof(Perk))) if (!Has(p)) left.Add(p);
            for (int i = 0; i < left.Count; i++) { int j = Random.Range(i, left.Count); (left[i], left[j]) = (left[j], left[i]); }
            if (StageIndex >= stages.Length - 1) { titleIndex = StageIndex; hud.Card("창가의 겨울", "세 개의 크리스마스가 돌아왔어요.\n할머니가 창문을 열고 미소 지어요.\n\n\"얘, 거기 있었구나.\"\n\n메리 크리스마스!", ("창가로", ToTitle)); return; }
            titleIndex = StageIndex + 1; int next = StageIndex + 1;
            if (left.Count == 0) { Go(next); return; }
            hud.ChoosePerk(left.GetRange(0, Mathf.Min(3, left.Count)), p => { Perks.Give(p); PlayerPrefs.Save(); Sfx.Play("bank"); Go(next); });
        }
        public void ToTitle() => StartCoroutine(Transition(ShowTitle));

        // ---------- 공용 효과 ----------
        public void Kick(float force, Vector3 dir = default)
        {
            var v = dir.sqrMagnitude > .1f ? cam.transform.InverseTransformDirection(dir) * .8f + Vector3.down * .5f : new Vector3(Random.Range(-.5f, .5f), -1f, 0);
            impulse.GenerateImpulseWithVelocity(v * force * (.5f + (ball ? ball.Radius * .22f : 0)));
        }
        public void Confetti(Vector3 p, int n) { confetti.transform.position = p; confetti.Emit(n); }
        public void Burst(Vector3 p, int n, bool ice) { var b = ice ? iceBurst : snowBurst; b.transform.position = p; b.Emit(n); }

        public bool Target(out Vector3 p)
        {
            p = Vector3.zero;
            if (Phase == Phase.Boss) { if (!Boss) return false; p = Boss.transform.position; return true; }
            if (Phase != Phase.Collect) return false;
            float best = float.MaxValue; bool carry = false;
            for (int i = 0; i < 3; i++)
            {
                var f = Map.fragments[i]; if (Map.Banked[i]) continue; if (f.Absorbed) { carry = true; continue; }
                if (!f.gameObject.activeInHierarchy) continue;
                float d = (f.transform.position - ball.Pos).sqrMagnitude; if (d < best) { best = d; p = f.transform.position; }
            }
            if (carry && (best == float.MaxValue || ball.Flat.sqrMagnitude < best)) { p = Vector3.zero; return true; }
            return best < float.MaxValue;
        }

        void SetPaused(bool on)
        {
            Paused = on; time.NormalTimeScale = on ? 0 : 1; charging = false; Charge = 0; aimArrow.gameObject.SetActive(false); int k = StageIndex;
            if (on) hud.Card("잠깐 멈춤", Map.info.rule, ("계속하기", () => SetPaused(false)), ("다시 시작", () => Go(k)), ("창가로", ToTitle)); else hud.HideCard(); hud.CardSettings(on);
        }
        /// <summary>언어를 바꾸면 지금 떠 있는 글도 바로 바꾼다.</summary>
        public void OnLanguage()
        {
            if (Phase == Phase.Title) { RefreshTitle(); return; }
            if (Paused) SetPaused(true);
            if (Phase == Phase.Boss) hud.SetGoal(Map.info.bossHint); else if (Phase == Phase.Collect) RefreshGoal();
        }
        void Unpause() { Paused = false; time.NormalTimeScale = 1; }

        void Update()
        {
            bool live = WorldLive, locked = live && !hud.CardOpen; float dt = Time.deltaTime, un = Time.unscaledDeltaTime;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked; Sfx.Tick();
            var mv = move.ReadValue<Vector2>();
            if (Phase == Phase.Title) { if (Mathf.Abs(mv.x) > .5f && Mathf.Abs(lastMove.x) <= .5f) TitleMove(mv.x > 0 ? 1 : -1); }
            lastMove = mv;
            if (live && mv.sqrMagnitude > .001f || !Driven) ball.Move = live ? mv : Vector2.zero;
            if (live)
            {
                var l = look.ReadValue<Vector2>() * lookSpeed; yaw += l.x; pitch = Mathf.Clamp(pitch - l.y, 6, 70);
                runTime += dt; tapWait -= dt; Energy = Mathf.Min(maxEnergy, Energy + dt * idleEnergy * (Phase == Phase.Boss ? 1.6f : 1f));
                if (comboLeft > 0f && (comboLeft -= dt) <= 0f) BreakCombo(); else if (Combo > 0) hud.SetCombo(Combo, comboLeft / comboTime);
                if (charging) { Charge += un; if (Charge > .18f) time.NormalTimeScale = .35f; }
                bool ready = charging && Charge >= bigHold && Energy >= 1f; if (aimArrow.gameObject.activeSelf != ready) { aimArrow.gameObject.SetActive(ready); if (ready) Sfx.Play("tap", 1.5f, .4f); }
                if (ready)
                {
                    var d = ShakeDir(); bool any = d != Vector3.zero; aimArrow.position = ball.Flat + Vector3.up * .12f + d * (ball.Radius + 2.6f); aimArrow.localScale = Vector3.one * (any ? 1f + ball.Radius * .5f : .01f);
                    if (any) aimArrow.rotation = Quaternion.LookRotation(d);
                }
                Map.Tick(dt); if (!WorldLive) return;
                TryBank();
                if (Phase == Phase.Boss && Boss) { hud.SetBoss(Map.info.bossName, Boss.Hp, Boss.MaxHp); if ((supply -= dt) < 0f) { supply = 6f; if (Loose(false) < 240) for (int i = 0; i < 4; i++) Rain(i == 0 ? assets.gifts : assets.candies, 4f, 14f); } }
                if (Phase == Phase.Collect && (supply -= dt) < 0f) { supply = 5f; if (Loose(true) < 24) for (int i = 0; i < 5; i++) Rain(i < 2 ? assets.gifts : assets.candies, 4f, 12f); }   // 가까이에 품을 것이 모자라면 하늘에서 채워 준다
                if ((sparkWait -= dt) < 0f)
                {   // 지금 낚아챌 수 있는 것에 금빛이 돈다
                    sparkWait = .07f; int n = 0; var ep = new ParticleSystem.EmitParams();
                    foreach (var it in Map.Items) { if (!it || !it.Airborne || it.Absorbed || it.NeedNow > ball.Radius) continue; ep.position = it.transform.position + Random.insideUnitSphere * .5f * (.6f + it.need); sparkle.Emit(ep, 1); if (++n > 36) break; }
                }
                hud.SetEnergy(Energy / maxEnergy, charging ? Mathf.Clamp01(Charge / bigHold) : 0f, Energy >= 1f); hud.SetFrost(1f - Mathf.InverseLerp(Map.frost.loseAt, Map.radius, Map.frost.Radius));
            }
            bool title = Phase == Phase.Title;
            if (title) { titleX = Mathf.Lerp(titleX, titleIndex * spacing, 1f - Mathf.Exp(-4f * un)); titleTarget.position = new Vector3(titleX, 2f, 0); }
            yaw = Mathf.Repeat(yaw + 180f, 360f) - 180f;
            float want = title ? 212f : Phase == Phase.Restore || Phase == Phase.Outro ? 36f : 5.5f + ball.Radius * 5f + (charging && Charge > .18f ? 3f + ball.Radius * 1.5f : 0f) + (Phase == Phase.Boss ? 3f : 0f);
            orbit.Radius = title ? want : Mathf.Lerp(Mathf.Min(orbit.Radius, 60f), want, 1f - Mathf.Exp(-3.5f * un));
            orbit.HorizontalAxis.Value = title ? Mathf.Sin(Time.unscaledTime * .22f) * 11f : yaw; orbit.VerticalAxis.Value = title ? 5f + Mathf.Sin(Time.unscaledTime * .17f) * 2f : pitch;
            aim.TargetOffset = title || vcam.Follow == titleTarget ? Vector3.zero : Vector3.up * (ball.Radius * .9f);
            var lens = vcam.Lens; lens.Dutch = Mathf.Lerp(lens.Dutch, charging && Charge > .18f ? -ball.Move.x * 7f + Mathf.Sin(Time.unscaledTime * 38f) * .7f : 0f, 1f - Mathf.Exp(-9f * un)); vcam.Lens = lens;
        }
        /// <summary>자동 점검이 눈덩이를 대신 몰 때만 켠다.</summary>
        public static bool Driven;
    }
}
