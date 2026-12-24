using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage.EditorTools
{
    /// <summary>기본 도형을 붙여 하나의 메시로 굽는 조각 도구. 색은 팔레트 텍스처의 칸(UV)으로 칠한다.</summary>
    public class Sculpt
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
        public Matrix4x4 M = Matrix4x4.identity; public bool planarUv; public float planarSize = 1f;
        public int Count => v.Count;

        void Tri(Sw c, Matrix4x4 m, Vector3 a, Vector3 b, Vector3 d, Vector3 na, Vector3 nb, Vector3 nd)
        {
            a = m.MultiplyPoint3x4(a); b = m.MultiplyPoint3x4(b); d = m.MultiplyPoint3x4(d); var it = m.inverse.transpose;
            na = it.MultiplyVector(na).normalized; nb = it.MultiplyVector(nb).normalized; nd = it.MultiplyVector(nd).normalized;
            var f = Vector3.Cross(b - a, d - a); if (f.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(f, na + nb + nd) < 0) { (b, d) = (d, b); (nb, nd) = (nd, nb); }
            int k = v.Count; v.Add(a); v.Add(b); v.Add(d); n.Add(na); n.Add(nb); n.Add(nd); t.Add(k); t.Add(k + 1); t.Add(k + 2);
            foreach (var p in new[] { a, b, d }) uv.Add(planarUv ? new Vector2(p.x / planarSize * .5f + .5f, p.z / planarSize * .5f + .5f) : Palette.Uv(c));
        }
        void Flat(Sw c, Matrix4x4 m, Vector3 outward, params Vector3[] p)
        {
            var nn = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized; if (Vector3.Dot(nn, outward) < 0) nn = -nn;
            for (int i = 2; i < p.Length; i++) Tri(c, m, p[0], p[i - 1], p[i], nn, nn, nn);
        }
        Matrix4x4 At(Vector3 pos, Vector3 euler, Vector3 scale) => M * Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale);

        public Sculpt Box(Sw c, Vector3 pos, Vector3 size, Vector3 euler = default, float bevel = .05f)
        {
            var m = At(pos, euler, Vector3.one); var h = size * .5f; float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .6f);
            Vector3 P(int full, Vector3 s) { var r = Vector3.zero; for (int i = 0; i < 3; i++) r[i] = s[i] * (h[i] - (i == full ? 0 : b)); return r; }
            for (int a = 0; a < 3; a++)
            {
                int u = (a + 1) % 3, w = (a + 2) % 3;
                foreach (float s in new[] { -1f, 1f })
                {
                    var o = Vector3.zero; o[a] = s; var q = new Vector3[4];
                    for (int i = 0; i < 4; i++) { var sg = Vector3.zero; sg[a] = s; sg[u] = i == 0 || i == 3 ? -1 : 1; sg[w] = i < 2 ? -1 : 1; q[i] = P(a, sg); }
                    Flat(c, m, o, q);
                    foreach (float s2 in new[] { -1f, 1f })
                    {   // a축과 u축 사이의 모서리
                        var s0 = Vector3.zero; s0[a] = s; s0[u] = s2; s0[w] = -1; var s1 = s0; s1[w] = 1; var o2 = Vector3.zero; o2[a] = s; o2[u] = s2;
                        Flat(c, m, o2, P(a, s0), P(a, s1), P(u, s1), P(u, s0));
                    }
                }
            }
            for (int i = 0; i < 8; i++) { var s = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1); Flat(c, m, s, P(0, s), P(1, s), P(2, s)); }
            return this;
        }
        public Sculpt Ball(Sw c, Vector3 pos, Vector3 size, Vector3 euler = default, int seg = 14)
        {
            var m = At(pos, euler, size * .5f); int lat = Mathf.Max(5, seg / 2 + 1);
            Vector3 S(int i, int j) { float a = Mathf.PI * i / lat, b = Mathf.PI * 2 * j / seg; return new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)); }
            for (int i = 0; i < lat; i++) for (int j = 0; j < seg; j++) { Vector3 a = S(i, j), b = S(i, j + 1), d = S(i + 1, j + 1), e = S(i + 1, j); if (i > 0) Tri(c, m, a, b, d, a, b, d); if (i < lat - 1) Tri(c, m, a, d, e, a, d, e); }
            return this;
        }
        public Sculpt Ball(Sw c, Vector3 pos, float d, int seg = 12) => Ball(c, pos, Vector3.one * d, default, seg);
        /// <summary>아래 반지름 r0, 위 반지름 r1인 기둥. 가운데가 pos.</summary>
        public Sculpt Cyl(Sw c, Vector3 pos, float r0, float r1, float h, Vector3 euler = default, int seg = 14, bool flat = false)
        {
            var m = At(pos, euler, Vector3.one); float sl = (r0 - r1) / h; Vector3 lo = Vector3.down * h * .5f, hi = Vector3.up * h * .5f;
            for (int i = 0; i < seg; i++)
            {
                Vector3 D(float k) { float a = Mathf.PI * 2 * k / seg; return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }
                Vector3 a0 = D(i), a1 = D(i + 1), mid = D(i + .5f), N0 = (a0 + Vector3.up * sl).normalized, N1 = (a1 + Vector3.up * sl).normalized; if (flat) N0 = N1 = (mid + Vector3.up * sl).normalized;
                Vector3 p0 = lo + a0 * r0, p1 = lo + a1 * r0, p2 = hi + a1 * r1, p3 = hi + a0 * r1; Tri(c, m, p0, p1, p2, N0, N1, N1); Tri(c, m, p0, p2, p3, N0, N1, N0);
                if (r0 > .001f) Tri(c, m, lo, p0, p1, Vector3.down, Vector3.down, Vector3.down); if (r1 > .001f) Tri(c, m, hi, p3, p2, Vector3.up, Vector3.up, Vector3.up);
            }
            return this;
        }
        /// <summary>바닥이 pos에 놓인 원뿔.</summary>
        public Sculpt Cone(Sw c, Vector3 pos, float r, float h, Vector3 euler = default, int seg = 9, bool flat = true)
        { var keep = M; M = At(pos, euler, Vector3.one); Cyl(c, Vector3.up * h * .5f, r, .0005f, h, default, seg, flat); M = keep; return this; }
        /// <summary>바닥이 pos인 맞배지붕. 용마루는 z방향.</summary>
        public Sculpt Roof(Sw c, Vector3 pos, Vector3 size, Vector3 euler = default)
        {
            var m = At(pos, euler, size); Vector3 a = new Vector3(-.5f, 0, -.5f), b = new Vector3(.5f, 0, -.5f), d = new Vector3(.5f, 0, .5f), e = new Vector3(-.5f, 0, .5f), f = new Vector3(0, 1, -.5f), g = new Vector3(0, 1, .5f);
            Flat(c, m, Vector3.back, a, b, f); Flat(c, m, Vector3.forward, d, e, g); Flat(c, m, new Vector3(-1, .5f, 0), a, e, g, f); Flat(c, m, new Vector3(1, .5f, 0), b, d, g, f); Flat(c, m, Vector3.down, a, b, d, e); return this;
        }
        /// <summary>(반지름, 높이) 윤곽선을 돌려 만든 회전체.</summary>
        public Sculpt Lathe(Sw c, Vector2[] p, int seg = 64, bool smooth = false, bool inside = false)
        {
            var N = new Vector3[p.Length];   // x: 바깥, y: 위
            for (int i = 0; i < p.Length; i++) { Vector2 s = Vector2.zero; if (i > 0) s += Perp(p[i - 1], p[i]); if (i < p.Length - 1) s += Perp(p[i], p[i + 1]); N[i] = s.normalized; }
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector2 fn = Perp(p[i], p[i + 1]).normalized, nA = smooth ? (Vector2)N[i] : fn, nB = smooth ? (Vector2)N[i + 1] : fn; if (inside) { nA = -nA; nB = -nB; }
                for (int j = 0; j < seg; j++)
                {
                    Vector3 D(int k, Vector2 q) { float a = Mathf.PI * 2 * k / seg; return new Vector3(Mathf.Cos(a) * q.x, q.y, Mathf.Sin(a) * q.x); }
                    Tri(c, M, D(j, p[i]), D(j + 1, p[i]), D(j + 1, p[i + 1]), D(j, nA), D(j + 1, nA), D(j + 1, nB)); Tri(c, M, D(j, p[i]), D(j + 1, p[i + 1]), D(j, p[i + 1]), D(j, nA), D(j + 1, nB), D(j, nB));
                }
            }
            return this;
        }
        // 윤곽선은 위에서 아래로 적는다 → 바깥쪽 법선
        static Vector2 Perp(Vector2 a, Vector2 b) { var d = (b - a).normalized; return new Vector2(-d.y, d.x); }
        public Sculpt Tube(Sw c, IList<Vector3> p, float r, int seg = 6, bool closed = false)
        {
            int cnt = p.Count; var ring = new List<Vector3[]>(); var up = Vector3.up;
            for (int i = 0; i < cnt; i++)
            {
                var d = (p[closed ? (i + 1) % cnt : Mathf.Min(i + 1, cnt - 1)] - p[closed ? (i + cnt - 1) % cnt : Mathf.Max(i - 1, 0)]).normalized; if (Mathf.Abs(Vector3.Dot(d, up)) > .95f) up = Vector3.right;
                var x = Vector3.Cross(up, d).normalized; var y = Vector3.Cross(d, x); up = y; var o = new Vector3[seg]; for (int k = 0; k < seg; k++) { float a = Mathf.PI * 2 * k / seg; o[k] = x * Mathf.Cos(a) + y * Mathf.Sin(a); } ring.Add(o);
            }
            for (int i = 0; i < (closed ? cnt : cnt - 1); i++) for (int k = 0; k < seg; k++)
            { int j = (i + 1) % cnt, l = (k + 1) % seg; Vector3 a = ring[i][k], b = ring[i][l], d = ring[j][l], e = ring[j][k]; Tri(c, M, p[i] + a * r, p[i] + b * r, p[j] + d * r, a, b, d); Tri(c, M, p[i] + a * r, p[j] + d * r, p[j] + e * r, a, d, e); }
            return this;
        }
        public Sculpt Ring(Sw c, Vector3 pos, float R, float r, Vector3 euler = default, int seg = 24)
        { var keep = M; M = At(pos, euler, Vector3.one); var l = new List<Vector3>(); for (int i = 0; i < seg; i++) { float a = Mathf.PI * 2 * i / seg; l.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R); } Tube(c, l, r, 6, true); M = keep; return this; }
        public Sculpt Disc(Sw c, Vector3 pos, float r, int seg = 48) { for (int i = 0; i < seg; i++) { float a = Mathf.PI * 2 * i / seg, b = Mathf.PI * 2 * (i + 1) / seg; Tri(c, M, pos, pos + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, pos + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r, Vector3.up, Vector3.up, Vector3.up); } return this; }

        public Mesh Bake(string name)
        {
            // 같은 점을 합쳐 용량을 줄인다.
            var map = new Dictionary<(Vector3, Vector3, Vector2), int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new int[t.Count];
            for (int i = 0; i < t.Count; i++) { int k = t[i]; var key = (Round(v[k]), Round(n[k]), uv[k]); if (!map.TryGetValue(key, out int id)) { id = V.Count; map[key] = id; V.Add(v[k]); N.Add(n[k]); U.Add(uv[k]); } T[i] = id; }
            var m = new Mesh { name = name }; if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, U); m.SetTriangles(T, 0); m.RecalculateBounds(); return m;
        }
        static Vector3 Round(Vector3 a) => new Vector3(Mathf.Round(a.x * 2000f), Mathf.Round(a.y * 2000f), Mathf.Round(a.z * 2000f));
    }
}
