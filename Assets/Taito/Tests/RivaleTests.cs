using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Il rivale (§4, V48-V60): priorita', tempo, voci, arresto, uscita di scena, nessuna scorciatoia.</summary>
    public class RivaleTests
    {
        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static void Fatta(EsitoAzione esito) => Assert.IsTrue(esito.Fatta, esito.Motivo.ToString());

        private static List<AzioneFatta> DelRivale(Partita p) => p.Azioni.Where(a => a.Azione.Chi == Lui).ToList();

        private static bool Ha(Partita p, TipoAzione tipo, int bersaglio) =>
            DelRivale(p).Any(a => a.Azione.Tipo == tipo && a.Azione.Bersaglio == bersaglio);

        private static int Posto(Partita p, TipoAzione tipo, int bersaglio) =>
            DelRivale(p).FindIndex(a => a.Azione.Tipo == tipo && a.Azione.Bersaglio == bersaglio);

        /// <summary>La banda tiene l'isolato 8 (confina con 5 e 7) con un uomo.</summary>
        private static Partita Banda(int tempoRivale = 10)
        {
            Partita p = Vuota(TipoRivale.BandaDelMercato, tempoRivale: tempoRivale);
            p.Quartiere.Isolati[8].PassaA(Lui);
            p.Quartiere.Isolati[8].ImpostaUomini(Lui, 1);
            Temono(p, 8, Lui, 10); // cosi' lo tiene anche dopo uno scatto
            return p;
        }

        /// <summary>L'attivista rivale tiene l'isolato 8 con 7 seguaci.</summary>
        private static Partita Attivista(System.Func<int, (int, int, int)> tratti = null)
        {
            Partita p = Vuota(TipoRivale.AttivistaRivale, tratti: tratti);
            p.Quartiere.Isolati[8].PassaA(Lui);
            Seguono(p, 8, Lui, 7);
            return p;
        }

        // --- Banda del mercato (§4.2) ---

        [Test]
        public void Banda_Priorita1_SiNascondeEComprailSilenzio()
        {
            Partita p = Banda();
            p.Fazione(Lui).Sospetto = 70;
            p.Fazione(Lui).UominiNonAssegnati = 2;
            p.Fazione(Lui).Scopre(70); // senza nascondersi lo punirebbe (vedi il test dopo)
            var rivale = new ComportamentoRivale();

            rivale.Agisci(p);
            Assert.AreEqual(0, Posto(p, TipoAzione.ComprareIlSilenzio, Azione.Nessuno));
            Assert.AreEqual(55, p.Fazione(Lui).Sospetto, 1e-9);
            Assert.AreEqual(4, rivale.NascostaFinoA); // V51: 4 settimane, questa compresa
            Assert.IsFalse(DelRivale(p).Any(a => a.Azione.Tipo == TipoAzione.Intimidire || a.Azione.Tipo == TipoAzione.PunizioneEsemplare));
        }

        [Test]
        public void Banda_Priorita3_PunisceIlTestimoneEsposto_UnaVolta()
        {
            Partita p = Banda();
            p.Fazione(Lui).UominiNonAssegnati = 2;
            p.Fazione(Lui).Scopre(70);
            var rivale = new ComportamentoRivale();

            rivale.Agisci(p);
            Assert.IsTrue(Ha(p, TipoAzione.PunizioneEsemplare, 70));
            Assert.AreEqual(2, p.Quartiere.Isolati[7].Uomini(Lui));
            rivale.Agisci(p);
            Assert.AreEqual(1, DelRivale(p).Count(a => a.Azione.Tipo == TipoAzione.PunizioneEsemplare));
        }

        [Test]
        public void Banda_Priorita2_SpegneLaRivolta_PrimaDiPunire()
        {
            Partita p = Banda();
            p.Quartiere.Isolati[8].ImpostaUomini(Lui, 2);
            for (int id = 80; id <= 83; id++) A(p, id).Imposta(Grandezza.Rancore, Lui, 45); // 40% a 5 punti dalla soglia
            p.Fazione(Lui).Scopre(85); // abita nell'isolato da calmare

            new ComportamentoRivale().Agisci(p);
            List<AzioneFatta> fatte = DelRivale(p);
            Assert.AreEqual(Azione.FareUnFavore(Lui, 80), fatte[0].Azione);
            Assert.AreEqual(1, fatte.Count(a => a.Azione.Tipo == TipoAzione.FareUnFavore)); // poi resta il 30%: basta
            Assert.IsFalse(Ha(p, TipoAzione.PunizioneEsemplare, 85));
        }

        [Test]
        public void Banda_Priorita3_IntimidisceIPartecipantiDellaSettimanaPrima()
        {
            Partita p = Banda();
            p.Quartiere.Isolati[7].ImpostaUomini(Lui, 1);
            for (int id = 70; id <= 74; id++)
            {
                A(p, id).Incontra(Io);
                A(p, id).Imposta(Grandezza.Sostegno, Io, 30 + id - 70);
            }

            Fatta(p.Esegui(Azione.Assemblea(Io, 7)));
            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            Assert.IsFalse(Ha(p, TipoAzione.Intimidire, 74), "la settimana stessa no: la settimana dopo");

            p.AvanzaScatto();
            rivale.Agisci(p);
            var intimiditi = DelRivale(p).Where(a => a.Azione.Tipo == TipoAzione.Intimidire && A(p, a.Azione.Bersaglio).Isolato == 7)
                .Select(a => a.Azione.Bersaglio);
            CollectionAssert.AreEqual(new[] { 74, 73, 72 }, intimiditi); // i 3 con piu' sostegno verso di te
        }

        [Test]
        public void Banda_Priorita3_PunisceDoveHaiPresoUnIsolatoConfinante_DopoIlTestimone()
        {
            Partita p = Banda();
            p.Fazione(Lui).UominiNonAssegnati = 4;
            p.Fazione(Lui).Scopre(55);
            p.Quartiere.Isolati[7].PassaA(Io);
            A(p, 70).Imposta(Grandezza.Sostegno, Io, 80);
            A(p, 71).Imposta(Grandezza.Sostegno, Io, 90);

            new ComportamentoRivale().Agisci(p);
            int testimone = Posto(p, TipoAzione.PunizioneEsemplare, 55);
            int risposta = Posto(p, TipoAzione.PunizioneEsemplare, 71);
            Assert.That(testimone, Is.GreaterThanOrEqualTo(0));
            Assert.That(risposta, Is.GreaterThan(testimone));
        }

        [Test]
        public void Banda_Priorita3_RispondeAUnaTuaAssembleaVicina_MaNonDoveDifendi([Values] bool difesa)
        {
            Partita p = Banda();
            p.Fazione(Lui).UominiNonAssegnati = 1;
            Seguono(p, 5, Io, 2, 80);
            A(p, 51).Imposta(Grandezza.Sostegno, Io, 90);
            A(p, 50).Incontra(Io);
            A(p, 51).Incontra(Io);
            Fatta(p.Esegui(difesa ? Azione.OrganizzareLaDifesa(Io, 5) : Azione.Assemblea(Io, 5)));
            p.AvanzaScatto();

            new ComportamentoRivale().Agisci(p);
            if (difesa)
                Assert.IsFalse(DelRivale(p).Any(a => a.Azione.Tipo == TipoAzione.Intimidire), "la difesa protegge (V30)");
            else
                Assert.IsTrue(Ha(p, TipoAzione.Intimidire, 51)); // chi ti segue di piu'
        }

        [Test]
        public void Banda_Priorita4_AnnunciaUnaSettimanaPrimaPoiSiAllarga()
        {
            Partita p = Banda();
            p.Quartiere.Isolati[7].Coesione = 30; // la piu' bassa tra 5 e 7
            p.Fazione(Lui).UominiNonAssegnati = 2;
            var rivale = new ComportamentoRivale();

            rivale.Agisci(p);
            Voce voce = p.Voci.Single();
            Assert.AreEqual(new Voce(Lui, 7, 1, 2), voce);
            Assert.AreEqual(0, p.Quartiere.Isolati[7].Uomini(Lui), "la settimana della voce non si muove");

            p.Comportamento = rivale;
            p.AvanzaScatto();
            AzioneFatta primo = DelRivale(p).First(a => a.Azione.Tipo == TipoAzione.Presidiare && a.Azione.Bersaglio == 7);
            Assert.AreEqual(voce.DallaSettimana, primo.Settimana);
            var intimiditi = DelRivale(p).Where(a => a.Azione.Tipo == TipoAzione.Intimidire).Select(a => a.Azione.Bersaglio);
            CollectionAssert.AreEqual(new[] { 70, 71, 72 }, intimiditi); // al massimo 3 (V50), a parita' per id
            Assert.AreEqual(1, p.Voci.Count);
        }

        [TestCase(8, 450)]
        [TestCase(10, 350)]
        [TestCase(12, 250)]
        public void Banda_Priorita5_PizzoERecluta_SopraLaSogliaDellaDifficolta(int tempoRivale, int soglia)
        {
            Partita p = Banda(tempoRivale);
            p.Fazione(Lui).Denaro = soglia + 1;
            new ComportamentoRivale().Agisci(p);
            Assert.IsTrue(p.Quartiere.Isolati[8].PizzoAttivo);
            Assert.AreEqual(2, p.UominiTotali(Lui));

            Partita q = Banda(tempoRivale);
            q.Fazione(Lui).Denaro = soglia;
            new ComportamentoRivale().Agisci(q);
            Assert.IsTrue(q.Quartiere.Isolati[8].PizzoAttivo);
            Assert.AreEqual(1, q.UominiTotali(Lui), "V63: la soglia dipende dalla difficolta'");
        }

        /// <summary>Tieni gli isolati 0-4 (nessuno confina con l'8 del rivale): il 4, con 5 seguaci su 10, e' il piu' debole.</summary>
        private static void CinqueIsolatiTuoi(Partita p)
        {
            for (int b = 0; b <= 4; b++)
            {
                p.Quartiere.Isolati[b].PassaA(Io);
                Seguono(p, b, Io, b == 4 ? 5 : 8);
            }
        }

        [Test]
        public void Banda_Reazione_AnnunciaIlTuoIsolatoPiuDebole_PoiCiPortaTuttiGliUomini()
        {
            Partita p = Banda();
            p.Fazione(Lui).UominiNonAssegnati = 3;
            CinqueIsolatiTuoi(p);
            var banda = new ComportamentoRivale();

            banda.Agisci(p);
            Assert.AreEqual(new Voce(Lui, 4, 1, 2), p.Voci.Single(), "V64: la voce al posto della priorita' 4");
            Assert.AreEqual(0, p.Quartiere.Isolati[4].Uomini(Lui));

            p.AvanzaScatto();
            Assert.AreEqual(5, p.IsolatiTenuti(Io));
            banda.Agisci(p);
            Assert.AreEqual(1, p.Quartiere.Isolati[8].Uomini(Lui), "un uomo resta dove tiene");
            Assert.AreEqual(3, p.Quartiere.Isolati[4].Uomini(Lui));
            int b3 = DelRivale(p).Count(a => a.Settimana == 2 && a.Azione.Tipo == TipoAzione.Intimidire && a.Azione.Bersaglio / PerIsolato == 4);
            Assert.Greater(b3, p.Parametri.IntimidazioniPerAllargarsi, "senza il limite di 3");
            Assert.AreEqual(1, p.Voci.Count);
        }

        [Test]
        public void Banda_SenzaCinqueIsolati_NessunaReazione()
        {
            Partita p = Banda();
            CinqueIsolatiTuoi(p);
            p.Quartiere.Isolati[3].PassaA(null);
            new ComportamentoRivale().Agisci(p);
            Assert.AreNotEqual(4, p.Voci.Single().Isolato, "annuncia il suo bersaglio solito (priorita' 4)");
        }

        // --- Attivista rivale (§4.3) ---

        [Test]
        public void Attivista_Priorita1SiDifende_Priorita2TiDenuncia()
        {
            Partita p = Attivista();
            p.Quartiere.Isolati[8].ImpostaUomini(Io, 1);
            p.Fazione(Io).Sospetto = 40;
            A(p, 81).Imposta(Grandezza.Sostegno, Lui, 90);  // il testimone migliore
            A(p, 82).Imposta(Grandezza.Paura, Io, 60);      // ha paura di te: non testimonia (e' diviso)

            new ComportamentoRivale().Agisci(p);
            List<AzioneFatta> fatte = DelRivale(p);
            Assert.AreEqual(Azione.OrganizzareLaDifesa(Lui, 8), fatte[0].Azione);
            Assert.AreEqual(Azione.Denunciare(Lui, 80), fatte[1].Azione); // 80 ha sostegno 100: il piu' alto
            Assert.IsTrue(p.Quartiere.Isolati[8].DifesoDa(Lui, 1));

            Partita q = Attivista();
            q.Fazione(Io).Sospetto = 39;
            new ComportamentoRivale().Agisci(q);
            Assert.IsFalse(DelRivale(q).Any(a => a.Azione.Tipo == TipoAzione.Denunciare));
        }

        [Test]
        public void Attivista_Reazione_AssembleaNelTuoIsolatoPiuDebole_ConLEvento()
        {
            Partita p = Attivista();
            CinqueIsolatiTuoi(p);
            for (int id = 45; id <= 47; id++)
            {
                A(p, id).Incontra(Lui);
                A(p, id).Imposta(Grandezza.Sostegno, Lui, 31); // dopo lo scatto 30: vengono
            }

            p.Comportamento = new ComportamentoRivale();
            p.AvanzaScatto();
            Assert.AreEqual(5, p.IsolatiTenuti(Io));
            Assert.AreEqual(TipoEvento.AssembleaDelRivale, p.EventoInAttesa.Tipo, "V65");
            CollectionAssert.AreEqual(new[] { 4 }, p.EventoInAttesa.Isolati);
        }

        /// <summary>Prendi l'isolato 7, confinante: i suoi 4 abitanti piu' bassi lo conoscono e verrebbero all'assemblea.</summary>
        private static Partita IsolatoPresoDaTe()
        {
            Partita p = Attivista();
            p.Quartiere.Isolati[7].PassaA(Io);
            Seguono(p, 7, Io, 7);
            for (int id = 70; id <= 73; id++)
            {
                A(p, id).Incontra(Lui);
                A(p, id).Imposta(Grandezza.Sostegno, Lui, 31); // dopo uno scatto 30: vengono ancora
            }

            return p;
        }

        [Test]
        public void Attivista_Priorita3_AssembleaNelTuoIsolato_ApreLEvento([Values] SceltaEvento scelta)
        {
            if (scelta != SceltaEvento.AndareERibattere && scelta != SceltaEvento.Screditarlo && scelta != SceltaEvento.LasciarFare) return;
            Partita p = IsolatoPresoDaTe();
            p.Comportamento = new ComportamentoRivale();
            p.AvanzaScatto();

            Assert.AreEqual(TipoEvento.AssembleaDelRivale, p.EventoInAttesa.Tipo);
            CollectionAssert.AreEqual(new[] { 7 }, p.EventoInAttesa.Isolati);
            Assert.IsTrue(Ha(p, TipoAzione.Assemblea, 7)); // pagata dal rivale
            Assert.AreEqual(30, A(p, 70).Sostegno(Lui), 1e-9, "l'effetto arriva con la tua scelta");

            int tempo = p.Fazione(Io).Tempo;
            EsitoAzione esito = p.Scegli(scelta);
            Fatta(esito);
            double pieno = 5 * 0.8; // (4 + 4/3 intero) x (1 - 0,4 x 50/100)
            switch (scelta)
            {
                case SceltaEvento.LasciarFare:
                    Assert.AreEqual(30 + pieno, A(p, 70).Sostegno(Lui), 1e-9);
                    break;
                case SceltaEvento.AndareERibattere:
                    Assert.AreEqual(30 + pieno / 2, A(p, 70).Sostegno(Lui), 1e-9);
                    Assert.AreEqual(tempo - 2, p.Fazione(Io).Tempo);
                    break;
                case SceltaEvento.Screditarlo:
                    Assert.AreEqual(30 + pieno - 8, A(p, 70).Sostegno(Lui), 1e-9);
                    Assert.AreEqual(tempo - 1, p.Fazione(Io).Tempo);
                    Assert.IsTrue(p.Cause.Di(70).Any(v => v.Causa == Causa.Screditare && v.Fazione == Lui));
                    break;
            }

            CollectionAssert.AreEqual(new[] { 70, 71, 72, 73 }, esito.Coinvolti);
        }

        [Test]
        public void Attivista_Priorita3_SlittaSeCeGiaStatoUnEvento()
        {
            Partita p = IsolatoPresoDaTe();
            p.ApriEvento(TipoEvento.ChiudeLaFabbrica);
            p.Scegli(SceltaEvento.NonFareNiente);
            Assert.AreEqual(MotivoRifiuto.EventoGiaQuestaSettimana, p.PuoFare(Azione.Assemblea(Lui, 7)));

            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            Assert.IsFalse(Ha(p, TipoAzione.Assemblea, 7));

            p.Comportamento = rivale;
            p.AvanzaScatto();
            Assert.AreEqual(TipoEvento.AssembleaDelRivale, p.EventoInAttesa.Tipo);
            Assert.AreEqual(2, p.EventoInAttesa.Settimana);
        }

        [Test]
        public void Attivista_Priorita4_VocePoiAssembleaEPoiParlaAiPiuSocievoli()
        {
            Partita p = Attivista(id => (id == 53 ? 90 : id == 54 ? 80 : 50, 50, 50));
            p.Quartiere.Isolati[5].Coesione = 70; // la piu' alta tra 5 e 7
            for (int id = 50; id <= 52; id++)
            {
                A(p, id).Incontra(Lui);
                A(p, id).Imposta(Grandezza.Sostegno, Lui, 32);
            }

            var rivale = new ComportamentoRivale();
            rivale.Agisci(p);
            Assert.AreEqual(new Voce(Lui, 5, 1, 2), p.Voci.Single());
            Assert.IsFalse(Ha(p, TipoAzione.Assemblea, 5));

            p.Comportamento = rivale;
            p.AvanzaScatto();
            List<AzioneFatta> settimana2 = DelRivale(p).Where(a => a.Settimana == 2).ToList();
            Assert.AreEqual(Azione.Assemblea(Lui, 5), settimana2[0].Azione);
            var parlate = settimana2.Where(a => a.Azione.Tipo == TipoAzione.Parlare).Select(a => a.Azione.Bersaglio);
            CollectionAssert.AreEqual(new[] { 53, 54, 50, 51 }, parlate); // al massimo 4 (V50)
        }

        [Test]
        public void Attivista_Priorita5_AiutaUnaVoltaEPoiIMilitanti()
        {
            Partita p = Vuota(TipoRivale.AttivistaRivale, legami: new[] { (80, 81), (80, 82) });
            p.Quartiere.Isolati[8].PassaA(Lui);
            A(p, 80).Imposta(Grandezza.Sostegno, Lui, 90);
            new ComportamentoRivale().Agisci(p); // annuncia il 5, poi la priorita' 5
            List<AzioneFatta> fatte = DelRivale(p);
            Assert.AreEqual(1, fatte.Count(a => a.Azione.Tipo == TipoAzione.Aiutare));
            Assert.AreEqual(5, A(p, fatte.Single(a => a.Azione.Tipo == TipoAzione.Aiutare).Azione.Bersaglio).Isolato);
            Assert.That(fatte.FindIndex(a => a.Azione.Tipo == TipoAzione.Aiutare),
                Is.LessThan(fatte.FindIndex(a => a.Azione.Tipo == TipoAzione.ChiedereAUnMilitante)));
        }

        // --- Regole comuni (§4.1) ---

        [Test]
        public void NonSuperaIlSuoTempo_ENonFaAzioniRifiutate([Values(TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale)] TipoRivale tipo,
                                                              [Values(8, 10, 12)] int tempo)
        {
            foreach (Copione copione in new[] { Copione.A1A2A4, Copione.Misto, Copione.BandaPrudente })
                for (int seme = 0; seme < 3; seme++)
                {
                    bool haAgito = false;
                    Partita p = Copioni.Gioca(seme, tipo, copione, out _, osserva: q =>
                    {
                        Assert.That(q.Fazione(Lui).Tempo, Is.InRange(0, tempo));
                        if (q.Fazione(Lui).Tempo < tempo) haAgito = true;
                    }, tempoRivale: tempo);

                    Assert.IsTrue(DelRivale(p).All(a => a.Fatta), "solo azioni permesse");
                    Assert.IsTrue(haAgito || !p.Fazione(Lui).InScena);
                }
        }

        [Test]
        public void TempoDelRivale_ImpostazioneDellaPartita()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, tempoRivale: 12), RegoleDiPrima());
            Assert.AreEqual(12, p.Fazione(Lui).Tempo);
            Assert.AreEqual(10, new ImpostazioniPartita(3, TipoRivale.BandaDelMercato).TempoRivale);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, tempoRivale: 9));
        }

        [Test]
        public void Arresto_DelRivale_PerUnaTuaDenuncia()
        {
            Partita p = Banda();
            p.Quartiere.Isolati[8].ImpostaUomini(Lui, 3);
            p.Fazione(Lui).UominiNonAssegnati = 2;
            p.Fazione(Lui).Sospetto = 95;
            Seguono(p, 0, Io, 1);

            Fatta(p.Esegui(Azione.Denunciare(Io, 0)));
            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
            Assert.AreEqual(2, p.UominiTotali(Lui)); // perde 3 su 5: meta' per eccesso
            Assert.AreEqual(0, p.Fazione(Lui).UominiNonAssegnati); // prima i non assegnati (V15)
            Assert.AreEqual(0, p.Fazione(Lui).Sospetto);
            Assert.AreEqual(6, p.Fazione(Lui).ArrestatoFinoA);
            Assert.AreEqual(1, p.Fazione(Lui).Arresti);

            // Per 6 settimane solo la priorita' 5: niente favori, punizioni, intimidazioni, spostamenti.
            p.Fazione(Lui).Scopre(70);
            p.Fazione(Lui).Sospetto = 70;
            new ComportamentoRivale().Agisci(p);
            Assert.IsTrue(DelRivale(p).All(a => a.Azione.Tipo == TipoAzione.ChiedereIlPizzo || a.Azione.Tipo == TipoAzione.Reclutare));
            Assert.IsTrue(Ha(p, TipoAzione.ChiedereIlPizzo, 8));
        }

        [Test]
        public void Arresto_DelRivale_DuranteLoScatto()
        {
            Partita p = Vuota();
            p.Quartiere.Isolati[3].ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Sospetto = 99.5;
            p.AvanzaScatto();
            Assert.AreEqual(1, p.Fazione(Lui).Arresti);
            Assert.AreEqual(1, p.UominiTotali(Lui));
            Assert.AreEqual(0, p.Fazione(Lui).Sospetto);
            Assert.AreEqual(6, p.Fazione(Lui).ArrestatoFinoA);
        }

        [Test]
        public void FuoriScena_NonAgisce()
        {
            Partita p = Banda();
            p.Comportamento = new ComportamentoRivale();
            p.Fazione(Lui).InScena = false;
            Avanza(p, 3);
            Assert.IsEmpty(DelRivale(p));
            Assert.AreEqual(MotivoRifiuto.FuoriScena, p.PuoFare(Azione.Reclutare(Lui)));
        }

        [Test]
        public void Voci_UnaSettimanaPrima_NellePartiteVere([Values(TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale)] TipoRivale tipo)
        {
            for (int seme = 0; seme < 5; seme++)
            {
                Partita p = Copioni.Gioca(seme, tipo, Copione.A1A2A4, out _);
                Assert.IsNotEmpty(p.Voci);
                Assert.IsTrue(p.Voci.All(v => v.DallaSettimana == v.Settimana + 1));
                if (tipo != TipoRivale.AttivistaRivale) continue;

                // L'attivista parla (A1) solo nell'isolato annunciato: mai prima della prima voce su quell'isolato.
                foreach (AzioneFatta parlata in DelRivale(p).Where(a => a.Azione.Tipo == TipoAzione.Parlare))
                {
                    int isolato = A(p, parlata.Azione.Bersaglio).Isolato;
                    Assert.IsTrue(p.Voci.Any(v => v.Isolato == isolato && v.DallaSettimana <= parlata.Settimana),
                        $"A1 nell'isolato {isolato} alla settimana {parlata.Settimana} senza voce prima");
                }
            }
        }

        [Test]
        public void Determinismo_RivaleCompreso([Values(TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale)] TipoRivale tipo)
        {
            Partita a = Copioni.Gioca(7, tipo, Copione.Misto, out _);
            Partita b = Copioni.Gioca(7, tipo, Copione.Misto, out _);
            Assert.AreEqual(Impronta(a), Impronta(b));
            CollectionAssert.AreEqual(a.Azioni, b.Azioni);
            CollectionAssert.AreEqual(a.Voci, b.Voci);
        }

        /// <summary>Un rivale che rifa' soltanto, con Esegui, le azioni di un'altra partita.</summary>
        private sealed class Ripete : IComportamentoRivale
        {
            private readonly Partita _originale;
            private int _letto;

            internal Ripete(Partita originale) => _originale = originale;

            public void Agisci(Partita partita)
            {
                for (; _letto < _originale.Azioni.Count; _letto++)
                {
                    AzioneFatta fatta = _originale.Azioni[_letto];
                    if (fatta.Azione.Chi != Lui || fatta.Settimana != partita.SettimanaInCorso) continue;
                    Fatta(partita.Esegui(fatta.Azione));
                }
            }
        }

        /// <summary>
        /// Nessuna scorciatoia: la stessa partita con un rivale che rifa' solo le azioni registrate
        /// resta identica settimana per settimana. Quindi il rivale cambia lo stato solo con Esegui.
        /// </summary>
        [Test]
        public void NessunaScorciatoia_IlRivaleCambiaLoStatoSoloConLeAzioni(
            [Values(TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale)] TipoRivale tipo,
            [Values(Copione.A1A2A4, Copione.Misto)] Copione copione)
        {
            for (int seme = 0; seme < 3; seme++)
            {
                var originale = new Partita(new ImpostazioniPartita(seme, tipo), RegoleDiPrima());
                var copia = new Partita(new ImpostazioniPartita(seme, tipo), RegoleDiPrima()) { Comportamento = null };
                copia.Comportamento = new Ripete(originale); // solo Esegui, nessuna decisione

                while (originale.Esito == EsitoPartita.InCorso)
                {
                    Assert.AreEqual(Impronta(originale), Impronta(copia), $"settimana {originale.SettimanaInCorso}");
                    if (originale.EventoInAttesa != null)
                    {
                        SceltaEvento scelta = Copioni.Risposta(originale.EventoInAttesa, copione);
                        originale.Scegli(scelta);
                        copia.Scegli(scelta);
                        continue;
                    }

                    Copioni.GiocaLaSettimana(originale, copione);
                    Copioni.GiocaLaSettimana(copia, copione);
                    if (originale.Esito != EsitoPartita.InCorso) break;
                    originale.AvanzaScatto();
                    copia.AvanzaScatto();
                }

                Assert.AreEqual(Impronta(originale), Impronta(copia));
                Assert.AreEqual(originale.Esito, copia.Esito);
            }
        }
    }
}
