// The matte painting behind the worlds: a real photo of clouds that loops from side to side and slowly scrolls.
// Two paintings can show at once, so one world's sky melts into the next.
Shader "DuckDuckMoose/Clouds"
{
    Properties
    {
        _From ("Painting we are leaving", 2D) = "white" {}
        _To ("Painting we are heading to", 2D) = "white" {}
        _FromTint ("Colour over the first one", Vector) = (1, 1, 1, 1)
        _ToTint ("Colour over the second one", Vector) = (1, 1, 1, 1)
        _View ("Width over height, how far it has scrolled, how much of the second one shows", Vector) = (1.78, 0, 1, 0)
        _Shape ("Width over height of each painting", Vector) = (2, 2, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "DDM_Common.hlsl"
            Texture2D _From;
            Texture2D _To;
            SamplerState sampler_From;
            SamplerState sampler_To;
            float4 _FromTint;
            float4 _ToTint;
            float4 _View;
            float4 _Shape;

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.world = float3(v.pos.x * _View.x + _View.y, v.pos.y + 0.5, 0.0);
                o.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, float4(v.pos, 1.0)));
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 from = _From.Sample(sampler_From, float2(i.world.x / _Shape.x, i.world.y)).rgb * _FromTint.rgb;
                float3 to = _To.Sample(sampler_To, float2(i.world.x / _Shape.y, i.world.y)).rgb * _ToTint.rgb;
                return FinalColor(lerp(from, to, _View.z), 1.0);
            }
            ENDHLSL
        }
    }
}
