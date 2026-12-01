Shader "Playground/Rim"
{
    Properties
    {
        _BaseColor    ("Base Color", Color) = (1, 1, 1, 1)
        _RimColor     ("Rim Color", Color) = (1, 1, 1, 1)
        _RimPower     ("Rim Power (falloff)", Range(0.5, 8)) = 3
        _RimIntensity ("Rim Intensity", Range(0, 3)) = 1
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
                half4 _RimColor;
                half  _RimPower;
                half  _RimIntensity;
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
                float3 positionWS  : TEXCOORD1;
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

                // --- Diffuse: same as before ---
                float NdotL = max(dot(N, L), 0.0);
                float3 diffuse = NdotL * mainLight.color * _BaseColor.rgb;

                float3 ambient = SampleSH(N) * _BaseColor.rgb;

                // --- Rim: new ---
                float3 V = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float NdotV = saturate(dot(N, V));
                float rim = 1 - NdotV;
                rim = pow(rim, _RimPower);
                float3 rimColor = rim * _RimIntensity * _RimColor.rgb;

                return half4(diffuse + rimColor + ambient, 1);
            }
            ENDHLSL
        }
    }
}