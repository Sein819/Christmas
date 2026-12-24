Shader "SnowVillage/Snow Tracks"
{
    // 눈 위에 눌린 자국을 곱하기로 덧그린다. _Mask의 알파(눈이 덮인 곳)에만 보인다.
    Properties
    {
        _Mask ("Ground (A = snow)", 2D) = "white" {} _Track ("Track", 2D) = "black" {} _Size ("Half Size", Float) = 50 _Center ("Center", Vector) = (0,0,0,0)
        _Tint ("Pressed Snow", Color) = (.70,.79,.94,1) _Relief ("Relief", Range(0,2)) = .75
    }
    SubShader
    {
        Tags { "Queue"="Geometry+450" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend DstColor Zero, Zero One ZWrite Off Offset -1,-1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Mask, _Track; float4 _Track_TexelSize, _Center, _Tint, _MainLightPosition; float _Size, _Relief;
            struct v2f { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.w = mul(unity_ObjectToWorld, v.vertex).xyz; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1,311.7))) * 43758.5453); }
            float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(hash(i), hash(i+float2(1,0)), f.x), lerp(hash(i+float2(0,1)), hash(i+1), f.x), f.y); }
            float height(float2 uv) { float2 t = saturate(tex2D(_Track, uv).rg); return t.g * saturate(1 - t.r * 1.6) * .55 - t.r; }
            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.w.xz - _Center.xz, uv = p / (_Size * 2) + .5;
                float snow = smoothstep(.45, .95, tex2D(_Mask, uv).a); if (snow < .01) return 1;
                float2 wob = (float2(noise(p * 3.1), noise(p * 3.1 + 17)) - .5) * .16 + (float2(noise(p * 9), noise(p * 9 + 31)) - .5) * .06; uv += wob / (_Size * 2);
                float2 e = float2(_Track_TexelSize.x * 1.6, 0); float h = height(uv);
                float2 g = float2(height(uv + e.xy) - height(uv - e.xy), height(uv + e.yx) - height(uv - e.yx));
                float2 L = normalize(_MainLightPosition.xz + 1e-4);
                float press = saturate(-h), grain = (noise(mul(float2x2(.8,-.6,.6,.8), p) * 7.3) + noise(mul(float2x2(.45,.893,-.893,.45), p) * 17.1) - 1) * .045 * press;
                float light = clamp(-dot(g, L) * _Relief, -.32, .22) + saturate(h) * .10 + grain;
                float3 c = lerp(1, _Tint.rgb, smoothstep(.05, .9, press)) + light;
                return float4(lerp(1, c, snow), 1);
            }
            ENDCG
        }
    }
}
