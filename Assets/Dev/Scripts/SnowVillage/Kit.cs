using System.Collections.Generic;
using UnityEngine;

namespace SnowVillage
{
    /// <summary>게임의 모든 색은 여기서만 가져온다.</summary>
    public static class Palette
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static readonly Color Snow = Hex("#EAF2FA");
        public static readonly Color SnowShade = Hex("#B9CDE6");
        public static readonly Color Ice = Hex("#8CC8E8");
        public static readonly Color Night = Hex("#18243F");
        public static readonly Color Ink = Hex("#0F1730");
        public static readonly Color Red = Hex("#D8484A");
        public static readonly Color Green = Hex("#2F8A5B");
        public static readonly Color Pine = Hex("#23664A");
        public static readonly Color Wood = Hex("#8A5A3C");
        public static readonly Color Cream = Hex("#F4E3C5");
        public static readonly Color Brick = Hex("#B8654C");
        public static readonly Color Blue = Hex("#4F8FD9");
        public static readonly Color Orange = Hex("#F08A3C");
        public static readonly Color Gold = Hex("#FFCF5A");
        public static readonly Color Skin = Hex("#F4C9A5");
        public static readonly Color Steel = Hex("#66758F");
    }

    /// <summary>기본 도형, 재질, 소품 제작 도우미.</summary>
    public static class Kit
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<PrimitiveType, Mesh> prims = new Dictionary<PrimitiveType, Mesh>();
        static Mesh cone, roof;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { mats.Clear(); prims.Clear(); cone = null; roof = null; }

        static Material Make(string asset, Color c, float power)
        {
            string key = asset + ColorUtility.ToHtmlStringRGBA(c) + power.ToString("F1");
            if (mats.TryGetValue(key, out var m) && m) return m;
            m = new Material(Resources.Load<Material>(asset)) { name = key };
            m.SetColor("_BaseColor", c);
            if (power > 0f) m.SetColor("_EmissionColor", c * power);
            return mats[key] = m;
        }
        public static Material Mat(Color c) => Make("SV_Base", c, 0f);
        public static Material Glow(Color c, float power = 2f) => Make("SV_Glow", c, power);
        public static Material Glass(Color c, float alpha) { c.a = alpha; return Make("SV_Glass", c, 0f); }

        public static Material Beam(Color c, float alpha, float power) { var e = c; c.a = alpha; var m = Make("SV_Beam", c, 0f); m.SetColor("_EmissionColor", e * power); return m; }

        static Mesh Prim(PrimitiveType t)
        {
            if (prims.TryGetValue(t, out var m) && m) return m;
            var g = GameObject.CreatePrimitive(t);
            m = g.GetComponent<MeshFilter>().sharedMesh;
            g.SetActive(false);
            Object.Destroy(g);
            return prims[t] = m;
        }
        public static Mesh Cube => Prim(PrimitiveType.Cube);
        public static Mesh Ball => Prim(PrimitiveType.Sphere);
        public static Mesh Cyl => Prim(PrimitiveType.Cylinder);
        public static Mesh Caps => Prim(PrimitiveType.Capsule);

        public static Mesh Cone
        {
            get
            {
                if (cone) return cone;
                var v = new List<Vector3>();
                var top = Vector3.up;
                for (int i = 0; i < 9; i++)
                {
                    float a = i * Mathf.PI * 2 / 9, b = (i + 1) * Mathf.PI * 2 / 9;
                    var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .5f;
                    var q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * .5f;
                    Tri(v, p, q, top); Tri(v, p, q, Vector3.zero, true);
                }
                return cone = Build(v, "Cone");
            }
        }
        public static Mesh Roof
        {
            get
            {
                if (roof) return roof;
                var v = new List<Vector3>();
                Vector3 a = new Vector3(-.5f, 0, -.5f), b = new Vector3(.5f, 0, -.5f), c = new Vector3(.5f, 0, .5f), d = new Vector3(-.5f, 0, .5f);
                Vector3 e = new Vector3(0, 1, -.5f), f = new Vector3(0, 1, .5f);
                Tri(v, a, b, e); Tri(v, c, d, f);
                Tri(v, a, d, f); Tri(v, a, f, e);
                Tri(v, b, c, f); Tri(v, b, f, e);
                Tri(v, a, b, c, true); Tri(v, a, c, d, true);
                return roof = Build(v, "Roof");
            }
        }
        // 바깥을 향하도록 정점 순서를 맞춘다.
        static void Tri(List<Vector3> v, Vector3 a, Vector3 b, Vector3 c, bool down = false)
        {
            var n = Vector3.Cross(b - a, c - a);
            var outward = down ? Vector3.down : (a + b + c) / 3f - new Vector3(0, .3f, 0);
            v.Add(a);
            if (Vector3.Dot(n, outward) >= 0) { v.Add(b); v.Add(c); } else { v.Add(c); v.Add(b); }
        }
        static Mesh Build(List<Vector3> v, string name)
        {
            var m = new Mesh { name = name };
            var t = new int[v.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        public static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, bool shadow = true)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        public static ParticleSystem Particles(Transform parent, string name, Material mat, float size, float life, float speed, float gravity)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = true;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size);
            main.startLifetime = life;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
            main.gravityModifier = gravity;
            main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0;
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh;
            r.mesh = Ball; r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }
    }
}
