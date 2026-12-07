Shader "HillDrive/HimalayanTriplanarTerrain"
{
    Properties
    {
        [Header(Himalayan Cliff Rock Triplanar)]
        _RockTex ("Cliff Rock Albedo", 2D) = "gray" {}
        _RockBump ("Cliff Rock Normal", 2D) = "bump" {}
        _RockColor ("Rock Tint", Color) = (0.76, 0.72, 0.66, 1)
        _RockScale ("Rock World Scale", Float) = 0.085
        _RockBumpScale ("Rock Normal Strength", Range(0, 2)) = 1.15

        [Header(Cut Soil and Gravel Scree)]
        _SoilTex ("Cut Soil Albedo", 2D) = "gray" {}
        _SoilColor ("Soil Tint", Color) = (0.78, 0.70, 0.58, 1)
        _SoilScale ("Soil World Scale", Float) = 0.11

        [Header(Alpine Pine Grass)]
        _GrassTex ("Grass Albedo", 2D) = "gray" {}
        _GrassColor ("Grass Tint", Color) = (0.48, 0.58, 0.34, 1)
        _GrassScale ("Grass World Scale", Float) = 0.075

        [Header(High Altitude Snow)]
        _SnowTex ("Snow Albedo", 2D) = "white" {}
        _SnowColor ("Snow Tint", Color) = (0.92, 0.95, 0.99, 1)
        _SnowHeight ("Snow Start Altitude Y", Float) = 320.0
        _SnowBlend ("Snow Transition Range", Float) = 60.0

        [Header(Slope and Stratification)]
        _RockSlopeStart ("Rock Slope Threshold", Range(0.1, 0.85)) = 0.30
        _RockSlopeSharpness ("Rock Slope Sharpness", Range(1.0, 12.0)) = 5.5
        _StrataStrength ("Rock Strata Banding", Range(0.0, 0.45)) = 0.18
        _MacroVariation ("Macro Anti Tiling Strength", Range(0.0, 0.4)) = 0.22
        _Smoothness ("Surface Smoothness Matte Rock", Range(0.0, 0.4)) = 0.07
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry-100"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 shadowCoord: TEXCOORD2;
                float  fogCoord   : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_RockTex);  SAMPLER(sampler_RockTex);
            TEXTURE2D(_RockBump); SAMPLER(sampler_RockBump);
            TEXTURE2D(_SoilTex);  SAMPLER(sampler_SoilTex);
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_SnowTex);  SAMPLER(sampler_SnowTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _RockColor;
                float _RockScale;
                float _RockBumpScale;
                half4 _SoilColor;
                float _SoilScale;
                half4 _GrassColor;
                float _GrassScale;
                half4 _SnowColor;
                float _SnowHeight;
                float _SnowBlend;
                float _RockSlopeStart;
                float _RockSlopeSharpness;
                float _StrataStrength;
                float _MacroVariation;
                half  _Smoothness;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float ValueNoise2D(float2 p)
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

            half3 SampleTriplanarAlbedo(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 weights, float scale)
            {
                half3 cx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * scale).rgb;
                half3 cy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * scale).rgb;
                half3 cz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * scale).rgb;
                return cx * weights.x + cy * weights.y + cz * weights.z;
            }

            float3 SampleTriplanarNormal(TEXTURE2D_PARAM(bumpTex, samp), float3 posWS, float3 normalWS, float3 weights, float scale, float strength)
            {
                float3 tnx = UnpackNormalScale(SAMPLE_TEXTURE2D(bumpTex, samp, posWS.zy * scale), strength);
                float3 tny = UnpackNormalScale(SAMPLE_TEXTURE2D(bumpTex, samp, posWS.xz * scale), strength);
                float3 tnz = UnpackNormalScale(SAMPLE_TEXTURE2D(bumpTex, samp, posWS.xy * scale), strength);

                // Whiteout blend per axis into world space
                float3 nx = float3(normalWS.x, tnx.y + normalWS.y, tnx.x + normalWS.z);
                float3 ny = float3(tny.x + normalWS.x, normalWS.y, tny.y + normalWS.z);
                float3 nz = float3(tnz.x + normalWS.x, tnz.y + normalWS.y, normalWS.z);
                return normalize(nx * weights.x + ny * weights.y + nz * weights.z);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs vpi = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vpi.positionCS;
                output.positionWS = vpi.positionWS;
                output.normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                output.shadowCoord = GetShadowCoord(vpi);
                output.fogCoord = ComputeFogFactor(vpi.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 posWS = input.positionWS;
                float3 nGeom = normalize(input.normalWS);

                // Sharp triplanar blend weights — completely eliminates vertical cliff stretching
                float3 triW = pow(abs(nGeom), 4.0);
                triW /= max(dot(triW, float3(1.0, 1.0, 1.0)), 0.0001);

                // Low-frequency macro noise breaks up tiling across huge mountains
                float macro1 = ValueNoise2D(posWS.xz * 0.012);
                float macro2 = ValueNoise2D(posWS.xy * 0.025 + posWS.zy * 0.018);
                float macroFactor = lerp(1.0 - _MacroVariation, 1.0 + _MacroVariation, macro1 * 0.65 + macro2 * 0.35);

                // Subtle geological Himalayan rock strata banding
                float strataWave = sin(posWS.y * 0.42 + macro1 * 6.0) * 0.5 + 0.5;
                float strataTint = lerp(1.0 - _StrataStrength, 1.0 + _StrataStrength * 0.65, strataWave);

                // Sample textures
                half3 rockCol = SampleTriplanarAlbedo(TEXTURE2D_ARGS(_RockTex, sampler_RockTex), posWS, triW, _RockScale) * _RockColor.rgb * strataTint;
                half3 soilCol = SampleTriplanarAlbedo(TEXTURE2D_ARGS(_SoilTex, sampler_SoilTex), posWS, triW, _SoilScale) * _SoilColor.rgb;
                half3 grassCol = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, posWS.xz * _GrassScale).rgb * _GrassColor.rgb;
                half3 snowCol = SAMPLE_TEXTURE2D(_SnowTex, sampler_SnowTex, posWS.xz * 0.06).rgb * _SnowColor.rgb;

                // Slope-driven geological blending (flat = alpine grass, medium = earthy cut-soil, steep = crisp triplanar rock)
                float slope = 1.0 - saturate(nGeom.y);
                float soilMask = saturate((slope - (_RockSlopeStart * 0.45)) * 4.5);
                float rockMask = saturate((slope - _RockSlopeStart) * _RockSlopeSharpness);

                half3 albedo = lerp(grassCol, soilCol, soilMask * 0.85);
                albedo = lerp(albedo, rockCol, rockMask);

                // High-altitude Himalayan snow cap on flatter upper ridges
                float snowAlt = saturate((posWS.y - _SnowHeight) / max(_SnowBlend, 1.0));
                float snowMask = saturate(snowAlt * (1.0 - rockMask * 0.75) * (0.7 + 0.3 * macro1));
                albedo = lerp(albedo, snowCol, snowMask);

                // Apply macro variation & slight crevice darkening on rocky cliffs
                albedo *= macroFactor;

                // Triplanar rock normal detail on slopes
                float3 N = SampleTriplanarNormal(TEXTURE2D_ARGS(_RockBump, sampler_RockBump), posWS, nGeom, triW, _RockScale, _RockBumpScale * lerp(0.35, 1.0, rockMask));

                // URP Main Light + Real-Time Shadows
                Light mainLight = GetMainLight(input.shadowCoord);
                float NdotL = saturate(dot(N, mainLight.direction));
                float shadowAtten = lerp(1.0, mainLight.shadowAttenuation, 0.65);

                // Warm sunlight + natural sky-hemisphere bounce so shadowed gorge walls remain crisp & readable
                float wrapDiffuse = saturate((dot(N, mainLight.direction) + 0.28) / 1.28);
                half3 directLight = mainLight.color * (NdotL * shadowAtten * 0.88 + wrapDiffuse * 0.18 * shadowAtten);

                // Natural hemispherical ambient (bright cool sky bounce from above, warm earthy bounce from valley)
                half3 shAmbient = SampleSH(N);
                half3 valleyBounce = lerp(half3(0.28, 0.26, 0.23), half3(0.46, 0.56, 0.70), saturate(N.y * 0.5 + 0.5));
                half3 ambient = max(shAmbient, valleyBounce * 0.85h);

                // Very subtle matte specular sheen on sunlit snow/wet edges only
                float3 V = normalize(GetWorldSpaceViewDir(posWS));
                float3 H = normalize(mainLight.direction + V);
                float specPow = lerp(12.0, 32.0, snowMask);
                half specStrength = lerp(_Smoothness * 0.15h, 0.22h, snowMask);
                half3 specular = mainLight.color * pow(saturate(dot(N, H)), specPow) * specStrength * shadowAtten;

                half3 finalColor = albedo * (directLight + ambient) + specular;
                finalColor = MixFog(finalColor, input.fogCoord);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
