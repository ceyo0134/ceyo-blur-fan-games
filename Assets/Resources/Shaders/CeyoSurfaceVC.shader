Shader "Ceyo/SurfaceVC"
{
    // Kose rengi (vertex color) ile boyanan uzak/hafif arac modelleri icin: rgb = renk, a = parlaklik
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.7
        _Metallic ("Metallic", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        struct Input { float4 color : COLOR; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = IN.color.rgb * _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * IN.color.a;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
