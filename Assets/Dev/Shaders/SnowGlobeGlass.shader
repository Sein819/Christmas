Shader "SnowVillage/Globe Glass"
{
    // 가장자리만 살짝 빛나고 창문이 비치는 스노우볼 유리
    Properties { _Color ("Rim", Color) = (.8,.93,1,1) _Rim ("Rim Power", Float) = 3 _Strength ("Strength", Float) = .8 _Window ("Window Glint", Float) = .5 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Rim, _Strength, _Window;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float box(float2 p, float2 c, float2 h) { float2 d = abs(p - c) - h; return smoothstep(.02, -.01, max(d.x, d.y)); }
            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w); float f = pow(1 - saturate(abs(dot(n, v))), _Rim);
                // 카메라를 기준으로 한 구면 위 위치 → 왼쪽 위에 창문 모양 반사
                float3 c = mul((float3x3)UNITY_MATRIX_V, n); float2 p = c.xy; p += p * dot(p, p) * .12;
                float g = 0; [unroll] for (int a = 0; a < 2; a++) [unroll] for (int b = 0; b < 2; b++) g += box(p, float2(-.56 + a * .15, .5 + b * .17), float2(.062, .072));
                float arc = smoothstep(.05, 0, abs(length(p) - .87)) * smoothstep(.2, .7, dot(normalize(p + 1e-4), normalize(float2(.7, -.6)))) * .5;
                float al = saturate(f * _Strength + (g * .55 + arc) * _Window);
                return float4(lerp(_Color.rgb, 1, saturate(g + arc)) * (1 + f * .4), al);
            }
            ENDCG
        }
    }
}
