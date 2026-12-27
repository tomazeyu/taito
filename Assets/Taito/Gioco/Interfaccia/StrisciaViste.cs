using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 1: la striscia delle viste sopra la mappa (linguette Potere ... Soldi, tasti F2-F8), la domanda della vista
    /// sotto la striscia (sparisce con un'azione in mano, al suo posto c'e' la riga dell'azione) e la legenda in basso a
    /// sinistra. Dall'alto: striscia, riga dell'azione o domanda, avviso del conto. [inventata per il gioco]
    /// </summary>
    public sealed class StrisciaViste
    {
        /// <summary>Le viste che hanno una linguetta, con i tasti F2-F8 (parte 4: Soldi).</summary>
        public static readonly Vista[] Linguette =
            { Vista.Potere, Vista.Qualita, Vista.Influenze, Vista.Legami, Vista.Consenso, Vista.Paura, Vista.Soldi };

        private readonly Dictionary<Vista, Button> _linguette = new Dictionary<Vista, Button>();
        private readonly VisualElement _domanda, _legenda;
        private readonly Label _titolo, _spiegazione;
        private Vista? _vistaLegenda;
        private TipoRivale? _rivaleLegenda;
        private bool _corrottaLegenda;

        public StrisciaViste(VisualElement contenitore, VisualElement rigaMano, VisualElement centro, Suggerimento suggerimento,
            Func<Partita> partita, Action<Vista> scegli)
        {
            VisualElement striscia = Blocco("riga", "striscia-viste");
            foreach (Vista vista in Linguette)
            {
                Vista v = vista;
                Button linguetta = Pulsante(Frasi.NomeVista(v), () => scegli(v), "linguetta-vista");
                suggerimento.Collega(linguetta, () => partita() == null ? "" : Frasi.SuggerimentoVista(v, partita()));
                _linguette[v] = linguetta;
                striscia.Add(linguetta);
            }

            contenitore.Insert(0, striscia);

            _domanda = Blocco("domanda-vista");
            _domanda.pickingMode = PickingMode.Ignore;
            _titolo = Testo("", "domanda-vista-titolo");
            _spiegazione = Testo("", "domanda-vista-spiega");
            _titolo.pickingMode = _spiegazione.pickingMode = PickingMode.Ignore;
            _domanda.Add(_titolo);
            _domanda.Add(_spiegazione);
            contenitore.Insert(contenitore.IndexOf(rigaMano) + 1, _domanda);

            _legenda = Blocco("legenda-qualita", "legenda-vista");
            _legenda.pickingMode = PickingMode.Ignore;
            centro.Add(_legenda);
        }

        /// <summary>Ogni fotogramma: linguetta accesa, domanda (nascosta con un'azione in mano), legenda.</summary>
        public void Aggiorna(Partita p, Vista vista, bool azioneInMano)
        {
            foreach (KeyValuePair<Vista, Button> l in _linguette)
            {
                l.Value.EnableInClassList("accesa", l.Key == vista);
                Mostra(l.Value, l.Key != Vista.Qualita || p.Parametri.QualitaEMerito);
            }

            bool domanda = !azioneInMano && vista != Vista.Potere;
            Mostra(_domanda, domanda);
            if (domanda)
            {
                _titolo.text = Frasi.DomandaVista(vista, p);
                _spiegazione.text = Frasi.SpiegaVista(vista, p);
            }

            bool corrotta = p.PoliziaCorrottaDa.HasValue; // T50: la riga del lampeggiante spento solo quando serve
            if (_vistaLegenda != vista || _rivaleLegenda != p.Rivale || _corrottaLegenda != corrotta)
            {
                _vistaLegenda = vista;
                _rivaleLegenda = p.Rivale;
                _corrottaLegenda = corrotta;
                Legenda(vista, p.Rivale, p.Parametri.PoliziaPossibile, corrotta);
            }
        }

        /// <summary>La vista scelta con F2-F8 (null se nessun tasto).</summary>
        public static Vista? DaiTasti(Func<int, bool> premuto)
        {
            for (int i = 0; i < Linguette.Length; i++)
                if (premuto(i))
                    return Linguette[i];
            return null;
        }

        /// <summary>Rivale vivo, parte 0: la legenda della vista, che l'interfaccia mette nell'angolo libero.</summary>
        public VisualElement ElementoLegenda => _legenda;

        private void Legenda(Vista vista, TipoRivale rivale, bool polizia, bool corrotta)
        {
            _legenda.Clear();
            switch (vista)
            {
                case Vista.Qualita:
                    Gradini(Frasi.TitoloLegendaQualita, VistaQualita.Gradini, VistaQualita.Etichetta);
                    Riga(Frasi.LegendaVistaQualita);
                    break;
                case Vista.Consenso:
                    Gradini(Frasi.TitoloLegendaConsenso, DatiViste.TerrenoConsenso, DatiViste.Etichetta);
                    Riga(Frasi.LegendaConsenso);
                    break;
                case Vista.Paura:
                    Gradini(Frasi.TitoloLegendaPaura(rivale), DatiViste.TerrenoPaura, DatiViste.Etichetta);
                    Segno(Colori.PedinaGrigia, Frasi.LegendaPaura);
                    if (polizia) Riga(Frasi.LegendaPauraPolizia);
                    if (polizia && corrotta) Riga(Frasi.LegendaPoliziaCorrotta); // T50
                    break;
                case Vista.Influenze:
                    _legenda.Add(Testo(Frasi.NomeVista(vista), "legenda-qualita-titolo"));
                    Segno(Colori.TuSeguaci, "Freccia blu: sostegno a te");
                    Segno(Colori.RivaleSeguaci, $"Freccia arancio: sostegno {(rivale == TipoRivale.BandaDelMercato ? "alla banda" : "all'attivista rivale")}");
                    Riga(Frasi.LegendaInfluenzeAlberi);
                    Riga(Frasi.LegendaInfluenzeUomini);
                    break;
                case Vista.Soldi:
                    _legenda.Add(Testo(Frasi.TitoloLegendaSoldi, "legenda-qualita-titolo"));
                    foreach (StatoSoldi stato in new[] { StatoSoldi.Rende, StatoSoldi.InPari, StatoSoldi.Costa, StatoSoldi.NonMio })
                        Segno(Colore(DatiViste.ColoriSoldi[(int)stato]), Frasi.EtichettaSoldi(stato));
                    break;
                case Vista.Legami:
                    _legenda.Add(Testo(Frasi.NomeVista(vista), "legenda-qualita-titolo"));
                    Segno(StratoViste.LineaTraIsolati, Frasi.LegendaLegamiLinee);
                    Segno(StratoViste.ColoreCerchio, Frasi.LegendaLegamiCerchio);
                    Segno(StratoViste.ColoreStella, Frasi.LegendaLegamiStella);
                    break;
            }

            _legenda.Query<VisualElement>().ForEach(e => e.pickingMode = PickingMode.Ignore);
            Mostra(_legenda, _legenda.childCount > 0);
        }

        private void Gradini(string titolo, int[] colori, Func<int, string> etichetta)
        {
            _legenda.Add(Testo(titolo, "legenda-qualita-titolo"));
            for (int g = colori.Length - 1; g >= 0; g--)
            {
                VisualElement riga = Blocco("riga", "riga-legenda");
                VisualElement quadratino = Blocco("quadratino-legenda");
                quadratino.style.backgroundColor = Colore(colori[g]);
                riga.Add(quadratino);
                riga.Add(Testo(etichetta(g), "piccolo"));
                _legenda.Add(riga);
            }
        }

        private void Segno(Color colore, string testo)
        {
            VisualElement riga = Blocco("riga", "riga-legenda");
            VisualElement quadratino = Blocco("quadratino-legenda");
            quadratino.style.backgroundColor = colore;
            riga.Add(quadratino);
            riga.Add(Testo(testo, "piccolo"));
            _legenda.Add(riga);
        }

        private void Riga(string testo) => _legenda.Add(Testo(testo, "piccolo", "attenuato"));

        private static Color Colore(int c) => new Color(((c >> 16) & 0xFF) / 255f, ((c >> 8) & 0xFF) / 255f, (c & 0xFF) / 255f);
    }
}
