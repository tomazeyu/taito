using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>T73: che cosa si legge quando il rivale reagisce, e la Difesa che non serve.</summary>
    public class ReazioneMisurataGiocoTests
    {
        [TestCase(TipoRivale.AttivistaRivale)]
        [TestCase(TipoRivale.Imprenditore)]
        [TestCase(TipoRivale.BandaDelMercato)]
        public void OgniFattoDellaReazione_HaLaSuaFrase(TipoRivale rivale)
        {
            var p = new Partita(new ImpostazioniPartita(3, rivale));
            foreach (TipoFattoSituazione t in new[] { TipoFattoSituazione.ReazioneAnnunciata, TipoFattoSituazione.ReazioneForte, TipoFattoSituazione.ReazioneLasciata, TipoFattoSituazione.TornaADifendere })
            {
                string frase = Frasi.FattoSituazione(new FattoSituazione(4, t, IdFazione.Rivale, 6), p, Nomi.Assegna(3, p.Quartiere.Abitanti.Count));
                Assert.That(frase, Does.Contain("isolato 6"), t.ToString());
                Assert.That(frase, Does.Not.Contain("tutto"), "non ci mette piu' tutto");
                Assert.That(frase, Does.EndWith("."));
            }
        }

        [Test]
        public void LaDifesaInutile_DiceCheCosaRestaECheNonServe()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.AttivistaRivale));
            string frase = Frasi.NonServeControIlRivale(p, TipoAzione.OrganizzareLaDifesa);
            Assert.That(frase, Does.Contain("non serve").And.Contain("solo la coesione"));
            Assert.That(Frasi.NonServeControIlRivale(p, TipoAzione.PostoDiPolizia), Does.Not.Contain("coesione"));
        }
    }
}