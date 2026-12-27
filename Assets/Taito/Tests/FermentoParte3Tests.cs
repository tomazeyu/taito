using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Passo "Quartiere in fermento", parte 3: i caratteri (3a) e gli incerti (3c).</summary>
    public class FermentoParte3Tests
    {
        private const double Tolleranza = 1e-9;

        private static Partita Vuota3(TipoRivale rivale = TipoRivale.BandaDelMercato, params (int, int)[] legami)
        {
            Partita p = VuotaCon(new ParametriSimulazione(), rivale, legami: legami);
            p.Comportamento = null;
            p.Fazione(Io).Denaro = 1000;
            return p;
        }

        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static void Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
        }

        // --- 3a caratteri ---

        [Test]
        public void Caratteri_Il28PerCentoSenza_GliAltriAlla_Pari_EGliAltriSorteggiNonCambiano()
        {
            int totale = 0;
            var conti = new int[7];
            for (int seme = 1; seme <= 30; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52));
                foreach (Abitante a in p.Quartiere.Abitanti) conti[(int)a.Carattere]++;
                totale += p.Quartiere.Abitanti.Count;

                var senza = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52),
                    new ParametriSimulazione { CaratteriPossibili = false });
                Assert.That(senza.Quartiere.Abitanti.All(a => a.Carattere == Carattere.Nessuno), Is.True);
                for (int i = 0; i < p.Quartiere.Abitanti.Count; i++)
                    Assert.AreEqual(senza.Quartiere.Abitanti[i].Sostegno(Io), p.Quartiere.Abitanti[i].Sostegno(Io), "stesso quartiere");
            }

            Assert.That(conti[0] / (double)totale, Is.InRange(0.24, 0.32), "senza carattere");
            for (int c = 1; c < 7; c++)
                Assert.That(conti[c] / (double)totale, Is.InRange(0.09, 0.15), ((Carattere)c).ToString());
        }

        [TestCase(Carattere.Nessuno, 1.0)]
        [TestCase(Carattere.Ambizioso, 0.75)]
        [TestCase(Carattere.Brontolone, 0.5)]
        [TestCase(Carattere.Orgoglioso, 1.25)]
        [TestCase(Carattere.Festaiolo, 0.75)]
        [TestCase(Carattere.Riservato, 1.5)]
        [TestCase(Carattere.Altruista, 1.0)]
        public void Parlare_SecondoIlCarattere(Carattere carattere, double fattore)
        {
            Partita p = Vuota3();
            A(p, 0).Carattere = carattere;
            Fai(p, Azione.Parlare(Io, 0));
            Assert.AreEqual(p.Parametri.SostegnoParlare * fattore * p.FattoreTestardaggine(A(p, 0)), A(p, 0).Sostegno(Io), Tolleranza);
        }

        [Test]
        public void Assemblea_FestaioloUnoEMezzo_RiservatoMeta()
        {
            Partita p = Vuota3();
            foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti)
            {
                a.Incontra(Io);
                a.Imposta(Grandezza.Sostegno, Io, 40);
            }

            A(p, 1).Carattere = Carattere.Festaiolo;
            A(p, 2).Carattere = Carattere.Riservato;
            Fai(p, Azione.Assemblea(Io, 0));
            double base_ = A(p, 0).Sostegno(Io) - 40;
            Assert.That(base_, Is.GreaterThan(0));
            Assert.AreEqual(base_ * 1.5, A(p, 1).Sostegno(Io) - 40, Tolleranza);
            Assert.AreEqual(base_ * 0.5, A(p, 2).Sostegno(Io) - 40, Tolleranza);
        }

        [Test]
        public void Aiutare_OrgogliosoMeta_AltruistaCheLoConosceDoppio()
        {
            Partita p = Vuota3(TipoRivale.BandaDelMercato, (0, 1), (0, 2));
            A(p, 0).Carattere = Carattere.Orgoglioso;
            A(p, 1).Carattere = Carattere.Altruista;
            Fai(p, Azione.Aiutare(Io, 0));
            Assert.AreEqual(p.Parametri.SostegnoAiuto * 0.5, A(p, 0).Sostegno(Io), Tolleranza);
            Assert.AreEqual(p.Parametri.SostegnoAiutoConoscenti, A(p, 2).Sostegno(Io), Tolleranza);
            Assert.AreEqual(p.Parametri.SostegnoAiutoConoscenti * 2, A(p, 1).Sostegno(Io), Tolleranza);
        }

        [Test]
        public void Favore_AllAltruistaCheLoConosceArrivaComeUnAiutoDoppio()
        {
            Partita p = Vuota3(TipoRivale.BandaDelMercato, (0, 1), (0, 2));
            A(p, 1).Carattere = Carattere.Altruista;
            Fai(p, new Azione(Io, TipoAzione.FareUnFavore, 0));
            Assert.AreEqual(p.Parametri.SostegnoAiutoConoscenti * 2, A(p, 1).Sostegno(Io), Tolleranza);
            Assert.AreEqual(0, A(p, 2).Sostegno(Io), Tolleranza, "chi non e' altruista: niente, come prima");
        }

        [Test]
        public void Intimidire_OrgogliosoPauraMetaRancoreDoppio_AltruistaRancoreDoppio()
        {
            Partita p = Vuota3(TipoRivale.AttivistaRivale, (0, 1), (0, 2));
            p.Quartiere.Isolati[0].ImpostaUomini(Io, 2);
            A(p, 0).Carattere = Carattere.Orgoglioso;
            A(p, 1).Carattere = Carattere.Altruista;
            Fai(p, Azione.Intimidire(Io, 0));
            ParametriSimulazione par = p.Parametri;
            Assert.AreEqual(par.PauraIntimidazione * 0.5, A(p, 0).Paura(Io), Tolleranza);
            Assert.AreEqual(par.RancoreIntimidazione * 2, A(p, 0).Rancore(Io), Tolleranza);
            Assert.AreEqual(par.RancoreIntimidazioneConoscenti, A(p, 2).Rancore(Io), Tolleranza);
            Assert.AreEqual(par.RancoreIntimidazioneConoscenti * 2, A(p, 1).Rancore(Io), Tolleranza);
            Assert.AreEqual(A(p, 2).Paura(Io), A(p, 1).Paura(Io), Tolleranza, "la paura dei conoscenti non cambia");
        }

        [Test]
        public void Fattori_BrontoloneEAmbizioso()
        {
            Partita p = Vuota3();
            A(p, 0).Carattere = Carattere.Brontolone;
            A(p, 1).Carattere = Carattere.Ambizioso;
            Assert.AreEqual(2, p.FattoreBrontolone(A(p, 0)));
            Assert.AreEqual(1, p.FattoreBrontolone(A(p, 1)));
            Assert.AreEqual(1.5, p.FattoreCollaboratore(A(p, 1)));
            Assert.AreEqual(1, p.FattoreCollaboratore(A(p, 0)));
        }

        // --- 3c incerti ---

        [Test]
        public void Incerto_ChiTemeIlRivaleAlmeno50_FinoAUnaConversazione_PoiDopo4Settimane()
        {
            Partita p = Vuota3();
            A(p, 0).Imposta(Grandezza.Paura, Lui, 60);
            A(p, 1).Imposta(Grandezza.Paura, Lui, 40);
            Assert.That(p.Incerto(A(p, 0)), Is.True);
            Assert.That(p.Incerto(A(p, 1)), Is.False);

            Fai(p, Azione.Parlare(Io, 0));
            Assert.That(p.Incerto(A(p, 0)), Is.False, "dopo che gli hai parlato");
            for (int i = 0; i < 3; i++) Avanza(p, 1);
            A(p, 0).Imposta(Grandezza.Paura, Lui, 60);
            Assert.That(p.Incerto(A(p, 0)), Is.False, "ancora entro 4 settimane");
            Avanza(p, 1);
            A(p, 0).Imposta(Grandezza.Paura, Lui, 60);
            Assert.That(p.Incerto(A(p, 0)), Is.True, "dopo 4 settimane torna incerto");
        }

        [Test]
        public void Incerto_Spento_MaiIncerto()
        {
            Partita p = VuotaCon(new ParametriSimulazione { IncertiPossibili = false });
            A(p, 0).Imposta(Grandezza.Paura, Lui, 90);
            Assert.That(p.Incerto(A(p, 0)), Is.False);
        }

        [Test]
        public void Intervallo_Largo30_ContieneIlVero_NonCentrato()
        {
            Partita p = Vuota3();
            foreach (Abitante a in p.Quartiere.Abitanti.Take(40))
            {
                a.Imposta(Grandezza.Sostegno, Io, 20 + a.Id);
                (int da, int fino) = p.IntervalloIncerto(a);
                double vero = a.Sostegno(Io);
                Assert.AreEqual(30, fino - da);
                Assert.That(vero, Is.InRange(da, fino), $"abitante {a.Id}");
                Assert.That(vero - da, Is.Not.EqualTo(15), "non centrato");
                Assert.AreEqual((da, fino), p.IntervalloIncerto(a), "stabile nella settimana");
            }
        }
    }
}
