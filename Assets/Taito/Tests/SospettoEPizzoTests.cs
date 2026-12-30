using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>T72: il pizzo che non rende non da' sospetto e si puo' togliere; il conto del sospetto e' quello vero.</summary>
    public sealed class SospettoEPizzoTests
    {
        private const IdFazione Io = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        /// <summary>L'isolato 0 tuo con una bancarella pronta e il pizzo chiesto; 7 ti seguono, <paramref name="pagano"/> si piegano.</summary>
        private static Partita ConIlPizzo(int pagano, ParametriSimulazione parametri = null, double sospetto = 50)
        {
            Partita p = VuotaCon(parametri ?? new ParametriSimulazione { SettimaneBancarella = 0 });
            p.Comportamento = null;
            Isolato b = p.Quartiere.Isolati[0];
            b.PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 0, Io, 7, 70);
            for (int i = 0; i < pagano; i++) b.Abitanti[9 - i].Imposta(Grandezza.Paura, Io, 95);
            p.Fazione(Io).Denaro = 1000;
            Fai(p, Azione.ApriBancarella(Io, 0));
            Avanza(p, 1);
            Fai(p, Azione.ChiedereIlPizzo(Io, 0));
            p.Fazione(Io).Sospetto = sospetto;
            return p;
        }

        private static void Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione e = p.Esegui(azione);
            Assert.That(e.Fatta, Is.True, $"{azione}: {e.Motivo}");
        }

        private static Azione Togli(int isolato) => new Azione(Io, TipoAzione.TogliereIlPizzo, isolato);

        [Test]
        public void PizzoCheNonPagaNessuno_NienteSospetto_ConLaRegolaDiPrimaSi()
        {
            Partita p = ConIlPizzo(0);
            Assert.That(p.QualcunoPagaIlPizzo(Io), Is.False);
            Avanza(p, 1);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(48).Within(1e-9), "solo il calo");

            Partita prima = ConIlPizzo(0, new ParametriSimulazione { SettimaneBancarella = 0, SospettoSoloSePagano = false });
            Avanza(prima, 1);
            Assert.That(prima.Fazione(Io).Sospetto, Is.EqualTo(49).Within(1e-9), "bastava averlo chiesto");
        }

        [Test]
        public void PizzoCheRende_UnoPerAttivita_LaCoperturaSempreIlSuo()
        {
            Partita p = ConIlPizzo(1);
            Assert.That(p.QualcunoPagaIlPizzo(Io), Is.True);
            Avanza(p, 1);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(49).Within(1e-9));

            Partita coperta = ConIlPizzo(0);
            Fai(coperta, Azione.Copertura(Io, 0, coperta.TutteLeAttivita().Single(a => a.Di == Io).Id));
            Avanza(coperta, 1);
            Assert.That(coperta.Fazione(Io).Sospetto, Is.EqualTo(49).Within(1e-9), "rende 4 crediti anche se nessuno paga: il suo +1 resta");
        }

        [Test]
        public void TogliereIlPizzo_Gratis_SoloDoveLoChiedi_FinisceAncheLaCopertura()
        {
            Partita p = ConIlPizzo(1);
            Attivita a = p.TutteLeAttivita().Single(x => x.Di == Io);
            Fai(p, Azione.Copertura(Io, 0, a.Id));
            Assert.That(p.CostoDi(Togli(0)), Is.EqualTo((0, 0)));
            Assert.That(p.PuoFare(Togli(1)), Is.EqualTo(MotivoRifiuto.IsolatoNonTuo));
            Fai(p, Togli(0));
            Assert.That((p.Quartiere.Isolati[0].PizzoAttivo, a.Copertura), Is.EqualTo((false, false)));
            Assert.That(p.PuoFare(Togli(0)), Is.EqualTo(MotivoRifiuto.NessunPizzo));
            Assert.That(p.PuoFare(Azione.ChiedereIlPizzo(Io, 0)), Is.EqualTo(MotivoRifiuto.Nessuno), "si puo' richiedere");
            Avanza(p, 1);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(48).Within(1e-9));
        }

        [Test]
        public void TogliereUnPizzoSuDue_LaCoperturaResta()
        {
            Partita p = ConIlPizzo(1);
            Attivita a = p.TutteLeAttivita().Single(x => x.Di == Io);
            p.Quartiere.Isolati[1].PassaA(Io, p.SettimanaInCorso);
            Fai(p, Azione.ChiedereIlPizzo(Io, 1));
            Fai(p, Azione.Copertura(Io, 0, a.Id));
            Fai(p, Togli(0));
            Assert.That(a.Copertura, Is.True);
        }

        [Test]
        public void Conto_LeCause_ELaStessaCifraDelloScatto()
        {
            Partita p = ConIlPizzo(1);
            Fai(p, Azione.Copertura(Io, 0, p.TutteLeAttivita().Single(x => x.Di == Io).Id));
            p.Quartiere.Isolati[0].ImpostaUomini(Io, 1);
            p.Quartiere.Isolati[3].ImpostaUomini(Io, 2);
            p.Fazione(Io).Denaro = 1000;
            ContoSospetto c = p.ContoDelSospetto(Io);
            Assert.That((c.Attivita, c.DalleAttivita, c.DallaCopertura, c.Presidi, c.DaiPresidi, c.DalCovo, c.Calo), Is.EqualTo((1, 1.0, 1.0, 2, 2.0, 0.0, 2.0)));
            Assert.That(c.Totale, Is.EqualTo(2));
            Avanza(p, 1);
            Assert.That(p.Fazione(Io).Sospetto, Is.EqualTo(c.Ora + c.Totale).Within(1e-9));
        }

        [TestCase(88)]
        [TestCase(93)]
        [TestCase(98)]
        public void SettimaneAllArresto_QuelleVere(double sospetto)
        {
            // Senza bancarotta e senza retate, che il conto non puo' sapere: cambia solo il sospetto.
            Partita p = ConIlPizzo(1, new ParametriSimulazione { SettimaneBancarella = 0, Bancarotta = false, SogliaRetata = 1000 }, sospetto);
            foreach (int b in new[] { 0, 3, 4, 5 }) p.Quartiere.Isolati[b].ImpostaUomini(Io, 1);
            int previste = p.ContoDelSospetto(Io).SettimaneAllArresto.Value, passate = 0;
            while (p.Esito == EsitoPartita.InCorso && p.Fazione(Io).Sospetto < p.Parametri.SospettoArresto && passate < 60)
            {
                p.Fazione(Io).Denaro = 1000;
                Avanza(p, 1);
                passate++;
            }

            Assert.That(passate, Is.EqualTo(previste));
        }

        [Test]
        public void SettimaneAllArresto_MaiSeScende_AdessoSeGiaA100()
        {
            Partita p = ConIlPizzo(1);
            Assert.That(p.ContoDelSospetto(Io).SettimaneAllArresto, Is.Null, "+1 -2");
            p.Fazione(Io).Sospetto = 100;
            Assert.That(p.ContoDelSospetto(Io).SettimaneAllArresto, Is.EqualTo(0));
        }

        [Test]
        public void IlConto_NonCambiaLaPartita_EValeAncheConLaRegolaDiPrima()
        {
            Partita p = ConIlPizzo(0, new ParametriSimulazione { SettimaneBancarella = 0, SospettoSoloSePagano = false });
            string prima = Impronta(p);
            Assert.That(p.ContoDelSospetto(Io).DalleAttivita, Is.EqualTo(1));
            p.ContoDelSospetto(Lui);
            Assert.That(Impronta(p), Is.EqualTo(prima));
        }
    }
}