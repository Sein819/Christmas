using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>플레이어 눈덩이. 굴러서 커지고, 자기보다 작은 것을 품는다.</summary>
    public class Snowball : MonoBehaviour
    {
        public float Radius { get; private set; } = .5f;
        public float Speed => new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).magnitude;
        public Vector3 Velocity => rb.linearVelocity;
        public readonly List<Item> Held = new List<Item>();
        public float DashCooldown { get; private set; }
        public Vector2 Move;

        Rigidbody rb;
        SphereCollider sphere;
        Transform visual, spin, shell, trail;
        TrailRenderer trailLine;
        ParticleSystem powder;
        readonly List<Vector3> dirs = new List<Vector3>();
        readonly MMSpringFloat squash = new MMSpringFloat { Damping = .35f, Frequency = 5f };
        float bonkTimer, dashTime;

        public void Build()
        {
            sphere = gameObject.AddComponent<SphereCollider>();
            sphere.material = new PhysicsMaterial("Slick") { dynamicFriction = 0, staticFriction = 0, bounciness = .1f, frictionCombine = PhysicsMaterialCombine.Minimum };
            rb = gameObject.AddComponent<Rigidbody>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.mass = 50f;

            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
            spin = new GameObject("Spin").transform; spin.SetParent(visual, false);
            shell = Kit.Part(spin, Kit.Ball, Kit.Mat(Palette.Snow), Vector3.zero, Vector3.one).transform;
            var coal = Kit.Mat(Palette.Ink);
            Kit.Part(shell, Kit.Ball, coal, new Vector3(-.16f, .12f, .44f), Vector3.one * .1f);
            Kit.Part(shell, Kit.Ball, coal, new Vector3(.16f, .12f, .44f), Vector3.one * .1f);
            Kit.Part(shell, Kit.Cone, Kit.Mat(Palette.Orange), new Vector3(0, 0, .46f), new Vector3(.12f, .3f, .12f), new Vector3(90, 0, 0));

            trail = new GameObject("Trail").transform;
            trail.SetParent(transform.parent, false);
            trail.rotation = Quaternion.Euler(90, 0, 0);
            trailLine = trail.gameObject.AddComponent<TrailRenderer>();
            trailLine.alignment = LineAlignment.TransformZ;
            trailLine.time = 6f; trailLine.minVertexDistance = .3f;
            trailLine.sharedMaterial = Kit.Mat(Palette.SnowShade); trailLine.generateLightingData = true; trailLine.numCornerVertices = 3;
            trailLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            powder = Kit.Particles(transform.parent, "Powder", Kit.Mat(Palette.Snow), .22f, .7f, 3.5f, 1f);
            var shape = powder.shape; shape.shapeType = ParticleSystemShapeType.Hemisphere; shape.radius = .3f;
            powder.transform.rotation = Quaternion.Euler(-90, 0, 0);
            powder.Play();

            squash.MoveToInstant(1f);
            SetRadius(.5f);
        }

        public void SetRadius(float r)
        {
            Radius = Mathf.Clamp(r, .45f, 6f);
            sphere.radius = Radius;
            shell.localScale = Vector3.one * Radius * 2f;
            for (int i = 0; i < Held.Count; i++) if (Held[i]) Held[i].transform.localPosition = dirs[i] * (Radius * .92f);
            trailLine.widthMultiplier = Radius * 1.3f;
        }

        public void Place(Vector3 p)
        {
            transform.position = p; rb.position = p; rb.linearVelocity = Vector3.zero;
            trailLine.Clear();
        }

        public void Freeze(bool on)
        {
            if (on) rb.linearVelocity = Vector3.zero;
            rb.isKinematic = on;
        }

        public void Launch(Vector3 v) { if (!rb.isKinematic) rb.linearVelocity = v; }

        public void Dash()
        {
            if (DashCooldown > 0f || rb.isKinematic || !Game.I.WorldLive) return;
            var d = WishDir();
            if (d.sqrMagnitude < .1f) d = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z).normalized;
            if (d.sqrMagnitude < .1f) d = Game.I.CameraForward;
            DashCooldown = 1.6f; dashTime = .45f;
            rb.linearVelocity = d * (13f + Radius * 3.5f) + Vector3.up * 1.5f;
            squash.Bump(-7f);
            Game.I.Fx.Dash.PlayFeedbacks();
            Sfx.Play("dash", 1f / Mathf.Sqrt(Radius + .5f) + .3f);
            powder.transform.position = transform.position + Vector3.down * Radius * .8f;
            powder.Emit(24);
        }

        /// <summary>타격으로 눈이 깎인다. 너무 작으면 false.</summary>
        public bool Damage(float mult, Vector3 push)
        {
            float next = Radius * mult;
            bool alive = next >= .6f;
            powder.transform.position = transform.position; powder.Emit(60);
            SetRadius(next);
            Launch(push);
            squash.Bump(12f);
            return alive;
        }

        public void Melt(float amount) { if (Radius > .7f) SetRadius(Radius - amount); }

        Vector3 WishDir()
        {
            var f = Game.I.CameraForward; var r = Vector3.Cross(Vector3.up, f);
            return Vector3.ClampMagnitude(f * Move.y + r * Move.x, 1f);
        }

        void FixedUpdate()
        {
            var gm = Game.I;
            if (rb.isKinematic || !gm.WorldLive) return;
            float dt = Time.fixedDeltaTime;
            bonkTimer -= dt; dashTime -= dt; DashCooldown -= dt;

            bool ice = gm.World.OnIce(transform.position);
            float max = 7f + Radius * 2.6f;
            var v = rb.linearVelocity; var flat = new Vector3(v.x, 0, v.z);
            var wish = WishDir();
            float accel = (ice ? 9f : 26f) + Radius * 4f;
            if (flat.magnitude < max || Vector3.Dot(flat, wish) < 0) flat += wish * (accel * dt);
            float drag = ice ? .15f : (wish.sqrMagnitude > .01f ? .8f : 2.2f);
            if (dashTime <= 0f && flat.magnitude > max) drag += 2f;
            flat *= Mathf.Clamp01(1f - drag * dt);

            var p = rb.position; var hp = new Vector3(p.x, 0, p.z); float lim = gm.World.Radius - Radius;
            if (hp.magnitude > lim)
            {
                var n = hp.normalized; float o = Vector3.Dot(flat, n);
                rb.position = n * lim + Vector3.up * p.y;
                if (o > 0) { flat -= n * (o * 1.7f); if (o > 7f) Bonk(null, o); }
            }
            float vy = v.y - 12f * dt;
            rb.linearVelocity = new Vector3(flat.x, vy, flat.z);

            // 눈 위를 구르기만 해도 조금씩 커진다: 막히는 상황이 없게.
            if (!ice && p.y < Radius + .3f && Radius < 2.2f) SetRadius(Radius + flat.magnitude * dt * .0022f);

            for (int i = Item.All.Count - 1; i >= 0; i--)
            {
                var it = Item.All[i];
                if (it.absorbed || Radius < it.need || !it.col) continue;
                if ((it.transform.position - transform.position).sqrMagnitude > (Radius + 12f) * (Radius + 12f)) continue;
                var c = it.col.ClosestPoint(transform.position);
                if ((c - transform.position).magnitude < Radius + .18f) Absorb(it);
            }
        }

        void Absorb(Item it)
        {
            var gm = Game.I;
            var dir = (it.col.bounds.center - transform.position).normalized;
            if (dir.sqrMagnitude < .1f) dir = Vector3.up;
            it.OnAbsorbed();
            it.transform.SetParent(spin, true);
            Held.Add(it); dirs.Add(spin.InverseTransformDirection(dir));
            it.transform.localScale *= Mathf.Min(1f, Radius * .8f / Mathf.Max(.2f, it.need));
            if (Held.Count > 60 && Held[Held.Count - 61]) Held[Held.Count - 61].gameObject.SetActive(false);
            float gain = it.need * it.need * it.need * .42f;
            SetRadius(Mathf.Pow(Radius * Radius * Radius + gain, 1f / 3f));
            squash.Bump(Mathf.Clamp(it.need * 5f, 2f, 9f));
            powder.transform.position = transform.position + dir * Radius; powder.Emit(it.need > 1f ? 40 : 8);
            Sfx.Play("pop", Mathf.Clamp(1.7f - it.need * .4f, .5f, 1.7f));
            if (it.cry.Length > 0) gm.Hud.Float(it.cry, transform.position + Vector3.up * (Radius + .6f), Palette.Cream, it.need > 1f ? 40 : 30);
            if (it.need > 1.1f) { gm.Kick(.4f); gm.Fx.BigGulp.PlayFeedbacks(); }
            gm.OnAbsorb(it);
        }

        void Bonk(Item it, float speed)
        {
            if (bonkTimer > 0) return;
            bonkTimer = .4f;
            squash.Bump(8f); Game.I.Kick(Mathf.Clamp(speed * .04f, .15f, .7f));
            Sfx.Play("bonk", Random.Range(.8f, 1.1f));
            if (it) Game.I.Hud.Float("쿵! 아직 커요 (" + Hud.Cm(it.need) + " 필요)", it.col.ClosestPoint(transform.position) + Vector3.up, Palette.SnowShade, 28);
        }

        void OnCollisionEnter(Collision c)
        {
            var n = c.GetContact(0).normal;
            if (n.y > .6f) { if (c.relativeVelocity.y > 7f) squash.Bump(-8f); return; }
            if (c.relativeVelocity.magnitude > 4.5f) Bonk(c.collider.GetComponentInParent<Item>(), c.relativeVelocity.magnitude);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                squash.UpdateSpringValue(dt);
                float s = Mathf.Clamp(squash.CurrentValue, .6f, 1.5f);
                visual.localScale = new Vector3(1f / Mathf.Sqrt(s), s, 1f / Mathf.Sqrt(s));
                var v = rb.isKinematic ? Vector3.zero : new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
                if (v.sqrMagnitude > .01f)
                    spin.Rotate(Vector3.Cross(Vector3.up, v.normalized), v.magnitude * dt / Radius * Mathf.Rad2Deg, Space.World);
                var em = powder.emission;
                bool ground = transform.position.y < Radius + .3f;
                em.rateOverTime = ground && Game.I.WorldLive ? v.magnitude * 1.5f : 0f;
                powder.transform.position = new Vector3(transform.position.x, .1f, transform.position.z);
                trailLine.emitting = ground;
            }
            trail.position = new Vector3(transform.position.x, .03f, transform.position.z);
        }

        /// <summary>품었던 모든 것을 원래 자리로 날려 보내기 위해 놓아준다.</summary>
        public List<Item> ReleaseAll()
        {
            var list = new List<Item>(Held);
            foreach (var it in list) { it.gameObject.SetActive(true); it.transform.SetParent(Game.I.World.Root, true); }
            Held.Clear(); dirs.Clear();
            return list;
        }
    }
}
