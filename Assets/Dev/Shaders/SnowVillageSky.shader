Shader "SnowVillage/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.05,0.08,0.2,1)
        _Horizon ("Horizon", Color) = (0.2,0.28,0.5,1)
        _Glow ("Horizon Glow", Color) = (1,0.7,0.4,1)
        _AuroraA ("Aurora A", Color) = (0.2,1,0.7,1)
        _AuroraB ("Aurora B", Color) = (0.5,0.4,1,1)
        _Warm ("Warmth", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Horizon, _Glow, _AuroraA, _AuroraB; float _Warm;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.dir = v.xyz; return o; }

            float hash3(float3 p) { p = frac(p * float3(.1031,.1030,.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float hash1(float n) { return frac(sin(n) * 43758.5453); }
            float noise1(float x) { float i = floor(x), f = frac(x); f = f*f*(3-2*f); return lerp(hash1(i), hash1(i+1), f); }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = saturate(d.y);
                float3 col = lerp(_Horizon.rgb, _Top.rgb, pow(h, .55));
                col += _Glow.rgb * exp(-abs(d.y) * 9) * (.05 + .3 * _Warm);

                float3 sp = d * 90; float3 id = floor(sp); float3 f = frac(sp) - .5;
                float r = hash3(id);
                float star = step(.985, r) * smoothstep(.32, .02, length(f));
                star *= .55 + .45 * sin(_Time.y * (1 + r * 40 % 3) + r * 700);
                col += star * float3(1,.95,.85) * 2.2 * smoothstep(.02, .25, d.y);

                float a = atan2(d.x, d.z);
                for (int k = 0; k < 3; k++)
                {
                    float band = .15 + k * .1 + .06 * sin(a * (2 + k) + _Time.y * .11 + k * 2) + .035 * sin(a * 7 - _Time.y * .23);
                    float up = d.y - band;
                    float curtain = exp(-max(up, 0) * 7) * smoothstep(-.025, .02, up);
                    float rays = .45 + .55 * noise1(a * 26 + k * 11 + _Time.y * .5) * noise1(a * 9 - _Time.y * .3);
                    float fade = smoothstep(.15, .6, noise1(a * 1.0 + 4 + k * 5 + _Time.y * .05));
                    float3 ac = lerp(_AuroraA.rgb, _AuroraB.rgb, saturate(up * 5 + k * .25));
                    col += ac * curtain * rays * fade * (.12 + .5 * _Warm);
                }
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
