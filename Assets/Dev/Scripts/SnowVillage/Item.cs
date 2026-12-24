using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>눈덩이가 품을 수 있는 모든 물건. need = 품는 데 필요한 눈덩이 반지름(m).</summary>
    public class Item : MonoBehaviour
    {
        public static readonly List<Item> All = new List<Item>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public float need = .3f;
        public string cry = "";
        public bool walker;
        public float walkSpeed = 1.6f, fleeSpeed = 3.5f;
        public int fragment = -1;
        public bool canToss = true;
        public Collider col;
        public GameObject casing;       // 품는 순간 깨지는 얼음
        public Item support;            // 이 물건이 올라가 있는 건물
        [HideInInspector] public bool absorbed;

        public Vector3 HomePos { get; private set; }
        public Quaternion HomeRot { get; private set; }
        public Vector3 HomeScale { get; private set; }
        public bool Flying => body != null;

        Rigidbody body;
        float flyTime, turn, stun, phase;

        void Awake() { All.Add(this); phase = Random.value * 6f; }
        void OnDestroy() => All.Remove(this);

        public void SetHome()
        {
            HomePos = transform.position; HomeRot = transform.rotation; HomeScale = transform.localScale;
        }

        public void Toss(Vector3 velocity)
        {
            if (absorbed) return;
            if (!body)
            {
                body = gameObject.AddComponent<Rigidbody>();
                body.mass = Mathf.Max(.05f, need * need);
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            flyTime = 0f;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 5f;
        }

        public void OnAbsorbed()
        {
            absorbed = true;
            col.enabled = false;
            if (casing) { casing.SetActive(false); Sfx.Play("crack", 1.3f); }
            if (body) { Destroy(body); body = null; }
        }

        void FixedUpdate()
        {
            var gm = Game.I;
            if (absorbed || gm == null) return;
            if (body)
            {
                flyTime += Time.fixedDeltaTime;
                KeepInside();
                if ((flyTime > .8f && body.linearVelocity.sqrMagnitude < .1f) || flyTime > 7f || transform.position.y < -2f)
                {
                    Destroy(body); body = null;
                    if (transform.position.y < 0f) transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                    if (walker) { Upright(); stun = 1.5f; }
                }
                return;
            }
            if (!walker || !gm.WorldLive) return;
            if (stun > 0f) { stun -= Time.fixedDeltaTime; return; }

            var ball = gm.Ball;
            Vector3 away = transform.position - ball.transform.position; away.y = 0;
            bool flee = away.magnitude < 6f + ball.Radius * 2f && ball.Radius >= need * .8f;
            Vector3 fwd = transform.forward;
            if (flee) fwd = away.normalized;
            else if ((turn -= Time.fixedDeltaTime) < 0f)
            {
                turn = Random.Range(1.5f, 4f);
                fwd = Quaternion.Euler(0, Random.Range(-120f, 120f), 0) * fwd;
            }
            if (Physics.Raycast(transform.position + Vector3.up * .5f, fwd, 1.6f)) fwd = Quaternion.Euler(0, 75f, 0) * fwd;
            var flat = new Vector3(transform.position.x, 0, transform.position.z);
            if (flat.magnitude > gm.World.Radius - 4f) fwd = Vector3.Slerp(fwd, Vector3.Cross(Vector3.up, flat.normalized) - flat.normalized * .6f, .6f);
            fwd.y = 0;
            if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fwd), 360f * Time.fixedDeltaTime);
            float s = flee ? fleeSpeed : walkSpeed;
            var p = transform.position + transform.forward * (s * Time.fixedDeltaTime);
            p.y = Mathf.Abs(Mathf.Sin(Time.time * s * 3f + phase)) * .12f;
            transform.position = p;
        }

        void Upright()
        {
            var e = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(0, e.y, 0);
            transform.position = new Vector3(transform.position.x, 0, transform.position.z);
        }

        void KeepInside()
        {
            var p = body.position; float y = p.y; p.y = 0;
            float max = Game.I.World.Radius - 2f;
            if (p.magnitude <= max) return;
            var n = p.normalized;
            body.position = n * max + Vector3.up * y;
            var v = body.linearVelocity; float o = Vector3.Dot(v, n);
            if (o > 0) body.linearVelocity = v - n * (o * 1.5f);
        }
    }
}
