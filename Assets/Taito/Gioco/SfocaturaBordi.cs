using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Taito.Gioco
{
    /// <summary>
    /// Paese di legno: la sfocatura in alto e in basso sullo schermo, come la foto di un plastico. E' un effetto sullo
    /// schermo e non la profondita' di campo di URP: con la telecamera ortografica quella sfoca solo il lontano (in modo
    /// gaussiano) e non il vicino. Si aggiunge alla telecamera da qui, senza toccare gli asset di URP; l'interfaccia viene
    /// disegnata dopo e resta nitida. La fascia di mezzo resta nitida, e da vicino (quando l'isolato riempie lo schermo)
    /// la sfocatura sparisce. [inventata per il gioco]
    /// </summary>
    public sealed class SfocaturaBordi : IDisposable
    {
        /// <summary>Dove comincia la sfocatura: sopra questa frazione dello schermo e sotto quest'altra.</summary>
        public const float FasciaAlta = 0.78f, FasciaBassa = 0.2f;

        /// <summary>Il raggio a 1080 righe (si scala con lo schermo).</summary>
        public const float RaggioPixel = 3.5f;

        /// <summary>Sotto questo zoom niente sfocatura; da questo in su piena.</summary>
        public const float ZoomNitido = 7f, ZoomPieno = 10f;

        public const string ChiaveMenu = "Taito.Sfocatura";

        private static readonly int Parametri = Shader.PropertyToID("_Sfocatura"), Passo = Shader.PropertyToID("_Passo");

        private readonly Material _materiale;
        private readonly Passaggio _passaggio;
        private readonly Func<bool> _accesa;

        /// <summary>Per le misure: se c'e' stata almeno una volta.</summary>
        public static bool Usata { get; private set; }

        /// <param name="accesa">Ogni fotogramma: la voce del menu (e la mappa di legno) dicono se sfocare.</param>
        public SfocaturaBordi(Material materiale, Func<bool> accesa)
        {
            _materiale = materiale;
            _accesa = accesa;
            _passaggio = new Passaggio(materiale);
            RenderPipelineManager.beginCameraRendering += Prima;
        }

        public void Dispose() => RenderPipelineManager.beginCameraRendering -= Prima;

        private void Prima(ScriptableRenderContext contesto, Camera camera)
        {
            if (_materiale == null || camera.cameraType != CameraType.Game || camera != Camera.main) return;
            if (!_accesa()) return;
            float forza = camera.orthographic ? Mathf.InverseLerp(ZoomNitido, ZoomPieno, camera.orthographicSize) : 1f;
            if (forza <= 0.001f) return;
            _materiale.SetVector(Parametri, new Vector4(forza, RaggioPixel * camera.pixelHeight / 1080f, FasciaAlta, FasciaBassa));
            _materiale.SetVector(Passo, new Vector4(1f / Mathf.Max(1, camera.pixelWidth), 1f / Mathf.Max(1, camera.pixelHeight), 0f, 0f));
            UniversalAdditionalCameraData dati = camera.GetUniversalAdditionalCameraData();
            if (dati == null || dati.scriptableRenderer == null) return;
            dati.scriptableRenderer.EnqueuePass(_passaggio);
            Usata = true;
        }

        private sealed class Passaggio : ScriptableRenderPass
        {
            private readonly Material _m;

            public Passaggio(Material m)
            {
                _m = m;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph grafo, ContextContainer dati)
            {
                var risorse = dati.Get<UniversalResourceData>();
                if (risorse.isActiveTargetBackBuffer) return;
                TextureHandle sorgente = risorse.activeColorTexture;
                TextureDesc d = grafo.GetTextureDesc(sorgente);
                d.name = "Sfocatura";
                d.clearBuffer = false;
                d.depthBufferBits = 0;
                d.msaaSamples = MSAASamples.None; // T70: con l'antialias acceso il passaggio di mezzo resta semplice
                TextureHandle meta = grafo.CreateTexture(d);
                grafo.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(sorgente, meta, _m, 0), "Sfocatura: orizzontale");
                grafo.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(meta, sorgente, _m, 1), "Sfocatura: verticale");
            }
        }
    }
}
