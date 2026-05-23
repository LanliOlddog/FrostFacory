Shader "Custom/SimpleWater"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.14, 0.52, 0.68, 0.55)
        [HDR] _FoamColor("Rim Color", Color) = (0.75, 0.94, 1.0, 1.0)
        _RimPower("Rim Power", Range(0.5, 8.0)) = 3.5
        _RimStrength("Rim Strength", Range(0.0, 2.0)) = 0.45
        _WaveScale("Wave Scale", Range(0.0, 0.2)) = 0.03
        _WaveSpeedX("Wave Speed X", Range(-3.0, 3.0)) = 0.35
        _WaveSpeedZ("Wave Speed Z", Range(-3.0, 3.0)) = 0.22
        _WaveHeight("Wave Height", Range(0.0, 0.25)) = 0.04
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
                half4 _FoamColor;
                half _RimPower;
                half _RimStrength;
                half _WaveScale;
                half _WaveSpeedX;
                half _WaveSpeedZ;
                half _WaveHeight;
            CBUFFER_END

            Varyings Vert(Attributes input)
            {
                Varyings output;

                float3 positionOS = input.positionOS.xyz;
                float waveTime = _Time.y;
                float wave = sin((positionOS.x * 1.7 + waveTime * _WaveSpeedX) * 3.14159 * _WaveScale * 8.0)
                           + cos((positionOS.z * 1.2 + waveTime * _WaveSpeedZ) * 3.14159 * _WaveScale * 8.0);
                positionOS.y += wave * _WaveHeight;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(positionOS);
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
                half rim = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower) * _RimStrength;

                half3 color = lerp(_BaseColor.rgb, _FoamColor.rgb, saturate(rim));
                half alpha = saturate(_BaseColor.a + rim * 0.25h);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
