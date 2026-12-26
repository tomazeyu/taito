using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class ScattoTests
    {
        private const double Tolleranza = 1e-9;

        // --- Sostegno ---

        [Test]
        public void Contagio_UnSoloConoscenteNonBasta()
        {
            Partita p = Vuota(legami: new[] { (0, 5) });
            Seguono(p, 0, Io, 1);
            Abitante a = p.Quartiere.Abitanti[5];
            a.Imposta(Grandezza.Sostegno, Io, 20);
            p.AvanzaScatto();
            Assert.AreEqual(20, a.Sostegno(Io));
        }

        [Test]
        public void Contagio_ConDueConoscentiSiMuove()
        {
            Partita p = Vuota(legami: new[] { (0, 5), (1, 5) });
            Seguono(p, 0, Io, 2);
            Abitante a = p.Quartiere.Abitanti[5];
            a.Imposta(Grandezza.Sostegno, Io, 20);
            p.AvanzaScatto();
            Assert.AreEqual(24.8, a.Sostegno(Io), Tolleranza); // tutto a 50: 2 conoscenti danno 6 x 0,8
            Variazione v = p.Cause.Di(5).Single(x => x.Causa == Causa.Contagio);
            Assert.AreEqual(1, v.Settimana);
            Assert.AreEqual(0, v.IdOrigine);
        }

        [Test]
        public void Contagio_PiuForteDoveCeCoesione_ConUnMassimo()
        {
            var legami = Enumerable.Range(0, 9).Select(i => (i, 9)).ToArray();
            Partita p = Vuota(legami: legami);
            Seguono(p, 0, Io, 9);
            p.AvanzaScatto();
            Assert.AreEqual(8, p.Quartiere.Abitanti[9].Sostegno(Io), Tolleranza);

            Partita coesa = Vuota(legami: new[] { (0, 5), (1, 5) });
            coesa.Quartiere.Isolati[0].Coesione = 80;
            Seguono(coesa, 0, Io, 2);
            coesa.AvanzaScatto();
            Assert.AreEqual(6 * 0.8 * 1.3, coesa.Quartiere.Abitanti[5].Sostegno(Io), Tolleranza);
        }

        [Test]
        public void Contagio_IDivisiTacciono()
        {
            Partita p = Vuota(legami: new[] { (0, 5), (1, 5) });
            Seguono(p, 0, Io, 2);
            Temono(p, 0, Lui, 1);
            p.AvanzaScatto();
            Assert.AreEqual(0, p.Quartiere.Abitanti[5].Sostegno(Io));
        }

        [Test]
        public void Sostegno_CalaDiUnoSenzaConoscentiCheSeguono()
        {
            Partita p = Vuota();
            Seguono(p, 0, Io, 1, 70);
            p.AvanzaScatto();
            Assert.AreEqual(69, p.Quartiere.Abitanti[0].Sostegno(Io));
            Assert.AreEqual(Causa.NessunConoscenteCheSegue, p.Cause.Di(0).Single().Causa);
        }

        [Test]
        public void IdeeInConcorrenza_SoloTraAttivisti()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.AttivistaRivale, TipoRivale.BandaDelMercato })
            {
                // Il 6 segue il rivale: cosi' il 5 ne conosce uno e il suo sostegno non cala da solo.
                Partita p = Vuota(rivale, legami: new[] { (0, 5), (1, 5), (5, 6) });
                Seguono(p, 0, Io, 2);
                p.Quartiere.Abitanti[6].Imposta(Grandezza.Sostegno, Lui, 100);
                Abitante a = p.Quartiere.Abitanti[5];
                a.Imposta(Grandezza.Sostegno, Lui, 40);
                p.AvanzaScatto();
                Assert.AreEqual(4.8, a.Sostegno(Io), Tolleranza);
                Assert.AreEqual(rivale == TipoRivale.AttivistaRivale ? 37.6 : 40, a.Sostegno(Lui), Tolleranza);
            }
        }

        // --- Posizioni ---

        [Test]
        public void Posizioni()
        {
            Partita p = Vuota();
            Abitante a = p.Quartiere.Abitanti[0];
            Assert.AreEqual(TipoPosizione.Nessuno, p.PosizioneDi(a).Tipo);
            a.Imposta(Grandezza.Paura, Io, 50);
            Assert.IsTrue(p.PosizioneDi(a).SiPiega(Io));
            a.Imposta(Grandezza.Sostegno, Io, 60);
            Assert.IsTrue(p.PosizioneDi(a).Segue(Io));
            a.Imposta(Grandezza.Paura, Lui, 50);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(a).Tipo);
            Assert.IsNull(p.PosizioneDi(a).Fazione);
            p.Fazione(Lui).InScena = false;
            Assert.IsTrue(p.PosizioneDi(a).Segue(Io));
        }

        // --- Paura, presidio, pizzo ---

        [Test]
        public void Paura_SenzaUominiCalaDiCinque()
        {
            Partita p = Vuota();
            Temono(p, 3, Lui, 1, 65);
            p.AvanzaScatto();
            Assert.AreEqual(60, p.Quartiere.Abitanti[30].Paura(Lui));
            Assert.AreEqual(Causa.NessunUomoNellIsolato, p.Cause.Di(30).Single().Causa);
        }

        [Test]
        public void Presidio_PauraESospetto()
        {
            Partita p = Vuota();
            p.Quartiere.Isolati[3].ImpostaUomini(Lui, 2);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 1);
            p.Fazione(Lui).Sospetto = 10;
            Temono(p, 3, Lui, 1, 60);
            p.AvanzaScatto();
            Assert.AreEqual(63, p.Quartiere.Abitanti[30].Paura(Lui), Tolleranza); // V11: 1,5 per uomo
            Assert.AreEqual(3, p.Quartiere.Abitanti[31].Paura(Lui), Tolleranza);
            Assert.AreEqual(1.5, p.Quartiere.Abitanti[40].Paura(Lui), Tolleranza);
            Assert.AreEqual(10 + 2 - 2, p.Fazione(Lui).Sospetto, Tolleranza);
        }

        [Test]
        public void Presidio_CoesioneFrenaLaPaura_PrudenzaLaAumenta()
        {
            Partita p = Vuota();
            var prudente = new Abitante(30, 3, 50, 50, 90);
            var temerario = new Abitante(31, 3, 50, 50, 10);
            var abitanti = p.Quartiere.Abitanti.ToArray();
            abitanti[30] = prudente;
            abitanti[31] = temerario;
            Isolato[] isolati = p.Quartiere.Isolati.ToArray();
            isolati[3] = new Isolato(3, 80, 50, abitanti.Skip(30).Take(10).ToArray());
            isolati[4].Coesione = 20;
            p = new Partita(p.Impostazioni, p.Parametri, new Quartiere(isolati, abitanti, p.Quartiere.Rete), p.Fazioni.ToArray());

            isolati[3].ImpostaUomini(Lui, 1);
            isolati[4].ImpostaUomini(Lui, 1);
            p.AvanzaScatto();
            Assert.AreEqual(1.5 * 1.4 * 0.7, prudente.Paura(Lui), Tolleranza);
            Assert.AreEqual(1.5 * 0.6 * 0.7, temerario.Paura(Lui), Tolleranza);
            Assert.AreEqual(1.5 * 1.0 * 1.3, abitanti[40].Paura(Lui), Tolleranza);
        }

        [Test]
        public void Pizzo_TreCreditiPerOgniPiegato()
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[3];
            Temono(p, 3, Lui, 7);
            b.PassaA(Lui);
            b.PizzoAttivo = true;
            p.AvanzaScatto();
            Assert.AreEqual(100 + 7 * 3 + 10, p.Fazione(Lui).Denaro);
        }

        [Test]
        public void Pizzo_FinisceQuandoLIsolatoSiPerde()
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[3];
            b.PassaA(Lui);
            b.PizzoAttivo = true;
            p.AvanzaScatto();
            Assert.IsNull(b.TenutoDa);
            Assert.IsFalse(b.PizzoAttivo);
        }

        // --- Rancore ---

        // Un decimo della distanza dal fondo, partendo da 0.
        [TestCase(true, false, 50, 2.5)]
        [TestCase(false, true, 50, 1.5)]
        [TestCase(true, true, 0, 4.5)]
        [TestCase(true, true, 50, 4)]
        [TestCase(true, true, 100, 3.5)]
        [TestCase(false, false, 50, 0)]
        public void Rancore_SaleDiUnDecimoVersoIlFondo(bool presidio, bool pizzo, double ricchezza, double atteso)
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[3];
            b.Ricchezza = ricchezza;
            Temono(p, 3, Lui, 7);
            b.ImpostaUomini(Lui, presidio ? 1 : 0);
            b.PassaA(Lui);
            b.PizzoAttivo = pizzo;
            p.AvanzaScatto();
            Assert.AreEqual(atteso, b.Abitanti[0].Rancore(Lui), Tolleranza);
            Assert.AreEqual(0, b.Abitanti[7].Rancore(Lui), "chi non si piega non ha rancore");

            var cause = p.Cause.Di(30).Where(v => v.Grandezza == Grandezza.Rancore).ToDictionary(v => v.Causa, v => v.Quantita);
            Assert.AreEqual((presidio ? 1 : 0) + (pizzo ? 1 : 0), cause.Count);
            if (presidio) Assert.AreEqual(2.5, cause[Causa.Presidio], Tolleranza);
            if (pizzo) Assert.AreEqual(2 * (1 - ricchezza / 200), cause[Causa.Pizzo], Tolleranza);
        }

        [Test]
        public void Rancore_SiAssestaSulFondoSenzaSuperarlo()
        {
            Partita p = Vuota(durata: 78);
            Isolato b = p.Quartiere.Isolati[3]; // ricchezza 50: fondo 25 + 15
            b.ImpostaUomini(Lui, 1);
            Temono(p, 3, Lui, PerIsolato);
            b.PassaA(Lui);
            b.PizzoAttivo = true;
            Seguono(p, 0, Io, 1);
            double prima = 0;
            for (int i = 0; i < 40; i++)
            {
                p.AvanzaScatto();
                double ora = b.Abitanti[0].Rancore(Lui);
                Assert.That(ora, Is.GreaterThan(prima).And.LessThan(40));
                prima = ora;
            }

            Assert.AreEqual(40, prima, 1);
        }

        [Test]
        public void Rancore_UnaTantumScendeVersoIlFondo()
        {
            Partita p = Vuota();
            Abitante libero = p.Quartiere.Abitanti[30];
            Abitante presidiato = p.Quartiere.Abitanti[40];
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 1);
            Temono(p, 4, Lui, 1);
            libero.Imposta(Grandezza.Rancore, Lui, 20);
            presidiato.Imposta(Grandezza.Rancore, Lui, 45);
            p.AvanzaScatto();
            Assert.AreEqual(18, libero.Rancore(Lui), Tolleranza);
            Assert.AreEqual(43, presidiato.Rancore(Lui), Tolleranza);
            Assert.AreEqual(Causa.RancoreCheSiSmorza, p.Cause.Di(30).Single().Causa);
            p.AvanzaScatto();
            Assert.AreEqual(16.2, libero.Rancore(Lui), Tolleranza);
        }

        // --- Isolati ---

        [Test]
        public void Isolato_SiPrendeAl60_RestaFinoAl40_SiPerdeSotto()
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[4];
            Seguono(p, 4, Io, 5);
            p.AvanzaScatto();
            Assert.IsNull(b.TenutoDa, "al 50% non si prende");

            Seguono(p, 4, Io, 6);
            p.AvanzaScatto();
            Assert.AreEqual(Io, b.TenutoDa);

            for (int i = 4; i < 6; i++) b.Abitanti[i].Imposta(Grandezza.Sostegno, Io, 0);
            p.AvanzaScatto();
            Assert.AreEqual(Io, b.TenutoDa, "al 40% resta");

            b.Abitanti[3].Imposta(Grandezza.Sostegno, Io, 0);
            p.AvanzaScatto();
            Assert.IsNull(b.TenutoDa, "al 30% si perde");
        }

        [Test]
        public void Isolato_ContanoInsiemeSeguaciEPiegati_NonIDivisi()
        {
            Partita p = Vuota();
            Seguono(p, 4, Io, 3);
            for (int i = 3; i < 6; i++) p.Quartiere.Isolati[4].Abitanti[i].Imposta(Grandezza.Paura, Io, 90);
            p.AvanzaScatto();
            Assert.AreEqual(Io, p.Quartiere.Isolati[4].TenutoDa);

            Partita divisa = Vuota();
            Seguono(divisa, 4, Io, 6);
            Temono(divisa, 4, Lui, 1);
            divisa.AvanzaScatto();
            Assert.IsNull(divisa.Quartiere.Isolati[4].TenutoDa);
        }

        [Test]
        public void Isolato_PassaAChiArrivaAl60_AncheSeLAltroEAl40()
        {
            foreach (IdFazione prima in new[] { Io, Lui })
            {
                IdFazione dopo = prima == Io ? Lui : Io;
                Partita p = Vuota();
                Isolato b = p.Quartiere.Isolati[4];
                b.PassaA(prima);
                Seguono(p, 4, prima, 4);
                for (int i = 4; i < 10; i++) b.Abitanti[i].Imposta(Grandezza.Sostegno, dopo, 100);
                p.AvanzaScatto();
                Assert.AreEqual(dopo, b.TenutoDa);
            }
        }

        // --- Rivolta ---

        private static Partita Rancorosa(int isolato, IdFazione fazione, int quanti, double rancore)
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[isolato];
            b.ImpostaUomini(fazione, 2);
            b.PassaA(fazione);
            Temono(p, isolato, fazione, 10, 90);
            for (int i = 0; i < quanti; i++) b.Abitanti[i].Imposta(Grandezza.Rancore, fazione, rancore);
            return p;
        }

        [Test]
        public void Rivolta_OltreLaSoglia_ToglieIsolatoUominiEPaura()
        {
            Partita p = Rancorosa(4, Lui, 6, 60);
            p.AvanzaScatto();
            Isolato b = p.Quartiere.Isolati[4];
            Assert.IsNull(b.TenutoDa);
            Assert.AreEqual(0, b.Uomini(Lui));
            Assert.IsTrue(b.Abitanti.All(a => a.Paura(Lui) == 0));
            Assert.AreEqual(56.5, b.Abitanti[0].Rancore(Lui), Tolleranza, "il rancore resta, a parte l'assestamento");
            Assert.IsTrue(p.Cause.Di(40).Any(v => v.Causa == Causa.Rivolta));
            Assert.IsTrue(p.Fazione(Lui).InScena, "non era il suo isolato di partenza");
        }

        [Test]
        public void Rivolta_NonScoppiaConMetaDegliAbitantiNeSullaSogliaEsatta()
        {
            Partita meta = Rancorosa(4, Lui, 5, 60);
            meta.AvanzaScatto();
            Assert.AreEqual(Lui, meta.Quartiere.Isolati[4].TenutoDa);

            Partita esatta = Rancorosa(4, Lui, 10, 50); // pari alla prudenza, e il rancore non si muove
            esatta = new Partita(esatta.Impostazioni, RegoleDiPrima(new ParametriSimulazione { QuotaRancoreASettimana = 0 }),
                esatta.Quartiere, esatta.Fazioni.ToArray());
            esatta.AvanzaScatto();
            Assert.AreEqual(Lui, esatta.Quartiere.Isolati[4].TenutoDa);
        }

        [Test]
        public void Rivolta_NonDoveIPiegatiNonSonoPiuDeiSeguaci()
        {
            Partita p = Rancorosa(4, Lui, 10, 90);
            Seguono(p, 4, Lui, 5);
            p.AvanzaScatto();
            Assert.AreEqual(Lui, p.Quartiere.Isolati[4].TenutoDa);
        }

        [Test]
        public void Rivolta_IsolatoChiusoPerQuattroSettimane()
        {
            Partita p = Rancorosa(4, Lui, 6, 60);
            p.AvanzaScatto();
            Isolato b = p.Quartiere.Isolati[4];
            foreach (Abitante a in b.Abitanti) a.Imposta(Grandezza.Sostegno, Lui, 100);
            for (int i = 0; i < 4; i++)
            {
                p.AvanzaScatto();
                Assert.IsNull(b.TenutoDa);
            }

            p.AvanzaScatto();
            Assert.AreEqual(Lui, b.TenutoDa);
        }

        [Test]
        public void Rivolta_NelMercato_IlRivaleEsceDiScena()
        {
            Partita p = Rancorosa(8, Lui, 6, 60);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 1);
            p.Quartiere.Isolati[5].PassaA(Lui);
            Seguono(p, 5, Lui, 10);
            p.AvanzaScatto();
            Assert.IsFalse(p.Fazione(Lui).InScena);
            Assert.AreEqual(0, p.UominiTotali(Lui));
            Assert.AreEqual(0, p.IsolatiTenuti(Lui));
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
        }

        // --- Risorse ---

        [Test]
        public void Stipendi_SenzaDenaroUnUomoSeNeVa()
        {
            Partita p = Vuota();
            p.Fazione(Lui).Denaro = 0;
            p.Quartiere.Isolati[3].ImpostaUomini(Lui, 1);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 3);
            p.AvanzaScatto(); // 10 crediti: ne paga 2 su 4
            Assert.AreEqual(0, p.Fazione(Lui).Denaro);
            Assert.AreEqual(1, p.Quartiere.Isolati[3].Uomini(Lui));
            Assert.AreEqual(2, p.Quartiere.Isolati[4].Uomini(Lui));
            Assert.AreEqual(0, p.UominiTotali(Io), "chi non ha uomini non ne riceve");
        }

        [Test]
        public void Stipendi_PrimaVannoViaINonAssegnati_EPassanoAChiHaPosto()
        {
            Partita p = Vuota();
            p.Fazione(Lui).Denaro = 0;
            p.Fazione(Lui).UominiNonAssegnati = 1;
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 2);
            p.Fazione(Io).UominiNonAssegnati = 1;
            p.AvanzaScatto();
            Assert.AreEqual(0, p.Fazione(Lui).UominiNonAssegnati);
            Assert.AreEqual(2, p.UominiTotali(Lui));
            Assert.AreEqual(2, p.UominiTotali(Io));
            Assert.AreEqual(105, p.Fazione(Io).Denaro);
        }

        [Test]
        public void Ricarica_TempoDenaroESospetto()
        {
            Partita p = Vuota();
            p.Fazione(Io).Tempo = 3;
            p.Fazione(Io).Sospetto = 30;
            p.AvanzaScatto();
            Assert.AreEqual(10, p.Fazione(Io).Tempo);
            Assert.AreEqual(28, p.Fazione(Io).Sospetto);
            Assert.AreEqual(110, p.Fazione(Io).Denaro);
        }

        [Test]
        public void Passaparola_UnPassoASettimana_EPalliniPerEccesso()
        {
            // Solo lo 0 sta con te: lo viene a sapere l'1, non ancora il 2.
            Partita p = Vuota(legami: new[] { (0, 1), (1, 2) });
            Seguono(p, 0, Io, 1);
            p.AvanzaScatto();
            Assert.IsTrue(p.Quartiere.Abitanti[1].Conosce(Io));
            Assert.IsFalse(p.Quartiere.Abitanti[2].Conosce(Io));
            Assert.AreEqual(1, p.PalliniNotorieta(Io));
            Assert.AreEqual(0, p.PalliniNotorieta(Lui));

            foreach (Abitante a in p.Quartiere.Abitanti.Take(23)) a.Incontra(Lui); // 23 su 90: oltre il 25%
            Assert.AreEqual(2, p.PalliniNotorieta(Lui));
            foreach (Abitante a in p.Quartiere.Abitanti) a.Incontra(Lui);
            Assert.AreEqual(4, p.PalliniNotorieta(Lui));
        }

        // --- Registro ---

        [Test]
        public void Registro_ValoreInizialePiuCauseUgualeValoreAttuale()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                for (int seme = 0; seme < 10; seme++)
                {
                    var p = new Partita(new ImpostazioniPartita(seme, rivale), RegoleDiPrima());
                    p.Quartiere.Isolati[7].ImpostaUomini(Io, 2); // anche un presidio del giocatore
                    double[][] iniziali = p.Quartiere.Abitanti.Select(Stato).ToArray();
                    Avanza(p, 52);

                    foreach (Abitante a in p.Quartiere.Abitanti)
                    {
                        double[] atteso = iniziali[a.Id];
                        foreach (Variazione v in p.Cause.Di(a.Id))
                        {
                            Assert.AreNotEqual(0, v.Quantita);
                            Assert.That(v.Settimana, Is.InRange(1, p.SettimanaInCorso)); // il rivale agisce all'inizio della settimana dopo (V48)
                            atteso[(int)v.Grandezza * 2 + (int)v.Fazione] += v.Quantita;
                        }

                        Assert.That(Stato(a), Is.EqualTo(atteso).Within(1e-6));
                    }
                }
            }
        }

        private static double[] Stato(Abitante a) => new[]
        {
            a.Sostegno(Io), a.Sostegno(Lui), a.Paura(Io), a.Paura(Lui), a.Rancore(Io), a.Rancore(Lui)
        };
    }
}
