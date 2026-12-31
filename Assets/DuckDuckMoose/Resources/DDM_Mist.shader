// Soft cloud: pieces cut from a real photo that always face the camera and drift a little.
// Each corner carries the middle of its piece as its position, and its own offset in the second texture coordinate.
Shader "DuckDuckMoose/Mist"
{
    Properties
    {
        _Puffs ("Four pieces of cloud", 2D) = "white" {}
        _Tint ("Colour", Vector) = (1, 1, 1, 1)
        _Shade ("Colour of the hollows", Vector) = (0.6, 0.68, 0.8, 1)
        _Look ("Unused, unused, unused, opacity", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-100" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _Puffs;
            SamplerState sampler_Puffs;
            float4 _Tint;
            float4 _Shade;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 world = mul(unity_ObjectToWorld, float4(v.pos, 1.0)).xyz;
                float3 ahead = normalize(world - _WorldSpaceCameraPos);
                float3 right = normalize(cross(float3(0.0, 1.0, 0.0), ahead));
                float3 up = cross(ahead, right);
                float phase = v.shape.z;
                world.x += sin(_DDMTime * 0.21 + phase) * 0.22;
                world.y += sin(_DDMTime * 0.33 + phase * 1.7) * 0.07;
                float grow = 1.0 + 0.04 * sin(_DDMTime * 0.27 + phase * 2.3);
                world += (right * v.shape.x + up * v.shape.y) * grow;
                o.color = v.color;
                o.world = world;
                o.data = v.data;
                o.pos = mul(unity_MatrixVP, float4(world, 1.0));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float4 puff = _Puffs.Sample(sampler_Puffs, i.data);
                float3 rgb = lerp(_Shade.rgb, _Tint.rgb, saturate(puff.r * 1.9 - 0.9)) * i.color.rgb;
                return FinalColor(Hazed(rgb, i.world), saturate(puff.g * 1.06 - 0.03) * i.color.a * _Look.w);
            }
            ENDHLSL
        }
    }
}
