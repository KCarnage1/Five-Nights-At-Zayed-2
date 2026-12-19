// Fuzzy, slightly worn animatronic skin: Standard PBR plus a rim "fuzz" glow, a faint wear mask and an emissive channel for eyes.
Shader "Fnaz/Animatronic"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0,2)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.28
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _RimColor ("Fuzz colour", Color) = (0.55,0.6,0.75,1)
        _RimPower ("Fuzz falloff", Range(0.5,6)) = 2.6
        _Fuzz ("Fuzz strength", Range(0,1.5)) = 0.35
        _Wear ("Grime in the creases", Range(0,1)) = 0.25
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color, _RimColor; half4 _EmissionColor;
        half _Glossiness, _Metallic, _BumpScale, _RimPower, _Fuzz, _Wear;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            half rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            // grime collects where the surface turns away from the viewer and near the floor
            half dirt = saturate(rim * 0.8 + saturate(0.6 - IN.worldPos.y) * 0.8) * _Wear;
            o.Albedo = lerp(c.rgb, c.rgb * 0.45, dirt);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * (1.0 - dirt * 0.6);
            o.Emission = _RimColor.rgb * rim * _Fuzz + _EmissionColor.rgb;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Standard"
}
