using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>T59: la variante spenta "le Assemblee contro la paura" e la lettura del sospetto di una denuncia.</summary>
    public class CapireEReagireTests
    {
        /// <summary>
        /// Tu tieni l'isolato 0, il rivale 4-8 (5 isolati: il suo conto corre). Nell'isolato 1 (accanto al tuo) e nel 2
        /// (non accanto) i primi 3 ti seguono e hanno paura 30 del rivale.
        /// </summary>
        private static Partita ConIlContoDelRivale(bool variante, int isolatiDelRivale = 5)
        {
            Partita p = VuotaCon(RegoleDiPrima(new ParametriSimulazione { AssembleeControLaPaura = variante }));
            p.Quartiere.Isolati[0].PassaA(Io);
            for (int b = 8; b > 8 - isolatiDelRivale; b--) p.Quartiere.Isolati[b].PassaA(Lui);
            foreach (int b in new[] { 1, 2 })
            {
                Seguono(p, b, Io, 3);
                Temono(p, b, Lui, 3, 30);
                for (int i = 0; i < 3; i++) p.Quartiere.Isolati[b].Abitanti[i].Incontra(Io);
            }

            return p;
        }

        private static double[] Paure(Partita p, int isolato) =>
            p.Quartiere.Isolati[isolato].Abitanti.Take(3).Select(a => a.Paura(Lui)).ToArray();

        [Test]
        public void Spenta_LAssembleaNonToccaLaPaura()
        {
            Assert.That(new ParametriSimulazione().AssembleeControLaPaura, Is.False, "spenta di difetto");
            Partita p = ConIlContoDelRivale(false);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.Assemblea, 1)).Fatta, Is.True);
            Assert.That(Paure(p, 1), Is.All.EqualTo(30));
        }

        [Test]
        public void Accesa_AccantoATe_ConIlContoCheCorre_Toglie10()
        {
            Partita p = ConIlContoDelRivale(true);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.Assemblea, 1)).Fatta, Is.True);
            Assert.That(Paure(p, 1), Is.All.EqualTo(20));
            int id = p.Quartiere.Isolati[1].Abitanti[0].Id;
            Assert.That(p.Cause.Di(id).Any(v => v.Causa == Causa.Assemblea && v.Grandezza == Grandezza.Paura && v.Fazione == Lui && v.Quantita == -10),
                Is.True, "la causa e' scritta: si spiega");
        }

        [Test]
        public void Accesa_NonAccantoATe_NonToglie()
        {
            Partita p = ConIlContoDelRivale(true);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.Assemblea, 2)).Fatta, Is.True);
            Assert.That(Paure(p, 2), Is.All.EqualTo(30));
        }

        [Test]
        public void Accesa_SenzaIlConto_NonToglie()
        {
            Partita p = ConIlContoDelRivale(true, 4);
            Assert.That(p.Esegui(new Azione(Io, TipoAzione.Assemblea, 1)).Fatta, Is.True);
            Assert.That(Paure(p, 1), Is.All.EqualTo(30));
        }

        [Test]
        public void Accesa_NonScendeSottoZero()
        {
            Partita p = ConIlContoDelRivale(true);
            Temono(p, 1, Lui, 3, 4);
            p.Esegui(new Azione(Io, TipoAzione.Assemblea, 1));
            Assert.That(Paure(p, 1), Is.All.EqualTo(0));
        }

        [Test]
        public void SospettoDaUnaDenuncia_ELaRegola()
        {
            Partita p = Vuota();
            Assert.That(p.SospettoDaUnaDenuncia(Lui), Is.GreaterThanOrEqualTo(p.Parametri.SospettoDenuncia));
        }
    }
}
