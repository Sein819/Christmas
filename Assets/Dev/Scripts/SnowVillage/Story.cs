using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 컷신. 대사는 스노우볼의 StageInfo(introLines, outroLines)에 있고 여기서는 카메라와 움직임만 맡는다.
    /// 할머니의 얼굴이나 모습은 나오지 않는다. 기억 속에서는 옅은 노란빛 형체로만, 유리 너머에서는 커다란 빛의 형체와 목소리로만 느껴진다.
    /// </summary>
    public class Story : MonoBehaviour
    {
        public CinemachineCamera cam; public CinemachineBrain brain;
        [Tooltip("노란빛 형체. 일곱 살, 열두 살, 스무 살, 할머니 순서")] public Renderer[] figures = new Renderer[4]; [Tooltip("유리 너머에서 들여다보는 커다란 형체")] public Renderer giant;
        [Tooltip("형체를 따라다니는 빛")] public Light glow; public ParticleSystem motes;
        [Tooltip("유리 너머에서 말할 때 하늘에 번지는 빛")] public Light sky; public Transform halo;

        public bool Playing { get; private set; }
        Game g; Hud hud; bool next, skip; Vector3 ghost, at; float power, voice, step, fade, lean, leanTo, floorY, soft, bob; bool left; GameObject prop; Renderer who; Vector3 faceTo, was; MaterialPropertyBlock block; float mote; Color hue; Coroutine going, leaping;
        /// <summary>마을의 달빛 아래, 할머니의 방, 불 켜진 창문 앞. 어디서나 옅은 노란빛으로 보이도록 자리마다 조금씩 다르다.</summary>
        static readonly Color Moonlit = new Color(1.5f, 1.1f, .36f, .5f), Indoor = new Color(1.12f, .94f, .56f, .24f), Backlit = new Color(.95f, .55f, .1f, .8f);
        /// <summary>유리 너머에서 들여다보는 얼굴 쪽.</summary>
        static readonly Vector3 Sky = new Vector3(0, 66, 86);
        StageMap Map => g.Map; Snowball Ball => g.Ball; Vector3 B => Ball.transform.position;

        void Awake() { Rest(); }
        void Rest() { StopAllCoroutines(); going = leaping = null; Playing = false; next = skip = false; power = voice = 0; glow.intensity = 0; sky.intensity = 0; halo.gameObject.SetActive(false); cam.Priority = -1; if (prop) Destroy(prop); foreach (var f in figures) f.gameObject.SetActive(false); giant.gameObject.SetActive(false); who = null; fade = lean = leanTo = 0; transform.position = Vector3.zero; }
        /// <summary>장면이 바뀌어 컷신을 그만둘 때.</summary>
        public void Abort(Game game) { g = game; hud = g.Hud; Rest(); hud.ShowStory(false); }
        public void Next() { if (hud.Typing) hud.FinishLine(); else next = true; }
        public void Skip() => skip = true;

        void LateUpdate()
        {
            if (!Playing) return; float dt = Time.deltaTime;
            glow.transform.position = ghost + Vector3.up * 1.7f; glow.intensity = Mathf.MoveTowards(glow.intensity, power, dt * 30f);
            if (power > 0f && (mote -= dt) < 0f) { mote = .05f; var ep = new ParticleSystem.EmitParams { position = ghost + Vector3.up * UnityEngine.Random.Range(.2f, 2.2f) + UnityEngine.Random.insideUnitSphere * .5f }; motes.Emit(ep, 1); }
            float want = voice * (1f + .25f * Mathf.Sin(Time.time * 2.3f)); sky.intensity = Mathf.MoveTowards(sky.intensity, want, dt * 160f);
            float k = Mathf.Clamp01(sky.intensity / 90f); if (halo.gameObject.activeSelf != k > .01f) halo.gameObject.SetActive(k > .01f);
            halo.localScale = Vector3.one * (150f * k * (1f + .06f * Mathf.Sin(Time.time * 1.7f))); halo.rotation = Quaternion.LookRotation(halo.position - cam.transform.position) * Quaternion.Euler(-90, 0, 0);
            if (giant.gameObject.activeSelf != k > .01f) giant.gameObject.SetActive(k > .01f); if (k > .01f) Tint(giant, k, 34f, 26f, Moonlit);
            Figure(dt);
        }
        void Tint(Renderer r, float a, float floor, float softness, Color c) { if (block == null) block = new MaterialPropertyBlock(); block.SetColor("_Color", c); block.SetFloat("_Fade", a); block.SetFloat("_Floor", floor); block.SetFloat("_Soft", softness); r.SetPropertyBlock(block); }
        /// <summary>형체를 ghost 자리에 세운다. 움직이면 가는 쪽을 보고, 멈추면 faceTo를 본다.</summary>
        void Figure(float dt)
        {
            if (!who) return; fade = Mathf.MoveTowards(fade, power > 0f ? 1f : 0f, dt * 1.8f); if (fade <= 0f && power <= 0f) { who.gameObject.SetActive(false); who = null; return; }
            var d = ghost - was; was = ghost; d.y = 0; bool moving = d.magnitude > .4f * dt && d.magnitude < 3f; if (moving) faceTo = d; bob = Mathf.MoveTowards(bob, moving ? 1f : 0f, dt * 4f); lean = Mathf.Lerp(lean, leanTo, 1f - Mathf.Exp(-9f * dt)); var t = who.transform; float size = t.localScale.y;
            t.position = ghost + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 6.5f)) * .06f * bob * size); if (faceTo.sqrMagnitude > .0001f) { var want = Quaternion.LookRotation(faceTo) * Quaternion.Euler(-lean, 0, Mathf.Sin(Time.time * 6.5f) * 3.5f * bob + Mathf.Sin(Time.time * 1.3f) * 1.2f); t.rotation = fade < .1f ? want : Quaternion.Slerp(t.rotation, want, 1f - Mathf.Exp(-10f * dt)); }
            Tint(who, fade, floorY, soft, hue);
        }

        // ---------- 틀 ----------
        void Open(bool cut, float blend)
        {
            Playing = true; next = skip = false; brain.DefaultBlend = new CinemachineBlendDefinition(cut ? CinemachineBlendDefinition.Styles.Cut : CinemachineBlendDefinition.Styles.EaseInOut, cut ? 0 : blend); cam.Priority = 50; hud.ShowStory(true);
        }
        void Close(float blend) { brain.DefaultBlend = new CinemachineBlendDefinition(blend <= 0f ? CinemachineBlendDefinition.Styles.Cut : CinemachineBlendDefinition.Styles.EaseInOut, blend); Rest(); hud.ShowStory(false); }
        void Aim(Vector3 p, Vector3 look) { cam.transform.position = p; at = look; cam.transform.rotation = Quaternion.LookRotation(look - p); }
        /// <summary>건물 속에 카메라가 박히지 않도록 위로 비킨다.</summary>
        static Vector3 Free(Vector3 p) { for (int i = 0; i < 12 && Physics.CheckSphere(p, 1f, ~0, QueryTriggerInteraction.Ignore); i++) p.y += 1.2f; return p; }
        static bool Said(string s) => s.Length > 0 && s[0] == '"';

        IEnumerator Shot(Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, float time, string line, Func<Vector3> follow = null)
        {
            if (skip) yield break;
            if (line != null) { hud.Say(line); voice = Said(line) ? 90f : 0f; if (Said(line)) Sfx.Play("sting", .5f, .22f, 0f); time = Mathf.Max(time, 1.3f + Loc.T(line).Length * (Loc.English ? .055f : .1f)); }
            next = false;
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / time); var o = follow != null ? follow() : Vector3.zero; Aim(Vector3.Lerp(p0, p1, k) + o, Vector3.Lerp(l0, l1, k) + o); yield return null;
                if (skip) yield break; if (next && t > .25f) break;
            }
        }
        IEnumerator Dark(Action act) { if (skip) { act(); yield break; } hud.Fade(1); yield return new WaitForSeconds(.4f); act(); hud.Fade(0); }

        // ---------- 움직임 ----------
        // 곁가지 움직임은 모두 이 컴포넌트에서 돌린다. 컷신이 끝나거나 건너뛰면 Rest()가 한꺼번에 멈춘다.
        void Halt(ref Coroutine c) { if (c != null) StopCoroutine(c); c = null; }
        /// <summary>형체의 움직임. 앞의 것이 남아 있으면 멈추고 바꾼다.</summary>
        void Stroll(IEnumerator move) { Halt(ref going); going = StartCoroutine(move); }
        /// <summary>눈덩이의 움직임.</summary>
        void Leap(IEnumerator move) { Halt(ref leaping); leaping = StartCoroutine(move); }
        /// <summary>빛의 형체가 걷는다. 발자국이 남는다.</summary>
        IEnumerator Walk(float speed, bool prints, params Vector3[] to)
        {
            foreach (var p in to) while ((ghost - p).sqrMagnitude > .02f)
            {
                var d = p - ghost; ghost = Vector3.MoveTowards(ghost, p, speed * Time.deltaTime); step += speed * Time.deltaTime;
                if (prints && step > .62f && Map && Map.tracks) { step = 0; left = !left; var side = Vector3.Cross(Vector3.up, d.normalized) * (left ? .17f : -.17f); Map.tracks.Press(ghost + side, .19f, .95f); Map.tracks.Press(ghost + side + d.normalized * .2f, .16f, .9f); Sfx.Play("pop", .55f, .16f); }
                yield return null;
            }
        }
        void Appear(Vector3 p, float light = 16f) { ghost = p; power = light; }
        /// <summary>노란빛 형체가 나타난다. floor 아래는 흐려져 보이지 않는다.</summary>
        void Appear(Vector3 p, float light, int age, Vector3 face, float scale = 1f, float floor = -.15f, float softness = .4f)
        {
            Appear(p, light); if (who) who.gameObject.SetActive(false); who = figures[age]; who.gameObject.SetActive(true); who.transform.localScale = Vector3.one * scale; was = p; face.y = 0; faceTo = face; fade = 0f; lean = leanTo = 0f; floorY = floor; soft = softness; who.transform.SetPositionAndRotation(p, Quaternion.LookRotation(face)); hue = g.Room ? Indoor : Moonlit; Tint(who, 0, floor, softness, hue);
        }
        IEnumerator Hop(int n, float height = .7f)
        { var p = B; for (int i = 0; i < n; i++) { for (float t = 0; t < 1f; t += Time.deltaTime / .42f) { Ball.transform.position = p + Vector3.up * Mathf.Sin(t * Mathf.PI) * height; yield return null; } Ball.transform.position = p; g.Burst(p + Vector3.down * Ball.Radius, 14, false); Sfx.Play("pop", 1.1f + i * .15f, .5f); } }
        void Face(Vector3 toward) { toward.y = 0; if (toward.sqrMagnitude > .01f) Ball.spin.rotation = Quaternion.LookRotation(toward) * Quaternion.Euler(-12, 0, 0); }
        IEnumerator Turn(Vector3 toward) { var a = Ball.spin.rotation; Face(toward); var b = Ball.spin.rotation; for (float t = 0; t < 1; t += Time.deltaTime / .5f) { Ball.spin.rotation = Quaternion.Slerp(a, b, t); yield return null; } }
        void PlaceBall(Vector3 p, float r) { Ball.SetRadius(r); p.y = r; Ball.Place(p); }
        IEnumerator Snowman(Vector3 p, Vector3 look)
        {   // 눈이 저절로 뭉쳐 눈사람이 된다
            prop = Instantiate(g.assets.snowman, p, Quaternion.LookRotation(look), Map.transform); foreach (var c in prop.GetComponentsInChildren<Collider>()) c.enabled = false;
            for (int i = 1; i <= 3; i++) { float a = (i - 1) / 3f, b = i / 3f; g.Burst(p + Vector3.up * b * 1.5f, 26, false); Sfx.Play("pop", .6f + i * .2f, .6f); for (float t = 0; t < 1; t += Time.deltaTime / .45f) { prop.transform.localScale = Vector3.one * Mathf.Lerp(a, b, 1 - (1 - t) * (1 - t)); yield return null; } }
        }
        IEnumerator Memories(string line)
        {
            for (int i = 0; i < 3 && !skip; i++)
            {
                var f = Map.fragments[i]; if (!f.gameObject.activeInHierarchy) continue; var p = f.transform.position + Vector3.up * .6f; var o = -p; o.y = 0; o = o.normalized;
                var from = Free(p + Quaternion.Euler(0, 24, 0) * o * 7f + Vector3.up * 3f); yield return Shot(from, from - (from - p) * .3f, p, p, 1.5f, i == 0 ? line : null);
            }
        }
        House NearHouse() { House best = null; float d = 1e9f; foreach (var h in Map.GetComponentsInChildren<House>()) { float x = (h.transform.position - Map.spawn.position).sqrMagnitude; if (h.name.StartsWith("Town") && x < d) { d = x; best = h; } } return best; }

        // ---------- 시작 ----------
        public IEnumerator Intro(int stage)
        {
            var L = Map.info.introLines; Open(true, 0); Ball.Freeze(true); PlaceBall(Map.spawn.position, .5f); Vector3 b = B; hud.Fade(0);
            if (stage == 0)
            {
                yield return Shot(new Vector3(26, 26, -190), new Vector3(8, 16, -112), new Vector3(0, -4, 0), new Vector3(0, 4, 0), 4f, L[0]);
                yield return Dark(() => Aim(new Vector3(-15, 15, -38), Vector3.up * 3f));
                yield return Shot(new Vector3(-15, 15, -38), new Vector3(-5, 11, -33), Vector3.up * 3f, Vector3.up * 5f, 3.6f, L[1]);
                Face(new Vector3(-3, 0, -4)); Appear(b + new Vector3(8, -b.y, -9), 16f, 0, new Vector3(-1, 0, 1)); Stroll(Walk(2.6f, true, new Vector3(b.x + 4.5f, 0, b.z - 6f), new Vector3(b.x + 1.2f, 0, b.z - 1.7f)));
                yield return Shot(b + new Vector3(-4.6f, 2.4f, -5.2f), b + new Vector3(-2.7f, 1.3f, -3.6f), b + new Vector3(3, 0, -3), b + new Vector3(.5f, .1f, -.6f), 5f, L[2]);
                g.Kick(1.1f); Sfx.Play("roar", .5f, .25f); g.Air.Storm();
                yield return Shot(new Vector3(-7, 9, -23), new Vector3(-6, 8.5f, -20), new Vector3(0, 36, 86), Sky, 4.8f, L[3]);
                power = 0; yield return Memories(L[4]); Face(new Vector3(2.8f, 0, 3.2f));
                yield return Shot(b + new Vector3(2.8f, 1f, 3.2f), b + new Vector3(1.8f, .6f, 2.4f), b, b, 1.4f, L[5], null); 
                StartCoroutine(Turn(Vector3.forward)); Leap(Hop(2)); yield return Shot(b + new Vector3(1.6f, 1.1f, -4.6f), b + new Vector3(0, 2.6f, -7f), b + Vector3.up * .3f, new Vector3(0, 5, 0), 3f, L[6]);
            }
            else if (stage == 1)
            {
                Vector3 c = Map.lakeCenter; Vector3 O(float a, float r) => c + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                var kids = Map.contents.Find("Skaters"); var kid = Map.fragments[2].support; if (kids) kids.gameObject.SetActive(false); if (kid) kid.gameObject.SetActive(false);   // 지금은 혼자다
                yield return Shot(new Vector3(31, 17, 6), new Vector3(24, 11, 10), c, c, 3.8f, L[0]);
                Appear(O(2.4f, 11), 20f, 1, O(1.9f, 10) - O(2.4f, 11)); var arc = new Vector3[14]; for (int i = 0; i < 14; i++) arc[i] = O(2.4f - i * .26f, 11f - i * .25f + Mathf.Sin(i * 1.7f) * .8f); Stroll(Walk(6f, false, arc));
                yield return Shot(new Vector3(8.5f, 3.4f, -5f), new Vector3(6f, 2.2f, -3f), Vector3.up * .8f, Vector3.up * .8f, 4.4f, L[1], () => ghost);
                Halt(ref going); g.Burst(ghost + Vector3.up * .3f, 60, true); g.Kick(.9f); Sfx.Play("bonk", .8f); power = 12f; leanTo = 52f; var q = ghost; var side = (new Vector3(20, 0, 10) - q); side.y = 0; side.Normalize();
                yield return Shot(q + side * 7f + Vector3.up * 2.4f, q + side * 5.5f + Vector3.up * 1.7f, q + Vector3.up * .5f, q + Vector3.up * .5f, 2.4f, L[2]);
                power = 30f; leanTo = 0f; yield return Shot(q + side * 5.5f + Vector3.up * 1.7f, q + side * 5f + Vector3.up * 1.2f, q + Vector3.up * 1f, Sky, 4.8f, L[3]);
                if (kids) kids.gameObject.SetActive(true); if (kid) kid.gameObject.SetActive(true);
                power = 0; yield return Memories(L[4]);
                Face(new Vector3(-2, 0, -3)); yield return Shot(b + new Vector3(-2.6f, 1.2f, -3.9f), b + new Vector3(-1.7f, .7f, -2.7f), b, b, 3f, L[5]);
            }
            else
            {
                var h = NearHouse(); Vector3 hp = h ? h.transform.position : new Vector3(0, 0, -22), f = h ? h.transform.forward : Vector3.forward, r = Vector3.Cross(Vector3.up, f), w = hp + f * 2.3f + r * 1.45f + Vector3.up * 3.85f;
                yield return Shot(new Vector3(6, 33, -46), new Vector3(0, 21, -38), Vector3.up * 2f, Vector3.up * 5f, 4f, L[0]);
                Appear(w + f * .28f - Vector3.up * 1.3f, 22f, 2, f, 1f, w.y - .62f, .3f); hue = Backlit;
                yield return Shot(w + f * 11f + r * 3f + Vector3.up * 2f, w + f * 7f + r * 2f + Vector3.up * .6f, w, w, 3.8f, L[1]);
                StartCoroutine(Knock(w)); yield return Shot(w + f * 5f + r * 1.2f, w + f * 3.8f + r * .8f, w, w, 3f, L[2]);
                yield return Shot(new Vector3(-10, 14, -18), new Vector3(-9, 13, -15), new Vector3(0, 40, 86), Sky, 4.8f, L[3]);
                power = 0; yield return Memories(L[4]);
                Face(new Vector3(2, 0, -3)); Leap(Hop(1)); yield return Shot(b + new Vector3(2.8f, 1.2f, -4f), b + new Vector3(1.8f, .7f, -2.7f), b, b, 3f, L[5]);
            }
            Finish(b);
        }
        void Finish(Vector3 b) { PlaceBall(b, .5f); Face(Vector3.forward); Close(1.1f); }
        IEnumerator Knock(Vector3 w) { yield return new WaitForSeconds(.5f); for (int i = 0; i < 2; i++) { Sfx.Play("tap", .7f, .9f, 0); g.Burst(w, 10, false); g.Kick(.25f); yield return new WaitForSeconds(.42f); } }

        // ---------- 끝 ----------
        public IEnumerator Outro(int stage)
        {
            var L = Map.info.outroLines; Open(false, 1f); hud.ShowPlay(false);
            if (stage == 0)
            {
                var m = Map.fragments[0].transform.position; var o = new Vector3(m.x, 0, m.z).normalized; yield return Shot(m + o * 7f + Vector3.up * 1.5f, m + o * 4.6f + Vector3.up * .4f, m, m, 3.4f, L[0]);
                var b = new Vector3(0, .8f, -13); yield return Dark(() => { PlaceBall(b, .8f); Face(Vector3.back); Aim(b + new Vector3(-6, 3, -8), b); });
                Appear(new Vector3(7, 0, -21), 16f, 0, new Vector3(-1, 0, 1)); Stroll(Walk(3f, true, new Vector3(4.4f, 0, -16), new Vector3(3f, 0, -14.6f))); StartCoroutine(Later(1.8f, Snowman(new Vector3(1.9f, 0, -13), Vector3.back)));
                yield return Shot(b + new Vector3(-6, 3, -8), b + new Vector3(-3, 1.6f, -6), b + Vector3.right, b + new Vector3(1.2f, .4f, 0), 5.2f, L[1]);
                Stroll(Walk(2.6f, true, new Vector3(6, 0, -19), new Vector3(9, 0, -27)));
                yield return Shot(new Vector3(-7, 9, -23), new Vector3(-6, 8.5f, -20), new Vector3(0, 36, 86), Sky, 4.8f, L[2]);
                yield return Shot(b + new Vector3(-3, 3, -9), new Vector3(-6, 17, -38), b, Vector3.up * 5f, 4.6f, L[3]);
            }
            else if (stage == 1)
            {
                var c = Map.lakeCenter; var b = c + new Vector3(0, 0, -15.5f); yield return Dark(() => { PlaceBall(b, .8f); Face(Vector3.forward); prop = Instantiate(g.assets.snowman, c, Quaternion.identity, Map.transform); foreach (var q in prop.GetComponentsInChildren<Collider>()) q.enabled = false; Aim(c + new Vector3(15, 6, -8), c); });
                Stroll(Together(c)); yield return Shot(c + new Vector3(15, 6, -8), c + new Vector3(10, 4, -9), c + Vector3.up, c + Vector3.up, 4f, L[0]);
                yield return Shot(c + new Vector3(-7, 2.6f, -8), c + new Vector3(-5, 2f, -8), c + Vector3.up, c + Vector3.up, 4f, L[1]);
                yield return Shot(c + new Vector3(2, 1.4f, -10), c + new Vector3(1, 1f, -10), c + Vector3.up, Sky, 4.8f, L[2]);
                yield return Shot(b + new Vector3(-2.8f, 1.5f, 5.4f), b + new Vector3(-1.4f, .7f, 3.8f), b, b, 4.4f, L[3]); Halt(ref going);
            }
            else
            {
                var h = NearHouse(); Vector3 hp = h ? h.transform.position : new Vector3(0, 0, -22), f = h ? h.transform.forward : Vector3.forward, r = Vector3.Cross(Vector3.up, f), w = hp + f * 2.3f + r * 1.45f + Vector3.up * 3.85f, b = hp + f * 4.6f;
                Appear(w + f * .28f - Vector3.up * 1.3f, 24f, 2, f, 1f, w.y - .62f, .3f); hue = Backlit; yield return Shot(w + f * 9f + r * 3f, w + f * 6f + r * 1.5f, w, w, 3.4f, L[0]);
                var her = hp + f * 4.3f - r * 1.3f; PlaceBall(b, .6f); Face(her - b); Appear(hp + f * 3.2f - r * .9f, 24f, 2, f); Stroll(Walk(.7f, true, her)); faceTo = r; yield return Shot(b + f * 5.6f + r * 1.6f + Vector3.up * 1.9f, b + f * 4.2f + r * 1f + Vector3.up * 1f, b - r * .5f + Vector3.up * .3f, b - r * .6f + Vector3.up * .3f, 4f, L[1]);
                power = 40f; faceTo = b - her; yield return Shot(b + f * 3.6f + r * 1.3f + Vector3.up * .5f, b + f * 3.2f + r * 1f + Vector3.up * .3f, b - r * .6f + Vector3.up * .3f, b - r * .8f + Vector3.up * .5f, 4.4f, L[2]);
                Face(f); Leap(Hop(5, 1.3f)); g.Confetti(b + Vector3.up * 3f, 60); yield return Shot(b + f * 4f + r + Vector3.up, b + f * 13f + r * 3f + Vector3.up * 8f, b + Vector3.up * .5f, b + Vector3.up * 2f, 4.2f, L[3]); Halt(ref leaping); PlaceBall(b, .6f);
            }
            Close(0f);
        }
        IEnumerator Later(float t, IEnumerator then) { yield return new WaitForSeconds(t); yield return then; }
        IEnumerator Together(Vector3 c)
        {   // 눈사람과 빛의 형체가 손을 잡고 돈다
            Appear(c + Vector3.forward * 1.2f, 26f, 1, Vector3.back); for (float a = 0; ; a += Time.deltaTime * .9f) { var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); ghost = c + d * 1.2f; was = ghost; faceTo = -d; if (prop) prop.transform.SetPositionAndRotation(c - d * 1.1f, Quaternion.LookRotation(d)); yield return null; }
        }

        /// <summary>세 스노우볼을 모두 되찾은 뒤, 다시 창가.</summary>
        public IEnumerator Ending(string[] L)
        {
            Open(true, 0); hud.ShowTitle(false); hud.Fade(0); float x = g.spacing; transform.position = Vector3.right * (3 * x);
            yield return Shot(new Vector3(-10, 30, -150), new Vector3(2 * x, 26, -185), new Vector3(0, 0, 0), new Vector3(2.4f * x, 2, 0), 6f, L[0]);
            yield return Shot(new Vector3(3 * x + 24, 16, -120), new Vector3(3 * x + 8, 10, -74), new Vector3(3 * x, 2, 0), new Vector3(3 * x, 8, 0), 5.5f, L[1]);
            yield return Shot(new Vector3(3 * x + 8, 10, -74), new Vector3(3 * x, 9, -86), new Vector3(3 * x, 8, 0), Vector3.right * (3 * x) + Sky, 5.5f, L[2]);
            Close(0f);
        }

        // ---------- 할머니의 방 ----------
        public IEnumerator RoomIntro(Room r)
        {
            var L = g.Info.introLines; Open(true, 0); Ball.Freeze(true); r.Begin(g); var b = B; var o = r.transform.position; hud.Fade(0); Face(Vector3.back);
            yield return Shot(b + new Vector3(3f, 7f, -16f), b + new Vector3(2f, 3f, -9f), b + Vector3.up * 2f, b, 4f, L[0]);
            yield return Shot(o + new Vector3(16, 26, -30), o + new Vector3(12, 20, 30), o + new Vector3(0, 4, 60), o + new Vector3(0, 6, 150), 5f, L[1]);
            var e = r.goal.position; InBed(e, 30f); yield return Shot(e + new Vector3(9, 9, -30), e + new Vector3(4, 7, -21), e + new Vector3(0, 4, 6), e + new Vector3(0, 7, 8), 4.4f, L[2]); power = 0;
            yield return Shot(b + new Vector3(10, 3, 12), b + new Vector3(9, 4, 15), b + new Vector3(0, 1, 9), new Vector3(o.x - 70, 26, b.z + 4), 4.6f, L[3]);
            Face(new Vector3(1.8f, 0, 3)); Leap(Hop(2)); yield return Shot(b + new Vector3(3f, 1.6f, 5.4f), b + new Vector3(2f, .9f, 3.8f), b, b, 3.4f, L[4]);
            r.Begin(g); Face(Vector3.forward); Close(1.1f);
        }
        /// <summary>침대에 일어나 앉은 할머니. 이불 위로 노란빛 형체만 보인다.</summary>
        void InBed(Vector3 e, float light) => Appear(e + new Vector3(0, -10.5f, 10f), light, 3, Vector3.back, 15f, e.y + .4f, 4f);
        /// <summary>대답. 얼굴은 끝까지 보이지 않는다.</summary>
        public IEnumerator RoomOutro(Room r)
        {
            var L = g.Info.outroLines; Open(false, 1f); hud.ShowPlay(false); var e = r.goal.position; var b = e + new Vector3(0, .8f, -5f); Ball.SetRadius(.8f); Ball.Place(b); Face(Vector3.forward);
            InBed(e, 34f); yield return Shot(b + new Vector3(-7f, 3.4f, -11.5f), b + new Vector3(-5f, 2.4f, -9.5f), b + new Vector3(0, 3f, 6f), b + new Vector3(0, 5f, 10f), 4.6f, L[0]);
            yield return Shot(b + new Vector3(2.6f, 1f, 4f), b + new Vector3(1.8f, .6f, 3.2f), b, b, 6f, L[1]);
            power = 60f; leanTo = -12f; g.Air.Flash(.8f); yield return Shot(b + new Vector3(2.4f, .5f, -6.5f), b + new Vector3(1.6f, .2f, -5.4f), b + new Vector3(0, 4.5f, 8f), b + new Vector3(0, 6f, 9f), 5f, L[2]);
            Leap(Hop(4, 1.1f)); g.Confetti(b + Vector3.up * 3f, 60); yield return Shot(b + new Vector3(0, 1f, 5f), b + new Vector3(.4f, 1.6f, 7f), b + Vector3.up * .4f, b + Vector3.up * .5f, 4.6f, L[3]);
            var gl = r.tinyGlobe.position; Face(new Vector3(-4f, 0, -6.5f)); Leap(Into(b, gl)); yield return Shot(gl + new Vector3(-7f, 4f, -9f), gl + new Vector3(-4f, 3f, -6.5f), gl + Vector3.up * 1.5f, gl + Vector3.up * 2f, 5.4f, L[4]);
            hud.Fade(1); yield return new WaitForSeconds(.5f); Halt(ref leaping); Ball.transform.position = gl + Vector3.up * 1.9f; Close(0f); hud.Fade(0);
        }
        IEnumerator Into(Vector3 a, Vector3 to)
        { yield return new WaitForSeconds(1.2f); for (float t = 0; t < 1f; t += Time.deltaTime / 1.6f) { Ball.transform.position = Vector3.Lerp(a, to + Vector3.up * 1.9f, Mathf.SmoothStep(0, 1, t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 4f; yield return null; } g.Confetti(to + Vector3.up * 3f, 70); g.Air.Flash(1f); Sfx.Play("bank"); }

        // ---------- 플레이 도중의 짧은 장면 ----------
        IEnumerator Brief(IEnumerator scene)
        {
            var v = Ball.Velocity; Ball.Freeze(true); Open(false, .55f); hud.ShowPlay(false); yield return scene; Close(.55f);
            Ball.Freeze(false); Ball.Launch(v * .5f); Ball.Protect(1.3f); hud.ShowPlay(true);
        }
        /// <summary>등불지기가 새 소원을 부탁한다.</summary>
        public IEnumerator Ask(string line) => Brief(AskShot(line));
        IEnumerator AskShot(string line)
        {
            var k = Map.keeper; var p = k.position + Vector3.up * 1.2f; var f = k.forward; var s = k.right;
            yield return Shot(Free(p + f * 5.6f + s * 2.2f + Vector3.up * 2.6f), Free(p + f * 4.4f + s * 1.6f + Vector3.up * 1.9f), p, p, 2f, line);
        }
        /// <summary>등불지기의 불씨가 날아가 얼어붙은 기억을 녹인다.</summary>
        public IEnumerator Wake(int i, string line, Action melt) => Brief(WakeShot(i, line, melt));
        IEnumerator WakeShot(int i, string line, Action melt)
        {
            var k = Map.keeper; var a = k.position + k.right * .5f + Vector3.up * .2f; var f = Map.fragments[i].transform; bool hidden = !f.gameObject.activeInHierarchy; var t = f.position; var o = -t; o.y = 0; o = o.sqrMagnitude < 1f ? Vector3.back : o.normalized;
            var end = Free(t + Quaternion.Euler(0, 20, 0) * o * 7.5f + Vector3.up * 3.2f); var from = k.position + k.forward * 5f + Vector3.up * 2.4f; Appear(a, 24f); hud.Say(line); Sfx.Play("sting", 1.3f, .4f); next = false;
            for (float u = 0; u < 1f && !skip && !(next && u > .3f); u += Time.deltaTime / 1.9f)
            {
                float e = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .95f, u)); ghost = Vector3.Lerp(a, t, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 9f; var mid = Vector3.Lerp(from, end, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 12f; Aim(mid, Vector3.Lerp(a + Vector3.up, t + Vector3.up * .5f, e)); yield return null;
            }
            ghost = t; Aim(end, t + Vector3.up * .5f); melt(); if (!skip) { g.Air.Flash(.7f); g.Kick(.4f); }
            for (float u = 0; u < 1.1f && !skip; u += Time.deltaTime) { Aim(Vector3.Lerp(end, end - (end - t) * .15f, u), t + Vector3.up * .5f); yield return null; }
        }
        /// <summary>보스를 잠깐 비춘다.</summary>
        public IEnumerator Meet(Transform boss, float size, string name) => Brief(MeetShot(boss, size, name));
        IEnumerator MeetShot(Transform boss, float size, string name)
        {
            var p = boss.position + Vector3.up * size; var f = boss.forward; var s = boss.right; g.Kick(1f);
            yield return Shot(p + f * size * 5.5f + s * size * 2f - Vector3.up * size * .5f, p + f * size * 4.2f + s * size, p, p, 2.2f, name);
        }
    }
}
