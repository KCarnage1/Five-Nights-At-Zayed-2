// Stage curtain cloth: velvet. Grazing angles catch a warm sheen and the folds darken in the valleys.
Shader "Fnaz/Velvet"
{
    Properties
    {
        _Color ("Colour", Color) = (0.45,0.05,0.09,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _SheenColor ("Sheen", Color) = (0.95,0.35,0.3,1)
        _SheenPower ("Sheen falloff", Range(0.5,5)) = 1.8
        _Sheen ("Sheen strength", Range(0,2)) = 0.7
        _Folds ("Fold darkening", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Lambert
        sampler2D _MainTex;
        fixed4 _Color, _SheenColor;
        half _SheenPower, _Sheen, _Folds;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; };
        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            half fold = 0.5 + 0.5 * sin(IN.worldPos.x * 38.0 + IN.worldPos.z * 4.0);
            half rim = pow(1.0 - saturate(abs(dot(normalize(IN.viewDir), o.Normal))), _SheenPower);
            o.Albedo = _Color.rgb * t.rgb * lerp(1.0 - _Folds, 1.0, fold);
            o.Emission = _SheenColor.rgb * rim * _Sheen * (0.4 + 0.6 * fold);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
