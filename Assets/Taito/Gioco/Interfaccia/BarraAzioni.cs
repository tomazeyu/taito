using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La barra delle azioni in basso (T19): due gruppi, Attivista (A1-A6) e Banda (B1-B7). Ogni pulsante ha il tasto
    /// nell'angolo, l'icona, il nome breve e il costo breve. Spento se non c'e' nessun bersaglio valido (il motivo al
    /// passaggio del mouse); giallo se e' in mano, con testo, icona e quadratino scuri (T20); attenuato con bordo giallo
    /// se e' in mano ma in attesa. Clic destro senza trascinare su un pulsante: la guida su quell'azione (T20).
    /// T35: un terzo gruppo, Parco, con i due parchi (senza tasto), solo se la regola e' accesa.
    /// </summary>
    public sealed class BarraAzioni
    {
        private readonly Avvio _avvio;
        private readonly Selezione _selezione;
        private readonly Dictionary<TipoAzione, Button> _pulsanti = new Dictionary<TipoAzione, Button>();
        private readonly Dictionary<TipoAzione, MotivoRifiuto> _motivi = new Dictionary<TipoAzione, MotivoRifiuto>();
        private int _versionePartita = -1, _versioneMano = -1;
        private StatoMano _statoDisegnato;
        private UnityEngine.Vector2? _destroPremuto;
        private readonly VisualElement _gruppoParco;

        /// <summary>Scuro sul giallo del pulsante in mano.</summary>
        private static readonly UnityEngine.Color ScuroSulGiallo = new UnityEngine.Color32(28, 25, 23, 255);

        /// <summary>Clic destro su un pulsante: apre la guida su quell'azione.</summary>
        public System.Action<TipoAzione> ApriGuida { get; set; }

        public BarraAzioni(VisualElement barra, Avvio avvio, Selezione selezione, Suggerimento suggerimento)
        {
            _avvio = avvio;
            _selezione = selezione;

            VisualElement attivista = Gruppo(barra, "Attivista");
            VisualElement banda = Gruppo(barra, "Banda");
            VisualElement parco = Gruppo(barra, "Parco");
            _gruppoParco = parco.parent;
            var tipi = new List<TipoAzione>(ElencoAzioni.Tutte);
            tipi.AddRange(ElencoAzioni.Parchi);
            for (int i = 0; i < tipi.Count; i++)
            {
                TipoAzione tipo = tipi[i];
                Button pulsante = Pulsante("", () => _selezione.Usa(tipo), "azione-barra");
                if (i < Selezione.NomiTasti.Length) pulsante.Add(Testo(Selezione.NomiTasti[i], "tasto"));
                pulsante.Add(new Icona(tipo));
                pulsante.Add(Testo(Frasi.NomeBreve(tipo), "azione-barra-nome"));
                pulsante.Add(Blocco("costo-breve"));
                suggerimento.Collega(pulsante, () => Spiega(tipo));
                pulsante.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (e.button == 1) _destroPremuto = e.position;
                });
                pulsante.RegisterCallback<PointerUpEvent>(e =>
                {
                    if (e.button != 1 || !_destroPremuto.HasValue) return;
                    bool fermo = UnityEngine.Vector2.Distance(_destroPremuto.Value, e.position) < Selezione.PixelClicDestro;
                    _destroPremuto = null;
                    if (fermo) ApriGuida?.Invoke(tipo);
                });
                // I nomi dei parchi sono i piu' lunghi ("A pagamento"): pulsanti un po' piu' larghi, con margine ai lati.
                if (i >= ElencoAzioni.Tutte.Length) pulsante.AddToClassList("azione-barra-larga");
                (i >= ElencoAzioni.Tutte.Length ? parco : ElencoAzioni.DellAttivista(tipo) ? attivista : banda).Add(pulsante);
                _pulsanti[tipo] = pulsante;
            }
        }

        private static VisualElement Gruppo(VisualElement barra, string titolo)
        {
            VisualElement gruppo = Blocco("gruppo-azioni");
            gruppo.Add(Testo(titolo.ToUpperInvariant(), "gruppo-azioni-titolo"));
            VisualElement riga = Blocco("riga");
            gruppo.Add(riga);
            barra.Add(gruppo);
            return riga;
        }

        /// <summary>Il testo al passaggio del mouse: effetto e rischio, oppure perche' e' spento.</summary>
        private string Spiega(TipoAzione tipo)
        {
            Partita p = _avvio.Partita;
            if (p == null) return null;
            string testo = EffettoERischio(tipo, p);
            MotivoRifiuto motivo = _motivi.TryGetValue(tipo, out MotivoRifiuto m) ? m : MotivoRifiuto.Nessuno;
            if (_selezione.Mano.Tipo == tipo && _selezione.StatoMano == StatoMano.InAttesa)
                return $"{Frasi.InAttesa(tipo, _selezione.MotivoAttesa, p)}\n{testo}";
            return motivo == MotivoRifiuto.Nessuno ? testo : $"{Frasi.RifiutoAzione(tipo, motivo, p)}\n{testo}";
        }

        /// <summary>Ogni fotogramma; ricalcola solo quando cambiano la partita o la mano.</summary>
        public void Aggiorna()
        {
            Partita p = _avvio.Partita;
            if (p == null) return;
            if (_versionePartita == _avvio.Versione && _versioneMano == _selezione.Mano.Versione && _statoDisegnato == _selezione.StatoMano) return;
            _versionePartita = _avvio.Versione;
            _versioneMano = _selezione.Mano.Versione;
            _statoDisegnato = _selezione.StatoMano;
            Mostra(_gruppoParco, p.Parametri.ParcoPossibile);

            foreach (KeyValuePair<TipoAzione, Button> coppia in _pulsanti)
            {
                TipoAzione tipo = coppia.Key;
                Button pulsante = coppia.Value;
                MotivoRifiuto motivo = ElencoAzioni.MotivoDelPulsante(p, tipo);
                _motivi[tipo] = motivo;

                bool inMano = _selezione.Mano.Tipo == tipo;
                bool attesa = inMano && _selezione.StatoMano == StatoMano.InAttesa;
                pulsante.EnableInClassList("in-mano", inMano && !attesa);
                pulsante.EnableInClassList("in-attesa", attesa);
                pulsante.EnableInClassList("spento", !inMano && motivo != MotivoRifiuto.Nessuno);

                (int tempo, int denaro) = p.CostoDi(tipo);
                VisualElement vecchio = pulsante.Q(className: "costo-breve");
                int indice = pulsante.IndexOf(vecchio);
                pulsante.RemoveAt(indice);
                // T28: spento, al posto del costo il motivo in poche parole; la spiegazione e il passo al passaggio del mouse.
                bool spento = !inMano && motivo != MotivoRifiuto.Nessuno;
                VisualElement costo = spento
                    ? Testo(Frasi.MotivoBreve(tipo, motivo, p), "costo-breve", "motivo-breve")
                    : CostoBreve(tempo, denaro, tipo == TipoAzione.Presidiare ? 1 : 0);
                pulsante.Insert(indice, costo);

                // Il quadratino ha il colore scritto nel codice: sul giallo diventa scuro. L'icona si ridisegna col colore nuovo.
                if (inMano && !attesa) costo.Query(className: "quadratino-costo").ForEach(q => q.style.backgroundColor = ScuroSulGiallo);
                pulsante.Q<Icona>()?.MarkDirtyRepaint();
            }
        }
    }
}
