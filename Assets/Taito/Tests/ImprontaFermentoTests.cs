using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", vincolo tecnico: con le novita' del passo spente la partita e' quella di a0bb494.
    /// L'impronta di ogni copione (stesso seme, stesse mosse, regole di difetto) e' stata presa su a0bb494, prima del passo.
    /// </summary>
    public class ImprontaFermentoTests
    {
        private static readonly Dictionary<string, string> Attese = new Dictionary<string, string>
        {
            { "SoloA1/BandaDelMercato", "c80f76baaa9383c3" },
            { "SoloA1/AttivistaRivale", "89958e9ec9b69f71" },
            { "A1A2A4/BandaDelMercato", "d52b4a220d51fa15" },
            { "A1A2A4/AttivistaRivale", "b0651c0f3f7bb7d9" },
            { "SoloBanda/BandaDelMercato", "538d76d6b1b4ce1a" },
            { "SoloBanda/AttivistaRivale", "6ddb07bca8b471df" },
            { "Misto/BandaDelMercato", "b410c143fec35fb7" },
            { "Misto/AttivistaRivale", "e1b4f375b168fb71" },
            { "BandaPrudente/BandaDelMercato", "84e3742b33594879" },
            { "BandaPrudente/AttivistaRivale", "82c5c0f2088aac40" },
            { "AttivistaFurbo/BandaDelMercato", "db5211d4774a746a" },
            { "AttivistaFurbo/AttivistaRivale", "351588fe6706b0ca" },
            { "BandaFurba/BandaDelMercato", "9896becf6b030db1" },
            { "BandaFurba/AttivistaRivale", "13acee944764c289" },
            { "AttivistaFurboDivisi/BandaDelMercato", "db5211d4774a746a" },
            { "AttivistaFurboDivisi/AttivistaRivale", "351588fe6706b0ca" },
            { "AttivistaFurboConParchi/BandaDelMercato", "43dcc27b5b028952" },
            { "AttivistaFurboConParchi/AttivistaRivale", "0d4b5cb977e0c3a9" },
            { "BandaFurbaConParchi/BandaDelMercato", "98bb4b8eb6bf0dfd" },
            { "BandaFurbaConParchi/AttivistaRivale", "22c9dad430cffe65" },
            { "AttivistaParchiAlConfine/BandaDelMercato", "43dcc27b5b028952" },
            { "AttivistaParchiAlConfine/AttivistaRivale", "0d4b5cb977e0c3a9" },
            { "AttivistaCostruttore/BandaDelMercato", "df417edd6df72591" },
            { "AttivistaCostruttore/AttivistaRivale", "1f83617a6925e763" },
            { "BandaCostruttrice/BandaDelMercato", "efe723f22a79eb8f" },
            { "BandaCostruttrice/AttivistaRivale", "e4fde34f294a8a96" },
            { "AttivistaQuotaAlta/BandaDelMercato", "b60e528af7c53f0c" },
            { "AttivistaQuotaAlta/AttivistaRivale", "6bc70128a6d1ae43" },
            { "AttivistaQuotaNessuna/BandaDelMercato", "0203cf19f2a15cfc" },
            { "AttivistaQuotaNessuna/AttivistaRivale", "5a0010e4aa630c69" },
            { "AttivistaQuotaVariabile/BandaDelMercato", "1e3e70ebaabf9cbb" },
            { "AttivistaQuotaVariabile/AttivistaRivale", "a969aa7abe0c06c6" },
            { "BandaQuotaAlta/BandaDelMercato", "a5965b853dfc3083" },
            { "BandaQuotaAlta/AttivistaRivale", "bdf9ded7474f90ad" },
            { "BandaQuotaNessuna/BandaDelMercato", "c483affc4d0abe46" },
            { "BandaQuotaNessuna/AttivistaRivale", "39366bd359b7412f" },
            { "BandaQuotaVariabile/BandaDelMercato", "4a05ae826f9b399e" },
            { "BandaQuotaVariabile/AttivistaRivale", "362b65ced3ce9202" },
        };

        [Test]
        public void ConIlFermentoSpento_LePartiteSonoQuelleDiA0bb494()
        {
            var diverse = new List<string>();
            foreach (Copione copione in (Copione[])Enum.GetValues(typeof(Copione)))
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    string chiave = $"{copione}/{rivale}";
                    if (!Attese.TryGetValue(chiave, out string attesa)) continue; // i copioni nuovi del passo
                    string trovata = ImprontaDiOggiTests.Impronta(copione, rivale, Prova.SenzaFermento());
                    if (attesa != trovata) diverse.Add($"{chiave}: {trovata}");
                }

            Assert.That(diverse, Is.Empty);
        }
    }
}
