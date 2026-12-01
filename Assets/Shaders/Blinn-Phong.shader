Shader "Playground/BlinnPhong"
{
    Properties
    {
        _BaseColor     ("Base Color", Color) = (1, 1, 1, 1)
        _SpecIntensity ("Specular Intensity", Range(0, 2)) = 10
        _Shininess     ("Shininess", Range(1, 256)) = 32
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
                half  _SpecIntensity;
                half  _Shininess;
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
                float3 positionWS  : TEXCOORD1;   // NEW: needed to find V
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionWS  = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;

                // --- Diffuse ---
                float NdotL = max(dot(N, L), 0.0);
                float3 diffuse = NdotL * mainLight.color * _BaseColor.rgb;

                float3 ambient = SampleSH(N) * _BaseColor.rgb;

                // --- Specular ---
                float3 V = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float3 H = normalize(L + V);
                float NdotH = max(dot(N, H), 0.0);
                float spec = pow(NdotH, _Shininess);
                if (NdotL <= 0.0) spec = 0.0;
                float3 specular = spec * _SpecIntensity * mainLight.color;

                return half4(diffuse + specular + ambient, 1);
            }
            ENDHLSL
        }
    }
}