Shader "SnowVillage/Memory"
{
    // 기억 속의 사람. 얼굴도 옷도 없이 옅은 노란빛 형체만 보인다
    Properties { _Color ("Color", Color) = (1,.86,.45,.42) _Glow ("Glow", Float) = 1 _Fade ("Fade", Range(0,1)) = 1 _Floor ("Floor (world y)", Float) = 0 _Soft ("Floor softness", Float) = .4 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        // 먼저 깊이만 그려 두어 팔과 몸이 겹쳐도 한 덩어리 형체로 보인다
        Pass
        {
            ZWrite On ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Fade, _Floor, _Soft;
            struct v2f { float4 pos : SV_POSITION; float y : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.y = mul(unity_ObjectToWorld, v.vertex).y; return o; }
            float4 frag (v2f i) : SV_Target { clip(_Fade - .02); clip(i.y - _Floor); return 0; }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Glow, _Fade, _Floor, _Soft;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; o.n = UnityObjectToWorldNormal(v.normal); return o; }
            float4 frag (v2f i) : SV_Target
            {
                float rim = pow(1 - saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.w))), 2.2);
                float a = _Color.a * (.92 + .08 * sin(_Time.y * 1.7 + i.w.y * 2)) + rim * .5 * _Color.a; a *= smoothstep(_Floor, _Floor + _Soft, i.w.y) * _Fade;
                return float4(_Color.rgb * _Glow * (1 + rim * .35), saturate(a));
            }
            ENDCG
        }
    }
}
