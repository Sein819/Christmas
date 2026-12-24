Shader "SnowVillage/Track Stamp"
{
    // 0: 선분 모양으로 눈을 누른다 (R 깊이, G 밀려난 눈)  1: 눈이 다시 쌓인다
    Properties { _A ("A", Vector) = (0,0,0,0) }
    CGINCLUDE
    #include "UnityCG.cginc"
    float4 _A, _Rect, _Shape; float _Size;   // _A = 시작 xz, 끝 xz   _Shape = 반폭, 깊이, 채우는 양
    struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
    v2f vert (float4 v : POSITION)
    {
        v2f o; o.p = _Rect.xy + v.xy * _Rect.zw; o.pos = float4(o.p / _Size, .5, 1);
        #if UNITY_UV_STARTS_AT_TOP
        o.pos.y = -o.pos.y;
        #endif
        return o;
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            BlendOp Max Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target
            {
                float2 ab = _A.zw - _A.xy, ap = i.p - _A.xy; float u = saturate(dot(ap, ab) / max(dot(ab, ab), 1e-5)); float t = length(ap - ab * u) / _Shape.x;
                float rim = (t - 1.16) / .2; return float4(smoothstep(1.08, .5, t), exp(-rim * rim), 0, 0) * _Shape.y;
            }
            ENDCG
        }
        Pass
        {
            BlendOp RevSub Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag (v2f i) : SV_Target { return float4(_Shape.z, _Shape.z, 0, 0); }
            ENDCG
        }
    }
}
