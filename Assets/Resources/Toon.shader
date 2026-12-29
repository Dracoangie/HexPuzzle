Shader "HexPuzzle/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Shade("Shadow tint", Color) = (.67,.63,.77,1)
        _Threshold("Sunlit threshold", Range(.1,1)) = .62
        [HideInInspector] _Cull("Cull", Float) = 2
        [HideInInspector] _Trails("Dirt trails", 2D) = "black" {}
        [HideInInspector] _TrailScale("Trail scale", Float) = 0
        [HideInInspector] _ErrorFlash("Error flash", Float) = 0
        [HideInInspector] _Preview("Placement preview", Float) = 0
        [HideInInspector] _Neighbor("Drag neighbor", Float) = 0
        [HideInInspector] _Life("Building motion", Vector) = (0,0,0,0)
        [HideInInspector] _Tide("Shallow water motion", Float) = 0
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
            #pragma multi_compile_local _ _HEX_RIM _LANDSCAPE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BuildingMotion.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Trails);
            SAMPLER(sampler_Trails);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _Shade;
                half _Threshold;
                float _TrailScale;
                half _ErrorFlash;
                half _Preview;
                half _Neighbor;
                half _Tide;
                float4 _Life;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half sprouts : TEXCOORD4;
                #if defined(_LANDSCAPE)
                    half3 pigment : COLOR;
                #endif
                #if defined(_HEX_RIM)
                    float2 plot : TEXCOORD3;
                #endif
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0, half4 pigment : COLOR)
            {
                Varyings output;
                output.sprouts = AnimateBuilding(position, _Life);
                float tide = _Tide;
                #if defined(_LANDSCAPE)
                    tide = 1 - pigment.a;
                #endif
                if (tide > 0)
                {
                    float phase = _Time.y * 1.65 + dot(position.xz, float2(1.1, .8));
                    float wave = tide * sin(phase);
                    position.xz += position.xz / max(length(position.xz), .01) * (.065 * wave);
                    position.y += .025 * wave;
                }
                output.world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(normal);
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                #if defined(_LANDSCAPE)
                    output.pigment = pigment.rgb;
                #endif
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
                color = lerp(color, half3(.72,.36,.065) * tint, .68h * input.sprouts);
                #if defined(_HEX_RIM)
                    // Soft patches of grass continue across neighboring plots.
                    float2 field = input.world.xz * 2.4;
                    half variation = sin(field.x + sin(field.y)) * cos(field.y * 1.6 + field.x);
                    color *= 1 + .055h * variation;
                    // Shade dirt in the ground itself, including across tile bevels.
                    float2 uv = input.world.xz * _TrailScale + .5;
                    half wear = SAMPLE_TEXTURE2D(_Trails, sampler_Trails, uv).r;
                    // Feather the verges and let the district color show through the dirt.
                    half trail = .40h * smoothstep(.09h, .86h, wear);
                    half3 dirt = lerp(half3(.48,.26,.092), half3(.76,.49,.21), smoothstep(.43h,.68h,wear));
                    dirt *= 1 - .095h * smoothstep(.78h, .98h, wear);
                    color = lerp(color, dirt * tint * (1 + .095h * variation), trail);
                    float2 p = abs(input.plot);
                    float edge = max(p.x, dot(p, float2(.5, .8660254)));
                    float distance = .978 * .8660254 - edge;
                    color *= lerp(.65h + .22h * trail, 1.h, smoothstep(0, .035, distance));
                #elif defined(_LANDSCAPE)
                    color *= input.pigment;
                #endif
                color = lerp(color, half3(.39, 1, .8) * tint, .46h * _Preview);
                color = lerp(color, half3(.13, .63, .96) * tint, .32h * _Neighbor);
                color = lerp(color, half3(1, .035, .055) * tint, _ErrorFlash);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
