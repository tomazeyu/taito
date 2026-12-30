using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Il rivale": chi e', quanto e' forte e l'ultima voce (§4.1, V49). Rivale vivo 4: la tregua in corso, «Rompi la
    /// tregua» con la conferma, e il pulsante «Tratta» che apre qui sotto la finestra della proposta. T58: piu' corto,
    /// una riga per cosa; le frasi intere nel riquadro al passaggio.
    /// </summary>
    public sealed partial class PannelloRivale
    {
        private readonly VisualElement _contenuto;
        private readonly System.Action<int> _seleziona;
        private readonly System.Action<Azione> _fai;
        private readonly Suggerimento _suggerimento; // T58: le frasi intere al passaggio
        private readonly System.Action<MossaPossibile> _scegliMossa; // T59: "Che cosa posso fare"
        private readonly System.Action<MossaPossibile> _alClic; // T60: il registro dei clic
        private readonly System.Func<System.Collections.Generic.IReadOnlyList<string>> _nomi;
        private bool _cosaAperta;

        /// <param name="seleziona">Clic sulla voce: seleziona l'isolato di cui parla (T20).</param>
        /// <param name="fai">Rivale vivo 4: esegue la proposta o la rottura della tregua.</param>
        /// <param name="suggerimento">T58: il riquadro al passaggio (temperamento, piano, ultime mosse).</param>
        /// <param name="scegliMossa">T59: clic su una riga di "Che cosa posso fare".</param>
        public PannelloRivale(VisualElement colonna, System.Action<int> seleziona, System.Action<Azione> fai = null,
            Suggerimento suggerimento = null, System.Action<MossaPossibile> scegliMossa = null,
            System.Func<System.Collections.Generic.IReadOnlyList<string>> nomi = null, System.Action<MossaPossibile> alClic = null)
        {
            _alClic = alClic;
            _seleziona = seleziona;
            _fai = fai;
            _suggerimento = suggerimento;
            _scegliMossa = scegliMossa;
            _nomi = nomi;
            colonna.Add(Testo("IL RIVALE", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        private void Spiega(VisualElement elemento, string testo)
        {
            if (_suggerimento != null && !string.IsNullOrEmpty(testo)) _suggerimento.Collega(elemento, () => testo);
        }

        public void Ridisegna(Partita p)
        {
            _p = p;
            _contenuto.Clear();
            Fazione rivale = p.Fazione(IdFazione.Rivale);
            int uomini = p.UominiTotali(IdFazione.Rivale);
            string forza = uomini > 0 ? $" · {uomini} uomini" : "";
            if (p.Rivale == TipoRivale.Imprenditore) forza = Frasi.ForzaDellImprenditore(p); // rivale vivo 5
            var dice = Frasi.InformatoreDice(p); // rivale vivo 3: con un informatore, il piano esatto
            string crediti = dice != null ? $" · {Frasi.Crediti(rivale.Denaro)}" : ""; // T58: i crediti che dice l'informatore
            // Rivale vivo 7, in ordine: chi e', uomini, isolati; che cosa fa; le ultime mosse; la tregua e Tratta.
            _contenuto.Add(Testo($"{Frasi.NomeRivale(p.Rivale)}{forza} · {Frasi.IsolatiDelRivale(p.IsolatiTenuti(IdFazione.Rivale))}{crediti}", "piccolo"));
            if (!rivale.InScena) _contenuto.Add(Testo(Frasi.RivaleFuoriScena, "piccolo", "attenuato"));
            if (rivale.InScena && p.TemperamentoRivale != Temperamento.Nessuno) // rivale vivo 1b; T58: in una parola
            {
                bool noto = p.TemperamentoNoto || p.HaUnInformatore;
                Label temperamento = Testo(Frasi.TemperamentoBreve(p, noto), "piccolo");
                temperamento.EnableInClassList("attenuato", !noto);
                Spiega(temperamento, noto ? Frasi.Temperamento(p.TemperamentoRivale) : Frasi.TemperamentoIgnoto(p));
                _contenuto.Add(temperamento);
            }

            bool pianoEsatto = false;
            if (dice != null)
            {
                Label informatore;
                if (p.PianoDelRivale is PianoRivale piano)
                {
                    // T58: la frase del piano si clicca (al posto di «Vai all'isolato»); la voce vecchia non serve piu'.
                    pianoEsatto = true;
                    informatore = Testo(Frasi.PianoInBreve(piano), "piccolo", "cliccabile", "piano-esatto");
                    informatore.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(piano.Isolato));
                }
                else informatore = Testo("Informatore: per ora nessun piano", "piccolo");

                Spiega(informatore, string.Join("\n", dice));
                _contenuto.Add(informatore);
            }

            if (rivale.InScena && Frasi.ReazioneNelPannello(p) is (string testo, int bersaglio)) // fermento 5b
            {
                Label reazione = Testo(testo, "piccolo", "voce", "voce-nuova", "cliccabile");
                reazione.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(bersaglio));
                _contenuto.Add(reazione);
            }

            Voce ultima = null;
            foreach (Voce v in p.Voci)
                if (v.Fazione == IdFazione.Rivale) ultima = v;

            // T71: chi ha lasciato il quartiere non prepara piu' niente.
            if (pianoEsatto || (!rivale.InScena && p.Impostazioni.SenzaScadenza)) ultima = null; // T58: il piano esatto prende il posto della voce
            else if (ultima == null) _contenuto.Add(Testo(Frasi.NessunaVoce, "piccolo", "attenuato"));
            else
            {
                // La voce di questa settimana si nota: dice dove il rivale colpira' la settimana dopo.
                bool nuova = ultima.Settimana >= p.SettimanaInCorso;
                // 7: senza informatore e' solo una voce. T59: con un isolato solo la voce e' certa, niente "Forse".
                string forse = dice == null && ultima.Possibili.Count > 1 ? Frasi.Forse : "";
                Label voce = Testo(nuova ? $"<b>Voce nuova</b> · {forse}{Frasi.Voce(ultima, p.Rivale)}"
                        : $"Settimana {ultima.Settimana}: {forse}{Frasi.Voce(ultima, p.Rivale)}",
                    "piccolo", "voce");
                voce.EnableInClassList("voce-nuova", nuova);
                voce.AddToClassList("cliccabile");
                int isolato = ultima.Possibili[0]; // rivale vivo 1d: il primo per id, mai quello vero
                voce.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(isolato));
                _contenuto.Add(voce);
            }

            CosaPossoFare(p); // T59: accanto al piano o alla voce
            UltimeMosse(p); // rivale vivo 7
            Trattativa(p); // rivale vivo 4
        }

        /// <summary>
        /// T59: una riga che si apre con al massimo 3 mosse possibili adesso contro cio' che il rivale sta facendo (costo e
        /// perche'; l'anteprima intera al passaggio). Clic su una: prendi in mano l'azione.
        /// </summary>
        private void CosaPossoFare(Partita p)
        {
            if (!p.Fazione(IdFazione.Rivale).InScena) return;
            System.Collections.Generic.List<MossaPossibile> mosse = Gioco.CosaPossoFare.Calcola(p, _nomi?.Invoke());
            if (mosse.Count == 0) return;
            Label titolo = Testo($"{(_cosaAperta ? "▾" : "▸")} {Frasi.TitoloCosaPossoFare} ({mosse.Count})", "piccolo", "cliccabile", "cosa-posso-fare");
            titolo.RegisterCallback<ClickEvent>(_ => ApriOChiudiCosaPossoFare());
            _contenuto.Add(titolo);
            if (!_cosaAperta) return;
            foreach (MossaPossibile m in mosse)
            {
                Label riga = Testo(m.Riga, "piccolo", "cliccabile", "mossa-possibile");
                Spiega(riga, m.Dettaglio);
                MossaPossibile questa = m;
                riga.RegisterCallback<ClickEvent>(_ => Scegli(questa));
                _contenuto.Add(riga);
            }
        }

        /// <summary>T59: apre o chiude "Che cosa posso fare" (il clic sulla riga del titolo).</summary>
        public void ApriOChiudiCosaPossoFare()
        {
            _cosaAperta = !_cosaAperta;
            if (_p != null) Ridisegna(_p);
        }

        /// <summary>T59: la Tratta si apre qui con la proposta gia' scelta; le altre le prende in mano chi ha creato il pannello.</summary>
        public void Scegli(MossaPossibile m)
        {
            _alClic?.Invoke(m); // T60: per il registro
            if (m.Tipo == TipoAzione.Trattare)
            {
                _aperta = true;
                _tipo = m.Azione.Proposta;
                _mio = m.Azione.Proposta == TipoProposta.Lasciare ? m.Azione.Bersaglio : Azione.Nessuno;
                _suo = Azione.Nessuno;
                _crediti = 0;
                Ridisegna(_p);
                return;
            }

            _scegliMossa?.Invoke(m);
        }

        /// <summary>Rivale vivo 7: le sue ultime 4 mosse; clic su una, seleziona l'isolato.</summary>
        private void UltimeMosse(Partita p)
        {
            var mosse = MosseVisibili.Ultime(p, 4);
            if (mosse.Count == 0) return;
            _contenuto.Add(Testo(Frasi.TitoloUltimeMosseBreve, "piccolo", "attenuato"));
            foreach (MosseVisibili.Mossa m in mosse)
            {
                // T58: una riga breve; la frase intera e il motivo al passaggio
                Label riga = Testo(Frasi.MossaBreve(m), "piccolo", "mossa-rivale");
                Spiega(riga, Frasi.MossaPerIntero(p, m));
                if (m.Isolato is int isolato)
                {
                    riga.AddToClassList("cliccabile");
                    riga.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(isolato));
                }

                _contenuto.Add(riga);
            }
        }
    }
}
