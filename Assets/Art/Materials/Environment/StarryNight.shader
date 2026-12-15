Shader "GameHackathon/Starry Night"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f output;
                output.position = UnityObjectToClipPos(vertex);
                output.direction = vertex.xyz;
                return output;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 cell = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(cell), hash(cell + float2(1,0)), f.x),
                    lerp(hash(cell + float2(0,1)), hash(cell + 1), f.x), f.y);
            }
            float crater(float2 uv, float2 center, float radius)
            {
                float r = length(uv - center) / radius;
                return -.12 * (1 - smoothstep(.55, .9, r))
                    + .08 * (smoothstep(.72, .9, r) - smoothstep(.9, 1.08, r));
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float2 uv = float2(atan2(d.x, d.z) / UNITY_TWO_PI + .5,
                    asin(clamp(d.y, -1, 1)) / UNITY_PI + .5);
                float2 grid = uv * float2(1024, 512);
                float2 cell = floor(grid);
                float seed = hash(cell);
                float2 center = .25 + .5 * float2(hash(cell + 17), hash(cell + 91));
                float radius = lerp(.07, .19, hash(cell + 41));
                float stars = (1 - smoothstep(radius * .3, radius, length(frac(grid) - center)))
                    * step(.996, seed) * smoothstep(-.02, .10, d.y);
                float3 sky = lerp(float3(.025, .038, .075), float3(.003, .007, .025), saturate(d.y));
                float3 moonDirection = normalize(float3(.55, .28, 1));
                float angle = acos(clamp(dot(d, moonDirection), -1, 1));
                float moon = 1 - smoothstep(.024, .026, angle);
                float glow = exp(-angle * 27) * .07;
                float3 moonRight = normalize(cross(float3(0, 1, 0), moonDirection));
                float3 moonUp = cross(moonDirection, moonRight);
                float2 moonUV = float2(dot(d, moonRight), dot(d, moonUp)) / .025;
                float terrain = noise(moonUV * 3.2 + 19) * .65
                    + noise(moonUV * 7.3 + 41) * .25 + noise(moonUV * 25 + 7) * .10;
                float maria = 1 - smoothstep(.40, .59, terrain);
                float surface = .91 - .29 * maria + .08 * noise(moonUV * 65);
                surface += crater(moonUV, float2(-.32, .25), .24)
                    + crater(moonUV, float2(.38, -.18), .15)
                    + crater(moonUV, float2(-.16, -.56), .12)
                    + crater(moonUV, float2(.47, .45), .10);
                float limb = .58 + .42 * sqrt(saturate(1 - dot(moonUV, moonUV)));
                float3 color = sky + stars * float3(.78, .85, 1) + glow * float3(.5, .65, 1);
                color = lerp(color, float3(1, .97, .89) * surface * limb, moon);
                float2 cloudUV = d.xz / max(.12, d.y + .2) * 2.4 + _Time.y * float2(.006, .002);
                float clouds = noise(cloudUV) * .6 + noise(cloudUV * 2.03) * .3
                    + noise(cloudUV * 4.1) * .1;
                float cover = smoothstep(.49, .71, clouds) * smoothstep(.01, .20, d.y) * .8;
                color = lerp(color, float3(.075, .095, .14) + glow * .3, cover);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
