using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class CopioniTests
    {
        [Test]
        public void StessoSemeEStesseAzioni_StessaPartita([Values] Copione copione)
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 0; seme < 3; seme++)
                    Assert.AreEqual(Impronta(Copioni.Gioca(seme, rivale, copione, out _)),
                        Impronta(Copioni.Gioca(seme, rivale, copione, out _)));
        }

        [Test]
        public void IlRegistroTornaAncheConLeAzioni([Values] Copione copione)
        {
            Partita p = Copioni.Gioca(4, TipoRivale.BandaDelMercato, copione, out _);
            foreach (Abitante a in p.Quartiere.Abitanti)
                Assert.IsTrue(p.Cause.Di(a.Id).All(v => v.Quantita != 0 && v.Settimana >= 1 && v.Settimana <= p.SettimanaInCorso));
        }

        /// <summary>Misura, non verifica (§4 del prompt del passo 2): la tabella finisce nell'uscita del test.</summary>
        [Test, Explicit("Misura: si lancia a mano")]
        public void TabellaDeiCopioni() => TestContext.WriteLine(Copioni.Tabella(20));
    }
}
