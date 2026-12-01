Shader "Playground/Toon"
{
    Properties
    {
        _BaseColor  ("Base Color", Color) = (1, 1, 1, 1)
        _Bands      ("Bands", Range(1, 8)) = 3
        _Softness   ("Edge Softness", Range(0, 0.5)) = 0.02
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Bands;
                half _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float NdotL = max(dot(N, L), 0.0);

                float3 ambient = SampleSH(N) * _BaseColor.rgb;

                float x    = NdotL * _Bands;              // stretch 0..1 to 0..bands
                float band = floor(x);                    // which band: 0, 1, 2, ...
                float f    = frac(x);                     // position inside the band, 0..1
                float soft = max(_Softness, 0.001);       // avoid a == b, see below
                float s    = smoothstep(0.5 - soft, 0.5 + soft, f);
                float stepped = (band + s) / _Bands;

                float3 finalColor = stepped * mainLight.color * _BaseColor.rgb + ambient;

                return half4(finalColor, 1);
            }
            ENDHLSL
        }
    }
}