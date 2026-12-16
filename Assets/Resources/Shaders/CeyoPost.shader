Shader "Hidden/Ceyo/Post"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold;
    float4 _BlurDir;
    float _Radial;
    float4 _Center;
    float _BloomInt;
    float _Vignette;
    float _Chroma;
    float4 _Tint;
    float _Flash;
    float4 _FlashColor;
    float _Tonemap;

    // ACES film egrisi (Narkowicz): HDR -> ekran, parlak yerler yanmadan yumusak doyar
    float3 ACESFilm(float3 x)
    {
        x *= 0.62;
        return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
    }

    fixed4 fragBright (v2f_img i) : SV_Target
    {
        float2 o = _MainTex_TexelSize.xy;
        float3 c = tex2D(_MainTex, i.uv + o * float2(-1, -1)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(1, -1)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(-1, 1)).rgb;
        c += tex2D(_MainTex, i.uv + o * float2(1, 1)).rgb;
        c *= 0.25;
        float br = max(c.r, max(c.g, c.b));
        float k = saturate((br - _Threshold) / max(1e-4, 1.0 - _Threshold));
        return fixed4(c * k, 1);
    }

    fixed4 fragBlur (v2f_img i) : SV_Target
    {
        float2 d = _BlurDir.xy;
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
        c += tex2D(_MainTex, i.uv + d * 1.384).rgb * 0.316;
        c += tex2D(_MainTex, i.uv - d * 1.384).rgb * 0.316;
        c += tex2D(_MainTex, i.uv + d * 3.230).rgb * 0.070;
        c += tex2D(_MainTex, i.uv - d * 3.230).rgb * 0.070;
        return fixed4(c, 1);
    }

    fixed4 fragFinal (v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        float2 c = _Center.xy;
        float2 dv = uv - c;
        float dist = length(dv * float2(1.6, 1.0));
        float mask = smoothstep(0.12, 0.75, dist);
        float amt = _Radial * mask;
        float3 col = 0;
        const int S = 8;
        for (int k = 0; k < S; k++)
        {
            float t = (float)k / (S - 1);
            col += tex2D(_MainTex, c + dv * (1.0 - amt * t)).rgb;
        }
        col /= S;
        float ca = _Chroma * mask;
        col.r = lerp(col.r, tex2D(_MainTex, c + dv * (1.0 + ca)).r, 0.6);
        col.b = lerp(col.b, tex2D(_MainTex, c + dv * (1.0 - ca)).b, 0.6);

        float2 buv = uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) buv.y = 1.0 - buv.y;
        #endif
        col += tex2D(_BloomTex, buv).rgb * _BloomInt;
        if (_Tonemap > 0.5) col = ACESFilm(col * 1.55);

        float lum = dot(col, float3(0.299, 0.587, 0.114));
        col = lerp(float3(lum, lum, lum), col, 1.12);
        float3 shadowT = float3(0.86, 0.98, 1.08);
        float3 hiT = float3(1.06, 1.0, 0.94);
        col *= lerp(shadowT, hiT, saturate(lum * 1.4));
        col = (col - 0.5) * 1.08 + 0.5;
        col *= _Tint.rgb;

        float v = 1.0 - _Vignette * dot(dv * float2(1.2, 1.0), dv * float2(1.2, 1.0)) * 2.2;
        col *= saturate(v);
        col = lerp(col, _FlashColor.rgb, _Flash * (0.35 + mask * 0.65));
        return fixed4(saturate(col), 1);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragFinal
            #pragma target 3.0
            ENDCG }
    }
}
