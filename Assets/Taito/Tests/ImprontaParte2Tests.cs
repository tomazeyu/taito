using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Parte 3, vincolo tecnico: con costruire, quota e richieste spenti la partita e' quella della parte 2. L'impronta di
    /// ogni copione (stesso seme, stesse mosse, regole di difetto) e' stata presa sul commit a4b80fb, prima della parte 3.
    /// </summary>
    public class ImprontaParte2Tests
    {
        private static readonly Dictionary<string, string> Attese = new Dictionary<string, string>
        {
            { "SoloA1/BandaDelMercato", "f50142a5a9a230b0" },
            { "SoloA1/AttivistaRivale", "49e5ba86fb2606bf" },
            { "A1A2A4/BandaDelMercato", "ce651cd06fdd052c" },
            { "A1A2A4/AttivistaRivale", "d9f61a8dda4533ab" },
            { "SoloBanda/BandaDelMercato", "538d76d6b1b4ce1a" },
            { "SoloBanda/AttivistaRivale", "7634f55d3893e74d" },
            { "Misto/BandaDelMercato", "1e3ac314083f8ca0" },
            { "Misto/AttivistaRivale", "dcc7e4fe8a58979f" },
            { "BandaPrudente/BandaDelMercato", "1ea70c3678bf25e9" },
            { "BandaPrudente/AttivistaRivale", "2c9efd652da94705" },
            { "AttivistaFurbo/BandaDelMercato", "2586b07ff2e28773" },
            { "AttivistaFurbo/AttivistaRivale", "468314ec5c3a6784" },
            { "BandaFurba/BandaDelMercato", "d1b6df3c5afb4145" },
            { "BandaFurba/AttivistaRivale", "b94b3f0c1e3aa3b0" },
            { "AttivistaFurboDivisi/BandaDelMercato", "2586b07ff2e28773" },
            { "AttivistaFurboDivisi/AttivistaRivale", "468314ec5c3a6784" },
            { "AttivistaFurboConParchi/BandaDelMercato", "46dcfbfa726b9681" },
            { "AttivistaFurboConParchi/AttivistaRivale", "680d6c9d91b000ae" },
            { "BandaFurbaConParchi/BandaDelMercato", "1bc30328730ec54d" },
            { "BandaFurbaConParchi/AttivistaRivale", "5c21a3d1f540d65a" },
            { "AttivistaParchiAlConfine/BandaDelMercato", "46dcfbfa726b9681" },
            { "AttivistaParchiAlConfine/AttivistaRivale", "680d6c9d91b000ae" },
        };

        [Test]
        public void ConLaParte3Spenta_LePartiteSonoQuelleDellaParte2()
        {
            var diverse = new List<string>();
            foreach (Copione copione in (Copione[])Enum.GetValues(typeof(Copione)))
                foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                {
                    string chiave = $"{copione}/{rivale}";
                    if (!Attese.TryGetValue(chiave, out string attesa)) continue; // i copioni nuovi della parte 3
                    string trovata = ImprontaDiOggiTests.Impronta(copione, rivale, Prova.SenzaParte3());
                    if (attesa != trovata) diverse.Add($"{chiave}: {trovata}");
                }

            Assert.That(diverse, Is.Empty);
        }
    }
}
