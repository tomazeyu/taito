using System;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    public class NomiEFrasiTests
    {
        [Test]
        public void Nomi_UniciNellaPartita_AncheAlMassimoDegliAbitanti()
        {
            int massimo = Rete.NumeroIsolati * new ParametriSimulazione().AbitantiMassimi;
            Assert.That(Nomi.Massimo, Is.GreaterThanOrEqualTo(massimo));
            Assert.That(Nomi.Richiesti.Concat(Nomi.Altri).Distinct().Count(), Is.EqualTo(Nomi.Massimo), "nessun nome ripetuto negli elenchi");

            for (int seme = 0; seme < 50; seme++)
            {
                string[] nomi = Nomi.Assegna(seme, massimo);
                Assert.That(nomi.Distinct().Count(), Is.EqualTo(massimo));
            }
        }

        [Test]
        public void Nomi_StessoSemeStessiNomi_SemeDiversoNomiDiversi()
        {
            Assert.That(Nomi.Assegna(4, 110), Is.EqualTo(Nomi.Assegna(4, 110)));
            Assert.That(Nomi.Assegna(4, 110), Is.Not.EqualTo(Nomi.Assegna(5, 110)));
        }

        [Test]
        public void Nomi_IRichiestiCiSonoSempre()
        {
            for (int seme = 0; seme < 50; seme++)
                Assert.That(Nomi.Assegna(seme, 90), Is.SupersetOf(Nomi.Richiesti));
        }

        [Test]
        public void Nomi_NonToccanoLaSimulazione()
        {
            // La partita con lo stesso seme e' la stessa, che i nomi si chiedano o no.
            var a = new Partita(new ImpostazioniPartita(7, TipoRivale.ACaso), RegoleDiPrima());
            Nomi.Assegna(7, a.Quartiere.Abitanti.Count);
            var b = new Partita(new ImpostazioniPartita(7, TipoRivale.ACaso), RegoleDiPrima());
            for (int i = 0; i < 10; i++)
            {
                if (a.EventoInAttesa != null) { a.Scegli(a.EventoInAttesa.Scelte[0]); b.Scegli(b.EventoInAttesa.Scelte[0]); }
                a.AvanzaScatto();
                b.AvanzaScatto();
            }

            for (int i = 0; i < a.Quartiere.Abitanti.Count; i++)
                Assert.That(a.Quartiere.Abitanti[i].Sostegno(IdFazione.Giocatore), Is.EqualTo(b.Quartiere.Abitanti[i].Sostegno(IdFazione.Giocatore)));
        }

        [Test]
        public void Frasi_UnaPerOgniCaso()
        {
            var p = new ParametriSimulazione();
            var partita = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato), RegoleDiPrima());

            foreach (TipoAzione t in Enum.GetValues(typeof(TipoAzione)))
            {
                Assert.That(Frasi.NomeAzione(t), Is.Not.Empty, t.ToString());
                Assert.That(Frasi.Effetto(t, p), Is.Not.Empty, t.ToString());
            }

            foreach (MotivoRifiuto m in Enum.GetValues(typeof(MotivoRifiuto)))
                if (m != MotivoRifiuto.Nessuno)
                    Assert.That(Frasi.Rifiuto(m, partita), Is.Not.Empty.And.Not.EqualTo(m.ToString()), m.ToString());

            foreach (Causa c in Enum.GetValues(typeof(Causa)))
                Assert.That(Frasi.Causa(c), Is.Not.EqualTo(c.ToString()), c.ToString());

            foreach (TipoEvento e in Enum.GetValues(typeof(TipoEvento)))
                Assert.That(Frasi.TitoloEvento(e), Is.Not.Empty, e.ToString());

            foreach (SceltaEvento s in Enum.GetValues(typeof(SceltaEvento)))
                Assert.That(Frasi.Scelta(s), Is.Not.Empty, s.ToString());
        }

        [Test]
        public void Rischio_DellAssemblea_SoloControLaBanda()
        {
            var p = new ParametriSimulazione();
            Assert.That(Frasi.Rischio(TipoAzione.Assemblea, p, TipoRivale.BandaDelMercato), Does.Contain("banda"));
            Assert.That(Frasi.Rischio(TipoAzione.Assemblea, p, TipoRivale.AttivistaRivale), Is.Empty);
            Assert.That(Frasi.Rischio(TipoAzione.Presidiare, p, TipoRivale.AttivistaRivale), Is.Not.Empty);
        }
    }
}
