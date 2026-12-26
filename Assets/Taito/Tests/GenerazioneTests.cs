using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class GenerazioneTests
    {
        private static Partita Nuova(int seme, TipoRivale rivale = TipoRivale.BandaDelMercato) =>
            new Partita(new ImpostazioniPartita(seme, rivale), RegoleDiPrima());

        [Test]
        public void StessoSeme_StessaPartita([Values] TipoRivale rivale)
        {
            for (int seme = 0; seme < 10; seme++)
            {
                Partita a = Nuova(seme, rivale), b = Nuova(seme, rivale);
                Assert.AreEqual(Impronta(a), Impronta(b));
                Avanza(a, 52);
                Avanza(b, 52);
                Assert.AreEqual(Impronta(a), Impronta(b));
            }
        }

        [Test]
        public void SemiDiversi_PartiteDiverse() => Assert.AreNotEqual(Impronta(Nuova(1)), Impronta(Nuova(2)));

        [Test]
        public void LaMappaNonDipendeDalRivale()
        {
            Partita a = Nuova(7), b = Nuova(7, TipoRivale.AttivistaRivale);
            CollectionAssert.AreEqual(a.Quartiere.Isolati.Select(i => i.Coesione), b.Quartiere.Isolati.Select(i => i.Coesione));
            CollectionAssert.AreEqual(a.Quartiere.Abitanti.Select(x => x.Prudenza), b.Quartiere.Abitanti.Select(x => x.Prudenza));
        }

        [Test]
        public void RivaleACaso_EsconoTuttiEDue()
        {
            var usciti = Enumerable.Range(0, 30).Select(s => Nuova(s, TipoRivale.ACaso).Rivale).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale }, usciti);
        }

        [Test]
        public void Rete_LegamiSoloDentroLIsolatoOTraConfinanti()
        {
            for (int seme = 0; seme < 50; seme++)
            {
                Quartiere q = Nuova(seme).Quartiere;
                Assert.AreEqual(9, q.Isolati.Count);
                foreach (Abitante a in q.Abitanti)
                {
                    var conoscenti = q.Rete.Conoscenti(a.Id);
                    Assert.IsFalse(conoscenti.Contains(a.Id));
                    Assert.AreEqual(conoscenti.Count, conoscenti.Distinct().Count());
                    foreach (int c in conoscenti)
                        Assert.IsTrue(q.Rete.Conoscenti(c).Contains(a.Id));

                    int dentro = conoscenti.Count(c => q.Abitanti[c].Isolato == a.Isolato);
                    var fuori = conoscenti.Where(c => q.Abitanti[c].Isolato != a.Isolato).ToList();
                    Assert.That(dentro, Is.InRange(4, 6));
                    Assert.That(fuori.Count, Is.LessThanOrEqualTo(1));
                    foreach (int c in fuori)
                        Assert.IsTrue(Rete.Confinanti(a.Isolato, q.Abitanti[c].Isolato));
                }
            }
        }

        [Test]
        public void Confinanti_SoloConUnLatoInComune()
        {
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 7 }, Enumerable.Range(0, 9).Where(b => Rete.Confinanti(4, b)));
            CollectionAssert.AreEqual(new[] { 1, 3 }, Enumerable.Range(0, 9).Where(b => Rete.Confinanti(0, b)));
            CollectionAssert.AreEqual(new[] { 1, 5 }, Enumerable.Range(0, 9).Where(b => Rete.Confinanti(2, b)));
        }

        [Test]
        public void ValoriDiPartenzaNeiLimiti()
        {
            for (int seme = 0; seme < 50; seme++)
            {
                Partita p = Nuova(seme);
                foreach (Isolato b in p.Quartiere.Isolati)
                {
                    Assert.That(b.Abitanti.Count, Is.InRange(10, 14));
                    Assert.That(b.Coesione, Is.InRange(20, 80));
                    Assert.That(b.Ricchezza, Is.InRange(20, 80));
                }

                foreach (Abitante a in p.Quartiere.Abitanti)
                {
                    Assert.That(a.Socievolezza, Is.InRange(5, 95));
                    Assert.That(a.Testardaggine, Is.InRange(5, 95));
                    Assert.That(a.Prudenza, Is.InRange(5, 95));
                }
            }
        }

        [Test]
        public void Partenza_GiocatoreConTreSeguaciCheSiConoscono()
        {
            for (int seme = 0; seme < 20; seme++)
            {
                Partita p = Nuova(seme);
                var seguaci = p.Quartiere.Abitanti.Where(a => p.PosizioneDi(a).Segue(Io)).ToList();
                Assert.AreEqual(3, seguaci.Count);
                Assert.IsTrue(seguaci.All(a => a.Isolato == 0));
                foreach (Abitante a in seguaci)
                    Assert.AreEqual(2, seguaci.Count(b => p.Quartiere.Rete.Conoscenti(a.Id).Contains(b.Id)));

                Assert.AreEqual(100, p.Fazione(Io).Denaro);
                Assert.AreEqual(10, p.Fazione(Io).Tempo);
                Assert.AreEqual(0, p.UominiTotali(Io));
                Assert.AreEqual(1, p.PalliniNotorieta(Io));
                Assert.AreEqual(0, p.IsolatiTenuti(Io));
            }
        }

        [Test]
        public void Partenza_BandaTieneIlMercato()
        {
            for (int seme = 0; seme < 20; seme++)
            {
                Partita p = Nuova(seme);
                Isolato mercato = p.Quartiere.Isolati[8];
                Assert.AreEqual(Lui, mercato.TenutoDa);
                Assert.IsTrue(mercato.PizzoAttivo);
                Assert.AreEqual(3, mercato.Uomini(Lui));
                Assert.AreEqual(60, p.Fazione(Lui).Denaro);
                int piegati = mercato.Abitanti.Count(a => p.PosizioneDi(a).SiPiega(Lui));
                Assert.That(piegati * 100, Is.GreaterThanOrEqualTo(mercato.Abitanti.Count * 80));
            }
        }

        [Test]
        public void Partenza_AttivistaRivaleConQuattroSeguaci()
        {
            Partita p = Nuova(3, TipoRivale.AttivistaRivale);
            var seguaci = p.Quartiere.Abitanti.Where(a => p.PosizioneDi(a).Segue(Lui)).ToList();
            Assert.AreEqual(4, seguaci.Count);
            Assert.IsTrue(seguaci.All(a => a.Isolato == 8));
            Assert.AreEqual(100, p.Fazione(Lui).Denaro);
            Assert.AreEqual(0, p.UominiTotali(Lui));
        }

        [Test]
        public void DurataNonAmmessa_Rifiutata() =>
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ImpostazioniPartita(1, TipoRivale.ACaso, 40));
    }
}
