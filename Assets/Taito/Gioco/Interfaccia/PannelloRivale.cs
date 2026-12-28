using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Il rivale": chi e', quanto e' forte e l'ultima voce (§4.1, V49). Rivale vivo 4: la tregua in corso, «Rompi la
    /// tregua» con la conferma, e il pulsante «Tratta» che apre qui sotto la finestra della proposta.
    /// </summary>
    public sealed partial class PannelloRivale
    {
        private readonly VisualElement _contenuto;
        private readonly System.Action<int> _seleziona;
        private readonly System.Action<Azione> _fai;

        /// <param name="seleziona">Clic sulla voce: seleziona l'isolato di cui parla (T20).</param>
        /// <param name="fai">Rivale vivo 4: esegue la proposta o la rottura della tregua.</param>
        public PannelloRivale(VisualElement colonna, System.Action<int> seleziona, System.Action<Azione> fai = null)
        {
            _seleziona = seleziona;
            _fai = fai;
            colonna.Add(Testo("IL RIVALE", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Partita p)
        {
            _p = p;
            _contenuto.Clear();
            Fazione rivale = p.Fazione(IdFazione.Rivale);
            int uomini = p.UominiTotali(IdFazione.Rivale);
            string forza = uomini > 0 ? $" · {uomini} uomini" : "";
            if (p.Rivale == TipoRivale.Imprenditore) forza = Frasi.ForzaDellImprenditore(p); // rivale vivo 5
            // Rivale vivo 7, in ordine: chi e', uomini, isolati; che cosa fa; le ultime mosse; la tregua e Tratta.
            _contenuto.Add(Testo($"{Frasi.NomeRivale(p.Rivale)}{forza} · {Frasi.IsolatiDelRivale(p.IsolatiTenuti(IdFazione.Rivale))}", "piccolo"));
            if (!rivale.InScena) _contenuto.Add(Testo(Frasi.RivaleFuoriScena, "piccolo", "attenuato"));
            // rivale vivo 1b; parte 7: con un informatore il temperamento lo dice lui, più sotto (niente «non lo sai ancora»)
            if (rivale.InScena && p.TemperamentoRivale != Temperamento.Nessuno && (p.TemperamentoNoto || !p.HaUnInformatore))
                _contenuto.Add(p.TemperamentoNoto ? Testo(Frasi.Temperamento(p.TemperamentoRivale), "piccolo")
                    : Testo(Frasi.TemperamentoIgnoto(p), "piccolo", "attenuato"));
            if (Frasi.InformatoreDice(p) is { } dice) // rivale vivo 3: con un informatore, il piano esatto
            {
                foreach (string riga in dice) _contenuto.Add(Testo(riga, "piccolo"));
                if (p.PianoDelRivale is PianoRivale piano)
                {
                    Label freccia = Testo($"Vai all'isolato {piano.Isolato}", "piccolo", "cliccabile");
                    freccia.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(piano.Isolato));
                    _contenuto.Add(freccia);
                }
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

            if (ultima == null)
            {
                _contenuto.Add(Testo(Frasi.NessunaVoce, "piccolo", "attenuato"));
                UltimeMosse(p); // rivale vivo 7
                Trattativa(p); // rivale vivo 4
                return;
            }

            // La voce di questa settimana si nota: dice dove il rivale colpira' la settimana dopo.
            bool nuova = ultima.Settimana >= p.SettimanaInCorso;
            string forse = Frasi.InformatoreDice(p) == null ? Frasi.Forse : ""; // 7: senza informatore e' solo una voce
            Label voce = Testo(nuova ? $"<b>Voce nuova</b> · {forse}{Frasi.Voce(ultima, p.Rivale)}"
                    : $"Settimana {ultima.Settimana}: {forse}{Frasi.Voce(ultima, p.Rivale)}",
                "piccolo", "voce");
            voce.EnableInClassList("voce-nuova", nuova);
            voce.AddToClassList("cliccabile");
            int isolato = ultima.Possibili[0]; // rivale vivo 1d: il primo per id, mai quello vero
            voce.RegisterCallback<ClickEvent>(_ => _seleziona?.Invoke(isolato));
            _contenuto.Add(voce);
            UltimeMosse(p); // rivale vivo 7
            Trattativa(p); // rivale vivo 4
        }

        /// <summary>Rivale vivo 7: le sue ultime 4 mosse; clic su una, seleziona l'isolato.</summary>
        private void UltimeMosse(Partita p)
        {
            var mosse = MosseVisibili.Ultime(p, 4);
            if (mosse.Count == 0) return;
            _contenuto.Add(Testo(Frasi.TitoloUltimeMosse, "piccolo", "attenuato"));
            foreach (MosseVisibili.Mossa m in mosse)
            {
                Label riga = Testo($"{m.Settimana}: {MosseVisibili.Frase(p, m)}", "piccolo", "mossa-rivale");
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
