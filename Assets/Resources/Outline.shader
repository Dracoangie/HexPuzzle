Shader "HexPuzzle/Outline"
{
    Properties
    {
        _Ink("Ink", Color) = (.25,.19,.31,1)
        _Width("Width at 540 px", Range(0,4)) = 1.55
        [HideInInspector] _Life("Building motion", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "BuildingMotion.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Ink;
                float _Width;
                float4 _Life;
            CBUFFER_END

            float4 Vert(float3 position : POSITION, float3 smoothNormal : TEXCOORD2) : SV_POSITION
            {
                AnimateBuilding(position, _Life);
                float4 clipPos = TransformObjectToHClip(position);
                float3 normal = TransformObjectToWorldNormal(smoothNormal, false);
                float2 direction = TransformWorldToViewDir(normal).xy;
                // Render textures can flip the camera projection vertically.
                direction.y *= _ProjectionParams.x;
                direction *= rsqrt(max(dot(direction, direction), .0001));
                // Scale with the short edge, including the small preview render target.
                float2 size = _ScaledScreenParams.xy;
                float pixels = .42 * _Width * max(.8, min(size.x, size.y) / 540.0);
                clipPos.xy += direction * (2 * pixels / size) * clipPos.w;
                return clipPos;
            }

            half4 Frag() : SV_Target { return _Ink; }
            ENDHLSL
        }
    }
}
