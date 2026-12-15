Shader "GameHackathon/Low Poly Night"
{
    Properties
    {
        _BaseColor("Color", Color) = (1,1,1,1)
        _BaseMap("Texture", 2D) = "white" {}
        _EmissionColor("Emission", Color) = (0,0,0,1)
        _AmbientColor("Night fill", Color) = (.18,.22,.32,1)
        _Cull("Cull", Float) = 0
        _GroundSnow("Snow ground grain", Range(0,1)) = 0
        _WorldTextureScale("World paving scale", Float) = 0
        _SnowAmount("Snow on upper faces", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _EmissionColor;
                float4 _AmbientColor;
                float _SnowAmount;
                float _GroundSnow;
                float _WorldTextureScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS);
                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 lighting = _AmbientColor.rgb + moon.color * saturate(dot(normal, moon.direction))
                    * moon.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint i = 0; i < count; i++)
                {
                    Light lamp = GetAdditionalLight(i, input.positionWS);
                    lighting += lamp.color * saturate(dot(normal, lamp.direction)) * lamp.distanceAttenuation;
                }
                #endif
                float snow = smoothstep(.1, .6, normal.y) * _SnowAmount;
                float3 baseColor = lerp(_BaseColor.rgb, float3(.86, .92, .95), snow);
                if (_WorldTextureScale > 0) { baseColor *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.positionWS.xz * _WorldTextureScale).rgb; }
                float grain = frac(sin(dot(floor(input.positionWS.xz * 35), float2(12.9898, 78.233))) * 43758.5453);
                float drift = sin(input.positionWS.x * .7 + sin(input.positionWS.z * .43)) * .012;
                baseColor *= 1 + _GroundSnow * ((grain - .5) * .045 + drift);
                return half4(MixFog(baseColor * lighting + _EmissionColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 depthVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }
            half4 depthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 shadowVert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }
            half4 shadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
