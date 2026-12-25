using UnityEngine;

namespace SnowVillage
{
    /// <summary>바깥에서 조여 오는 망각의 서리. 크게 흔들거나 기억을 되돌리면 물러난다.</summary>
    public class Frost : MonoBehaviour
    {
        public Transform wall; public Renderer ground;
        [Tooltip("여기까지 오면 트리가 얼어 실패")] public float loseAt = 8.5f;
        public float Radius { get; private set; } = 60f;
        public float SpeedScale { get; set; } = 1f;
        public float Floor { get; set; }
        StageMap map; float shown = 60f; MaterialPropertyBlock block; bool warned;

        void Awake() { map = GetComponentInParent<StageMap>(); Radius = shown = 60f; Apply(); }
        public void Begin() { ground.gameObject.SetActive(true); Radius = map.radius + 6f; shown = map.radius + 14f; Floor = 0; SpeedScale = 1f; warned = false; }
        public bool Covers(Vector3 p) { p.y = 0; return p.magnitude > shown; }
        public void Push(float m) => Radius = Mathf.Min(Mathf.Max(Radius, shown) + m, map.radius + 6f);

        /// <summary>안쪽으로 훅 다가온다. 이것만으로 트리가 얼지는 않는다.</summary>
        public void Rush(float m) => Radius = Mathf.Min(Radius, Mathf.Max(Radius - m, loseAt + 5f));

        public void Tick(float dt, Snowball ball)
        {
            float near = Mathf.Lerp(.5f, 1f, (Radius - loseAt) / 26f);   // 트리에 가까울수록 느려져 만회할 틈을 준다
            Radius = Mathf.Max(Radius - map.info.frostSpeed * SpeedScale * near * dt, Floor);
            shown = Mathf.MoveTowards(shown, Radius, dt * (Radius > shown ? 14f : 3f));
            Apply();
            bool cold = Covers(ball.Pos);
            if (cold) { ball.Melt(.025f, dt); Game.I.Hud.Warn("서리에 얼고 있어요! 안쪽으로!"); }
            Game.I.Hud.SetCold(cold);
            Sfx.Loop("frost_loop", cold ? .5f : Mathf.Clamp01((22f - shown) / 20f) * .35f);
            if (shown < 20f && !warned && Floor <= 0f) { warned = true; Game.I.Hud.Float("서리가 트리에 가까워져요! 크게 흔들어 몰아내요!", ball.Pos + Vector3.up * 3f, Palette.Ice, 44); Sfx.Play("whistle", .6f, .4f); }
            if (shown > 26f) warned = false;
            if (Floor <= 0f && Radius <= loseAt) Game.I.GameOver("큰 트리가 얼어붙었어요");
        }

        void Apply()
        {
            bool near = !map || shown < map.radius + 1.5f; if (wall.gameObject.activeSelf != near) wall.gameObject.SetActive(near);
            wall.localScale = new Vector3(shown, 9f, shown);
            if (block == null) block = new MaterialPropertyBlock();
            block.SetFloat("_Inner", shown); block.SetVector("_Center", transform.position); ground.SetPropertyBlock(block);
        }
    }
}
