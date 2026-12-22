Shader "Ceyo/Shield"
{
    Properties
    {
        _Color ("Color", Color) = (0.2,0.6,1,1)
        _Hit ("Hit", Float) = 0
        _HitDir ("Hit Dir", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Hit;
            float4 _HitDir;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; float3 op : TEXCOORD2; };
            v2f vert (appdata i)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.v = WorldSpaceViewDir(i.vertex);
                o.op = i.vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 v = normalize(i.v);
                float rim = pow(1.0 - saturate(abs(dot(n, v))), 2.2);
                float3 p = normalize(i.op);
                float hex = abs(sin(p.x * 18.0 + _Time.y * 2.0) * sin(p.y * 18.0) * sin(p.z * 18.0 - _Time.y * 1.5));
                float grid = smoothstep(0.85, 1.0, hex);
                float d = dot(p, normalize(_HitDir.xyz));
                float ripple = _Hit * saturate(sin(d * 14.0 - _Time.y * 30.0) * 0.5 + 0.5) * saturate(d * 0.5 + 0.6);
                float a = rim * 1.4 + 0.12 + grid * 0.25 + ripple * 1.5;
                return fixed4(_Color.rgb * a, saturate(a) * _Color.a);
            }
            ENDCG
        }
    }
}
