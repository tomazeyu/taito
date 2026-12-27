using System;
using System.Collections.Generic;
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
    /// Fermento 0.4: in cima, fissi, saldo, mese e crediti tra 4 settimane; sotto, una riga per gruppo (lavoro e uomini, poi
    /// un isolato per riga) che si apre con un clic; la parte sotto scorre e ha un'altezza massima, cosi' l'obiettivo nella
    /// colonna resta sempre visibile.
    /// </summary>
    public sealed class PannelloBilancio
    {
        public const string ChiaveAperto = "Taito.BilancioAperto";

        private readonly VisualElement _pannello, _contenuto;
        private readonly Action<int> _selezionaIsolato;
        private readonly HashSet<int> _aperti = new HashSet<int>(); // -1: il gruppo generale
        private Partita _partita;
        private MovimentiDeiCrediti _crediti;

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

            _partita = p;
            _crediti = crediti;
            float scorreva = _scorre?.scrollOffset.y ?? 0f;
            _contenuto.Clear();
            ContenutoBilancio b = Bilancio.Di(crediti.Previsione, crediti.UnaTantum(p.SettimanaInCorso, Bilancio.SettimaneDelMese), p);

            // Sempre visibili: i totali e gli avvisi.
            foreach (string avviso in b.Avvisi) _contenuto.Add(Testo(avviso, "piccolo", "avviso-bilancio"));
            VisualElement saldo = Blocco("tabella", "totali-bilancio");
            saldo.Add(Riga(new RigaBilancio("Saldo a settimana", b.Saldo)));
            saldo.Add(Riga(new RigaBilancio($"Al mese ({Bilancio.SettimaneDelMese} settimane)", b.SaldoMese)));
            saldo.Add(Riga(new RigaBilancio($"Crediti tra {Bilancio.SettimaneDelMese} settimane", 0,
                Nota: $"circa {Frasi.Crediti(b.TraQuattro)}, se non cambia niente"), conSegno: false));
            _contenuto.Add(saldo);

            // Il dettaglio scorre: un gruppo per riga, che si apre.
            _scorre = new ScrollView(ScrollViewMode.Vertical);
            _scorre.AddToClassList("bilancio-scorre");
            _contenuto.Add(_scorre);
            _scorre.Add(Testo("A SETTIMANA, PER ISOLATO", "sezione"));
            IReadOnlyList<GruppoBilancio> gruppi = b.Gruppi;
            if (gruppi.Count == 0) _scorre.Add(Testo("Niente.", "piccolo", "attenuato"));
            foreach (GruppoBilancio g in gruppi)
            {
                int chiave = g.Isolato ?? -1;
                bool aperto = _aperti.Contains(chiave);
                _scorre.Add(Gruppo(g, chiave, aperto));
                if (aperto)
                    foreach (RigaBilancio r in g.Righe) _scorre.Add(Riga(r, rientro: true));
            }

            _scorre.Add(Testo("SPESE UNA TANTUM", "sezione"));
            _scorre.Add(Testo($"le ultime {Bilancio.SettimaneDelMese} settimane; non cambiano il saldo", "piccolo", "attenuato"));
            if (b.UnaTantum.Count == 0) _scorre.Add(Testo("Nessuna.", "piccolo", "attenuato"));
            foreach (RigaBilancio r in b.UnaTantum) _scorre.Add(Riga(r));
            _scorre.schedule.Execute(() => _scorre.scrollOffset = new Vector2(0f, scorreva));
        }

        private ScrollView _scorre;

        /// <summary>La riga di un gruppo: ▸ o ▾, il titolo e il totale. Il clic la apre o la chiude.</summary>
        private VisualElement Gruppo(GruppoBilancio g, int chiave, bool aperto)
        {
            Button riga = Pulsante("", () =>
            {
                if (!_aperti.Remove(chiave)) _aperti.Add(chiave);
                Ridisegna(_partita, _crediti);
            }, "riga-bilancio", "cliccabile", "gruppo-bilancio");
            VisualElement sopra = Blocco("riga", "riga-centrata");
            sopra.Add(Testo($"{(aperto ? "▾" : "▸")} {g.Titolo}", "riga-bilancio-voce"));
            sopra.Add(Testo(Frasi.Segno(g.Totale), "riga-bilancio-valore"));
            riga.Add(sopra);
            return riga;
        }

        private VisualElement Riga(RigaBilancio r, bool conSegno = true, bool rientro = false)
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
            riga.EnableInClassList("rientro", rientro);
            return riga;
        }
    }
}
