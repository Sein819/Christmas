using UnityEngine;

namespace SnowVillage
{
    /// <summary>눈덩이가 품을 수 있는 모든 물건. need = 품는 데 필요한 눈덩이 반지름(m).</summary>
    public class Item : MonoBehaviour
    {
        /// <summary>공중에 떠 있을 때는 이 비율만큼 작아도 낚아챌 수 있다.</summary>
        public const float CatchBonus = .55f;

        public float need = .3f;
        [Tooltip("소원에서 찾는 종류: 장식, 선물, 아이, 난로 …")] public string kind = "";
        [Tooltip("삼킬 때 외치는 말")] public string cry = "";
        [Tooltip("크게 흔들면 날아오르는가")] public bool canToss = true;
        [Tooltip("집, 나무처럼 땅에 박혀 있어 크게 흔들 때만 뽑힌다")] public bool rooted;
        [Tooltip("삼키면 붙지 않고 사라진다")] public bool consumed;
        public Collider col;
        [Tooltip("이 물건이 올라가 있는 건물")] public Item support;
        [Tooltip("품는 순간 깨지는 껍데기")] public GameObject casing;
        [Tooltip("기억 조각 번호. 아니면 -1")] public int fragment = -1;

        public bool Absorbed { get; private set; }
        /// <summary>얼음 속에 얼어 있어 아직 품을 수 없다.</summary>
        public bool Locked { get; set; }
        public bool Flying => body != null;
        /// <summary>사람이나 동물. 난로에 던지지 않는다.</summary>
        public bool Living => walker;
        /// <summary>눈덩이가 던져서 날아가는 중. 그동안은 아무것에도 걸리지 않는다.</summary>
        public bool Thrown { get => thrown; set { thrown = value; if (col) col.isTrigger = value; } }
        bool thrown;
        public bool Airborne => body != null && (flyTime < .5f || transform.position.y > landY + .45f);
        public bool CanGrab => !Absorbed && !Locked && noGrab <= 0f && col && col.enabled;
        /// <summary>크게 흔들 때 이 크기의 눈덩이가 뽑아 올릴 수 있는가. 건물은 훨씬 커져야 들린다.</summary>
        public bool Lifts(float radius) => need * (kind == "건물" ? .8f : CatchBonus) <= radius * 1.05f;
        public float NeedNow => Airborne && fragment < 0 ? need * CatchBonus : need;
        public Vector3 HomePos { get; private set; }
        public Quaternion HomeRot { get; private set; }
        public Vector3 HomeScale { get; private set; }

        Rigidbody body; StageMap map; Walker walker;
        float flyTime, noGrab, landY, maxFly;

        public void Init(StageMap m)
        {
            map = m; walker = GetComponent<Walker>(); enabled = false;
            HomePos = transform.position; HomeRot = transform.rotation; HomeScale = transform.localScale;
        }

        public void Toss(Vector3 velocity, float ground = 0f)
        {
            if (Absorbed) return;
            if (!body)
            {
                body = gameObject.AddComponent<Rigidbody>();
                body.mass = Mathf.Max(.05f, need * need);
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.linearDamping = .25f;
            }
            if (support || transform.parent != map.contents) transform.SetParent(map.contents, true);
            support = null; landY = ground; flyTime = 0f; maxFly = 7f; enabled = true;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * Mathf.Min(5f, 3f / Mathf.Max(.4f, need));
        }

        /// <summary>하늘이나 트리에서 떨어질 때 작게 시작해 커진다.</summary>
        public void GrowIn() => StartCoroutine(Growing());
        System.Collections.IEnumerator Growing() { for (float t = .1f; t < 1f && !Absorbed; t += Time.deltaTime / .5f) { transform.localScale = HomeScale * t; yield return null; } if (!Absorbed) transform.localScale = HomeScale; }

        public void Absorb()
        {
            Absorbed = true; support = null; enabled = false; if (thrown) Thrown = false;
            if (col) col.enabled = false;
            if (casing) { casing.SetActive(false); Sfx.Play("shatter"); }
            if (body) { Destroy(body); body = null; }
        }

        /// <summary>눈덩이에서 빠져나와 처음 자리에 다시 선다.</summary>
        public void Return()
        {
            Absorbed = false; gameObject.SetActive(true); transform.SetParent(map.contents, true); transform.SetPositionAndRotation(HomePos, HomeRot); transform.localScale = HomeScale * .1f; col.enabled = true; noGrab = 0f; Game.I.Burst(HomePos + Vector3.up, 24, false); GrowIn();
        }
        /// <summary>눈덩이에서 떨어져 나온다. 다시 주울 수 있다.</summary>
        public void Drop(Vector3 velocity)
        {
            Absorbed = false; gameObject.SetActive(true);
            transform.SetParent(map.contents, true); transform.localScale = HomeScale;
            col.enabled = true; noGrab = .9f;
            Toss(velocity);
        }

        /// <summary>품고 있던 것을 던진다.</summary>
        public void Fling(Vector3 velocity) { Drop(velocity); noGrab = 1.6f; Thrown = true; }
        /// <summary>to 쪽으로 빨려 간다.</summary>
        public void Pull(Vector3 to, float force, float dt)
        { if (!body) Toss(Vector3.up * 3f); if (!body) return; body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, (to - transform.position).normalized * 24f, force * dt); flyTime = Mathf.Min(flyTime, maxFly - 1.5f); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            noGrab -= dt;
            if (!body) { if (noGrab <= 0f) enabled = false; return; }
            flyTime += dt;
            body.AddForce(Vector3.up * 3.6f, ForceMode.Acceleration);   // 물속처럼 천천히 떨어진다
            var p = body.position; float y = p.y; p.y = 0; float max = map.radius - 2f;
            if (p.magnitude > max)
            {
                var n = p.normalized; body.position = n * max + Vector3.up * y;
                var v = body.linearVelocity; float o = Vector3.Dot(v, n); if (o > 0) body.linearVelocity = v - n * (o * 1.5f);
            }
            if ((flyTime > .9f && body.linearVelocity.sqrMagnitude < .12f) || flyTime > maxFly || y < -2f || thrown && y < .1f && body.linearVelocity.y < 0f) Land();
        }

        void Land()
        {
            Destroy(body); body = null; if (thrown) Thrown = false;
            var p = transform.position; if (p.y < 0f) p.y = 0f;
            if (walker || rooted) { transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0); p.y = 0; if (walker) walker.Stun(1.6f); }
            transform.position = p;
            if (map.tracks && p.y < .2f) map.tracks.Press(p, Mathf.Clamp(need * .5f, .12f, 1.1f), .55f);
        }
    }
}
