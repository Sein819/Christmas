Shader "SnowVillage/Halo"
{
    // 유리 너머에서 번지는 흐릿한 빛
    Properties { _Color ("Color", Color) = (1,.8,.5,1) _Glow ("Glow", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color; float _Glow;
            struct v2f { float4 pos : SV_POSITION; float3 o : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.o = v.vertex.xyz; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float r = length(i.o.xz) * 2; float a = pow(saturate(1 - r), 2.4) + .35 * pow(saturate(1 - r * 1.9 + .05 * sin(_Time.y * 1.3 + i.o.x * 9)), 2);
                return float4(_Color.rgb * _Glow * a, 0);
            }
            ENDCG
        }
    }
}
