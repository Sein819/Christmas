using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>
    /// 마지막 스테이지, 할머니의 방. 흔들 수도 커질 수도 없고 계속 녹는다. 크기가 곧 남은 시간이다.
    /// 아침 해는 진짜 그림자를 만든다. 눈덩이에서 해 쪽으로 가려진 것이 없으면 햇빛을 받는 것으로 본다.
    /// </summary>
    public class Room : MonoBehaviour
    {
        [Tooltip("화면을 가리면 잠깐 투명해지는 소품들")] public Transform props; public Transform start, goal; [Tooltip("지나가야 할 길. 화살표와 다시 시작 자리로 쓴다")] public Transform[] path;
        [Tooltip("몸에 걸칠 기억")] public Transform[] pieces = new Transform[3]; public Vector3[] wear = new Vector3[3];
        [Tooltip("먹으면 커지는 눈")] public Transform[] piles; public Transform rocker, yarn, tinyGlobe; public GameObject step;
        [Header("녹는 빠르기 (1초에 줄어드는 비율)")] public float idleMelt = .004f; public float sunMelt = .1f;
        [Header("아침 해")] public float sunFrom = 15f, sunTo = 46f, sunTime = 210f, sunYaw = 82f, sunPower = 1.7f;
        public float startRadius = 1.3f, stepCost = .08f; public string[] whispers;

        public int Found { get; private set; }
        /// <summary>도착했을 때 남은 크기.</summary>
        public float Left { get; private set; }
        public bool InSun { get; private set; }
        readonly bool[] got = new bool[3]; readonly List<GameObject> steps = new List<GameObject>(); Snowball ball; Game g; float time, lit, sizzle, yarnX; int at; Vector3 safe; bool near;
        Transform Sun => g.Air.sun.transform;

        public void Begin(Game game)
        {
            g = game; ball = g.Ball; time = 0; at = 0; Found = 0; Left = startRadius; near = false; safe = start.position; lit = 0; ball.SetRadius(startRadius); ball.Place(start.position + Vector3.up * startRadius); yarnX = yarn ? yarn.localPosition.x : 0; Shine();
        }
        /// <summary>방을 떠난다. 걸친 기억을 치우고 달빛으로 되돌린다.</summary>
        public void Close() { foreach (var p in pieces) if (p) Destroy(p.gameObject); if (g) g.Air.Moonlight(); }
        void Shine() { Sun.rotation = Quaternion.Euler(Mathf.Lerp(sunFrom, sunTo, time / sunTime), sunYaw, 0); g.Air.SunPower = sunPower; }
        public void Greet() => g.Hud.Whisper(whispers[0]);

        void Update()
        {   // 아무도 없는데 흔들리는 의자
            if (rocker) rocker.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f) * 5f, rocker.localEulerAngles.y, 0);
            if (g == null) return; for (int i = 0; i < pieces.Length; i++) if (pieces[i]) { if (got[i]) { pieces[i].localPosition = wear[i].normalized * ball.Radius * .96f; pieces[i].localScale = Vector3.one * Mathf.Max(.5f, ball.Radius) * .7f; } else pieces[i].Rotate(0, 50f * Time.deltaTime, 0, Space.World); }
        }
        bool Lit(Vector3 p) => !Physics.Raycast(p, -Sun.forward, 260f, ~0, QueryTriggerInteraction.Ignore);

        public void Tick(float dt)
        {
            time += dt; Shine(); float r = ball.Radius; var pos = ball.Pos; var side = Vector3.Cross(Sun.forward, Vector3.up).normalized * r * .7f; float hit = (Lit(pos + Vector3.up * r * .2f) ? .5f : 0) + (Lit(pos + side) ? .25f : 0) + (Lit(pos - side) ? .25f : 0);
            lit = Mathf.MoveTowards(lit, hit, dt * 6f); InSun = lit > .4f; ball.Melt(idleMelt + sunMelt * lit, dt); if (g.Phase != Phase.Room) return;
            if (InSun) { g.Hud.Warn("햇볕에 녹고 있어요! 그림자로!"); if ((sizzle -= dt) < 0f) { sizzle = .35f; Sfx.Play("sizzle", 1.4f, .25f); ball.powder.Emit(5); } }
            if (yarn) { float x = yarnX + Mathf.Sin(time * .9f) * 8f, v = Mathf.Cos(time * .9f); yarn.localPosition = new Vector3(x, yarn.localPosition.y, yarn.localPosition.z); yarn.localRotation = Quaternion.Euler(0, 0, -x * 26f); var d = pos - yarn.position; if (d.magnitude < r + 2.1f) { d.y = 0; ball.Hit(.93f, d.normalized * 8f + new Vector3(v * 6f, 6f, 0), 0, "데구르르, 쿵!"); } }
            for (int i = 0; i < piles.Length; i++) if (piles[i] && piles[i].gameObject.activeSelf && (piles[i].position - pos).magnitude < r + 1.5f) { piles[i].gameObject.SetActive(false); ball.SetRadius(Mathf.Min(1.5f, r + .36f)); g.Burst(piles[i].position, 60, false); Sfx.Play("bank", 1.3f, .6f); g.Hud.Float("차가운 눈이다!", pos + Vector3.up * 2f, Palette.Ice, 42); g.Hud.PopSize(); }
            for (int i = 0; i < 3; i++) if (!got[i] && pieces[i] && (pieces[i].position - pos).magnitude < r + 1.5f) Wear(i);
            while (at < path.Length - 1 && pos.z > path[at].position.z - 1.5f && Mathf.Abs(pos.y - r - path[at].position.y) < 3f) { safe = path[at].position; at++; }
            if (pos.y < -9f) { ball.SetRadius(r * .88f); if (ball.Radius <= Snowball.MeltAt) { g.Crumble("너무 많이 부서졌어요"); return; } Back(); g.Hud.Float("아이쿠! 다시 올라왔어요", ball.Pos + Vector3.up * 2f, Palette.Cream, 40); }
            float left = (goal.position - pos).magnitude; if (!near && left < 26f) { near = true; g.Hud.Whisper(whispers[4]); } if (left < 4.5f + r) { Left = r; g.RoomCleared(); }
        }
        void Wear(int i)
        {
            got[i] = true; Found++; pieces[i].SetParent(ball.spin, true); pieces[i].localRotation = Quaternion.LookRotation(wear[i], Vector3.up); Sfx.Play("sting"); g.Fx.Memory.PlayFeedbacks(); g.Air.Flash(.6f); g.Confetti(ball.Pos, 30); g.Hud.Whisper(whispers[1 + i]); g.RefreshRoom();
        }
        public bool Got(int i) => got[i];
        public void Back() { ball.Place(safe + Vector3.up * (ball.Radius + .6f)); ball.Protect(1.5f); }
        /// <summary>다 녹으면 마지막으로 지나온 자리에서 다시. 대신 해가 더 떠오른다.</summary>
        public void Melted() { time += 9f; ball.SetRadius(startRadius * .8f); Back(); ball.Protect(3f); }
        public Vector3 Next => path[Mathf.Min(at, path.Length - 1)].position;
        public void Jump() { if (!ball.Grounded) return; ball.Launch(new Vector3(ball.Velocity.x, 10.3f, ball.Velocity.z)); Sfx.Play("tap", 1.2f, .5f); g.Burst(ball.Pos + Vector3.down * ball.Radius, 14, false); g.Fx.Tap.PlayFeedbacks(); }
        /// <summary>제 눈을 떼어 앞에 발판을 만든다.</summary>
        public void Step(Vector3 dir)
        {
            float r = ball.Radius; if (r < .5f) { g.Hud.Warn("너무 작아져서 눈을 뗄 수 없어요"); Sfx.Play("click", .6f); return; }
            if (dir.sqrMagnitude < .1f) dir = g.CameraForward; bool under = Blocked(dir); var p = StepAt(dir); if (under) { ball.Place(ball.Pos + Vector3.up * 2f); ball.Launch(Vector3.up * 2f); } if (!Physics.Raycast(p + Vector3.up * .5f, Vector3.down, out var h, 6f, ~0, QueryTriggerInteraction.Ignore)) { g.Hud.Warn("여기에는 놓을 수 없어요"); return; }
            if (steps.Count >= 4) { Destroy(steps[0]); steps.RemoveAt(0); } var s = Instantiate(step, h.point, Quaternion.LookRotation(dir), transform); steps.Add(s); ball.SetRadius(r * (1f - stepCost)); g.Burst(h.point + Vector3.up, 40, false); Sfx.Play("pop", .7f, .8f); g.Hud.PopSize();
        }
        public Vector3 StepSpot(Vector3 dir) => StepAt(dir.sqrMagnitude < .1f ? g.CameraForward : dir) + Vector3.down * (ball.Radius - .15f);
        /// <summary>앞이 벽이면 발밑에 쌓아 스스로 올라선다.</summary>
        bool Blocked(Vector3 dir) => Physics.Raycast(ball.Pos, dir, ball.Radius + 3f, ~0, QueryTriggerInteraction.Ignore);
        Vector3 StepAt(Vector3 dir) => ball.Pos + (Blocked(dir) ? Vector3.zero : dir.normalized * (ball.Radius + 1.5f));
    }
}
