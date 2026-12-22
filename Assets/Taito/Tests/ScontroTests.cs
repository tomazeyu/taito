using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class ScontroTests
    {
        /// <summary>I miei uomini entrano nell'isolato 4, dove la banda ne ha "suoi".</summary>
        private static (Partita, EsitoAzione) Entra(int miei, int suoi, int seme = 1)
        {
            Partita p = Vuota(seme: seme);
            p.Fazione(Io).UominiNonAssegnati = miei;
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, suoi);
            return (p, p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, 4, miei)));
        }

        [Test]
        public void ChiPerdePerdeUnUomoERitiraGliAltri()
        {
            for (int seme = 0; seme < 20; seme++)
            {
                (Partita p, EsitoAzione esito) = Entra(3, 2, seme);
                EsitoScontro s = esito.Scontro;
                Assert.IsNotNull(s);
                Isolato b = p.Quartiere.Isolati[4];
                int perse = s.Perdente == Io ? 3 : 2;
                Assert.AreEqual(s.Vincitore == Io ? 3 : 2, s.UominiVincitore);
                Assert.AreEqual(perse, s.UominiPerdente);
                Assert.AreEqual(0, b.Uomini(s.Perdente));
                Assert.AreEqual(s.UominiVincitore, b.Uomini(s.Vincitore));
                Assert.AreEqual(perse - 1, p.Fazione(s.Perdente).UominiNonAssegnati);
                Assert.AreEqual(perse - 1, p.UominiTotali(s.Perdente));

                Assert.AreEqual(5, p.Fazione(Io).Sospetto, 1e-9); // V62
                Assert.AreEqual(5, p.Fazione(Lui).Sospetto, 1e-9);
                Assert.IsTrue(b.Abitanti.All(a => a.Paura(Io) == 10 && a.Paura(Lui) == 10));
                Assert.AreEqual(0, p.Quartiere.Abitanti[50].Paura(Io));
                Assert.IsTrue(esito.Variazioni.All(v => v.Causa == Causa.Scontro));
            }
        }

        [TestCase(3, 1, 0.75)]
        [TestCase(1, 3, 0.25)]
        [TestCase(2, 2, 0.5)]
        public void VinceChiHaPiuUomini_SalvoIl25(int miei, int suoi, double attesa)
        {
            const int prove = 400;
            int vinte = Enumerable.Range(0, prove).Count(s => Entra(miei, suoi, s).Item2.Scontro.Vincitore == Io);
            Assert.That((double)vinte / prove, Is.EqualTo(attesa).Within(0.07));
        }

        [Test]
        public void IlSospettoCresceConLaNotorieta()
        {
            Partita p = Vuota();
            foreach (Abitante a in p.Quartiere.Abitanti) a.Incontra(Io);
            p.Fazione(Io).UominiNonAssegnati = 1;
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 1);
            p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, 4, 1));
            Assert.AreEqual(10, p.Fazione(Io).Sospetto, 1e-9);
            Assert.AreEqual(5, p.Fazione(Lui).Sospetto, 1e-9);
        }

        [Test]
        public void ChiPerdeNonTornaNellaStessaSettimana()
        {
            (Partita p, EsitoAzione esito) = Entra(3, 3);
            IdFazione perdente = esito.Scontro.Perdente;
            var torna = Azione.Presidiare(perdente, Azione.NonAssegnati, 4, 1);
            Assert.AreEqual(MotivoRifiuto.RitiratoDopoUnoScontro, p.PuoFare(torna));
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.Presidiare(perdente, Azione.NonAssegnati, 5, 1)));
            p.AvanzaScatto();
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(torna));
        }

        [Test]
        public void IntimidireDoveLAltroChiedeIlPizzo_PrimaSiCombatte()
        {
            bool vista = false, persa = false;
            for (int seme = 0; seme < 40; seme++)
            {
                Partita p = Vuota(seme: seme);
                Isolato mercato = p.Quartiere.Isolati[8];
                mercato.PassaA(Lui);
                mercato.PizzoAttivo = true;
                mercato.ImpostaUomini(Lui, 1);
                mercato.ImpostaUomini(Io, 2);

                EsitoAzione esito = p.Esegui(Azione.Intimidire(Io, 80));
                Assert.IsTrue(esito.Fatta);
                Assert.IsNotNull(esito.Scontro);
                Assert.AreEqual(9, p.Fazione(Io).Tempo);
                bool vinta = esito.Scontro.Vincitore == Io;
                Assert.AreEqual(vinta ? 35 : 10, p.Quartiere.Abitanti[80].Paura(Io), 1e-9);
                vista |= vinta;
                persa |= !vinta;
            }

            Assert.IsTrue(vista && persa);
        }

        [Test]
        public void SenzaUominiDellAltroIlPizzoNonProtegge()
        {
            Partita p = Vuota();
            Isolato mercato = p.Quartiere.Isolati[8];
            mercato.PassaA(Lui);
            mercato.PizzoAttivo = true;
            mercato.ImpostaUomini(Io, 1);
            EsitoAzione esito = p.Esegui(Azione.Intimidire(Io, 80));
            Assert.IsNull(esito.Scontro);
            Assert.AreEqual(25, p.Quartiere.Abitanti[80].Paura(Io));
        }
    }
}
