// Full-screen look for the whole game (Built-in Render Pipeline image effect): chromatic aberration that grows with fear,
// a cheap bloom on bright lights, a cold-shadow / warm-highlight grade, faint CRT scanlines, vignette and film grain.
Shader "Fnaz/PostFX"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Vignette, _Grain, _Aberration, _Scan, _Bloom, _GrainTime, _Saturation, _Contrast, _Fear, _Exposure;
            float4 _ShadowTint, _HighlightTint;

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 sampleCA(float2 uv, float2 c, float ab)
            {
                float3 col;
                col.r = tex2D(_MainTex, uv + c * ab).r;
                col.g = tex2D(_MainTex, uv).g;
                col.b = tex2D(_MainTex, uv - c * ab).b;
                return col;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float2 c = uv - 0.5;
                float r2 = dot(c, c);
                float ab = _Aberration * (0.35 + r2 * 2.2) * (1.0 + _Fear * 2.5);
                float3 col = sampleCA(uv, c, ab);

                // bloom: eight taps in two rings, keep only what is brighter than the threshold
                float2 px = _MainTex_TexelSize.xy;
                float3 b = 0;
                const float2 dirs[8] = { float2(1,0), float2(-1,0), float2(0,1), float2(0,-1), float2(.7,.7), float2(-.7,.7), float2(.7,-.7), float2(-.7,-.7) };
                for (int k = 0; k < 8; k++)
                {
                    float3 s1 = tex2D(_MainTex, uv + dirs[k] * px * 3.0).rgb;
                    float3 s2 = tex2D(_MainTex, uv + dirs[k] * px * 8.0).rgb;
                    b += max(s1 - 0.55, 0) + max(s2 - 0.55, 0) * 0.7;
                }
                col += b * (_Bloom / 8.0);

                col *= _Exposure;
                // grade
                float l = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(float3(l, l, l), col, _Saturation);
                col = (col - 0.5) * _Contrast + 0.5;
                col += _ShadowTint.rgb * (1.0 - saturate(l * 2.0)) * 0.08;
                col += _HighlightTint.rgb * saturate(l - 0.4) * 0.10;

                // scanlines, vignette, grain
                col *= 1.0 - _Scan * (0.5 + 0.5 * sin(uv.y * _ScreenParams.y * 3.14159));
                float v = smoothstep(0.22, 0.95, sqrt(r2) * 1.414);
                col *= 1.0 - (_Vignette + _Fear * 0.25) * v;
                col += (hash12(uv * _ScreenParams.xy + _GrainTime) - 0.5) * _Grain;
                return fixed4(saturate(col), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
