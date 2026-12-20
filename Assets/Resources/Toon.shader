Shader "HexPuzzle/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Shade("Shadow tint", Color) = (.67,.63,.77,1)
        _Threshold("Sunlit threshold", Range(.1,1)) = .62
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Ink("Rim ink", Color) = (0,0,0,1)
        [HideInInspector] _Width("Rim width", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _HEX_RIM
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _Shade;
                half _Threshold;
                half4 _Ink;
                float _Width;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                #if defined(_HEX_RIM)
                    float2 plot : TEXCOORD3;
                #endif
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(normal);
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                #if defined(_HEX_RIM)
                    output.plot = position.xz;
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.world));
                half facing = dot(normalize(input.normal), sun.direction);
                half lit = .48h * step(.04h, facing) + .52h * step(_Threshold, facing);
                // Keep cast shadows crisp while softening their outermost pixels.
                lit *= smoothstep(.34h, .66h, sun.shadowAttenuation);
                half3 tint = lerp(_Shade.rgb, saturate(sun.color), lit);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 color = base * _BaseColor.rgb * tint;
                #if defined(_HEX_RIM)
                    // Follow the flat top of HexTileMesh, clear of the beveled sides.
                    float2 p = abs(input.plot);
                    float edge = max(p.x, dot(p, float2(.5, .8660254)));
                    float distance = .88 * .8660254 - edge;
                    float pixels = _Width * min(_ScaledScreenParams.x, _ScaledScreenParams.y) / 540;
                    float rim = step(.99h, input.normal.y) * saturate(pixels - distance / max(fwidth(edge), .00001));
                    color = lerp(color, _Ink.rgb, .85h * rim);
                #endif
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
