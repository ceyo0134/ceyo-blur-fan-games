Shader "Ceyo/SkyPano"
{
    Properties
    {
        _Tex ("Panorama", 2D) = "grey" {}
        _Exposure ("Exposure", Float) = 1
        _Rotation ("Rotation", Float) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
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
            sampler2D _Tex;
            float _Exposure;
            float _Rotation;
            fixed4 _Tint;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float lon = atan2(d.x, d.z) / (2.0 * UNITY_PI) + 0.5 + _Rotation;
                float lat = asin(clamp(d.y, -1.0, 1.0)) / UNITY_PI + 0.5;
                // mip kullanma: atan2 dikisinde cizgi olusmasin
                fixed3 c = tex2Dlod(_Tex, float4(lon, lat, 0, 0)).rgb;
                return fixed4(c * _Tint.rgb * _Exposure, 1);
            }
            ENDCG
        }
    }
}
