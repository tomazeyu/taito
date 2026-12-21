using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Una partita nel quartiere. Non conosce il tempo reale: avanza di una settimana
    /// solo quando si chiama <see cref="AvanzaScatto"/>.
    /// </summary>
    public sealed partial class Partita
    {
        private readonly Fazione[] _fazioni;

        public Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri = null)
        {
            Impostazioni = impostazioni ?? throw new ArgumentNullException(nameof(impostazioni));
            Parametri = parametri ?? new ParametriSimulazione();

            var rng = new Rng(impostazioni.Seme);

            // Estratto sempre, cosi' la mappa di un seme e' la stessa con ogni rivale.
            bool bandaACaso = rng.ProssimoIntero(2) == 0;
            Rivale = impostazioni.Rivale != TipoRivale.ACaso ? impostazioni.Rivale
                : bandaACaso ? TipoRivale.BandaDelMercato
                : TipoRivale.AttivistaRivale;

            Quartiere = GeneratoreQuartiere.Genera(Parametri, rng);
            _fazioni = GeneratoreQuartiere.Schiera(Quartiere, Rivale, Parametri, rng);
            Cause = new RegistroCause(Quartiere.Abitanti.Count);
        }

        /// <summary>Situazione costruita a mano, per i test.</summary>
        internal Partita(ImpostazioniPartita impostazioni, ParametriSimulazione parametri, Quartiere quartiere, Fazione[] fazioni)
        {
            Impostazioni = impostazioni;
            Parametri = parametri;
            Rivale = impostazioni.Rivale;
            Quartiere = quartiere;
            _fazioni = fazioni;
            Cause = new RegistroCause(quartiere.Abitanti.Count);
        }

        public ImpostazioniPartita Impostazioni { get; }

        public ParametriSimulazione Parametri { get; }

        /// <summary>Rivale in campo: mai ACaso.</summary>
        public TipoRivale Rivale { get; }

        public Quartiere Quartiere { get; }

        public RegistroCause Cause { get; }

        /// <summary>Settimane (scatti) gia' giocate.</summary>
        public int Settimana { get; private set; }

        public EsitoPartita Esito { get; private set; }

        /// <summary>Fazioni in ordine di id.</summary>
        public IReadOnlyList<Fazione> Fazioni => _fazioni;

        public Fazione Fazione(IdFazione id) => _fazioni[(int)id];

        /// <summary>Da che parte sta l'abitante in questo momento (§1.4).</summary>
        public Posizione PosizioneDi(Abitante abitante) => Posizione.Calcola(abitante, _fazioni, Parametri);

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
                Cause.Aggiungi(new Variazione(Settimana, abitante.Id, fazione, grandezza, causa, variazione, idOrigine));

            return variazione;
        }
    }
}
