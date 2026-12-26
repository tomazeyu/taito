using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Le reazioni subito dopo una mossa (passo 5b): sopra il blocco una frase e il numero della variazione piu'
    /// grande, che sale appena e svanisce; sotto la barra in alto la differenza di tempo, denaro, uomini e sospetto.
    /// T23: quelle di una persona diventano il suo fumetto (<see cref="ArchiEFumetti"/>). Quelle di un isolato partono dal
    /// bordo in fondo del lotto, sopra la striscia libera, e salgono da li': misurato nelle 4 viste, coprono al massimo
    /// 2 persone (dal centro del blocco erano fino a 9).
    /// </summary>
    public sealed class ReazioniVisibili
    {
        public const float Durata = 2f;
        public const float Salita = 0.2f;

        /// <summary>Di quanto scende, in unita' del pannello, la differenza sotto la barra.</summary>
        public const float DiscesaBarra = 16f;

        private sealed class Viva
        {
            public VisualElement Elemento;
            public Reazione Reazione;
            public VisualElement Valore; // per le differenze della barra
            public int Quanto;
            public float Eta;
        }

        private readonly VisualElement _strato;
        private readonly Mappa _mappa;
        private readonly List<Viva> _vive = new List<Viva>();

        public ReazioniVisibili(VisualElement strato, Mappa mappa)
        {
            _strato = strato;
            _mappa = mappa;
        }

        public int Quante => _vive.Count;

        private readonly List<Rect> _riquadri = new List<Rect>();

        /// <summary>I riquadri delle reazioni degli isolati, nel pannello: i fumetti non ci vanno sopra.</summary>
        public IReadOnlyList<Rect> Riquadri => _riquadri;

        /// <summary>Spente le animazioni, le reazioni non salgono.</summary>
        public bool Animazioni { get; set; } = true;

        /// <summary>Una reazione nuova sulla stessa pedina o sullo stesso blocco prende il posto della vecchia.</summary>
        public void Mostra(Reazione reazione)
        {
            for (int i = _vive.Count - 1; i >= 0; i--)
            {
                Reazione vecchia = _vive[i].Reazione;
                if (vecchia == null || vecchia.SuAbitante != reazione.SuAbitante || vecchia.Id != reazione.Id) continue;
                _vive[i].Elemento.RemoveFromHierarchy();
                _vive.RemoveAt(i);
            }

            VisualElement elemento = Blocco("reazione");
            elemento.pickingMode = PickingMode.Ignore;
            elemento.Add(Testo(reazione.Frase, "reazione-frase"));
            if (reazione.Numero != null)
            {
                Label numero = Testo(reazione.Numero, "reazione-numero");
                numero.style.color = Colori.DellaGrandezza(reazione.Grandezza.Value);
                elemento.Add(numero);
            }

            elemento.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
            Aggiungi(new Viva { Elemento = elemento, Reazione = reazione });
        }

        /// <summary>Una differenza sotto un valore della barra in alto: "-1", "+20". Due mosse di fila si sommano.</summary>
        public void MostraSottoLaBarra(VisualElement valore, int quanto)
        {
            foreach (Viva viva in _vive)
            {
                if (viva.Valore != valore) continue;
                viva.Quanto += quanto;
                viva.Eta = 0;
                ((Label)viva.Elemento).text = Segno(viva.Quanto);
                return;
            }

            Label elemento = Testo(Segno(quanto), "reazione-barra");
            elemento.pickingMode = PickingMode.Ignore;
            Aggiungi(new Viva { Elemento = elemento, Valore = valore, Quanto = quanto });
        }

        private static string Segno(int quanto) => quanto > 0 ? $"+{quanto}" : quanto < 0 ? $"-{-quanto}" : "0";

        private void Aggiungi(Viva viva)
        {
            viva.Elemento.style.position = Position.Absolute;
            viva.Elemento.style.opacity = 0;
            _strato.Add(viva.Elemento);
            _vive.Add(viva);
        }

        public void Svuota()
        {
            foreach (Viva viva in _vive) viva.Elemento.RemoveFromHierarchy();
            _vive.Clear();
        }

        /// <summary>Ogni fotogramma: sale, svanisce, segue la pedina che passeggia.</summary>
        public void Aggiorna(float dt, Camera camera, IPanel pannello)
        {
            _riquadri.Clear();
            if (camera == null || pannello == null) return;

            for (int i = _vive.Count - 1; i >= 0; i--)
            {
                Viva viva = _vive[i];
                viva.Eta += dt;
                if (viva.Eta >= Durata)
                {
                    viva.Elemento.RemoveFromHierarchy();
                    _vive.RemoveAt(i);
                    continue;
                }

                float t = viva.Eta / Durata;
                // Piena per 1,2 s, poi svanisce.
                viva.Elemento.style.opacity = Mathf.Clamp01(1f - (viva.Eta - 1.2f) / (Durata - 1.2f));

                if (viva.Valore != null)
                {
                    Rect sotto = viva.Valore.worldBound;
                    viva.Elemento.style.left = sotto.xMin;
                    viva.Elemento.style.top = sotto.yMax + 2f + DiscesaBarra * t;
                    continue;
                }

                Reazione r = viva.Reazione;
                Vector3 mondo = r.SuAbitante
                    ? _mappa.SopraLaPedina(r.Id) + Vector3.up * 0.15f
                    : Mappa.CentroIsolato(r.Id) + new Vector3(0f, Mappa.AltezzaBlocco, Mappa.LatoLotto / 2f);
                if (Animazioni) mondo += Vector3.up * (Salita * t);
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, camera);
                viva.Elemento.style.left = punto.x;
                viva.Elemento.style.top = punto.y;
                if (!r.SuAbitante && viva.Elemento.resolvedStyle.opacity > 0.05f) _riquadri.Add(viva.Elemento.worldBound);
            }
        }
    }
}
