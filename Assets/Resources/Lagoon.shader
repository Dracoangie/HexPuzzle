Shader "HexPuzzle/Lagoon"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half3 water = lerp(half3(.095,.38,.54), half3(.34,.69,.76), uv.y);
                // Stagger the short, sunlit ripples across the water.
                float2 p = uv * _ScreenParams.xy / min(_ScreenParams.x, _ScreenParams.y) * float2(5, 12);
                float2 cell = floor(p);
                float seed = frac(dot(cell, float2(.319,.714)) + .157 * cell.y * cell.x);
                float2 d = frac(p) - .5;
                d -= .28 * float2(sin(seed * 19 + _Time.y * .38), cos(seed * 27));
                d.y *= .42;
                half ripple = 1 - smoothstep(.008,.018,length(float2(max(0,abs(d.x)-.06*seed), d.y)));
                return half4(water + ripple * (.03 + .13 * seed), 1);
            }
            ENDHLSL
        }
    }
}
