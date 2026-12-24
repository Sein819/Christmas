Shader "SnowVillage/Frost Ground"
{
    // _Inner 바깥의 땅을 얼음 결정으로 덮는다
    Properties { _Color ("Ice", Color) = (.55,.8,1,1) _Deep ("Deep", Color) = (.1,.2,.45,1) _Inner ("Inner Radius", Float) = 60 _Center ("Center", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color, _Deep; float _Inner; float4 _Center;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float2 h2(float2 p) { p = float2(dot(p, float2(127.1,311.7)), dot(p, float2(269.5,183.3))); return frac(sin(p) * 43758.5453); }
            float2 voro(float2 p) { float2 g = floor(p), f = frac(p); float a = 8, b = 8; for (int y=-1;y<=1;y++) for (int x=-1;x<=1;x++) { float2 o = float2(x,y); float2 r = o + h2(g+o) - f; float d = dot(r,r); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return float2(sqrt(a), sqrt(b)); }
            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.w.xz - _Center.xz; float r = length(p); float2 v1 = voro(p * .33), v2 = voro(p * 1.1);
                float jag = (v1.x - .5) * 3.2 + (v2.x - .5) * 1.1; float e = r - _Inner + jag; if (e < -.3) discard;
                float vein = smoothstep(.12, .0, v1.y - v1.x) * .8 + smoothstep(.1, .0, v2.y - v2.x) * .4;
                float edge = smoothstep(1.6, 0, e); float3 c = lerp(_Deep.rgb, _Color.rgb, saturate(vein + edge * .9 + .25)); c += edge * .45 + vein * .15;
                return float4(c, saturate(smoothstep(-.3, .4, e) * (.62 + vein * .3 + edge * .3)));
            }
            ENDCG
        }
    }
}
