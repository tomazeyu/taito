// Paese di legno: il colore nei vertici, la luce calda e le venature calcolate sul pezzo (come "grana" in
// docs/bozze/paese-di-legno/sorgenti/pl.js), senza immagini. Riceve e fa le ombre del sole.
Shader "Taito/Legno"
{
    Properties
    {
        _BaseColor ("Tinta (moltiplica il colore dei vertici)", Color) = (1, 1, 1, 1)
        _Venature ("Venature", Range(0, 1)) = 1
        _Piede ("Scuro ai piedi", Range(0, 1)) = 1
        _Luce ("Luce propria (i simboli)", Range(0, 1)) = 0
        _Piatto ("Colore piatto (viste a strati)", Range(0, 1)) = 0
        [HideInInspector] _SrcBlend ("Src", Float) = 1
        [HideInInspector] _DstBlend ("Dst", Float) = 0
        [HideInInspector] _ZWrite ("ZWrite", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Venature;
            half _Piede;
            half _Luce;
            half _Piatto;
        CBUFFER_END

        // Spenta dal menu delle misure: 1 toglie le venature a tutto il legno.
        float _TaitoSenzaVenature;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertice
            #pragma fragment Frammento
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertice(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.positionOS = i.positionOS.xyz;
                o.color = i.color;
                return o;
            }

            float H3(float3 p)
            {
                p = frac(p * 0.3183 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float N3(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(H3(i), H3(i + float3(1, 0, 0)), f.x), lerp(H3(i + float3(0, 1, 0)), H3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(H3(i + float3(0, 0, 1)), H3(i + float3(1, 0, 1)), f.x), lerp(H3(i + float3(0, 1, 1)), H3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            half4 Frammento(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // I colori nei vertici sono sRGB (le tavolozze della bozza): il progetto lavora in lineare.
                half3 albedo = SRGBToLinear(i.color.rgb);
                float3 vO = i.positionOS;

                // Le venature, come nella bozza: lungo l'asse del pezzo, due scale, sfumate da lontano.
                float venature = _Venature * (1.0 - _TaitoSenzaVenature) * (1.0 - _Piatto);
                if (venature > 0.001)
                {
                    float3 nn = normalize(cross(ddx(vO), ddy(vO)));
                    float3 an = abs(nn);
                    float3 q = vO + floor(i.color.rgb * 40.0) * 0.37 + 20.0;
                    float3 gg = an.y > 0.6 ? float3(q.x, q.z, 0) : an.x > 0.6 ? float3(q.z, q.y, 3) : float3(q.x, q.y, 7);
                    float ff = length(fwidth(vO));
                    float va = 1.0 - smoothstep(0.35, 1.1, ff * 15.0);
                    float vb = 1.0 - smoothstep(0.35, 1.1, ff * 62.0);
                    float on = N3(float3(gg.x * 0.7, gg.y * 2.0, gg.z)) * 2.2;
                    float s1 = N3(float3(gg.x * 0.9, gg.y * 15.0 + on, gg.z));
                    float s2 = N3(float3(gg.x * 3.0, gg.y * 62.0, gg.z));
                    albedo *= 1.0 + ((s1 - 0.5) * 0.2 * va + (s2 - 0.5) * 0.16 * vb) * venature;
                }

                // Un po' di scuro dove il pezzo tocca terra.
                if (_Piede > 0.001 && vO.y > -0.005) albedo *= lerp(1.0, lerp(0.66, 1.0, smoothstep(0.0, 0.13, vO.y)), _Piede);

                albedo *= _BaseColor.rgb;
                if (_Piatto > 0.999) return half4(albedo, _BaseColor.a);

                // Luce calda: cielo e terra (emisfero) piu' il sole con la sua ombra.
                float3 n = normalize(i.normalWS);
                half3 cielo = half3(1.0, 0.953, 0.875), terra = half3(0.49, 0.39, 0.28);
                half3 ambiente = lerp(terra, cielo, n.y * 0.5 + 0.5) * 0.62;
                float4 coordinate = TransformWorldToShadowCoord(i.positionWS);
                Light sole = GetMainLight(coordinate);
                half diretta = saturate(dot(n, sole.direction)) * sole.shadowAttenuation;
                half3 luce = ambiente + sole.color * half3(1.0, 0.92, 0.78) * diretta * 0.72;
                luce = lerp(luce, half3(1, 1, 1), _Luce);
                half3 colore = albedo * luce;
                colore = lerp(colore, albedo, _Piatto);
                return half4(colore, _BaseColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VerticeOmbra
            #pragma fragment FrammentoOmbra
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 VerticeOmbra(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 positionWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direzione = normalize(_LightPosition - positionWS);
            #else
                float3 direzione = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, direzione));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return positionCS;
            }

            half4 FrammentoOmbra() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VerticeProfondita
            #pragma fragment FrammentoProfondita
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 VerticeProfondita(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return TransformObjectToHClip(i.positionOS.xyz);
            }

            half FrammentoProfondita() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VerticeNormali
            #pragma fragment FrammentoNormali
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings VerticeNormali(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 FrammentoNormali(Varyings i) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
}
