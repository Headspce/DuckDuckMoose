Shader "DuckDuckMoose/Solid"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (0.4, -0.8, 0.45, 0)
        _SunColor ("Sun colour", Vector) = (0.6, 0.6, 0.55, 1)
        _SkyColor ("Light from above", Vector) = (0.55, 0.58, 0.62, 1)
        _GroundColor ("Light from below", Vector) = (0.35, 0.33, 0.36, 1)
        _Wind ("Wind", Vector) = (0, 0, 0, 1)
        _Look ("Above world, waves, clouds, opacity", Vector) = (0, 0, 0, 1)
        _Finish ("Detail scale, detail strength, sea level, light ripples", Vector) = (0.4, 1, -100, 0)
        _Detail ("Surface detail", 2DArray) = "" {}
        [Enum(Off, 0, Front, 1, Back, 2)] _Cull ("Hide faces", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"

            Varyings vert(Attributes v) { return TransformVertex(v); }

            float4 frag(Varyings i) : SV_Target
            {
                return FinalColor(ShadeSurface(i), 1.0);
            }
            ENDHLSL
        }
    }
}
