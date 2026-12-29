using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// T59: la lettura del sospetto di una denuncia. T60: la variante "le Assemblee contro la paura" e' stata tolta: l'Assemblea
    /// non tocca la paura del rivale, nemmeno con il suo conto che corre.
    /// </summary>
    public class CapireEReagireTests
    {
        [Test]
        public void LAssembleaNonToccaLaPaura_ConIlContoDelRivale()
        {
            Partita p = VuotaCon(RegoleDiPrima(new ParametriSimulazione()));
            p.Quartiere.Isolati[0].PassaA(Io);
            for (int b = 8; b > 3; b--) p.Quartiere.Isolati[b].PassaA(Lui);
            Seguono(p, 1, Io, 3);
            Temono(p, 1, Lui, 3, 30);
            for (int i = 0; i < 3; i++) p.Quartiere.Isolati[1].Abitanti[i].Incontra(Io);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.Assemblea, 1)).Fatta, Is.True);
            Assert.That(p.Quartiere.Isolati[1].Abitanti.Take(3).Select(a => a.Paura(Lui)), Is.All.EqualTo(30));
        }

        [Test]
        public void SospettoDaUnaDenuncia_ELaRegola()
        {
            Partita p = Vuota();
            Assert.That(p.SospettoDaUnaDenuncia(Lui), Is.GreaterThanOrEqualTo(p.Parametri.SospettoDenuncia));
        }
    }
}
