using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    public class AzioniTests
    {
        private const double Tolleranza = 1e-9;

        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static void Fatta(EsitoAzione esito) => Assert.IsTrue(esito.Fatta, esito.Motivo.ToString());

        /// <summary>Un'azione rifiutata non cambia niente, e PuoFare dice lo stesso motivo.</summary>
        private static void Rifiutata(Partita p, Azione azione, MotivoRifiuto motivo)
        {
            Assert.AreEqual(motivo, p.PuoFare(azione), "PuoFare");
            string prima = Impronta(p);
            EsitoAzione esito = p.Esegui(azione);
            Assert.AreEqual(motivo, esito.Motivo);
            Assert.IsFalse(esito.Fatta);
            Assert.IsEmpty(esito.Variazioni);
            Assert.AreEqual(prima, Impronta(p), "una azione rifiutata non cambia lo stato");
        }

        // --- In generale ---

        /// <summary>CostoDi dice i costi delle tabelle §3.2 e §3.3, gli stessi che Esegui scala.</summary>
        [TestCase(TipoAzione.Parlare, 1, 0)]
        [TestCase(TipoAzione.Assemblea, 2, 0)]
        [TestCase(TipoAzione.Aiutare, 1, 20)]
        [TestCase(TipoAzione.ChiedereAUnMilitante, 1, 0)]
        [TestCase(TipoAzione.OrganizzareLaDifesa, 4, 0)]
        [TestCase(TipoAzione.Denunciare, 1, 0)]
        [TestCase(TipoAzione.Reclutare, 1, 30)]
        [TestCase(TipoAzione.Presidiare, 0, 0)]
        [TestCase(TipoAzione.Intimidire, 1, 0)]
        [TestCase(TipoAzione.ChiedereIlPizzo, 1, 0)]
        [TestCase(TipoAzione.PunizioneEsemplare, 2, 0)]
        [TestCase(TipoAzione.ComprareIlSilenzio, 0, 40)]
        [TestCase(TipoAzione.FareUnFavore, 1, 20)]
        public void CostoDi_ComeNelleTabelle(TipoAzione tipo, int tempo, int denaro)
        {
            Assert.AreEqual((tempo, denaro), Vuota().CostoDi(tipo));
        }

        [Test]
        public void CostoDi_EQuelloCheEseguiScala()
        {
            Partita p = Vuota();
            p.Fazione(Io).Denaro = 100;
            (int tempo, int denaro) = p.CostoDi(TipoAzione.Reclutare);
            int tempoPrima = p.Fazione(Io).Tempo, denaroPrima = p.Fazione(Io).Denaro;

            Fatta(p.Esegui(Azione.Reclutare(Io)));

            Assert.AreEqual(tempoPrima - tempo, p.Fazione(Io).Tempo);
            Assert.AreEqual(denaroPrima - denaro, p.Fazione(Io).Denaro);
        }


        [Test]
        public void RifiutiGenerali()
        {
            Partita p = Vuota();
            p.Fazione(Io).Tempo = 0;
            Rifiutata(p, Azione.Parlare(Io, 5), MotivoRifiuto.TempoInsufficiente);
            Rifiutata(p, Azione.Parlare(Io, 999), MotivoRifiuto.BersaglioNonValido);
            Rifiutata(p, Azione.Parlare((IdFazione)7, 5), MotivoRifiuto.BersaglioNonValido);

            p.Fazione(Lui).InScena = false;
            Rifiutata(p, Azione.Parlare(Lui, 5), MotivoRifiuto.FuoriScena);

            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            Rifiutata(p, Azione.ComprareIlSilenzio(Io), MotivoRifiuto.EventoInAttesa);
        }

        [Test]
        public void LeVariazioniDellEsitoSonoQuelleDelRegistro()
        {
            Partita p = Vuota(legami: new[] { (50, 51), (50, 52) });
            EsitoAzione esito = p.Esegui(Azione.Aiutare(Io, 50));
            CollectionAssert.AreEqual(new[] { 50, 51, 52 }, esito.Variazioni.Select(v => v.IdAbitante));
            Assert.IsTrue(esito.Variazioni.All(v => p.Cause.Di(v.IdAbitante).Contains(v)));
            Assert.IsTrue(esito.Variazioni.All(v => v.Settimana == 1));
        }

        // --- A1 ---

        [Test]
        public void Parlare()
        {
            Partita p = Vuota();
            Fatta(p.Esegui(Azione.Parlare(Io, 5)));
            Assert.AreEqual(9.6, A(p, 5).Sostegno(Io), Tolleranza); // 12 x (1 - 0,4 x 50/100), V23
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Assert.IsTrue(A(p, 5).Conosce(Io));
            Assert.AreEqual(Causa.Parlare, p.Cause.Di(5).Single().Causa);
        }

        [Test]
        public void Parlare_UnaVoltaASettimanaConLaStessaPersona()
        {
            Partita p = Vuota();
            Fatta(p.Esegui(Azione.Parlare(Io, 5)));
            Rifiutata(p, Azione.Parlare(Io, 5), MotivoRifiuto.GiaParlatoQuestaSettimana);
            Fatta(p.Esegui(Azione.Parlare(Lui, 5)));
            Fatta(p.Esegui(Azione.Parlare(Io, 6)));
            p.AvanzaScatto();
            Fatta(p.Esegui(Azione.Parlare(Io, 5)));
        }

        [Test]
        public void Parlare_TestardaggineESchierati()
        {
            Partita p = Vuota(tratti: id => (50, id == 5 ? 80 : 50, 50));
            Fatta(p.Esegui(Azione.Parlare(Io, 5)));
            Assert.AreEqual(12 * (1 - 0.4 * 0.8), A(p, 5).Sostegno(Io), Tolleranza);

            A(p, 6).Imposta(Grandezza.Paura, Lui, 60);
            Fatta(p.Esegui(Azione.Parlare(Io, 6)));
            Assert.AreEqual(12 * 0.8 / 3, A(p, 6).Sostegno(Io), Tolleranza); // un terzo
        }

        [Test]
        public void IdeeInConcorrenza_AncheNelleAzioni()
        {
            Partita p = Vuota(TipoRivale.AttivistaRivale);
            A(p, 5).Imposta(Grandezza.Sostegno, Lui, 10);
            p.Esegui(Azione.Parlare(Io, 5));
            Assert.AreEqual(10 - 9.6 / 2, A(p, 5).Sostegno(Lui), Tolleranza);
            Assert.AreEqual(Causa.IdeeInConcorrenza, p.Cause.Di(5).Last().Causa);
        }

        // --- A2 ---

        [Test]
        public void Assemblea()
        {
            Partita p = Vuota(tratti: id => (id == 43 ? 70 : 50, 50, 50));
            for (int id = 40; id <= 44; id++) A(p, id).Incontra(Io);
            for (int id = 40; id <= 42; id++) A(p, id).Imposta(Grandezza.Sostegno, Io, 30);
            A(p, 44).Imposta(Grandezza.Sostegno, Io, 20); // conosce, ma tiepido e poco socievole
            A(p, 45).Imposta(Grandezza.Sostegno, Io, 40); // non ti conosce

            EsitoAzione esito = p.Esegui(Azione.Assemblea(Io, 4));
            Fatta(esito);
            CollectionAssert.AreEqual(new[] { 40, 41, 42, 43 }, esito.Coinvolti);
            Assert.AreEqual(34, A(p, 40).Sostegno(Io), Tolleranza); // (4 + 4/3 intero) x 0,8
            Assert.AreEqual(4, A(p, 43).Sostegno(Io), Tolleranza);
            Assert.AreEqual(20, A(p, 44).Sostegno(Io));
            Assert.AreEqual(53, p.Quartiere.Isolati[4].Coesione);
            Assert.AreEqual(8, p.Fazione(Io).Tempo);
            Assert.AreEqual(new Assemblea(Io, 4, 1, esito.Coinvolti), p.Assemblee.Single() with { Partecipanti = esito.Coinvolti });
        }

        [Test]
        public void Assemblea_FinoADieci()
        {
            Partita p = Vuota(tratti: _ => (90, 0, 50));
            foreach (Abitante a in p.Quartiere.Isolati[4].Abitanti) a.Incontra(Io);
            p.Esegui(Azione.Assemblea(Io, 4));
            Assert.AreEqual(7, A(p, 40).Sostegno(Io), Tolleranza); // 4 + 10/3

            var molti = new Partita(p.Impostazioni, RegoleDiPrima(new ParametriSimulazione { PartecipantiPerPunto = 1 }),
                p.Quartiere, p.Fazioni.ToArray());
            molti.Fazione(Io).Tempo = 10;
            molti.Esegui(Azione.Assemblea(Io, 4));
            Assert.AreEqual(17, A(p, 40).Sostegno(Io), Tolleranza); // +10 al massimo
        }

        [Test]
        public void Assemblea_SenzaPartecipantiRifiutata() =>
            Rifiutata(Vuota(), Azione.Assemblea(Io, 4), MotivoRifiuto.NessunPartecipante);

        // --- A3 ---

        [Test]
        public void Aiutare()
        {
            Partita p = Vuota(tratti: _ => (50, 90, 50), legami: new[] { (50, 51), (50, 52) });
            Fatta(p.Esegui(Azione.Aiutare(Io, 50)));
            Assert.AreEqual(15, A(p, 50).Sostegno(Io), Tolleranza, "la testardaggine non conta");
            Assert.AreEqual(3, A(p, 51).Sostegno(Io), Tolleranza);
            Assert.AreEqual(50, p.Cause.Di(52).Single().IdOrigine);
            Assert.AreEqual(80, p.Fazione(Io).Denaro);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);

            p.Fazione(Io).Denaro = 19;
            Rifiutata(p, Azione.Aiutare(Io, 50), MotivoRifiuto.DenaroInsufficiente);
            p.Fazione(Io).Tempo = 0;
            Rifiutata(p, Azione.Aiutare(Io, 50), MotivoRifiuto.TempoInsufficiente);
        }

        // --- A4 ---

        [Test]
        public void Militante()
        {
            Partita p = Vuota(legami: new[] { (0, 1), (0, 2), (0, 3), (0, 4), (0, 5), (4, 6) });
            A(p, 0).Imposta(Grandezza.Sostegno, Io, 90);
            A(p, 4).Imposta(Grandezza.Sostegno, Io, 100);
            A(p, 1).Imposta(Grandezza.Sostegno, Io, 40);
            A(p, 2).Imposta(Grandezza.Sostegno, Io, 20);
            A(p, 2).Imposta(Grandezza.Paura, Lui, 60); // si piega alla banda: riferisce
            A(p, 3).Imposta(Grandezza.Sostegno, Io, 10);

            EsitoAzione esito = p.Esegui(Azione.ChiedereAUnMilitante(Io, 0));
            Fatta(esito);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, esito.Coinvolti);
            Assert.AreEqual(44.8, A(p, 1).Sostegno(Io), Tolleranza); // 6 x 0,8
            Assert.AreEqual(0, A(p, 5).Sostegno(Io));
            Assert.AreEqual(10, A(p, 0).Paura(Lui), Tolleranza);
            Assert.AreEqual(2, p.Cause.Di(0).Single().IdOrigine);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);

            Rifiutata(p, Azione.ChiedereAUnMilitante(Io, 1), MotivoRifiuto.NonEUnMilitante);
            A(p, 6).Imposta(Grandezza.Sostegno, Io, 100);
            A(p, 0).Imposta(Grandezza.Sostegno, Io, 100);
            Rifiutata(p, Azione.ChiedereAUnMilitante(Io, 4), MotivoRifiuto.NessunoACuiParlare);
        }

        // --- A5 ---

        private static Partita ConMilitanti(int uominiDellaBanda)
        {
            Partita p = Vuota();
            Seguono(p, 4, Io, 3);
            A(p, 43).Imposta(Grandezza.Sostegno, Io, 70);
            Temono(p, 4, Lui, 4, 30);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, uominiDellaBanda);
            return p;
        }

        [Test]
        public void Difesa()
        {
            Partita p = ConMilitanti(2);
            Fatta(p.Esegui(Azione.OrganizzareLaDifesa(Io, 4)));
            for (int id = 40; id <= 43; id++) Assert.AreEqual(15, A(p, id).Paura(Lui), Tolleranza);
            Assert.AreEqual(55, p.Quartiere.Isolati[4].Coesione);
            Assert.AreEqual(6, p.Fazione(Io).Tempo);

            Rifiutata(p, Azione.Intimidire(Lui, 45), MotivoRifiuto.IsolatoDifeso);
            Rifiutata(p, Azione.PunizioneEsemplare(Lui, 45), MotivoRifiuto.IsolatoDifeso);
            Avanza(p, 2);
            Assert.AreEqual(MotivoRifiuto.IsolatoDifeso, p.PuoFare(Azione.Intimidire(Lui, 45)));
            Avanza(p, 1);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.Intimidire(Lui, 45)));
        }

        [Test]
        public void Difesa_RespintaSeLaBandaHaPiuUominiDeiMilitanti()
        {
            Partita p = ConMilitanti(4);
            Fatta(p.Esegui(Azione.OrganizzareLaDifesa(Io, 4)));
            Assert.AreEqual(90, A(p, 40).Sostegno(Io), Tolleranza);
            Assert.AreEqual(25, A(p, 40).Paura(Lui), Tolleranza);
            Assert.AreEqual(15, A(p, 43).Paura(Lui), Tolleranza, "non e' un militante");
            Assert.AreEqual(55, p.Quartiere.Isolati[4].Coesione);
            Assert.IsFalse(p.Quartiere.Isolati[4].DifesoDa(Io, 1));
            Assert.IsTrue(p.Cause.Di(40).Any(v => v.Causa == Causa.Scontro));
        }

        /// <summary>T21: la paura del rivale cala anche ai divisi con sostegno almeno SogliaSegue, non a chi ne ha meno.</summary>
        [Test]
        public void Difesa_AbbassaLaPauraAncheAiDivisi()
        {
            Partita p = Vuota();
            A(p, 40).Imposta(Grandezza.Sostegno, Io, 70);
            A(p, 40).Imposta(Grandezza.Paura, Lui, 55);
            A(p, 41).Imposta(Grandezza.Sostegno, Io, 50);
            A(p, 41).Imposta(Grandezza.Paura, Lui, 55);
            A(p, 42).Imposta(Grandezza.Sostegno, Io, 100);
            A(p, 42).Imposta(Grandezza.Paura, Lui, 20);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 40)).Tipo);

            Fatta(p.Esegui(Azione.OrganizzareLaDifesa(Io, 4)));
            Assert.AreEqual(40, A(p, 40).Paura(Lui), Tolleranza, "il diviso con sostegno 70");
            Assert.IsTrue(p.PosizioneDi(A(p, 40)).Segue(Io), "sbloccato: ora ti segue");
            Assert.AreEqual(55, A(p, 41).Paura(Lui), Tolleranza, "sostegno 50, sotto la soglia: niente");
            Assert.AreEqual(5, A(p, 42).Paura(Lui), Tolleranza, "chi ti segue, come prima");
            Assert.AreEqual(55, p.Quartiere.Isolati[4].Coesione);
        }

        /// <summary>T21: i militanti si contano prima del calo: un diviso sbloccato da questa Difesa non conta nello scontro.</summary>
        [Test]
        public void Difesa_DivisoSbloccato_NonContaNelloScontro()
        {
            Partita p = Vuota();
            A(p, 40).Imposta(Grandezza.Sostegno, Io, 90);
            A(p, 40).Imposta(Grandezza.Paura, Lui, 55);
            p.Quartiere.Isolati[4].ImpostaUomini(Lui, 1);
            Assert.IsFalse(p.EMilitante(A(p, 40), Io), "diviso: non e' un militante");

            Fatta(p.Esegui(Azione.OrganizzareLaDifesa(Io, 4)));
            Assert.IsTrue(p.EMilitante(A(p, 40), Io), "dopo il calo lo sarebbe");
            Assert.IsFalse(p.Quartiere.Isolati[4].DifesoDa(Io, 1), "respinta: 1 uomo della banda, 0 militanti prima del calo");
            Assert.AreEqual(90, A(p, 40).Sostegno(Io), Tolleranza, "nessuna penalita' dello scontro");
            Assert.AreEqual(40, A(p, 40).Paura(Lui), Tolleranza, "il calo vale lo stesso (V31)");
            Assert.IsFalse(p.Cause.Di(40).Any(v => v.Causa == Causa.Scontro));
        }

        /// <summary>T21, la stessa regola per il rivale: la sua Difesa abbassa la paura di te ai divisi che lo sostengono.</summary>
        [Test]
        public void Difesa_DelRivale_AbbassaLaPauraAiSuoiDivisi()
        {
            Partita p = Vuota(TipoRivale.AttivistaRivale);
            A(p, 80).Imposta(Grandezza.Sostegno, Lui, 70);
            A(p, 80).Imposta(Grandezza.Paura, Io, 55);
            A(p, 81).Imposta(Grandezza.Sostegno, Lui, 50);
            A(p, 81).Imposta(Grandezza.Paura, Io, 55);
            Assert.AreEqual(TipoPosizione.Diviso, p.PosizioneDi(A(p, 80)).Tipo);

            Fatta(p.Esegui(Azione.OrganizzareLaDifesa(Lui, 8)));
            Assert.AreEqual(40, A(p, 80).Paura(Io), Tolleranza);
            Assert.IsTrue(p.PosizioneDi(A(p, 80)).Segue(Lui));
            Assert.AreEqual(55, A(p, 81).Paura(Io), Tolleranza);
        }

        // --- A6 ---

        [Test]
        public void Denuncia()
        {
            Partita p = Vuota();
            Seguono(p, 0, Io, 3);
            Fatta(p.Esegui(Azione.Denunciare(Io, 0)));
            Assert.AreEqual(20, p.Fazione(Lui).Sospetto);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Rifiutata(p, Azione.Denunciare(Io, 1), MotivoRifiuto.GiaDenunciatoDiRecente);

            Avanza(p, 3); // settimana 4: ancora troppo presto (V61)
            Rifiutata(p, Azione.Denunciare(Io, 1), MotivoRifiuto.GiaDenunciatoDiRecente);

            p.AvanzaScatto(); // settimana 5
            A(p, 2).Imposta(Grandezza.Paura, Lui, 50);
            Rifiutata(p, Azione.Denunciare(Io, 2), MotivoRifiuto.TestimoneNonValido);
            Rifiutata(p, Azione.Denunciare(Io, 5), MotivoRifiuto.TestimoneNonValido);
            Fatta(p.Esegui(Azione.Denunciare(Io, 1)));

            Avanza(p, 4);
            p.Fazione(Lui).InScena = false;
            Rifiutata(p, Azione.Denunciare(Io, 0), MotivoRifiuto.TestimoneNonValido);
        }

        [Test]
        public void Denuncia_ScopertaUnaVoltaSuDue()
        {
            int scoperte = 0;
            for (int seme = 0; seme < 200; seme++)
            {
                Partita p = Vuota(seme: seme);
                Seguono(p, 0, Io, 1);
                EsitoAzione esito = p.Esegui(Azione.Denunciare(Io, 0));
                Assert.AreEqual(esito.Scoperta, p.Fazione(Lui).TestimoniScoperti.Contains(0));
                if (esito.Scoperta) scoperte++;
            }

            Assert.That(scoperte, Is.InRange(80, 120));
        }

        // --- B1, B2 ---

        [Test]
        public void Reclutare()
        {
            Partita p = Vuota();
            Fatta(p.Esegui(Azione.Reclutare(Io)));
            Assert.AreEqual(1, p.Fazione(Io).UominiNonAssegnati);
            Assert.AreEqual(70, p.Fazione(Io).Denaro);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            p.Fazione(Io).Denaro = 29;
            Rifiutata(p, Azione.Reclutare(Io), MotivoRifiuto.DenaroInsufficiente);
        }

        [Test]
        public void Presidiare()
        {
            Partita p = Vuota();
            p.Fazione(Io).UominiNonAssegnati = 3;
            Fatta(p.Esegui(Azione.Presidiare(Io, Azione.NonAssegnati, 4, 2)));
            Fatta(p.Esegui(Azione.Presidiare(Io, 4, 5, 1)));
            Fatta(p.Esegui(Azione.Presidiare(Io, 5, Azione.NonAssegnati, 1)));
            Assert.AreEqual(1, p.Quartiere.Isolati[4].Uomini(Io));
            Assert.AreEqual(0, p.Quartiere.Isolati[5].Uomini(Io));
            Assert.AreEqual(2, p.Fazione(Io).UominiNonAssegnati);
            Assert.AreEqual(10, p.Fazione(Io).Tempo, "non costa tempo");

            Rifiutata(p, Azione.Presidiare(Io, 4, 5, 2), MotivoRifiuto.UominiInsufficienti);
            Rifiutata(p, Azione.Presidiare(Io, 4, 4, 1), MotivoRifiuto.BersaglioNonValido);
            Rifiutata(p, Azione.Presidiare(Io, 4, 5, 0), MotivoRifiuto.BersaglioNonValido);
            Rifiutata(p, Azione.Presidiare(Io, 4, 9, 1), MotivoRifiuto.BersaglioNonValido);

            p.Quartiere.Isolati[6].ChiudiA(Io, 1);
            Rifiutata(p, Azione.Presidiare(Io, Azione.NonAssegnati, 6, 1), MotivoRifiuto.IsolatoChiusoDopoRivolta);

            p.Fazione(Io).PresidiSospesiFinoA = 1;
            Rifiutata(p, Azione.Presidiare(Io, Azione.NonAssegnati, 5, 1), MotivoRifiuto.PresidiSospesi);
            Fatta(p.Esegui(Azione.Presidiare(Io, 4, Azione.NonAssegnati, 1)));
        }

        // --- B3 ---

        [Test]
        public void Intimidire()
        {
            Partita p = Vuota(legami: new[] { (40, 41), (40, 42) });
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 1);
            A(p, 40).Imposta(Grandezza.Sostegno, Io, 80);
            Fatta(p.Esegui(Azione.Intimidire(Io, 40)));

            Assert.AreEqual(25, A(p, 40).Paura(Io));
            Assert.AreEqual(10, A(p, 40).Rancore(Io));
            Assert.AreEqual(64, A(p, 40).Sostegno(Io), Tolleranza, "ti seguiva: perde il 20%");
            Assert.AreEqual(Causa.CostoDelControllo, p.Cause.Di(40).Last().Causa);
            Assert.AreEqual(5, A(p, 41).Paura(Io));
            Assert.AreEqual(3, A(p, 42).Rancore(Io));
            Assert.AreEqual(40, p.Cause.Di(42).First().IdOrigine);
            Assert.AreEqual(3, p.Fazione(Io).Sospetto, Tolleranza);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Assert.IsTrue(A(p, 40).Conosce(Io));

            Fatta(p.Esegui(Azione.Intimidire(Io, 43)));
            Assert.AreEqual(0, A(p, 43).Sostegno(Io), "non ti seguiva: niente da perdere");
            Rifiutata(p, Azione.Intimidire(Io, 50), MotivoRifiuto.NessunUomoNellIsolato);
        }

        [Test]
        public void Intimidire_LaNotorietaRaddoppiaIlSospetto()
        {
            Partita p = Vuota();
            foreach (Abitante a in p.Quartiere.Abitanti) a.Incontra(Io);
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 1);
            p.Esegui(Azione.Intimidire(Io, 40));
            Assert.AreEqual(6, p.Fazione(Io).Sospetto, Tolleranza);
        }

        [Test]
        public void Arresto_SubitoDopoLAzione()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 98;
            p.Quartiere.Isolati[4].ImpostaUomini(Io, 1);
            Fatta(p.Esegui(Azione.Intimidire(Io, 40)));
            Assert.AreEqual(EsitoPartita.Arrestato, p.Esito);
            Rifiutata(p, Azione.Parlare(Io, 5), MotivoRifiuto.PartitaFinita);
        }

        // --- B4, B5, B6, B7 ---

        [Test]
        public void Pizzo()
        {
            Partita p = Vuota();
            p.Quartiere.Isolati[4].PassaA(Io);
            Rifiutata(p, Azione.ChiedereIlPizzo(Io, 5), MotivoRifiuto.IsolatoNonTuo);
            Fatta(p.Esegui(Azione.ChiedereIlPizzo(Io, 4)));
            Assert.IsTrue(p.Quartiere.Isolati[4].PizzoAttivo);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Rifiutata(p, Azione.ChiedereIlPizzo(Io, 4), MotivoRifiuto.PizzoGiaAttivo);
        }

        [Test]
        public void Punizione()
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[4];
            b.ImpostaUomini(Io, 1);
            Rifiutata(p, Azione.PunizioneEsemplare(Io, 40), MotivoRifiuto.UominiInsufficienti);
            Rifiutata(p, Azione.PunizioneEsemplare(Io, 50), MotivoRifiuto.NessunUomoNellIsolato);

            b.ImpostaUomini(Io, 2);
            Fatta(p.Esegui(Azione.PunizioneEsemplare(Io, 40)));
            Assert.AreEqual(40, A(p, 40).Paura(Io));
            Assert.AreEqual(15, A(p, 49).Paura(Io));
            Assert.IsTrue(b.Abitanti.All(a => a.Rancore(Io) == 20));
            Assert.AreEqual(0, A(p, 50).Paura(Io));
            Assert.AreEqual(25, p.Fazione(Io).Sospetto, Tolleranza);
            Assert.AreEqual(8, p.Fazione(Io).Tempo);
        }

        [Test]
        public void Punizione_ContraccolpoNegliIsolatiCoesi()
        {
            Partita p = Vuota();
            Isolato b = p.Quartiere.Isolati[4];
            b.Coesione = 60;
            b.ImpostaUomini(Io, 2);
            Fatta(p.Esegui(Azione.PunizioneEsemplare(Io, 40)));
            Assert.IsTrue(b.Abitanti.All(a => a.Paura(Io) == 0));
            Assert.IsTrue(b.Abitanti.All(a => a.Sostegno(Lui) == 10));
            Assert.IsTrue(b.Abitanti.All(a => a.Rancore(Io) == 20));
            Assert.AreEqual(Causa.Contraccolpo, p.Cause.Di(45).First().Causa);
            Assert.AreEqual(25, p.Fazione(Io).Sospetto, Tolleranza);
        }

        [Test]
        public void ComprareIlSilenzio()
        {
            Partita p = Vuota();
            p.Fazione(Io).Sospetto = 30;
            Fatta(p.Esegui(Azione.ComprareIlSilenzio(Io)));
            Assert.AreEqual(15, p.Fazione(Io).Sospetto, Tolleranza);
            Assert.AreEqual(60, p.Fazione(Io).Denaro);
            Assert.AreEqual(10, p.Fazione(Io).Tempo);
            p.Fazione(Io).Denaro = 39;
            Rifiutata(p, Azione.ComprareIlSilenzio(Io), MotivoRifiuto.DenaroInsufficiente);
        }

        [Test]
        public void FareUnFavore()
        {
            Partita p = Vuota(tratti: _ => (50, 90, 50));
            A(p, 40).Imposta(Grandezza.Rancore, Io, 20);
            Fatta(p.Esegui(Azione.FareUnFavore(Io, 40)));
            Assert.AreEqual(5, A(p, 40).Rancore(Io), Tolleranza);
            Assert.AreEqual(5, A(p, 40).Sostegno(Io), Tolleranza);
            Assert.AreEqual(80, p.Fazione(Io).Denaro);
            Assert.AreEqual(9, p.Fazione(Io).Tempo);
            Assert.IsTrue(p.Cause.Di(40).All(v => v.Causa == Causa.FareUnFavore));
        }
    }
}
