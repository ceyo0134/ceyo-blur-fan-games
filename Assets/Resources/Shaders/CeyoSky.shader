Shader "Ceyo/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.05,0.12,0.2,1)
        _Horizon ("Horizon", Color) = (0.35,0.5,0.6,1)
        _Bottom ("Bottom", Color) = (0.06,0.08,0.1,1)
        _Cloud ("Cloud", Color) = (0.12,0.2,0.27,1)
        _CloudLit ("Cloud Lit", Color) = (0.55,0.7,0.8,1)
        _SunDir ("Sun Dir", Vector) = (0.3,0.25,0.9,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Top, _Horizon, _Bottom, _Cloud, _CloudLit;
            float4 _SunDir;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash(i);
                float b = hash(i + float2(1, 0));
                float c = hash(i + float2(0, 1));
                float d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            float fbm (float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 5; k++) { s += noise(p) * a; p = p * 2.03 + 11.7; a *= 0.5; }
                return s;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                float3 col = y > 0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(y), 0.55)) : lerp(_Horizon.rgb, _Bottom.rgb, saturate(-y * 6.0));
                float3 sd = normalize(_SunDir.xyz);
                float sun = saturate(dot(d, sd));
                if (y > -0.02)
                {
                    float2 uv = d.xz / (y + 0.12) * 1.4;
                    uv += _Time.y * float2(0.012, 0.004);
                    float n = fbm(uv);
                    float n2 = fbm(uv * 2.3 + 3.1);
                    float dens = smoothstep(0.38, 0.75, n * 0.75 + n2 * 0.35);
                    float lit = saturate(n2 * 1.2 - 0.2) * (0.4 + 0.6 * pow(sun, 3.0));
                    float3 cc = lerp(_Cloud.rgb, _CloudLit.rgb, lit);
                    float fade = saturate(y * 6.0 + 0.1);
                    col = lerp(col, cc, dens * fade * 0.92);
                }
                col += float3(0.6, 0.75, 0.9) * pow(sun, 24.0) * 0.6;
                col += float3(0.3, 0.45, 0.6) * pow(sun, 4.0) * 0.25;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
