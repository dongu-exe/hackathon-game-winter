Shader "GameHackathon/Window Glass"
{
    Properties { _BaseColor("Tint", Color) = (.35,.55,.65,.16) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _BaseColor; CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; };
            V vert(float4 p : POSITION) { V o; o.positionCS = TransformObjectToHClip(p.xyz); return o; }
            half4 frag(V i) : SV_Target { return _BaseColor; }
            ENDHLSL
        }
    }
}
