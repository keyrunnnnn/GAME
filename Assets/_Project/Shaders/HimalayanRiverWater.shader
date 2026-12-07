Shader "HillDrive/HimalayanRiverWater"
{
    Properties
    {
        _WaterMap ("River Rapids Texture", 2D) = "white" {}
        _ShallowColor ("Shallow Glacial Teal", Color) = (0.10, 0.44, 0.46, 0.92)
        _DeepColor ("Deep River Emerald", Color) = (0.03, 0.16, 0.22, 0.97)
        _FoamColor ("Whitewater Foam Color", Color) = (0.88, 0.94, 0.97, 1.0)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.52, 0.74, 0.90, 1.0)
        _FlowSpeed ("Flow Speed (X, Z)", Vector) = (0.04, 0.28, 0, 0)
        _RippleScale ("Ripple Tiling", Float) = 0.055
        _RippleStrength ("Ripple Normal Strength", Range(0.05, 1.0)) = 0.48
        _FoamIntensity ("Foam Streak Intensity", Range(0.0, 1.5)) = 0.62
        _SpecularPower ("Sun Specular Power", Range(8.0, 256.0)) = 140.0
        _SpecularIntensity ("Sun Specular Intensity", Range(0.0, 2.0)) = 1.15
        _FresnelPower ("Fresnel Power", Range(1.0, 8.0)) = 2.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float fogCoord    : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_WaterMap);
            SAMPLER(sampler_WaterMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _WaterMap_ST;
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half4 _SkyReflectColor;
                float4 _FlowSpeed;
                float _RippleScale;
                float _RippleStrength;
                float _FoamIntensity;
                float _SpecularPower;
                float _SpecularIntensity;
                float _FresnelPower;
            CBUFFER_END

            // Lightweight procedural hash & value noise (zero texture fetches)
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float2 wp = input.positionWS.xz * _RippleScale;
                float t = _Time.y;

                // Dual scrolling wave layers + Rishikesh/Ganga rapids texture
                float2 uv1 = wp + _FlowSpeed.xy * t;
                float2 uv2 = wp * 1.45 - float2(_FlowSpeed.x * 0.5, _FlowSpeed.y * 0.75) * t;

                half3 tex1 = SAMPLE_TEXTURE2D(_WaterMap, sampler_WaterMap, uv1 * 0.65).rgb;
                half3 tex2 = SAMPLE_TEXTURE2D(_WaterMap, sampler_WaterMap, uv2 * 0.55 + float2(0.37, 0.19)).rgb;
                half3 rapidsTex = lerp(tex1, tex2, 0.45h);

                float n1 = ValueNoise(uv1 * 4.0);
                float n2 = ValueNoise(uv2 * 6.5);
                float wave = (n1 * 0.6 + n2 * 0.4);

                // Analytic perturbed normal for crisp sun glints & sky Fresnel
                float nx = (ValueNoise((uv1 + float2(0.08, 0.0)) * 4.0) - n1) * _RippleStrength * 4.0;
                float nz = (ValueNoise((uv2 + float2(0.0, 0.08)) * 6.5) - n2) * _RippleStrength * 4.0;
                float3 N = normalize(input.normalWS + float3(nx, 0.0, nz));

                float3 V = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                // Blend rich glacial emerald-teal with subtle rapids texture (avoid neon cyan washout)
                float depthMix = saturate(n1 * 0.55 + n2 * 0.25 + 0.12);
                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, depthMix);
                waterCol = lerp(waterCol, rapidsTex * mainLight.color * 0.82h, 0.36h);

                // Fresnel sky reflection
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                waterCol = lerp(waterCol, _SkyReflectColor.rgb * mainLight.color, fresnel * 0.58);

                // Whitewater foam streaks along flow direction
                float streak = ValueNoise(float2(wp.x * 2.8, wp.y * 0.45 + t * _FlowSpeed.y * 2.4));
                float foamMask = smoothstep(0.68, 0.88, streak * 0.65 + wave * 0.55);
                waterCol = lerp(waterCol, _FoamColor.rgb * mainLight.color, foamMask * _FoamIntensity * 0.50);

                // Crisp sun specular sparkle + broad water sheen
                float specSharp = pow(saturate(dot(N, H)), _SpecularPower) * _SpecularIntensity;
                float specBroad = pow(saturate(dot(N, H)), 18.0) * 0.14;
                waterCol += mainLight.color * (specSharp + specBroad);

                half alpha = lerp(_DeepColor.a, _ShallowColor.a, depthMix);
                alpha = saturate(alpha + foamMask * 0.15 + fresnel * 0.1);

                waterCol = MixFog(waterCol, input.fogCoord);
                return half4(waterCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
