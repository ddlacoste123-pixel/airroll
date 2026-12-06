// Ground shader for the diggable terrain: texture tinted by the mesh's vertex colours,
// which darken as the ground is dug deeper. Built-in render pipeline.
Shader "Airroll/DigTerrain"
{
    Properties
    {
        _MainTex ("Detail (greyscale)", 2D) = "white" {}
        _DetailStrength ("Detail strength", Range(0, 1)) = 0.35
        _Glossiness ("Smoothness", Range(0, 1)) = 0.08
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        half _DetailStrength;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            half detail = tex2D(_MainTex, IN.uv_MainTex).r;
            half shade = lerp(1.0, detail * 1.3, _DetailStrength);
            o.Albedo = IN.color.rgb * shade;
            o.Metallic = 0;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
