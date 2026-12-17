Shader "HillDrive/URP VertexColor Lit"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Contrast ("Color Contrast", Range(0.8, 1.6)) = 1.22
        _ShadowStrength ("Shadow Strength", Range(0.0, 1.0)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float4 color       : COLOR;
                float  fogFactor   : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Contrast;
                half _ShadowStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 normalWS = normalize(IN.normalWS);

                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half shadow = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 sun = mainLight.color * (NdotL * shadow * 1.15h);

                // Hemisphere ambient (cool sky top, warm earth bottom) for rich low-poly depth
                half hemi = normalWS.y * 0.5h + 0.5h;
                half3 skyAmb = half3(0.42h, 0.52h, 0.66h);
                half3 groundAmb = half3(0.22h, 0.20h, 0.17h);
                half3 ambient = lerp(groundAmb, skyAmb, hemi) * 0.75h;

                half3 albedo = saturate((IN.color.rgb - 0.5h) * _Contrast + 0.5h) * _BaseColor.rgb;
                half3 col = albedo * (ambient + sun);
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
