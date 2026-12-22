Shader "Ceyo/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.5
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1
        _RimColor ("Rim", Color) = (0,0,0,0)
        _RimPower ("Rim Power", Float) = 3
        _ReflAmt ("Planar Reflection", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _EmissionMap;
        sampler2D _BumpMap;
        half _BumpScale;
        fixed4 _RimColor;
        half _RimPower;
        half _ReflAmt;
        sampler2D _CeyoRefl;   // duzlemsel yansima (ChaseCamera)
        half _CeyoReflOn;
        fixed4 _Color;
        half _Glossiness;
        half _Metallic;
        fixed4 _EmissionColor;
        struct Input { float2 uv_MainTex; float3 viewDir; float4 screenPos; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * c.a;
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            half rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), _RimPower);
            o.Emission += _RimColor.rgb * rim * _RimColor.a;
            // islak yol: ekran uzayinda duzlemsel yansima (neon ve binalar yolda yansir), Fresnel ile kenarda guclenir
            if (_ReflAmt * _CeyoReflOn > 0.001)
            {
                float2 ruv = IN.screenPos.xy / IN.screenPos.w;
                ruv += o.Normal.xy * 0.035;
                half3 refl = tex2D(_CeyoRefl, ruv).rgb;
                half fres = lerp(0.35, 1.0, pow(1.0 - saturate(dot(normalize(IN.viewDir), half3(0,0,1))), 3.0));
                refl = min(refl, half3(1.2,1.2,1.2));   // asiri parlak noktalari kes (goz yormasin)
                o.Emission += refl * _ReflAmt * _CeyoReflOn * fres * (0.3 + _Glossiness * 0.4);
            }
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
