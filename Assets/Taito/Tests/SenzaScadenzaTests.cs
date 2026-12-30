using System.Collections.Generic;
using NUnit.Framework;

namespace Taito.Simulazione.Tests
{
    public partial class SenzaScadenzaTests
    {
        /// <summary>Durata, copione e rivale -> impronta di 6 partite con le regole di oggi, misurata sul commit a97ec43.</summary>
        private static readonly Dictionary<string, string> ConLaDurata = new Dictionary<string, string>
        {
            { "26/AttivistaImprenditore/BandaDelMercato", "6c4399a0117cfede" },
            { "26/AttivistaImprenditore/AttivistaRivale", "0667a384566ad2a7" },
            { "26/AttivistaImprenditore/Imprenditore", "46c8f515163a5438" },
            { "26/BandaFermento/BandaDelMercato", "253eaa11a478551d" },
            { "26/BandaFermento/AttivistaRivale", "e764ebbf66402ec8" },
            { "26/BandaFermento/Imprenditore", "0b17bf9fe3f2ce13" },
            { "39/AttivistaImprenditore/BandaDelMercato", "3226438a6023f3e2" },
            { "39/AttivistaImprenditore/AttivistaRivale", "c645082e925fb18f" },
            { "39/AttivistaImprenditore/Imprenditore", "75283cd7718df581" },
            { "39/BandaFermento/BandaDelMercato", "9b5cbe02ebdcd4e7" },
            { "39/BandaFermento/AttivistaRivale", "218290f38b05b34a" },
            { "39/BandaFermento/Imprenditore", "9a8f955320e68ea0" },
            { "52/AttivistaImprenditore/BandaDelMercato", "689e05eea628327a" },
            { "52/AttivistaImprenditore/AttivistaRivale", "3229c19e845dfc42" },
            { "52/AttivistaImprenditore/Imprenditore", "a8964c66add0b48b" },
            { "52/BandaFermento/BandaDelMercato", "b0a4eae4003afbd6" },
            { "52/BandaFermento/AttivistaRivale", "c51699263368c5ab" },
            { "52/BandaFermento/Imprenditore", "594a6262bfe90274" },
            { "78/AttivistaImprenditore/BandaDelMercato", "2a2756c67a4575a5" },
            { "78/AttivistaImprenditore/AttivistaRivale", "704588551a192814" },
            { "78/AttivistaImprenditore/Imprenditore", "f0bc30cdb4110f2b" },
            { "78/BandaFermento/BandaDelMercato", "a36cde1d92787970" },
            { "78/BandaFermento/AttivistaRivale", "89e9788632464308" },
            { "78/BandaFermento/Imprenditore", "c4b5d66cd0ade812" },
        };

        [Test]
        public void ConUnaDurata_LePartiteSonoQuelleDiPrima()
        {
            var diverse = new List<string>();
            foreach (int durata in new[] { 26, 39, 52, 78 })
                foreach (Copione copione in new[] { Copione.AttivistaImprenditore, Copione.BandaFermento })
                    foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale, TipoRivale.Imprenditore })
                    {
                        string chiave = $"{durata}/{copione}/{rivale}";
                        string trovata = ImprontaDiOggiTests.Impronta(copione, rivale, new ParametriSimulazione { SospettoSoloSePagano = false, ReazioneMisurataAttivista = false, ReazioneMisurataImprenditore = false, ReazioneMisurataBanda = false }, durata, 6);
                        if (!ConLaDurata.TryGetValue(chiave, out string attesa) || attesa != trovata) diverse.Add($"{{ \"{chiave}\", \"{trovata}\" }},");
                    }

            Assert.That(diverse, Is.Empty, string.Join("\n", diverse));
        }
    }
}