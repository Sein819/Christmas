using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowVillage
{
    /// <summary>
    /// 눈 바닥에 남는 자국. 눌린 깊이를 텍스처에 그려 두고 눈이 덮인 곳에만 보여 준다.
    /// 자국은 천천히 새 눈으로 메워지고, 크게 흔들면 한꺼번에 덮인다.
    /// </summary>
    public class SnowTracks : MonoBehaviour
    {
        /// <summary>이어지는 자국 하나의 붓끝.</summary>
        public class Pen { public Vector3 last; public bool down; }

        public Renderer overlay; public Material stamp;
        public float size = 50f;
        [Tooltip("자국이 완전히 메워지는 데 걸리는 시간(초)")] public float refillTime = 75f;
        static readonly int A = Shader.PropertyToID("_A"), RectId = Shader.PropertyToID("_Rect"), Shape = Shader.PropertyToID("_Shape"), Size = Shader.PropertyToID("_Size"), Track = Shader.PropertyToID("_Track"), Center = Shader.PropertyToID("_Center");
        struct Mark { public Vector4 line; public float half, depth; }
        readonly List<Mark> marks = new List<Mark>(); RenderTexture map; CommandBuffer cb; MaterialPropertyBlock block; Mesh quad; float refill, wait;

        /// <summary>붓끝을 옮기며 굴러간 자국을 잇는다. touching이 거짓이면 뗀다.</summary>
        public void Draw(Pen pen, Vector3 p, float half, float depth, bool touching)
        {
            if (!touching) { pen.down = false; return; }
            if (!pen.down) { pen.down = true; pen.last = p; Press(p, half, depth); return; }
            var d = p - pen.last; d.y = 0; if (d.magnitude < .1f) return;
            if (d.magnitude < 6f) Add(pen.last, p, half, depth); pen.last = p;
        }
        public void Press(Vector3 p, float half, float depth) => Add(p, p, half, depth);
        void Add(Vector3 a, Vector3 b, float half, float depth) { a -= transform.position; b -= transform.position; marks.Add(new Mark { line = new Vector4(a.x, a.z, b.x, b.z), half = half, depth = depth }); }

        /// <summary>새 눈이 내려 자국을 덮는다. 1이면 전부.</summary>
        public void Refill(float amount) => refill += amount;

        void LateUpdate()
        {
            if (!map && marks.Count == 0) return;
            if (!map) Build();
            refill += Time.deltaTime / refillTime; wait -= Time.deltaTime; bool fill = refill > .004f && wait <= 0f;
            if (!fill && marks.Count == 0) return;
            cb.Clear(); cb.SetRenderTarget(map);
            if (fill) { block.SetVector(RectId, new Vector4(0, 0, size, size)); block.SetVector(Shape, new Vector4(1, 0, refill, 0)); block.SetFloat(Size, size); cb.DrawMesh(quad, Matrix4x4.identity, stamp, 0, 1, block); refill = 0; wait = .25f; }
            foreach (var m in marks)
            {
                var l = m.line; float r = m.half * 1.7f; block.SetVector(A, l); block.SetVector(Shape, new Vector4(m.half, m.depth, 0, 0)); block.SetFloat(Size, size);
                block.SetVector(RectId, new Vector4((l.x + l.z) * .5f, (l.y + l.w) * .5f, Mathf.Abs(l.x - l.z) * .5f + r, Mathf.Abs(l.y - l.w) * .5f + r)); cb.DrawMesh(quad, Matrix4x4.identity, stamp, 0, 0, block);
            }
            marks.Clear(); Graphics.ExecuteCommandBuffer(cb);
        }

        void Build()
        {
            map = new RenderTexture(2048, 2048, 0, RenderTextureFormat.RGHalf, RenderTextureReadWrite.Linear) { name = "SnowTracks", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; map.Create();
            cb = new CommandBuffer { name = "Snow Tracks" }; block = new MaterialPropertyBlock();
            quad = new Mesh { vertices = new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            cb.SetRenderTarget(map); cb.ClearRenderTarget(false, true, Color.clear); Graphics.ExecuteCommandBuffer(cb);
            var b = new MaterialPropertyBlock(); b.SetTexture(Track, map); b.SetVector(Center, transform.position); overlay.SetPropertyBlock(b);
        }
        void OnDestroy() { if (map) { map.Release(); Destroy(map); } if (quad) Destroy(quad); cb?.Release(); }
    }
}
