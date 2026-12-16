Shader "GameHackathon/Stadium Beam"
{
    Properties
    {
        _BeamColor("Beam color", Color) = (1,.96,.78,1)
        _BeamLength("Length", Float) = 120
        _BeamRadius("Radius", Float) = 24
        _Density("Haze density", Float) = .009
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            Cull Front ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BeamColor;
                float _BeamLength, _BeamRadius, _Density;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            float BeamSample(float3 p)
            {
                float coneRadius = max(.01, _BeamRadius * p.z / _BeamLength);
                float edge = 1 - smoothstep(.35, 1, length(p.xy) / coneRadius);
                return edge * step(0, p.z) * step(p.z, _BeamLength) * rsqrt(1 + p.z * p.z * .0004);
            }
            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 surface = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 camera = GetCameraPositionWS();
                float3 direction = normalize(input.positionWS - camera);
                float3 center = TransformObjectToWorld(float3(0, 0, _BeamLength * .5));
                float3 offset = camera - center;
                float b = dot(offset, direction);
                float radiusSquared = _BeamLength * _BeamLength * .25 + _BeamRadius * _BeamRadius;
                float discriminant = b * b - dot(offset, offset) + radiusSquared;
                if (discriminant <= 0) { return 0; }
                float root = sqrt(discriminant);
                float start = max(0, -b - root);
                float end = min(-b + root, distance(camera, surface));
                if (end <= start) { return 0; }
                float3 originOS = TransformWorldToObject(camera);
                float3 directionOS = mul((float3x3)unity_WorldToObject, direction);
                #if defined(SHADER_API_MOBILE)
                if (_BeamLength <= 30)
                {
                    float shortStep = (end - start) / 12;
                    float shortDensity = 0;
                    [unroll] for (int j = 0; j < 12; j++)
                    { shortDensity += BeamSample(originOS + directionOS * (start + (j + .5) * shortStep)); }
                    return half4(_BeamColor.rgb * (1 - exp(-shortDensity * shortStep * _Density)), 0);
                }
                #endif
                float stepLength = (end - start) / 24;
                float density = 0;
                [unroll] for (int i = 0; i < 24; i++)
                {
                    float3 p = originOS + directionOS * (start + (i + .5) * stepLength);
                    density += BeamSample(p);
                }
                float glow = 1 - exp(-density * stepLength * _Density);
                return half4(_BeamColor.rgb * glow, 0);
            }
            ENDHLSL
        }
    }
}
