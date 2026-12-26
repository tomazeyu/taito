using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Quartiere vivo, le due varianti del parco: A (la voce gira) e B (l'assemblea al parco).</summary>
    public class ParcoVariantiTests
    {
        private const double Tolleranza = 1e-9;

        private static ParametriSimulazione Con(bool voce = false, bool assemblea = false, bool parcoDelRivale = true, bool qualita = true) =>
            new ParametriSimulazione
            {
                QualitaEMerito = qualita, PizzoImpoverisce = true, ParcoPossibile = true, ParcoDelRivale = parcoDelRivale,
                VoceDelParco = voce, AssembleaAlParco = assemblea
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

        // --- Variante A ---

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

        // --- Variante B ---

        private static readonly Dictionary<int, int> Socievoli = new Dictionary<int, int>
        {
            { 10, 60 }, { 11, 55 }, { 12, 50 }, { 30, 60 }, { 31, 40 }, { 32, 50 }
        };

        /// <summary>Tieni l'isolato 4 con il parco pronto e 5 partecipanti; 6 da fuori verrebbero (isolati 1 e 3), piu' uno dal 5 tuo e uno in diagonale.</summary>
        private static Partita AlParco(ParametriSimulazione parametri, TipoRivale rivale = TipoRivale.BandaDelMercato)
        {
            Partita p = VuotaCon(parametri, rivale, tratti: id => (Socievoli.TryGetValue(id, out int s) ? s : 30, 50, 50));
            ConParco(p, 4, Io, 50);
            I(p, 5).PassaA(Io);
            foreach (int id in new[] { 40, 41, 42, 43, 44, 10, 11, 12, 30, 31, 32, 50, 0 })
            {
                A(p, id).Incontra(Io);
                A(p, id).Imposta(Grandezza.Sostegno, Io, 40);
            }

            return p;
        }

        [Test]
        public void AssembleaAlParco_FinoA4DaFuori_DaiPiuSocievoli_StessoSostegno()
        {
            Partita p = AlParco(Con(assemblea: true));
            Assert.That(p.PartecipantiDaFuori(I(p, 4), Io).Select(a => a.Id), Is.EqualTo(new[] { 10, 30, 11, 12 }));

            EsitoAzione esito = p.Esegui(Azione.Assemblea(Io, 4));
            Assert.That(esito.Coinvolti, Is.EqualTo(new[] { 40, 41, 42, 43, 44, 10, 30, 11, 12 }));
            double atteso = (4 + 9 / 3) * 0.8; // 9 partecipanti; testardaggine 50
            foreach (int id in esito.Coinvolti)
                Assert.AreEqual(atteso, esito.Variazioni.Single(v => v.IdAbitante == id && v.Causa == Causa.Assemblea).Quantita, Tolleranza);
            Assert.AreEqual(53, I(p, 4).Coesione, Tolleranza);
            Assert.AreEqual(50, I(p, 1).Coesione, Tolleranza, "la coesione sale solo nell'isolato del parco");
            Assert.AreEqual(8, p.Fazione(Io).Tempo, "il costo non cambia");
        }

        [Test]
        public void AssembleaAlParco_DaFuoriUnaVoltaASettimana()
        {
            Partita p = AlParco(Con(assemblea: true));
            p.Esegui(Azione.Assemblea(Io, 4));
            Assert.That(p.PartecipantiDaFuori(I(p, 4), Io), Is.Empty);
            EsitoAzione seconda = p.Esegui(Azione.Assemblea(Io, 4));
            Assert.That(seconda.Coinvolti, Is.EqualTo(new[] { 40, 41, 42, 43, 44 }), "come oggi");

            Seguono(p, 4, Io, 6); // cosi' l'isolato resta tuo
            p.AvanzaScatto();
            Assert.That(p.PartecipantiDaFuori(I(p, 4), Io), Is.Not.Empty, "la settimana dopo tornano");
        }

        [Test]
        public void AssembleaAlParco_SoloNelTuoIsolatoConIlParcoPronto()
        {
            Partita spenta = AlParco(Con());
            Assert.That(spenta.PartecipantiDaFuori(I(spenta, 4), Io), Is.Empty);

            Partita cantiere = AlParco(Con(assemblea: true));
            I(cantiere, 4).ParcoProntoDa = 5;
            Assert.That(cantiere.PartecipantiDaFuori(I(cantiere, 4), Io), Is.Empty);

            Partita persa = AlParco(Con(assemblea: true));
            I(persa, 4).PassaA(Lui);
            Assert.That(persa.PartecipantiDaFuori(I(persa, 4), Io), Is.Empty);
            Assert.That(persa.Esegui(Azione.Assemblea(Io, 4)).Coinvolti, Is.EqualTo(new[] { 40, 41, 42, 43, 44 }));
        }

        [Test]
        public void AssembleaAlParco_BastaChiVieneDaFuori()
        {
            Partita p = AlParco(Con(assemblea: true));
            foreach (int id in new[] { 40, 41, 42, 43, 44 }) A(p, id).Imposta(Grandezza.Sostegno, Io, 0);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.Assemblea(Io, 4)));
            Assert.That(p.Esegui(Azione.Assemblea(Io, 4)).Coinvolti, Is.EqualTo(new[] { 10, 30, 11, 12 }));
        }

        [Test]
        public void AssembleaAlParco_AnteprimaUgualeAllEsito_ENonConsumaLaSettimana()
        {
            Partita p = AlParco(Con(assemblea: true));
            Anteprima anteprima = p.Anteprima(Azione.Assemblea(Io, 4));
            Assert.That(p.PartecipantiDaFuori(I(p, 4), Io), Has.Count.EqualTo(4));
            EsitoAzione esito = p.Esegui(Azione.Assemblea(Io, 4));
            Assert.That(anteprima.Variazioni, Is.EqualTo(esito.Variazioni));
            Assert.That(anteprima.Coinvolti, Is.EqualTo(esito.Coinvolti));
            Assert.That(p.Anteprima(Azione.Assemblea(Io, 4)).Coinvolti, Is.EqualTo(new[] { 40, 41, 42, 43, 44 }), "la copia sa che sono gia' venuti");
        }

        [Test]
        public void AssembleaAlParco_IlRivaleAttivistaLaFa_SeVengonoAlmeno3()
        {
            Partita p = VuotaCon(Con(assemblea: true), TipoRivale.AttivistaRivale);
            ConParco(p, 8, Lui, 50);
            Seguono(p, 8, Lui, 7);
            p.Fazione(Lui).Denaro = 0; // niente altro parco
            foreach (int id in new[] { 50, 51, 70 })
            {
                A(p, id).Incontra(Lui);
                A(p, id).Imposta(Grandezza.Sostegno, Lui, 30);
            }

            new ComportamentoRivale().Agisci(p);
            Assemblea fatta = p.Assemblee.Single(a => a.Fazione == Lui && a.Isolato == 8);
            Assert.That(fatta.Partecipanti, Is.SupersetOf(new[] { 50, 51, 70 }));

            Partita due = VuotaCon(Con(assemblea: true), TipoRivale.AttivistaRivale);
            ConParco(due, 8, Lui, 50);
            Seguono(due, 8, Lui, 7);
            due.Fazione(Lui).Denaro = 0;
            foreach (int id in new[] { 50, 51 })
            {
                A(due, id).Incontra(Lui);
                A(due, id).Imposta(Grandezza.Sostegno, Lui, 30);
            }

            new ComportamentoRivale().Agisci(due);
            Assert.That(due.Assemblee.Where(a => a.Isolato == 8), Is.Empty, "ne verrebbero solo 2");

            Partita senza = VuotaCon(Con(assemblea: true, parcoDelRivale: false), TipoRivale.AttivistaRivale);
            ConParco(senza, 8, Lui, 50);
            Assert.That(senza.PartecipantiDaFuori(I(senza, 8), Lui), Is.Empty, "il parco del rivale e' spento");
        }
    }
}
