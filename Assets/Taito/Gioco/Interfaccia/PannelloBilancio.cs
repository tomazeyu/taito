using System;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4 (T40): il pannello Bilancio, in cima alla colonna di sinistra (non copre la mappa). Si apre e si chiude
    /// con un clic sulla barretta del saldo o su Denaro, oppure con F9; resta aperto finche' non lo si chiude e il gioco
    /// lo ricorda tra le sessioni. Il clic su una riga con un isolato lo seleziona. Il contenuto viene da <see cref="Bilancio"/>.
    /// </summary>
    public sealed class PannelloBilancio
    {
        public const string ChiaveAperto = "Taito.BilancioAperto";

        private readonly VisualElement _pannello, _contenuto;
        private readonly Action<int> _selezionaIsolato;

        public PannelloBilancio(VisualElement sinistra, Action<int> selezionaIsolato)
        {
            _selezionaIsolato = selezionaIsolato;
            _pannello = Blocco("pannello-bilancio");
            VisualElement testa = Blocco("riga", "riga-centrata");
            testa.Add(Testo($"{Frasi.TitoloBilancio} (F9)", "titolo", "titolo-bilancio"));
            testa.Add(Pulsante("×", ApriOChiudi, "velocita", "chiudi-lotto"));
            _pannello.Add(testa);
            _contenuto = Blocco();
            _pannello.Add(_contenuto);
            sinistra.Insert(0, _pannello);
            Mostra(_pannello, Aperto);
        }

        public bool Aperto
        {
            get => PlayerPrefs.GetInt(ChiaveAperto, 0) == 1;
            private set
            {
                PlayerPrefs.SetInt(ChiaveAperto, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Si ridisegna alla prossima chiamata di <see cref="Ridisegna"/>.</summary>
        public bool DaRifare { get; private set; } = true;

        public void ApriOChiudi()
        {
            Aperto = !Aperto;
            Mostra(_pannello, Aperto);
            DaRifare = true;
        }

        public void Ridisegna(Partita p, MovimentiDeiCrediti crediti)
        {
            DaRifare = false;
            Mostra(_pannello, Aperto && p != null && crediti != null);
            if (!Aperto || p == null || crediti == null) return;

            _contenuto.Clear();
            ContenutoBilancio b = Bilancio.Di(crediti.Previsione, crediti.UnaTantum(p.SettimanaInCorso, Bilancio.SettimaneDelMese), p);

            foreach (string avviso in b.Avvisi) _contenuto.Add(Testo(avviso, "piccolo", "avviso-bilancio"));

            _contenuto.Add(Testo("ENTRATE A SETTIMANA", "sezione"));
            if (b.Entrate.Count == 0) _contenuto.Add(Testo("Nessuna.", "piccolo", "attenuato"));
            foreach (RigaBilancio r in b.Entrate) _contenuto.Add(Riga(r));

            _contenuto.Add(Testo("USCITE A SETTIMANA", "sezione"));
            if (b.Uscite.Count == 0) _contenuto.Add(Testo("Nessuna.", "piccolo", "attenuato"));
            foreach (RigaBilancio r in b.Uscite) _contenuto.Add(Riga(r));

            VisualElement saldo = Blocco("tabella");
            saldo.Add(Riga(new RigaBilancio("Saldo a settimana", b.Saldo)));
            saldo.Add(Riga(new RigaBilancio($"Al mese ({Bilancio.SettimaneDelMese} settimane)", b.SaldoMese)));
            saldo.Add(Riga(new RigaBilancio($"Crediti tra {Bilancio.SettimaneDelMese} settimane", 0,
                Nota: $"circa {Frasi.Crediti(b.TraQuattro)}, se non cambia niente"), conSegno: false));
            _contenuto.Add(saldo);

            _contenuto.Add(Testo("SPESE UNA TANTUM", "sezione"));
            _contenuto.Add(Testo($"le ultime {Bilancio.SettimaneDelMese} settimane; non cambiano il saldo", "piccolo", "attenuato"));
            if (b.UnaTantum.Count == 0) _contenuto.Add(Testo("Nessuna.", "piccolo", "attenuato"));
            foreach (RigaBilancio r in b.UnaTantum) _contenuto.Add(Riga(r));
        }

        private VisualElement Riga(RigaBilancio r, bool conSegno = true)
        {
            VisualElement riga;
            if (r.Isolato.HasValue)
            {
                int isolato = r.Isolato.Value;
                riga = Pulsante("", () => _selezionaIsolato(isolato), "riga-bilancio", "cliccabile");
            }
            else riga = Blocco("riga-bilancio");

            VisualElement sopra = Blocco("riga", "riga-centrata");
            sopra.Add(Testo(r.Voce, "riga-bilancio-voce"));
            if (conSegno) sopra.Add(Testo(r.Spenta ? "—" : Frasi.Segno(r.Quanto), "riga-bilancio-valore"));
            riga.Add(sopra);
            if (!string.IsNullOrEmpty(r.Nota)) riga.Add(Testo(r.Nota, "riga-bilancio-nota"));
            riga.EnableInClassList("spenta", r.Spenta);
            return riga;
        }
    }
}
