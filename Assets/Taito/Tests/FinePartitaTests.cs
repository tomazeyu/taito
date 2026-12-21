using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class FinePartitaTests
    {
        /// <summary>Tutti gli abitanti di "quanti" isolati, a partire da "primo", seguono la fazione.</summary>
        private static void Domina(Partita p, IdFazione fazione, int primo, int quanti)
        {
            for (int b = primo; b < primo + quanti; b++) Seguono(p, b, fazione, PerIsolato);
        }

        [Test]
        public void Vittoria_CinqueIsolatiPerQuattroSettimane()
        {
            Partita p = Vuota();
            Domina(p, Io, 0, 5);
            p.AvanzaScatto();
            Assert.AreEqual(1, p.Fazione(Io).SettimaneInVantaggio);
            Avanza(p, 2);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            p.AvanzaScatto();
            Assert.AreEqual(EsitoPartita.VittoriaPerControllo, p.Esito);
            Assert.AreEqual(4, p.Settimana);
            Assert.Throws<System.InvalidOperationException>(() => p.AvanzaScatto());
        }

        [Test]
        public void Vittoria_IlConteggioRiparteSeSiScendeSottoICinque()
        {
            Partita p = Vuota();
            Domina(p, Io, 0, 5);
            Avanza(p, 3);
            Seguono(p, 0, Io, PerIsolato, 0);
            p.AvanzaScatto();
            Assert.AreEqual(0, p.Fazione(Io).SettimaneInVantaggio);
            Domina(p, Io, 0, 1);
            Avanza(p, 3);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            p.AvanzaScatto();
            Assert.AreEqual(EsitoPartita.VittoriaPerControllo, p.Esito);
        }

        [Test]
        public void Vittoria_QuattroIsolatiNonBastano()
        {
            Partita p = Vuota();
            Domina(p, Io, 0, 4);
            Avanza(p, 10);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
        }

        [Test]
        public void Sconfitta_BattutoDalRivale()
        {
            Partita p = Vuota();
            Domina(p, Lui, 4, 5);
            Avanza(p, 10);
            Assert.AreEqual(EsitoPartita.BattutoDalRivale, p.Esito);
            Assert.AreEqual(4, p.Settimana);
        }

        [Test]
        public void Sconfitta_Arrestato()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 99;
            p.AvanzaScatto();
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            p.Scegli(SceltaEvento.FarSparireGliUomini); // sopra 60 arriva la retata
            p.Fazione(Io).Sospetto = 99;
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 1); // il presidio lo porta a 100
            p.AvanzaScatto();
            Assert.AreEqual(EsitoPartita.Arrestato, p.Esito);
        }

        [TestCase(0, EsitoPartita.RovesciatoDaUnaRivolta)]
        [TestCase(4, EsitoPartita.InCorso)]
        public void Sconfitta_RivoltaSoloNellIsolatoDiCasa(int isolato, EsitoPartita atteso)
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[isolato];
            b.ImpostaUomini(Io, 1);
            b.PassaA(Io);
            Temono(p, isolato, Io, PerIsolato);
            foreach (Abitante a in b.Abitanti) a.Imposta(Grandezza.Rancore, Io, 60);
            p.AvanzaScatto();
            Assert.IsNull(b.TenutoDa);
            Assert.AreEqual(atteso, p.Esito);
        }

        [Test]
        public void Sconfitta_Abbandonato_DallaSettimanaUndici()
        {
            Partita p = Vuota();
            Domina(p, Lui, 8, 1);
            Avanza(p, 10);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            p.AvanzaScatto();
            Assert.AreEqual(EsitoPartita.Abbandonato, p.Esito);
        }

        [Test]
        public void Abbandonato_IlRivaleEsceDiScena()
        {
            Partita p = Vuota();
            Domina(p, Io, 0, 1);
            Avanza(p, 10);
            Assert.IsTrue(p.Fazione(Lui).InScena);
            p.AvanzaScatto();
            Assert.IsFalse(p.Fazione(Lui).InScena);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
        }

        [TestCase(3, 2, EsitoPartita.VittoriaAllaFine)]
        [TestCase(3, 3, EsitoPartita.SconfittaAllaFine)] // pari: non sei in testa
        [TestCase(2, 1, EsitoPartita.SconfittaAllaFine)] // in testa, ma meno di 3
        [TestCase(3, 4, EsitoPartita.SconfittaAllaFine)]
        public void FineDellaDurata(int miei, int suoi, EsitoPartita atteso)
        {
            Partita p = Vuota(durata: 26);
            Domina(p, Io, 0, miei);
            Domina(p, Lui, 9 - suoi, suoi);
            Avanza(p, 25);
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            p.AvanzaScatto();
            Assert.AreEqual(atteso, p.Esito);
        }
    }
}
