using System;

namespace Taito.Simulazione
{
    public enum TipoRivale
    {
        BandaDelMercato,
        AttivistaRivale,

        /// <summary>Lo decide il seme.</summary>
        ACaso
    }

    /// <summary>Scelte fatte a inizio partita (§1.1, §4).</summary>
    public sealed class ImpostazioniPartita
    {
        private static readonly int[] DurateAmmesse = { 26, 39, 52, 78 };

        public ImpostazioniPartita(int seme, TipoRivale rivale, int durata = 52)
        {
            if (Array.IndexOf(DurateAmmesse, durata) < 0)
                throw new ArgumentOutOfRangeException(nameof(durata), "Durate ammesse: 26, 39, 52, 78 settimane.");

            Seme = seme;
            Rivale = rivale;
            Durata = durata;
        }

        public int Seme { get; }

        public TipoRivale Rivale { get; }

        /// <summary>Durata in settimane.</summary>
        public int Durata { get; }
    }
}
