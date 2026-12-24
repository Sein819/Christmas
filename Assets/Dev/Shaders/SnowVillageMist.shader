Shader "SnowVillage/Mist"
{
    // 서리 벽, 열기, 경고 원에 두루 쓰는 부드러운 투명 재질
    Properties { _Color ("Color", Color) = (.6,.85,1,1) _Glow ("Glow", Float) = 1 _Scroll ("Scroll", Float) = .3 _Tile ("Tile", Float) = 14 [KeywordEnum(Wall, Disc, Ring)] _Shape ("Shape", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull [_Cull] Offset -2,-2
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SHAPE_WALL _SHAPE_DISC _SHAPE_RING
            #include "UnityCG.cginc"
            fixed4 _Color; float _Glow, _Scroll, _Tile;
            struct v2f { float4 pos : SV_POSITION; float3 o : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.o = v.vertex.xyz; return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h(i),h(i+float2(1,0)),f.x), lerp(h(i+float2(0,1)),h(i+1),f.x), f.y); }
            float4 frag (v2f i) : SV_Target
            {
                float a;
                #if _SHAPE_WALL
                    float an = atan2(i.o.x, i.o.z) / 6.2831853 + .5; float y = saturate(i.o.y); float s = an * _Tile;
                    float n = ns(float2(frac(an) * _Tile * 4, y * 2 - _Time.y * _Scroll)) * .6 + ns(float2(frac(an) * _Tile * 11, y * 5 - _Time.y * _Scroll * 2)) * .4;
                    a = pow(1 - y, 1.6) * smoothstep(.15, .85, n + (1 - y) * .35) * smoothstep(0, .02, an) * smoothstep(1, .98, an);
                #elif _SHAPE_RING
                    float r = length(i.o.xz) * 2; a = smoothstep(1, .96, r) * (smoothstep(.72, .97, r) + .28 + .15 * sin(_Time.y * 14));
                #else
                    float2 p = i.o.xz * 2; float r = length(p); float w = ns(p * 4 + _Time.y * _Scroll) * .5 + ns(p * 9 - _Time.y * _Scroll) * .3;
                    a = smoothstep(1, .93, r) * (.25 + .5 * smoothstep(.55, 1, r) + w * .45);
                #endif
                return float4(_Color.rgb * _Glow, saturate(a * _Color.a));
            }
            ENDCG
        }
    }
}
