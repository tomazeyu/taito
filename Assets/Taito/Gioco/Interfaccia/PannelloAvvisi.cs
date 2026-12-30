using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6b: gli avvisi in cima alla colonna di sinistra, al massimo 5. Clic sulla riga: si va sul posto (l'isolato
    /// selezionato; per i crediti il bilancio). La crocetta lo chiude; sparisce anche da solo quando non e' piu' vero.
    /// </summary>
    public sealed class PannelloAvvisi
    {
        private readonly VisualElement _blocco, _righe;
        private readonly Action<int> _vaiAllIsolato;
        private readonly Action _apriBilancio;
        private readonly Action<Avviso> _alClic;
        private readonly Action<Azione> _fai;
        private readonly Suggerimento _suggerimento;
        private Avvisi _avvisi;
        private Partita _partita;
        private string _firma;

        /// <param name="alClic">T60: per il registro, a ogni clic su una riga.</param>
        /// <param name="fai">T72: i rimedi dell'avviso del sospetto si fanno da qui.</param>
        public PannelloAvvisi(VisualElement colonna, Action<int> vaiAllIsolato, Action apriBilancio, Action<Avviso> alClic = null,
            Action<Azione> fai = null, Suggerimento suggerimento = null)
        {
            _fai = fai;
            _suggerimento = suggerimento;
            _alClic = alClic;
            _vaiAllIsolato = vaiAllIsolato;
            _apriBilancio = apriBilancio;
            _blocco = Blocco("avvisi");
            _blocco.Add(Testo(Frasi.TitoloAvvisi.ToUpperInvariant(), "sezione"));
            _righe = Blocco();
            _blocco.Add(_righe);
            Mostra(_blocco, false);
            colonna.Insert(0, _blocco);
        }

        /// <summary>Gli avvisi di adesso (vuoto senza partita), per i suoni.</summary>
        public IReadOnlyList<Avviso> Ultimi { get; private set; } = new List<Avviso>();

        public void Ridisegna(Partita p, PrevisioneCrediti previsione, bool inPartita)
        {
            if (p != _partita)
            {
                _partita = p;
                _avvisi = new Avvisi();
            }

            List<Avviso> elenco = p != null && inPartita ? _avvisi.Calcola(p, previsione) : new List<Avviso>();
            Ultimi = elenco;
            List<Rimedio> rimedi = elenco.Exists(a => a.Tipo == TipoAvviso.Sospetto) ? Rimedi.DelSospetto(p) : new List<Rimedio>();
            string firma = string.Join("|", elenco.ConvertAll(a => a.Chiave + a.Testo)) + string.Join("|", rimedi.ConvertAll(r => r.Nome + r.Voce.Motivo + r.Voce.Denaro));
            if (firma == _firma) return;
            _firma = firma;
            _righe.Clear();
            Mostra(_blocco, elenco.Count > 0);
            foreach (Avviso a in elenco)
            {
                VisualElement riga = Blocco("riga", "riga-centrata", "avviso-riga", "cliccabile");
                riga.AddToClassList("avviso-" + a.Tipo.ToString().ToLowerInvariant());
                Label testo = Testo(a.Testo, "avviso-testo");
                riga.Add(testo);
                Avviso questo = a;
                riga.RegisterCallback<ClickEvent>(_ => Vai(questo));
                Button chiudi = Pulsante("×", () =>
                {
                    _avvisi.Chiudi(questo);
                    _firma = null;
                    Ridisegna(_partita, previsione, inPartita);
                }, "avviso-chiudi");
                chiudi.tooltip = Frasi.ChiudiAvviso;
                chiudi.RegisterCallback<ClickEvent>(e => e.StopPropagation());
                riga.Add(chiudi);
                _righe.Add(riga);
                if (a.Tipo != TipoAvviso.Sospetto || _fai == null) continue;
                foreach (Rimedio r in rimedi) // T72
                {
                    VisualElement rimedio = RigaRimedio(r, p, _fai, _suggerimento);
                    rimedio.AddToClassList("rimedio-avviso"); // la colonna e' stretta
                    _righe.Add(rimedio);
                }
            }
        }

        private void Vai(Avviso a)
        {
            _alClic?.Invoke(a);
            if (a.Isolato >= 0) _vaiAllIsolato(a.Isolato);
            else if (a.Tipo == TipoAvviso.Sospetto) return; // T72: i rimedi sono gia' sotto la riga
            else _apriBilancio();
        }
    }
}
