// World lettering that hides behind walls. The built-in font shader draws over everything.
Shader "Big Pigeon/Sign Text"
{
    Properties
    {
        _MainTex ("Font", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END

            struct Input { float4 position : POSITION; half4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; half4 colour : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Output Vert(Input v)
            {
                Output o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.colour = v.colour * _Color;
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }

            half4 Frag(Output i) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.colour.a;
                return half4(MixFog(i.colour.rgb, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
