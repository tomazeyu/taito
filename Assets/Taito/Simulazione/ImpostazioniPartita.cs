using System;

namespace Taito.Simulazione
{
    public enum TipoRivale
    {
        BandaDelMercato,
        AttivistaRivale,

        /// <summary>Lo decide il seme.</summary>
        ACaso,

        /// <summary>Un rivale vivo, parte 5: compra negozi e assume la gente (dopo ACaso, per non cambiare i numeri di oggi).</summary>
        Imprenditore
    }

    /// <summary>Scelte fatte a inizio partita (§1.1, §4).</summary>
    public sealed class ImpostazioniPartita
    {
        private static readonly int[] DurateAmmesse = { SenzaFine, 26, 39, 52, 78 };

        /// <summary>T71: la durata di una partita senza scadenza. Non e' un numero di settimane: chi la usa guarda prima <see cref="SenzaScadenza"/>.</summary>
        public const int SenzaFine = 0;
        private static readonly int[] TempiDelRivale = { 8, 10, 12 };

        /// <param name="tempoRivale">Difficolta': mezze giornate del rivale a settimana (8, 10, 12).</param>
        /// <param name="quartiere">T62: il tipo di quartiere (misto: come prima).</param>
        /// <param name="partenza">T63: chi sei (attivista: come prima).</param>
        public ImpostazioniPartita(int seme, TipoRivale rivale, int durata = 52, int tempoRivale = 10,
            TipoQuartiere quartiere = TipoQuartiere.Misto, TipoPartenza partenza = TipoPartenza.Attivista)
        {
            if (Array.IndexOf(DurateAmmesse, durata) < 0)
                throw new ArgumentOutOfRangeException(nameof(durata), "Durate ammesse: 26, 39, 52, 78 settimane, o 0: senza scadenza.");
            if (Array.IndexOf(TempiDelRivale, tempoRivale) < 0)
                throw new ArgumentOutOfRangeException(nameof(tempoRivale), "Tempi del rivale ammessi: 8, 10, 12.");

            TempoRivale = tempoRivale;

            Seme = seme;
            Rivale = rivale;
            Durata = durata;
            Quartiere = quartiere;
            Partenza = partenza;
        }

        public int Seme { get; }

        public TipoRivale Rivale { get; }

        /// <summary>Mezze giornate del rivale a settimana: la difficolta'.</summary>
        public int TempoRivale { get; }

        /// <summary>Durata in settimane; <see cref="SenzaFine"/> senza scadenza.</summary>
        public int Durata { get; }

        /// <summary>T71: si gioca fino alla conquista di tutto il quartiere o alla sconfitta.</summary>
        public bool SenzaScadenza => Durata == SenzaFine;

        /// <summary>T62: il quartiere scelto (anche ACaso).</summary>
        public TipoQuartiere Quartiere { get; }

        /// <summary>T63: chi sei (anche ACaso).</summary>
        public TipoPartenza Partenza { get; }
    }
}
