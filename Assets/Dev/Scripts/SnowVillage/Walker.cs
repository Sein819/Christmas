using UnityEngine;

namespace SnowVillage
{
    /// <summary>돌아다니다가 큰 눈덩이가 오면 도망간다. 사람, 순록, 스케이트 타는 아이, 고양이.</summary>
    [RequireComponent(typeof(Item))]
    public class Walker : MonoBehaviour
    {
        public float walkSpeed = 1.6f, fleeSpeed = 3.5f, fleeRange = 6f;
        [Tooltip("돌아다니는 범위. 0이면 마을 전체")] public float roamRadius;
        public Vector3 roamCenter;
        public float hop = .12f;
        float turn, stun, phase; Item item; StageMap map; Vector3 dir;

        Vector3 step; bool left;
        public void Init(StageMap m) { map = m; item = GetComponent<Item>(); phase = Random.value * 6f; dir = transform.forward; }
        public void Stun(float t) => stun = t;

        public void Tick(Snowball ball, float dt)
        {
            if (item.Absorbed || item.Flying) return;
            if (stun > 0f) { stun -= dt; return; }
            var pos = transform.position; pos.y = 0;
            var away = pos - ball.transform.position; away.y = 0;
            bool flee = away.magnitude < fleeRange + ball.Radius * 1.5f && ball.Radius >= need() * .7f;
            if (flee) dir = Vector3.Slerp(dir, away.normalized, dt * 8f);
            else if ((turn -= dt) < 0f) { turn = Random.Range(1.5f, 4f); dir = Quaternion.Euler(0, Random.Range(-120f, 120f), 0) * dir; }
            if (Physics.Raycast(transform.position + Vector3.up * .5f, dir, 1.8f)) dir = Quaternion.Euler(0, 70f, 0) * dir;
            var c = roamRadius > 0 ? roamCenter : Vector3.zero; float lim = roamRadius > 0 ? roamRadius : Mathf.Min(map.radius - 4f, map.frost ? map.frost.Radius - 1f : 999f);
            var fromC = pos - c;
            if (fromC.magnitude > lim) { var n = fromC.normalized; dir = Vector3.Slerp(dir, (Vector3.Cross(Vector3.up, n) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, n), dir) + .01f) - n * .8f).normalized, .5f); }
            dir.y = 0; if (dir.sqrMagnitude < .01f) dir = Vector3.forward; dir.Normalize();
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 420f * dt);
            float s = flee ? fleeSpeed : walkSpeed;
            pos += transform.forward * (s * dt);
            pos.y = Mathf.Abs(Mathf.Sin(Time.time * Mathf.Min(s, 5f) * 3f + phase)) * hop;
            transform.position = pos;
            if (map.tracks && (pos - step).sqrMagnitude > .3f) { step = pos; left = !left; map.tracks.Press(pos + transform.right * (left ? .13f : -.13f), .13f, .6f); }
        }
        float need() => item.need;
    }
}
