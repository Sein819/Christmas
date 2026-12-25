using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>플레이어 눈덩이. 굴러서 커지고, 자기보다 작은 것을 품는다.</summary>
    public class Snowball : MonoBehaviour
    {
        public const float MeltAt = .42f;
        [Header("조작감")]
        public float acceleration = 26f;
        public float baseSpeed = 7f, speedPerSize = 2.4f;
        public float dashSpeed = 13f, dashWait = 1.5f;
        [Tooltip("할머니의 방에서 구르는 빠르기")] public float roomSpeed = 4.8f;
        [Header("성장")]
        [Tooltip("한 번 품을 때 부피가 늘어나는 비율")] public float growth = .2f;
        [Tooltip("이 크기에 가까울수록 더디게 자란다(반지름 m)")] public float softLimit = 4.1f;
        [Header("깎임")]
        [Tooltip("맞았을 때 줄어드는 양의 비율. 1이면 원래대로, 0이면 안 줄어든다")] public float hurtScale = .45f;
        [Tooltip("한 번에 줄어들 수 있는 최대 반지름(m)")] public float hurtMax = .28f;
        [Header("연결")]
        public Rigidbody rb; public SphereCollider sphere; public Transform visual, spin, shell; public ParticleSystem powder;

        public float Radius { get; private set; } = .5f;
        public float Speed => new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;
        public Vector3 Velocity => rb.linearVelocity;
        public Vector3 Pos => transform.position;
        public Vector3 Flat { get { var p = transform.position; p.y = 0; return p; } }
        public bool Grounded => Game.I && Game.I.Room ? floor : transform.position.y < Radius + .35f;
        bool floor;
        public bool Dashing => dashTime > 0f;
        public bool Safe => invul > 0f;
        public readonly List<Item> Held = new List<Item>();
        [System.NonSerialized] public Vector2 Move;

        readonly List<Vector3> dirs = new List<Vector3>();
        readonly MMSpringFloat squash = new MMSpringFloat { Damping = .35f, Frequency = 5f };
        float bonkTimer, dashTime, dashCool, invul, rolled; readonly SnowTracks.Pen pen = new SnowTracks.Pen();

        void Awake() => squash.MoveToInstant(1f);

        public void ResetBall(Vector3 p, float r)
        {
            foreach (var it in Held) if (it) Destroy(it.gameObject);
            Held.Clear(); dirs.Clear(); invul = 0; dashCool = 0; dashTime = 0; Move = Vector2.zero;
            SetRadius(r); Place(p);
        }

        public void SetRadius(float r)
        {
            Radius = Mathf.Clamp(r, .4f, 6f);
            sphere.radius = Radius;
            shell.localScale = Vector3.one * Radius * 2f;
            for (int i = 0; i < Held.Count; i++) if (Held[i]) Held[i].transform.localPosition = dirs[i] * (Radius * .92f);
        }

        public void Place(Vector3 p)
        {
            transform.position = p; rb.position = p; if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            pen.down = false;
        }
        public void Freeze(bool on) { if (on && !rb.isKinematic) rb.linearVelocity = Vector3.zero; rb.isKinematic = on; }
        public void Launch(Vector3 v) { if (!rb.isKinematic) rb.linearVelocity = v; }
        public void Protect(float t) => invul = Mathf.Max(invul, t);

        public Vector3 WishDir()
        {
            var f = Game.I.CameraForward; var r = Vector3.Cross(Vector3.up, f);
            return Vector3.ClampMagnitude(f * Move.y + r * Move.x, 1f);
        }

        public void Dash()
        {
            if (dashCool > 0f || rb.isKinematic || !Game.I.WorldLive) return;
            var d = WishDir(); if (d.sqrMagnitude < .1f) d = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            if (d.sqrMagnitude < .1f) d = Game.I.CameraForward; d.Normalize();
            dashCool = dashWait * (Game.I.Has(Perk.Spring) ? .55f : 1f); dashTime = Game.I.Has(Perk.Runner) ? .7f : .5f;
            rb.linearVelocity = d * ((dashSpeed + (Game.I.Room ? 1f : Radius * 3.4f)) * (Game.I.Has(Perk.Runner) ? 1.3f : 1f)) + Vector3.up * 1.5f;
            squash.Bump(-7f);
            Game.I.Fx.Dash.PlayFeedbacks(); Sfx.Play("dash", 1.2f - Radius * .1f);
            Puff(26);
        }

        void Puff(int n) { powder.transform.position = Pos + Vector3.down * Radius * .7f; powder.Emit(n); }

        /// <summary>얻어맞는다. 눈이 깎이고 품은 것을 흘린다. 무적 중이면 false.</summary>
        public bool Hit(float keep, Vector3 push, int drop, string say = null)
        {
            var gm = Game.I;
            if (invul > 0f || !gm.WorldLive) return false;
            invul = 1.2f;
            keep = Mathf.Lerp(1f, keep, hurtScale); if (gm.Has(Perk.Thick)) keep = Mathf.Lerp(keep, 1f, .5f);
            Spill(drop, drop >= 4);
            SetRadius(Mathf.Max(Radius * keep, Radius - hurtMax)); Launch(push); squash.Bump(12f); Puff(60);
            gm.Fx.Hurt.PlayFeedbacks(); gm.Kick(1f); Sfx.Play("hurt"); gm.BreakCombo();
            if (say != null) gm.Hud.Float(say, Pos + Vector3.up * (Radius + .6f), Palette.Gold, 42);
            if (Radius <= MeltAt) gm.Crumble("눈덩이가 부서졌어요");
            return true;
        }

        /// <summary>1초에 per 비율만큼 녹는다.</summary>
        public void Melt(float per, float dt)
        {
            if (invul > 0f) return;
            if (Game.I.Has(Perk.Thick)) per *= .55f;
            SetRadius(Radius * (1f - per * dt));
            if (Radius <= MeltAt) Game.I.Crumble("눈덩이가 녹아버렸어요");
        }

        public void Spill(int n, bool memory)
        {
            for (int i = Held.Count - 1; i >= 0 && (n > 0 || memory); i--)
            {
                var it = Held[i]; if (!it) { Held.RemoveAt(i); dirs.RemoveAt(i); continue; }
                bool frag = it.fragment >= 0;
                if (frag ? !memory : n <= 0) continue;
                if (frag) memory = false; else n--;
                Held.RemoveAt(i); dirs.RemoveAt(i);
                var o = Random.insideUnitCircle.normalized;
                it.Drop(new Vector3(o.x, 0, o.y) * Random.Range(4f, 7f) + Vector3.up * Random.Range(5f, 8f));
                if (frag) Game.I.OnFragmentDropped(it);
            }
        }

        public Item TakeFragment()
        {
            for (int i = 0; i < Held.Count; i++) if (Held[i] && Held[i].fragment >= 0) { var it = Held[i]; Held.RemoveAt(i); dirs.RemoveAt(i); return it; }
            return null;
        }
        public void Release(Item it) { int i = Held.IndexOf(it); if (i >= 0) { Held.RemoveAt(i); dirs.RemoveAt(i); } }
        /// <summary>품은 것 중 가장 무거운 것을 꺼낸다. 기억과 살아 있는 것은 빼고.</summary>
        public Item TakeHeaviest()
        {
            int k = -1; for (int i = 0; i < Held.Count; i++) if (Held[i] && Held[i].fragment < 0 && !Held[i].Living && Held[i].need >= .3f && (k < 0 || Held[i].need > Held[k].need)) k = i;
            if (k < 0) return null; var it = Held[k]; Held.RemoveAt(k); dirs.RemoveAt(k); return it;
        }
        /// <summary>할머니의 방. 자라지 않고, 바닥의 높이가 제각각이다.</summary>
        void RoomMove(float dt)
        {
            floor = Physics.SphereCast(Pos + Vector3.up * .05f, Radius * .85f, Vector3.down, out _, Radius * .15f + .35f, ~0, QueryTriggerInteraction.Ignore);
            float max = roomSpeed + Radius * 1.6f; var v = rb.linearVelocity; var flat = new Vector3(v.x, 0, v.z); var wish = WishDir();
            if (flat.magnitude < max || Vector3.Dot(flat, wish) < 0) flat += wish * ((acceleration + Radius * 4f) * (floor ? 1f : .7f) * dt);
            float drag = wish.sqrMagnitude > .01f ? .8f : floor ? 3.2f : 1.2f; if (dashTime <= 0f && flat.magnitude > max) drag += 2f; flat *= Mathf.Clamp01(1f - drag * dt); rb.linearVelocity = new Vector3(flat.x, v.y - 12f * dt, flat.z);
        }

        void FixedUpdate()
        {
            var gm = Game.I;
            if (!gm || rb.isKinematic || !gm.WorldLive) return;
            var map = gm.Map; float dt = Time.fixedDeltaTime;
            bonkTimer -= dt; dashTime -= dt; dashCool -= dt; invul -= dt;
            if (gm.Room) { RoomMove(dt); return; }

            bool ice = map.OnIce(Pos), cold = map.frost.Covers(Pos);
            float max = (baseSpeed + Radius * speedPerSize) * (cold ? .6f : 1f);
            var v = rb.linearVelocity; var flat = new Vector3(v.x, 0, v.z); var wish = WishDir();
            float acc = ice ? 5.5f + Radius : acceleration + Radius * 4f;
            if (flat.magnitude < max || Vector3.Dot(flat, wish) < 0) flat += wish * (acc * dt);
            float drag = ice ? .06f : (wish.sqrMagnitude > .01f ? .8f : 2.2f);
            if (dashTime <= 0f && flat.magnitude > max && !ice) drag += 2f;
            flat *= Mathf.Clamp01(1f - drag * dt);

            var p = rb.position; var hp = new Vector3(p.x, 0, p.z); float lim = map.radius - Radius;
            if (hp.magnitude > lim)
            {
                var n = hp.normalized; float o = Vector3.Dot(flat, n);
                rb.position = n * lim + Vector3.up * p.y;
                if (o > 0) { flat -= n * (o * 1.7f); if (o > 7f) Bonk(null, o); }
            }
            rb.linearVelocity = new Vector3(flat.x, v.y - 12f * dt, flat.z);
            if (!ice && !cold && Grounded && Radius < 2.2f) SetRadius(Radius + flat.magnitude * dt * .003f);

            bool magnet = gm.Has(Perk.Magnet);
            for (int i = map.Items.Count - 1; i >= 0; i--)
            {
                var it = map.Items[i];
                if (!it) { map.Items.RemoveAt(i); continue; }
                if (!it.CanGrab || Radius < it.NeedNow || !it.gameObject.activeInHierarchy) continue;
                var d = it.transform.position - Pos;
                if (d.sqrMagnitude > (Radius + 12f) * (Radius + 12f)) continue;
                float reach = Radius + (it.Airborne ? .42f : .18f);
                if ((it.col.ClosestPoint(Pos) - Pos).sqrMagnitude < reach * reach) { gm.Absorb(it); continue; }
                if (magnet && it.need < .65f && !it.Flying && it.fragment < 0 && d.magnitude < Radius + 3.5f)
                    it.transform.position = Vector3.MoveTowards(it.transform.position, new Vector3(Pos.x, it.transform.position.y, Pos.z), 7f * dt);
            }
        }

        /// <summary>gm.Absorb가 점수 계산을 마친 뒤 실제로 몸에 붙인다.</summary>
        public void Attach(Item it, float bonus)
        {
            var dir = (it.col.bounds.center - Pos).normalized; if (dir.sqrMagnitude < .1f) dir = Vector3.up;
            float need = it.consumed ? Mathf.Min(it.need, Radius * .55f) : it.need;
            it.Absorb();
            float n = Mathf.Min(need, Radius), slow = Mathf.Clamp(1.2f - Radius / softLimit, .04f, 1f);
            SetRadius(Mathf.Pow(Radius * Radius * Radius + n * n * n * growth * bonus * slow, 1f / 3f));
            squash.Bump(Mathf.Clamp(need * 5f, 2f, 9f));
            powder.transform.position = Pos + dir * Radius; powder.Emit(need > 1f ? 40 : 8);
            if (it.consumed) { Destroy(it.gameObject); return; }
            it.transform.SetParent(spin, true);
            Held.Add(it); dirs.Add(spin.InverseTransformDirection(dir));
            it.transform.localScale *= Mathf.Min(1f, Radius * .8f / Mathf.Max(.2f, need));
            it.transform.localPosition = dirs[dirs.Count - 1] * (Radius * .92f);
            if (Held.Count > 60 && Held[Held.Count - 61] && Held[Held.Count - 61].fragment < 0) Held[Held.Count - 61].gameObject.SetActive(false);
            if (Held.Count > 140)
            {   // 눈 속 깊이 파묻힌 작은 것부터 정리한다
                int k = Held.FindIndex(x => x && !x.gameObject.activeSelf && x.need < .5f && x.fragment < 0 && !x.GetComponent<Walker>());
                if (k >= 0) { Destroy(Held[k].gameObject); Held.RemoveAt(k); dirs.RemoveAt(k); }
            }
        }

        void Bonk(Item it, float speed)
        {
            if (bonkTimer > 0) return;
            bonkTimer = .4f; squash.Bump(8f); Game.I.Kick(Mathf.Clamp(speed * .04f, .15f, .7f)); Sfx.Play("bonk");
            if (it && it.Locked) Game.I.Hud.Float("아직 꽁꽁 얼어 있어요", it.col.ClosestPoint(Pos) + Vector3.up, Palette.Ice, 28);
            else if (it && it.need < 50f) Game.I.Hud.Float(Loc.T(it.rooted ? "흔들어서 뽑아요!" : "아직 커요") + " " + Hud.Cm(it.need), it.col.ClosestPoint(Pos) + Vector3.up, Palette.SnowShade, 28);
        }

        void OnCollisionEnter(Collision c)
        {
            if (!Game.I || !Game.I.WorldLive) return;
            if (c.GetContact(0).normal.y > .6f) { if (c.relativeVelocity.y > 7f) { squash.Bump(-8f); Puff(20); } return; }
            if (c.relativeVelocity.magnitude > 4.5f) Bonk(c.collider.GetComponentInParent<Item>(), c.relativeVelocity.magnitude);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || !Game.I) return;
            squash.UpdateSpringValue(dt);
            float s = Mathf.Clamp(squash.CurrentValue, .6f, 1.5f);
            visual.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
            bool blink = invul > 0f && Game.I.WorldLive && Mathf.Repeat(Time.time * 9f, 1f) < .35f;
            if (shell.gameObject.activeSelf == blink) shell.gameObject.SetActive(!blink);
            var v = rb.isKinematic ? Vector3.zero : new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            if (v.sqrMagnitude > .01f) spin.Rotate(Vector3.Cross(Vector3.up, v.normalized), v.magnitude * dt / Radius * Mathf.Rad2Deg, Space.World);
            var em = powder.emission; em.rateOverTime = Grounded && Game.I.WorldLive ? v.magnitude * 1.5f : 0f;
            powder.transform.position = new Vector3(Pos.x, Game.I.Room ? Pos.y - Radius + .1f : .1f, Pos.z);
            if (Game.I.WorldLive && Game.I.Map && Game.I.Map.tracks) Game.I.Map.tracks.Draw(pen, Pos, Radius * (.56f + .05f * Mathf.Sin(rolled / Radius * 1.7f)), Mathf.Clamp01(.6f + Radius * .2f), Pos.y < Radius + .12f);
            rolled += v.magnitude * dt;
        }

        public List<Item> ReleaseAll()
        {
            var list = new List<Item>();
            foreach (var it in Held) if (it) { it.gameObject.SetActive(true); it.transform.SetParent(Game.I.Map.contents, true); list.Add(it); }
            Held.Clear(); dirs.Clear(); return list;
        }
    }
}
