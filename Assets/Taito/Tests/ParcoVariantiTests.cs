using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartiere vivo, la voce del parco gira (variante A, scelta per il gioco).</summary>
    public class ParcoVariantiTests
    {
        private const double Tolleranza = 1e-9;

        private static ParametriSimulazione Con(bool voce = false, bool parcoDelRivale = true, bool qualita = true) =>
            new ParametriSimulazione
            {
                QualitaEMerito = qualita, PizzoImpoverisce = true, ParcoPossibile = true, ParcoDelRivale = parcoDelRivale,
                VoceDelParco = voce
            };

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        /// <summary>L'isolato passa alla fazione (qualita' alla presa 50) con il parco pronto; poi la ricchezza da' il merito.</summary>
        private static void ConParco(Partita p, int isolato, IdFazione fazione, double ricchezza)
        {
            I(p, isolato).PassaA(fazione);
            I(p, isolato).ParcoProntoDa = 1;
            I(p, isolato).Ricchezza = ricchezza;
            I(p, isolato).RicchezzaSenzaPizzo = ricchezza;
        }

        private static List<Variazione> DallaVoce(Partita p, int abitante, IdFazione fazione) =>
            p.Cause.Di(abitante).Where(v => v.Causa == Causa.VoceDelParco && v.Fazione == fazione).ToList();

        [Test]
        public void Voce_NeiConfinantiCheNonTieni_MeritoDiviso20()
        {
            Partita p = VuotaCon(Con(voce: true));
            ConParco(p, 4, Io, 80); // merito +10 a inizio scatto: +0,5
            I(p, 5).PassaA(Io);     // confina ma e' tuo: niente
            p.AvanzaScatto();

            foreach (int isolato in new[] { 1, 3, 7 })
                for (int k = 0; k < 10; k++)
                    Assert.AreEqual(0.5, DallaVoce(p, 10 * isolato + k, Io).Single().Quantita, Tolleranza, $"isolato {isolato}");
            Assert.That(DallaVoce(p, 50, Io), Is.Empty, "isolato tuo");
            Assert.That(DallaVoce(p, 40, Io), Is.Empty, "l'isolato del parco");
            Assert.That(DallaVoce(p, 0, Io), Is.Empty, "in diagonale");
        }

        [Test]
        public void Voce_AlMassimo1_ConPiuParchiContaIlMigliore_IlMeritoNegativoNo()
        {
            Partita p = VuotaCon(Con(voce: true));
            ConParco(p, 1, Io, 80);  // merito +10: 0,5
            ConParco(p, 3, Io, 100); // merito +16,7: 0,83
            ConParco(p, 8, Io, 20);  // merito -10: niente
            p.AvanzaScatto();

            Assert.AreEqual(50.0 / 3 / 20, DallaVoce(p, 0, Io).Single().Quantita, Tolleranza, "l'isolato 0 confina con 1 e 3: il migliore");
            Assert.That(DallaVoce(p, 70, Io), Is.Empty, "il 7 confina solo con l'8, merito negativo");
            Assert.That(DallaVoce(p, 50, Io), Is.Empty);

            Partita alto = VuotaCon(Con(voce: true));
            ConParco(alto, 4, Io, 100);
            I(alto, 4).AmbienteIniziale = 100;
            I(alto, 4).Ambiente = 100; // merito (100 + 100 + 50) / 3 - 50 = 33: si fermerebbe a 1,67
            alto.AvanzaScatto();
            Assert.AreEqual(1, DallaVoce(alto, 10, Io).Single().Quantita, Tolleranza);
        }

        [Test]
        public void Voce_SoloSeTieniLIsolatoDelParcoAInizioScatto_ConLIdeeInConcorrenza()
        {
            Partita p = VuotaCon(Con(voce: true), TipoRivale.AttivistaRivale, tratti: id => (50, 100, 50));
            ConParco(p, 4, Lui, 80); // il parco l'ha fatto chiunque: conta chi tiene l'isolato
            I(p, 4).ParcoDi = Io;
            A(p, 10).Imposta(Grandezza.Sostegno, Io, 30);
            p.AvanzaScatto();

            Assert.AreEqual(0.5, DallaVoce(p, 10, Lui).Single().Quantita, Tolleranza, "piena anche con testardaggine 100");
            Assert.That(DallaVoce(p, 10, Io), Is.Empty);
            Variazione concorrenza = p.Cause.Di(10).Single(v => v.Causa == Causa.IdeeInConcorrenza && v.Fazione == Io);
            Assert.AreEqual(-0.5 * p.Parametri.QuotaIdeeInConcorrenza, concorrenza.Quantita, Tolleranza);

            // Isolato perso: niente voce dallo scatto dopo.
            I(p, 4).PassaA(null);
            int prima = DallaVoce(p, 10, Lui).Count;
            p.AvanzaScatto();
            Assert.AreEqual(prima, DallaVoce(p, 10, Lui).Count);
        }

        [Test]
        public void Voce_SpentaOCantiereOSenzaQualita_Niente()
        {
            foreach (ParametriSimulazione par in new[] { Con(), Con(voce: true, qualita: false) })
            {
                Partita p = VuotaCon(par);
                ConParco(p, 4, Io, 80);
                p.AvanzaScatto();
                Assert.That(DallaVoce(p, 10, Io), Is.Empty);
            }

            Partita cantiere = VuotaCon(Con(voce: true));
            ConParco(cantiere, 4, Io, 80);
            I(cantiere, 4).ParcoProntoDa = 3;
            cantiere.AvanzaScatto();
            Assert.That(DallaVoce(cantiere, 10, Io), Is.Empty);
        }
        // --- Previsione della voce, voci arrivate, merito stimato (T34) ---

        private static VoceVerso Verso(PrevisioneVoce pv, int isolato) => pv.Vicini.Single(v => v.Isolato == isolato);

        [Test]
        public void Previsione_UgualeAllaVoceArrivata_ConIlSostegnoArrivatoDavvero()
        {
            Partita p = VuotaCon(Con(voce: true));
            ConParco(p, 4, Io, 80); // merito +10: 0,5 a persona
            I(p, 5).PassaA(Io);
            Seguono(p, 4, Io, 6); // cosi' gli isolati restano tuoi
            Seguono(p, 5, Io, 6);

            PrevisioneVoce pv = p.DoveArrivaLaVoce(4);
            Assert.AreEqual(MotivoVoce.Arriva, pv.Motivo);
            Assert.AreEqual(Io, pv.Chi);
            Assert.That(pv.Vicini.Select(v => v.Isolato), Is.EqualTo(new[] { 1, 3, 5, 7 }));
            Assert.AreEqual(MotivoVoce.VicinoGiaSuo, Verso(pv, 5).Motivo);
            foreach (int b in new[] { 1, 3, 7 })
            {
                Assert.AreEqual(MotivoVoce.Arriva, Verso(pv, b).Motivo);
                Assert.AreEqual(0.5, Verso(pv, b).SostegnoPrevisto, Tolleranza);
                Assert.AreEqual(4, Verso(pv, b).Parco);
            }

            p.AvanzaScatto();
            Assert.That(p.VociDelParco.Select(v => v.Isolato), Is.EqualTo(new[] { 1, 3, 7 }));
            foreach (VoceArrivata v in p.VociDelParco)
            {
                Assert.AreEqual(4, v.Parco);
                Assert.AreEqual(Io, v.Chi);
                Assert.AreEqual(Verso(pv, v.Isolato).SostegnoPrevisto, v.SostegnoPrevisto, Tolleranza);
                double vere = Enumerable.Range(10 * v.Isolato, 10).Sum(a => DallaVoce(p, a, Io).Sum(x => x.Quantita));
                Assert.AreEqual(vere, v.SostegnoArrivato, Tolleranza);
            }


            Assert.That(p.VociDelParco.Select(v => v.Settimana), Is.All.EqualTo(1), "la settimana delle sue variazioni");
            p.AvanzaScatto();
            Assert.That(p.VociDelParco.Count(v => v.Settimana == 2), Is.EqualTo(3), "si tengono tutte, settimana per settimana");
            I(p, 4).PassaA(null);
            p.AvanzaScatto();
            Assert.That(p.VociDelParco.Where(v => v.Settimana == 3), Is.Empty, "isolato perso");
        }

        [Test]
        public void Previsione_ConPiuParchiContaIlMigliore_APariMeritoLIdPiuBasso()
        {
            Partita pari = VuotaCon(Con(voce: true));
            ConParco(pari, 1, Io, 80);
            ConParco(pari, 3, Io, 80);
            Assert.AreEqual(MotivoVoce.Arriva, Verso(pari.DoveArrivaLaVoce(1), 0).Motivo);
            VoceVerso daTre = Verso(pari.DoveArrivaLaVoce(3), 0);
            Assert.AreEqual(MotivoVoce.ArrivaDaUnAltroParco, daTre.Motivo);
            Assert.AreEqual(1, daTre.Parco);
            Assert.AreEqual(0, daTre.SostegnoPrevisto);
            pari.AvanzaScatto();
            Assert.AreEqual(1, pari.VociDelParco.Single(v => v.Isolato == 0).Parco);
            Assert.AreEqual(1, pari.VociDelParco.Single(v => v.Isolato == 4).Parco);

            Partita meglio = VuotaCon(Con(voce: true));
            ConParco(meglio, 1, Io, 80);
            ConParco(meglio, 3, Io, 100);
            Assert.AreEqual(3, Verso(meglio.DoveArrivaLaVoce(1), 0).Parco);
            Assert.AreEqual(MotivoVoce.Arriva, Verso(meglio.DoveArrivaLaVoce(1), 2).Motivo, "nel 2 arriva solo l'1");
            meglio.AvanzaScatto();
            Assert.AreEqual(3, meglio.VociDelParco.Single(v => v.Isolato == 0).Parco);
        }

        [Test]
        public void Previsione_IMotivi()
        {
            MotivoVoce Motivo(ParametriSimulazione par, System.Action<Partita> prepara)
            {
                Partita p = VuotaCon(par);
                prepara(p);
                PrevisioneVoce pv = p.DoveArrivaLaVoce(4);
                Assert.That(pv.Vicini.Select(v => v.Motivo), Is.All.EqualTo(pv.Motivo));
                return pv.Motivo;
            }

            Assert.AreEqual(MotivoVoce.RegolaSpenta, Motivo(Con(), p => ConParco(p, 4, Io, 80)));
            Assert.AreEqual(MotivoVoce.MeritoNonPositivo, Motivo(Con(voce: true), p => ConParco(p, 4, Io, 50)));
            Assert.AreEqual(MotivoVoce.ParcoNonPronto, Motivo(Con(voce: true), p =>
            {
                ConParco(p, 4, Io, 80);
                I(p, 4).ParcoProntoDa = 3;
            }));
            Assert.AreEqual(MotivoVoce.IsolatoDiNessuno, Motivo(Con(voce: true), p => I(p, 4).ParcoProntoDa = 1));
            Assert.That(VuotaCon(Con(voce: true)).DoveArrivaLaVoce(4).Merito, Is.Null, "di nessuno: niente merito");
        }

        [Test]
        public void MeritoStimatoConIlParco_APariDelResto()
        {
            Partita p = VuotaCon(Con(voce: true));
            Assert.That(p.MeritoStimatoConIlParco(4), Is.Null, "di nessuno");
            I(p, 4).PassaA(Io); // qualita' alla presa 50
            I(p, 4).Ricchezza = 80;
            Assert.AreEqual(10, I(p, 4).Merito.Value, Tolleranza);
            Assert.AreEqual((80 + 75 + 50) / 3.0 - 50, p.MeritoStimatoConIlParco(4).Value, Tolleranza);

            ConParco(p, 1, Lui, 50); // un parco pronto accanto: anche +10
            Seguono(p, 4, Io, 6);   // cosi' l'isolato resta tuo
            p.AvanzaScatto();
            double atteso = (I(p, 4).Ricchezza + 50 + 25 + 10 + I(p, 4).Salute) / 3.0 - 50;
            Assert.AreEqual(atteso, p.MeritoStimatoConIlParco(4).Value, Tolleranza);

            Assert.That(VuotaCon(Con(voce: true, qualita: false)).MeritoStimatoConIlParco(4), Is.Null, "regola spenta");
        }
    }
}
