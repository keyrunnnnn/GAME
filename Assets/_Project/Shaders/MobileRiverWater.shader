Shader "HillDrive/MobileRiverWater"
{
    Properties
    {
        _BaseColor ("Shallow Water Color", Color) = (0.16, 0.58, 0.66, 0.82)
        _DeepColor ("Deep Water Color", Color) = (0.06, 0.26, 0.38, 0.94)
        _FoamColor ("Foam Color", Color) = (0.92, 0.97, 1.00, 0.90)
        _FlowSpeed ("Flow Speed", Float) = 1.35
        _FlowDirection ("Flow Direction (XY)", Vector) = (0.0, 1.0, 0.0, 0.0)
        _WaveScale ("Wave Scale", Float) = 3.5
        _FoamThreshold ("Foam Crest Threshold", Range(0.0, 1.0)) = 0.62
        _Smoothness ("Surface Smoothness", Range(0.0, 1.0)) = 0.90
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.05
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent" 
            "RenderPipeline" = "UniversalPipeline" 
            "IgnoreProjector" = "True"
        }

        LOD 200
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 normalOS     : NORMAL;
                float2 uv           : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float2 uv           : TEXCOORD2;
                float fogFactor     : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _FlowSpeed;
                float4 _FlowDirection;
                float _WaveScale;
                half _FoamThreshold;
                half _Smoothness;
                half _Metallic;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _FlowSpeed;
                float2 dir = normalize(_FlowDirection.xy);

                // Dual UV scrolling wave frequencies for natural mountain river turbulence
                float2 uv1 = input.uv * _WaveScale + dir * time;
                float2 uv2 = input.uv * (_WaveScale * 1.6) - dir * (time * 0.75) + float2(0.35, 0.15);

                // Procedural sine-wave ripple normal distortion
                float wave1 = sin(uv1.x * 6.2831 + uv1.y * 3.1415);
                float wave2 = cos(uv2.x * 4.7123 - uv2.y * 6.2831);
                float combinedWave = (wave1 + wave2) * 0.5;

                // Tangent-space normal perturbation
                float3 perturbedNormalWS = normalize(input.normalWS + float3(wave1 * 0.12, 0.0, wave2 * 0.12));

                // Foam pattern at wave crests
                float foamFactor = saturate((combinedWave - _FoamThreshold) / (1.0 - _FoamThreshold + 0.001));

                // River depth gradient (subtle edge translucency)
                half4 waterCol = lerp(_BaseColor, _DeepColor, saturate(input.uv.y * 0.8 + 0.2));
                half4 finalAlbedo = lerp(waterCol, _FoamColor, foamFactor * 0.75);

                // Main light directional specular & diffuse
                Light mainLight = GetMainLight();
                float3 viewDirWS = normalize(GetCameraPositionWS() - input.positionWS);
                float NdotL = saturate(dot(perturbedNormalWS, mainLight.direction));
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                float NdotH = saturate(dot(perturbedNormalWS, halfDir));
                float specular = pow(NdotH, 48.0) * _Smoothness * 1.5;

                half3 diffuse = mainLight.color * (NdotL * 0.8 + 0.2);
                half3 color = finalAlbedo.rgb * diffuse + mainLight.color * specular;

                color = MixFog(color, input.fogFactor);
                return half4(color, finalAlbedo.a);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
