Shader "Custom/TransparentColorWall"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.1, 0.8, 1.0, 0.35)
        [HDR] _EdgeColor("Edge Color", Color) = (0.4, 1.0, 1.2, 1.0)
        _EdgePower("Edge Power", Range(0.5, 8.0)) = 3.0
        _EdgeStrength("Edge Strength", Range(0.0, 2.0)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half _EdgePower;
                half _EdgeStrength;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.normalWS = normalize(normalInputs.normalWS);
                output.viewDirWS = GetWorldSpaceViewDir(positionInputs.positionWS);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = normalize(input.viewDirWS);
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _EdgePower) * _EdgeStrength;

                half3 color = _BaseColor.rgb + _EdgeColor.rgb * fresnel;
                half alpha = saturate(_BaseColor.a + fresnel * 0.35h);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
