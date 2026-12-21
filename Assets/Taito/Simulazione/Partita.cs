using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Una partita nel quartiere. Non conosce il tempo reale: avanza di una settimana
    /// solo quando si chiama <see cref="AvanzaScatto"/>; tra uno scatto e l'altro si fanno le azioni.
    /// </summary>
    public sealed partial class Partita
    {
        private readonly Fazione[] _fazioni;

        /// <summary>L'unica fonte di caso: generazione, A6, scontri, eventi.</summary>
        private readonly IRng _rng;

        private readonly List<Assemblea> _assemblee = new List<Assemblea>();

        /// <summary>Dove finiscono le variazioni dell'azione o della scelta in corso.</summary>
        private List<Variazione> _raccolta;

        public Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri = null)
        {
            Impostazioni = impostazioni ?? throw new ArgumentNullException(nameof(impostazioni));
            Parametri = parametri ?? new ParametriSimulazione();
            _rng = new Rng(impostazioni.Seme);

            // Estratto sempre, cosi' la mappa di un seme e' la stessa con ogni rivale.
            bool bandaACaso = _rng.ProssimoIntero(2) == 0;
            Rivale = impostazioni.Rivale != TipoRivale.ACaso ? impostazioni.Rivale
                : bandaACaso ? TipoRivale.BandaDelMercato
                : TipoRivale.AttivistaRivale;

            Quartiere = GeneratoreQuartiere.Genera(Parametri, _rng);
            _fazioni = GeneratoreQuartiere.Schiera(Quartiere, Rivale, Parametri, _rng);
            Cause = new RegistroCause(Quartiere.Abitanti.Count);
            _prossimoEvento = TraEstremi(Parametri.PrimoEventoMinimo, Parametri.PrimoEventoMassimo);
        }

        /// <summary>Situazione costruita a mano, per i test: senza eventi a caso (la retata resta).</summary>
        internal Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri, Quartiere quartiere, Fazione[] fazioni)
        {
            Impostazioni = impostazioni;
            Parametri = parametri;
            Rivale = impostazioni.Rivale;
            Quartiere = quartiere;
            _fazioni = fazioni;
            _rng = new Rng(impostazioni.Seme);
            Cause = new RegistroCause(quartiere.Abitanti.Count);
            _prossimoEvento = int.MaxValue;
        }

        public ImpostazioniPartita Impostazioni { get; }

        public ParametriSimulazione Parametri { get; }

        /// <summary>Rivale in campo: mai ACaso.</summary>
        public TipoRivale Rivale { get; }

        public Quartiere Quartiere { get; }

        public RegistroCause Cause { get; }

        /// <summary>Settimane (scatti) gia' giocate.</summary>
        public int Settimana { get; private set; }

        /// <summary>La settimana che si sta giocando: azioni e scatto che la chiude la registrano cosi' (V21).</summary>
        public int SettimanaInCorso => Settimana + 1;

        public EsitoPartita Esito { get; private set; }

        /// <summary>Fazioni in ordine di id.</summary>
        public IReadOnlyList<Fazione> Fazioni => _fazioni;

        /// <summary>Assemblee fatte, dalla piu' vecchia.</summary>
        public IReadOnlyList<Assemblea> Assemblee => _assemblee;

        public Fazione Fazione(IdFazione id) => _fazioni[(int)id];

        /// <summary>Da che parte sta l'abitante in questo momento (§1.4).</summary>
        public Posizione PosizioneDi(Abitante abitante) => Posizione.Calcola(abitante, _fazioni, Parametri);

        /// <summary>Segue la fazione con sostegno almeno 85 (§1.4).</summary>
        public bool EMilitante(Abitante abitante, IdFazione fazione) =>
            PosizioneDi(abitante).Segue(fazione) && abitante.Sostegno(fazione) >= Parametri.SogliaMilitante;

        public int IsolatiTenuti(IdFazione fazione)
        {
            int tenuti = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.TenutoDa == fazione) tenuti++;
            return tenuti;
        }

        /// <summary>Uomini della fazione, assegnati e no.</summary>
        public int UominiTotali(IdFazione fazione)
        {
            int uomini = Fazione(fazione).UominiNonAssegnati;
            foreach (Isolato isolato in Quartiere.Isolati)
                uomini += isolato.Uomini(fazione);
            return uomini;
        }

        /// <summary>Pallini di notorieta', arrotondati per eccesso (§3.1.1).</summary>
        public int PalliniNotorieta(IdFazione fazione)
        {
            int conoscono = 0;
            foreach (Abitante abitante in Quartiere.Abitanti)
                if (abitante.Conosce(fazione)) conoscono++;

            int totale = Quartiere.Abitanti.Count;
            return (conoscono * Parametri.PalliniNotorieta + totale - 1) / totale;
        }

        /// <summary>
        /// Unico modo di cambiare sostegno, paura o rancore durante la partita: ogni variazione
        /// finisce nel registro con la sua causa. Restituisce la variazione vera, dopo i limiti 0-100.
        /// </summary>
        private double Varia(Abitante abitante, IdFazione fazione, Grandezza grandezza, double quantita, Causa causa, int? idOrigine = null)
        {
            double prima = abitante.Valore(grandezza, fazione);
            abitante.Imposta(grandezza, fazione, prima + quantita);
            double variazione = abitante.Valore(grandezza, fazione) - prima;

            if (variazione != 0)
            {
                var riga = new Variazione(SettimanaInCorso, abitante.Id, fazione, grandezza, causa, variazione, idOrigine);
                Cause.Aggiungi(riga);
                _raccolta?.Add(riga);
            }

            return variazione;
        }

        /// <summary>Aumento di sostegno con le idee in concorrenza tra due attivisti (§4.3, V24).</summary>
        private double AumentaSostegno(Abitante abitante, IdFazione fazione, double quantita, Causa causa, int? idOrigine = null)
        {
            double aumento = Varia(abitante, fazione, Grandezza.Sostegno, quantita, causa, idOrigine);
            if (aumento > 0 && Rivale == TipoRivale.AttivistaRivale)
                Varia(abitante, Altra(fazione), Grandezza.Sostegno, -aumento * Parametri.QuotaIdeeInConcorrenza, Causa.IdeeInConcorrenza);
            return aumento;
        }

        /// <summary>Aumento di sostegno che nasce dal convincere: lo frena la testardaggine (V23).</summary>
        private double Convince(Abitante abitante, IdFazione fazione, double quantita, Causa causa, int? idOrigine = null) =>
            AumentaSostegno(abitante, fazione, quantita * (1 - abitante.Testardaggine / 100.0), causa, idOrigine);

        private void AggiungiSospetto(Fazione fazione, double quantita) =>
            fazione.Sospetto = Math.Max(0, Math.Min(100, fazione.Sospetto + quantita));

        /// <summary>§3.1.1: le azioni violente producono piu' sospetto se la fazione e' conosciuta.</summary>
        private double MoltiplicatoreNotorieta(IdFazione fazione) =>
            1 + (double)PalliniNotorieta(fazione) / Parametri.PalliniNotorieta;

        /// <summary>V41: il giocatore e' arrestato appena un'azione o una scelta porta il sospetto a 100.</summary>
        private void ControllaArresto()
        {
            if (Esito == EsitoPartita.InCorso && Fazione(IdFazione.Giocatore).Sospetto >= Parametri.SospettoArresto)
                Esito = EsitoPartita.Arrestato;
        }

        private int TraEstremi(int minimo, int massimo) => minimo + _rng.ProssimoIntero(massimo - minimo + 1);

        private static IdFazione Altra(IdFazione fazione) =>
            fazione == IdFazione.Giocatore ? IdFazione.Rivale : IdFazione.Giocatore;
    }
}
