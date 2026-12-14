// Señal de salida de emergencia (URP, unlit emisivo).
// Mismas propiedades que SG_SenalEmergencia.shadergraph: el script solo cambia _Estado.
//   _Estado = 0 Normal (verde fijo) | 1 Emergencia (ámbar pulsante + flecha animada) | 2 Bloqueada (rojo parpadeo rápido)
Shader "Custom/SenalEmergencia"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.05, 0.85, 0.25, 1)
        _EmissionColor ("Emission (no usado)", Color) = (0, 0, 0, 1)
        _ColorNormal ("Color Normal", Color) = (0.05, 0.85, 0.25, 1)
        _ColorEmergencia ("Color Emergencia", Color) = (1.0, 0.72, 0.05, 1)
        _ColorBloqueada ("Color Bloqueada", Color) = (1.0, 0.08, 0.05, 1)
        _Estado ("Estado (0 normal, 1 emergencia, 2 bloqueada)", Range(0, 2)) = 0
        _VelocidadParpadeo ("Velocidad Parpadeo", Float) = 4.5
        _IntensidadEmision ("Intensidad Emision", Float) = 1.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EmissionColor;
                half4 _ColorNormal;
                half4 _ColorEmergencia;
                half4 _ColorBloqueada;
                float _Estado;
                float _VelocidadParpadeo;
                float _IntensidadEmision;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float estado = round(_Estado);
                half3 col = _ColorNormal.rgb;
                float k = 1.0;

                if (estado > 1.5)
                {
                    // Bloqueada: rojo intermitente rápido
                    float s = 0.5 + 0.5 * sin(t * _VelocidadParpadeo * 2.2 * 1.55);
                    col = _ColorBloqueada.rgb;
                    k = s > 0.45 ? 2.1 : 0.25;
                }
                else if (estado > 0.5)
                {
                    // Emergencia: ámbar pulsante con franjas que avanzan (indican la dirección)
                    float s = 0.5 + 0.5 * sin(t * _VelocidadParpadeo);
                    float franja = step(0.5, frac(i.uv.x * 3.0 - t * 1.5));
                    col = _ColorEmergencia.rgb;
                    k = lerp(0.4, 1.6, s) + franja * 0.35;
                }

                half3 c = col * k * _IntensidadEmision;
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
