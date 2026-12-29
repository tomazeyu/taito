// Paese di legno: la sfocatura in alto e in basso, come le foto dei plastici (tilt-shift). Due passaggi (orizzontale e
// verticale), con la forza che dipende dall'altezza sullo schermo: niente sfocatura nella fascia di mezzo.
Shader "Hidden/Taito/Sfocatura"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float4 _Passo; // xy: un pixel in uv
        float4 _Sfocatura; // x: forza (0..1), y: raggio in pixel, z: fascia alta (da dove comincia), w: fascia bassa

        float Quanto(float y)
        {
            // Piena forza poco dopo l'inizio della fascia: a quartiere intero i bordi estremi sono solo sfondo.
            float alto = smoothstep(_Sfocatura.z, _Sfocatura.z + 0.12, y);
            float basso = smoothstep(_Sfocatura.w, _Sfocatura.w - 0.12, y);
            return saturate(max(alto, basso)) * _Sfocatura.x;
        }

        half4 Sfoca(float2 uv, float2 verso)
        {
            float q = Quanto(uv.y);
            half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
            if (q <= 0.001) return c;
            float2 passo = verso * _Passo.xy * _Sfocatura.y * q;
            const float p[4] = { 0.2270270, 0.1945946, 0.1216216, 0.0540540 };
            half4 s = c * 0.2270270;
            [unroll] for (int i = 1; i < 4; i++)
            {
                s += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + passo * i) * p[i];
                s += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - passo * i) * p[i];
            }

            return s / (0.2270270 + 2.0 * (0.1945946 + 0.1216216 + 0.0540540));
        }
        ENDHLSL

        Pass
        {
            Name "Orizzontale"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frammento
            half4 Frammento(Varyings i) : SV_Target { return Sfoca(i.texcoord, float2(1, 0)); }
            ENDHLSL
        }

        Pass
        {
            Name "Verticale"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frammento
            half4 Frammento(Varyings i) : SV_Target { return Sfoca(i.texcoord, float2(0, 1)); }
            ENDHLSL
        }
    }
}
