// Faint volumetric beam: an additive cone with a noisy, dusty falloff. Attach to a cone mesh parented to the flashlight (uv.y = 0 at the lens, 1 at the far end).
Shader "Fnaz/LightShaft"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.95, 0.8, 1)
        _Intensity ("Intensity", Float) = 0.10
        _Scroll ("Scroll", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Intensity, _Scroll;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            fixed4 frag(v2f i) : SV_Target
            {
                float along = i.uv.y;
                float fade = (1.0 - along); fade *= fade;
                fade *= smoothstep(0.0, 0.08, along);
                float n = hash(float2(floor(i.uv.x * 48.0) + _Scroll, floor(along * 14.0)));
                float dust = 0.7 + 0.3 * n;
                return _Color * (_Intensity * fade * dust);
            }
            ENDCG
        }
    }
    Fallback Off
}
