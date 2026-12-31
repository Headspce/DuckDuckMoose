// Draws a mesh again, slightly larger and inside out, so only a thin edge shows, in a deep shade of the mesh's own colour.
Shader "DuckDuckMoose/Ink"
{
    Properties
    {
        _Width ("Line width", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            float _Width;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                float3 away = mul((float3x3)unity_ObjectToWorld, v.shape.xyz);
                float distance = mul(unity_MatrixVP, float4(world, 1.0)).w;
                // Nearly the same thickness on screen at any distance.
                world += normalize(away + 1e-5) * distance * 0.00105 * _Width;
                o.world = world;
                o.color = v.color;
                o.pos = mul(unity_MatrixVP, float4(world, 1.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                // Darker and a little richer, the way a real edge falls into shade. Never plain black.
                float3 c = i.color.rgb;
                return FinalColor(Hazed(c * lerp(0.3, 0.48, c), i.world), 1.0);
            }
            ENDHLSL
        }
    }
}
