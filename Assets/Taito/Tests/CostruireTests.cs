using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>
    /// Parte 3: lotti ed edifici (ambulatorio, clinica, scuola, polizia), mantenimento, quota, richieste.
    /// Situazioni a mano con le regole di prima e le novita' della parte 3 accese; il rivale (banda) non ha tempo.
    /// </summary>
    public class CostruireTests
    {
        /// <summary>Le regole di prima con le sei novita' della parte 3 accese (e il parco, per i lotti).</summary>
        private static ParametriSimulazione Parte3(ParametriSimulazione parametri = null, bool qualita = false)
        {
            ParametriSimulazione p = RegoleDiPrima(parametri);
            foreach (string nome in NovitaDellaParte3.Concat(new[] { nameof(ParametriSimulazione.ParcoPossibile) }))
                typeof(ParametriSimulazione).GetProperty(nome).SetValue(p, true);
            if (qualita) typeof(ParametriSimulazione).GetProperty(nameof(ParametriSimulazione.QualitaEMerito)).SetValue(p, true);
            return p;
        }

        private static Partita Nuova(ParametriSimulazione parametri = null, TipoRivale rivale = TipoRivale.BandaDelMercato, bool qualita = false) =>
            Ferma(VuotaCon(Parte3(parametri, qualita), rivale));

        /// <summary>Il rivale resta fermo: cambia solo con lo scatto.</summary>
        private static Partita Ferma(Partita p)
        {
            p.Comportamento = null;
            return p;
        }

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>L'isolato e' mio con tutti e dieci che mi seguono.</summary>
        private static void Mio(Partita p, int isolato, IdFazione chi = Io)
        {
            I(p, isolato).PassaA(chi, p.SettimanaInCorso);
            Seguono(p, isolato, chi, PerIsolato);
            foreach (Abitante a in I(p, isolato).Abitanti) a.Incontra(chi);
        }

        private static EsitoAzione Fai(Partita p, Azione azione)
        {
            p.Fazione(azione.Chi).Tempo = 10;
            return p.Esegui(azione);
        }

        // --- Lotti e requisiti ---

        [Test]
        public void Ambulatorio_ConIVicini_VuoleTreSeguaci_CostaECiVuoleTempo()
        {
            Partita p = Nuova();
            I(p, 0).PassaA(Io, 0);
            Seguono(p, 0, Io, 2);
            Assert.AreEqual(MotivoRifiuto.SeguaciInsufficienti, p.PuoFare(Azione.Costruisci(Io, TipoAzione.AmbulatorioConIVicini, 0)));
            Assert.AreNotEqual(MotivoRifiuto.SeguaciInsufficienti, p.PuoFare(Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0)),
                "a pagamento non servono seguaci");
            Seguono(p, 0, Io, 3);
            EsitoAzione esito = Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioConIVicini, 0));
            Assert.That(esito.Fatta, Is.True);
            Assert.AreEqual(50, p.Fazione(Io).Denaro);
            Assert.AreEqual(10 - 6, p.Fazione(Io).Tempo);
            Assert.AreEqual(MotivoRifiuto.IsolatoNonTuo, p.PuoFare(Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 1)));
        }

        [Test]
        public void Lotti_DueAIsolato_IlParcoNeOccupaUno_UnSoloEdificioPerTipo()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoScuolaPagata = 0, CostoAmbulatorioPagato = 0, CostoParcoPagato = 0 });
            Mio(p, 0);
            Assert.That(Fai(p, Azione.ParcoAPagamento(Io, 0)).Fatta, Is.True);
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0)).Fatta, Is.True);
            Assert.AreEqual(0, p.LottiLiberi(I(p, 0)));
            Assert.AreEqual(MotivoRifiuto.LottiPieni, p.PuoFare(Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0)));

            Mio(p, 1);
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 1)).Fatta, Is.True);
            Assert.AreEqual(MotivoRifiuto.EdificioGiaPresente, p.PuoFare(Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 1)));
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 1)).Fatta, Is.True);
            Assert.AreEqual(MotivoRifiuto.LottiPieni, p.PuoFare(Azione.ParcoAPagamento(Io, 1)), "anche il parco vuole un lotto");
        }

        [TestCase(Copione.BandaFurba, TipoRivale.BandaDelMercato)]
        [TestCase(Copione.AttivistaCostruttore, TipoRivale.AttivistaRivale)]
        [TestCase(Copione.BandaCostruttrice, TipoRivale.AttivistaRivale)]
        public void Previsione_LeEntrateIsolatoPerIsolato_SommanoContributiEPizzo(Copione copione, TipoRivale rivale)
        {
            foreach (int seme in new[] { 1, 2, 3, 4 })
            {
                Partita p = Copioni.Gioca(seme, rivale, copione, out _);
                foreach (IdFazione f in new[] { Io, Lui })
                {
                    PrevisioneCrediti prev = p.PrevisioneCrediti(f);
                    Assert.AreEqual(prev.Contributi, prev.PerIsolato.Sum(e => e.Contributo), $"seme {seme}, {f}: contributi");
                    Assert.AreEqual(prev.Pizzo, prev.PerIsolato.Sum(e => e.Pizzo), $"seme {seme}, {f}: pizzo");
                    Assert.AreEqual(prev.CheSiPiegano, prev.PerIsolato.Sum(e => e.CheSiPiegano));
                }
            }
        }

        [Test]
        public void Lotto_SiSceglie_OIlPrimoLibero()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoScuolaPagata = 0, CostoAmbulatorioPagato = 0, CostoParcoPagato = 0 });
            Mio(p, 0);
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0, lotto: 1)).Fatta, Is.True);
            Assert.AreEqual(1, I(p, 0).Edificio(TipoEdificio.Scuola).Lotto);
            Assert.AreEqual(MotivoRifiuto.LottoOccupato, p.PuoFare(Azione.ParcoAPagamento(Io, 0, lotto: 1)));
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.ParcoAPagamento(Io, 0, lotto: 2)));
            Assert.That(Fai(p, Azione.ParcoAPagamento(Io, 0)).Fatta, Is.True);
            Assert.AreEqual(0, I(p, 0).LottoParco, "il primo libero");
            Fai(p, Azione.Demolisci(Io, 0, TipoEdificio.Scuola));
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0)).Fatta, Is.True);
            Assert.AreEqual(1, I(p, 0).Edificio(TipoEdificio.Ambulatorio).Lotto);
        }

        [Test]
        public void Polizia_UnaSolaInTuttoIlQuartiere_AncheInCantiere_AncheDellAltro()
        {
            Partita p = Nuova();
            Mio(p, 0);
            Mio(p, 8, Lui);
            Assert.That(Fai(p, Azione.Costruisci(Lui, TipoAzione.PostoDiPolizia, 8)).Fatta, Is.True);
            Assert.AreEqual(MotivoRifiuto.PoliziaGiaPresente, p.PuoFare(Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 0)));
        }

        // --- Tempi, effetti, mantenimento ---

        [Test]
        public void Ambulatorio_ProntoDopoQuattroScatti_AiutaLaSalute_FaConoscereChiLoTiene_CostaCinque()
        {
            Partita p = Nuova();
            Mio(p, 4);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioConIVicini, 4));
            double fondoQui = p.FondoSalute(I(p, 4)), fondoAccanto = p.FondoSalute(I(p, 1)), fondoLontano = p.FondoSalute(I(p, 0));
            Assert.That(I(p, 1).Abitanti.Any(a => a.Conosce(Io)), Is.False);

            Avanza(p, 3);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Ambulatorio), Is.False, "ancora in cantiere");
            int prima = p.Fazione(Io).Denaro;
            int stipendi = p.PrevisioneCrediti(Io).DenaroDopo - prima + 5;
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Ambulatorio), Is.True);
            Assert.AreEqual(prima + stipendi - 5, p.Fazione(Io).Denaro, "mantenimento 5");
            Assert.AreEqual(fondoQui + 25, p.FondoSalute(I(p, 4)), 1e-9);
            Assert.AreEqual(fondoAccanto + 10, p.FondoSalute(I(p, 1)), 1e-9);
            Assert.AreEqual(fondoLontano, p.FondoSalute(I(p, 0)), 1e-9, "0 non confina con 4");
            Assert.That(I(p, 1).Abitanti.All(a => a.Conosce(Io)), Is.True, "all'apertura i confinanti lo conoscono");
            Assert.That(I(p, 0).Abitanti.Any(a => a.Conosce(Io)), Is.False);
        }

        [Test]
        public void AiutoSalute_NonSiSomma_ContaIlPiuAlto()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 });
            Mio(p, 0);
            Mio(p, 1);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 1));
            Avanza(p, 1);
            Assert.AreEqual(25, p.AiutoSalute(0), 1e-9, "il suo, non 25 + 10 del vicino");
            Assert.AreEqual(10, p.AiutoSalute(3), 1e-9);
            Assert.AreEqual(10, p.AiutoSalute(4), 1e-9, "confina con 1 soltanto (e non con 0)");
        }

        [Test]
        public void SoldiCheNonBastano_SiPaganoPrimaIPiuVecchi_ChiudeLUltimo_RiapreDaSolo()
        {
            Partita p = Nuova(new ParametriSimulazione
            {
                CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, SettimaneAmbulatorio = 1, SettimaneScuola = 1, CreditiLavoro = 0
            });
            Mio(p, 0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0));
            p.Fazione(Io).Denaro = 2; // + 5 di contributo: 7, basta per uno solo
            PrevisioneCrediti previsione = p.PrevisioneCrediti(Io);
            Assert.AreEqual(1, previsione.EdificiChePerdi, "il bilancio dice quale chiudera'");
            Assert.AreEqual(TipoEdificio.Scuola, previsione.Edifici.Single(e => !e.Pagato).Tipo);

            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.True);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Scuola), Is.False);
            Assert.AreEqual(2, p.Fazione(Io).Denaro);

            p.Fazione(Io).Denaro = 100;
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Scuola), Is.True, "riapre appena si puo' pagare");
            Assert.AreEqual(100 + 5 - 10, p.Fazione(Io).Denaro);
        }

        [Test]
        public void IsolatoCheCambiaMano_LEdificioLavoraPerChiLoTiene_DiNessunoResteChiuso()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 });
            Mio(p, 0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.True);

            I(p, 0).PassaA(null, p.SettimanaInCorso);
            Assert.That(p.EdificiDiNessuno(p.SettimanaInCorso + 1).Single().Motivo, Is.EqualTo(MotivoChiuso.IsolatoDiNessuno));
            Seguono(p, 0, Io, PerIsolato, 0);
            Avanza(p, 1);
            Assert.That(I(p, 0).TenutoDa, Is.Null);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.False);

            Mio(p, 0, Lui);
            p.Fazione(Lui).Denaro = 100;
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.False, "la banda rivale non paga i servizi");

            Partita q = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 }, TipoRivale.AttivistaRivale);
            Mio(q, 0);
            Fai(q, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Mio(q, 0, Lui);
            Seguono(q, 0, Io, PerIsolato, 0);
            int prima = q.Fazione(Lui).Denaro;
            Avanza(q, 1);
            Assert.That(q.Aperto(I(q, 0), TipoEdificio.Ambulatorio), Is.True, "l'attivista rivale lo tiene aperto");
            Assert.That(q.Fazione(Lui).Denaro, Is.LessThan(prima + 20));
        }

        [Test]
        public void Clinica_DopoOttoSettimaneDiAmbulatorioAperto_LAmbulatorioIntantoFunziona()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, CostoClinicaPagata = 0, SettimaneAmbulatorio = 1 });
            Mio(p, 4);
            p.Fazione(Io).Denaro = 1000;
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 4));
            Avanza(p, 8);
            Assert.AreEqual(MotivoRifiuto.AmbulatorioTroppoGiovane, p.PuoFare(Azione.Costruisci(Io, TipoAzione.ClinicaAPagamento, 4)), "aperto 7 settimane");
            Avanza(p, 1);
            Assert.That(Fai(p, Azione.Costruisci(Io, TipoAzione.ClinicaAPagamento, 4)).Fatta, Is.True);
            Assert.AreEqual(MotivoRifiuto.EdificioGiaPresente, p.PuoFare(Azione.Costruisci(Io, TipoAzione.ClinicaAPagamento, 4)));
            Assert.AreEqual(1, p.LottiLiberi(I(p, 4)), "l'ingrandimento non prende un lotto");

            int denaro = p.Fazione(Io).Denaro;
            Avanza(p, 3);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Ambulatorio), Is.True, "in cantiere l'ambulatorio funziona");
            Assert.AreEqual(25, p.AiutoSalute(4), 1e-9);
            int entrate = p.Parametri.CreditiLavoro + p.Parametri.CreditiContributo;
            Assert.AreEqual(denaro + 3 * (entrate - 5), p.Fazione(Io).Denaro, "e costa");
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Clinica), Is.True);
            Assert.AreEqual(35, p.AiutoSalute(4), 1e-9);
            Assert.AreEqual(20, p.AiutoSalute(1), 1e-9);
            Assert.AreEqual(denaro + 3 * (entrate - 5) + (entrate - 10), p.Fazione(Io).Denaro, "mantenimento 10 in tutto");
        }

        [Test]
        public void Scuola_CoesioneFinoA80_AssembleaConSocievolezza50()
        {
            Partita p = Ferma(VuotaCon(Parte3(new ParametriSimulazione { CostoScuolaPagata = 0, SettimaneScuola = 1 }),
                tratti: id => (id % 10 == 9 ? 55 : 50, 50, 50)));
            Mio(p, 0);
            Seguono(p, 0, Io, PerIsolato, 0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0));
            Mio(p, 0);
            Avanza(p, 1);
            I(p, 0).Coesione = 79.5;
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Scuola), Is.True);
            Assert.AreEqual(80, I(p, 0).Coesione, 1e-9);
            I(p, 0).Coesione = 90;
            Avanza(p, 1);
            Assert.AreEqual(90, I(p, 0).Coesione, 1e-9, "se e' piu' alta non cambia");
            Assert.AreEqual(50, p.SocievolezzaPerAssemblea(0));
            Assert.AreEqual(p.Parametri.SocievolezzaAlta, p.SocievolezzaPerAssemblea(1));
        }

        [Test]
        public void Polizia_PauraCalaDiPiu_PerTutteEDueLeParti_ESospettoComeUnPallinoInPiu()
        {
            Partita p = Nuova(new ParametriSimulazione { SettimanePolizia = 1 });
            Mio(p, 4);
            p.Fazione(Io).Denaro = 1000;
            Fai(p, Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 4));
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.True);
            Temono(p, 4, Lui, 1, 50);
            Temono(p, 3, Lui, 1, 50);
            Avanza(p, 1);
            double qui = 50 - I(p, 4).Abitanti[0].Paura(Lui), altrove = 50 - I(p, 3).Abitanti[0].Paura(Lui);
            Assert.AreEqual(altrove + 2, qui, 1e-9);
            Assert.That(p.Cause.Di(I(p, 4).Abitanti[0].Id).Any(v => v.Causa == Causa.Polizia && v.Fazione == Lui), Is.True);
        }

        // --- Chiudere, demolire ---

        [Test]
        public void ChiudereERiaprire_Gratis_DalloScattoDopo()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 });
            Mio(p, 0);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Avanza(p, 1);
            int tempo = p.Fazione(Io).Tempo;
            Assert.That(p.Esegui(Azione.Chiudi(Io, 0, TipoEdificio.Ambulatorio)).Fatta, Is.True);
            Assert.AreEqual(tempo, p.Fazione(Io).Tempo);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.True, "vale dallo scatto");
            Assert.AreEqual(MotivoRifiuto.EdificioGiaChiuso, p.PuoFare(Azione.Chiudi(Io, 0, TipoEdificio.Ambulatorio)));
            Assert.AreEqual(0, p.PrevisioneCrediti(Io).Mantenimento, "chiuso non si paga");
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.False);
            Assert.That(p.Esegui(Azione.Riapri(Io, 0, TipoEdificio.Ambulatorio)).Fatta, Is.True);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.False);
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.Ambulatorio), Is.True);
        }

        [Test]
        public void Demolire_LiberaIlLottoSubito_NienteRimborso_SostegnoMenoTre_AncheIlParco()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoParcoPagato = 0 });
            Mio(p, 0);
            Seguono(p, 0, Io, PerIsolato, 70);
            Fai(p, Azione.ParcoAPagamento(Io, 0));
            p.Fazione(Io).Denaro = 200;
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0));
            Assert.AreEqual(50, p.Fazione(Io).Denaro);
            EsitoAzione esito = Fai(p, Azione.Demolisci(Io, 0, TipoEdificio.Ambulatorio));
            Assert.That(esito.Fatta, Is.True);
            Assert.AreEqual(10 - 1, p.Fazione(Io).Tempo);
            Assert.AreEqual(50, p.Fazione(Io).Denaro);
            Assert.AreEqual(1, p.LottiLiberi(I(p, 0)));
            Assert.That(I(p, 0).Abitanti.All(a => System.Math.Abs(a.Sostegno(Io) - 67) < 1e-9), Is.True);
            Assert.That(Fai(p, Azione.Demolisci(Io, 0, TipoEdificio.Parco)).Fatta, Is.True);
            Assert.AreEqual(0, I(p, 0).ParcoProntoDa);
            Assert.AreEqual(2, p.LottiLiberi(I(p, 0)));
            Assert.AreEqual(MotivoRifiuto.NessunEdificio, p.PuoFare(Azione.Demolisci(Io, 0, TipoEdificio.Scuola)));
        }

        // --- Quota ---

        [Test]
        public void Quota_CreditiPerIsolatoCheContribuisce_FermaQuattroSettimane()
        {
            Partita p = Nuova(new ParametriSimulazione { CreditiLavoro = 0 });
            Mio(p, 0);
            Assert.AreEqual(5, p.ContributoCheRenderebbe(0, Io));
            Assert.That(p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Alta)).Fatta, Is.True);
            Assert.AreEqual(10, p.ContributoCheRenderebbe(0, Io), "si vede subito, vale dallo scatto");
            Assert.AreEqual(10, p.PrevisioneCrediti(Io).Contributi);
            int prima = p.Fazione(Io).Denaro;
            Avanza(p, 1);
            Assert.AreEqual(prima + 10, p.Fazione(Io).Denaro);
            Assert.AreEqual(MotivoRifiuto.QuotaFerma, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Nessuna)));
            Avanza(p, 3);
            Assert.AreEqual(MotivoRifiuto.Nessuno, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Nessuna)));
            Assert.AreEqual(MotivoRifiuto.QuotaGiaScelta, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Alta)));
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Nessuna));
            prima = p.Fazione(Io).Denaro;
            Avanza(p, 1);
            Assert.AreEqual(prima, p.Fazione(Io).Denaro);
        }

        [Test]
        public void QuotaNessuna_SostegnoPiuUnoATutti()
        {
            Partita p = Nuova();
            Mio(p, 0);
            Mio(p, 2); // per confronto, con la quota normale
            Seguono(p, 0, Io, PerIsolato, 70);
            Seguono(p, 2, Io, PerIsolato, 70);
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Nessuna));
            Avanza(p, 1);
            double normale = I(p, 2).Abitanti[0].Sostegno(Io);
            Assert.That(I(p, 0).Abitanti.All(a => System.Math.Abs(a.Sostegno(Io) - (normale + 1)) < 1e-9), Is.True);
        }

        [Test]
        public void QuotaAlta_LimiteOttanta_PerOgniFonte_ScendeDiTre_FondoDelRancore()
        {
            Partita p = Nuova(new ParametriSimulazione { CreditiLavoro = 0 });
            Mio(p, 0);
            Mio(p, 2); // per confronto, con la quota normale
            Seguono(p, 0, Io, 5, 90);
            Seguono(p, 0, Io, 3, 70);
            Seguono(p, 2, Io, PerIsolato, 90);
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Alta));
            Assert.That(p.LimiteSostegno(0, Io), Is.Null, "vale dallo scatto");
            Avanza(p, 1);
            Assert.AreEqual(80, p.LimiteSostegno(0, Io));
            Assert.AreEqual(I(p, 2).Abitanti[4].Sostegno(Io) - 3, I(p, 0).Abitanti[4].Sostegno(Io), 1e-9, "sopra il limite scende di 3");
            Assert.That(I(p, 0).Abitanti[0].Rancore(Io), Is.GreaterThan(0), "fondo del rancore");

            // Ogni fonte di sostegno si ferma a 80: un'azione e il suo anteprima lo dicono uguale.
            Seguono(p, 0, Io, 1, 79);
            Anteprima anteprima = p.Anteprima(Azione.Parlare(Io, 0));
            EsitoAzione esito = Fai(p, Azione.Parlare(Io, 0));
            Assert.That(esito.Fatta, Is.True);
            Assert.AreEqual(80, I(p, 0).Abitanti[0].Sostegno(Io), 1e-9);
            Assert.That(anteprima.Variazioni, Is.EqualTo(esito.Variazioni));
            Avanza(p, 4);
            Assert.That(I(p, 0).Abitanti[4].Sostegno(Io), Is.LessThanOrEqualTo(80));

            // Il limite e' di chi tiene l'isolato: il rivale no.
            Assert.That(p.LimiteSostegno(0, Lui), Is.Null);
        }

        [Test]
        public void QuotaAlta_ConMeritoDieci_LimiteNovanta()
        {
            Partita p = Nuova(new ParametriSimulazione { CreditiLavoro = 0 }, qualita: true);
            Mio(p, 0);
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Alta));
            Avanza(p, 1);
            I(p, 0).QualitaAllaPresa = I(p, 0).Qualita - 10;
            Assert.AreEqual(90, p.LimiteSostegno(0, Io));
        }

        // --- Richieste ---

        /// <summary>Isolato 0 mio da 4 settimane, che contribuisce, salute 30: chiede l'ambulatorio.</summary>
        private static Partita ConRichiesta(ParametriSimulazione parametri = null)
        {
            Partita p = Nuova(parametri ?? new ParametriSimulazione());
            Mio(p, 0);
            Seguono(p, 0, Io, PerIsolato, 70);
            I(p, 0).Salute = 30;
            I(p, 0).Coesione = 50;
            I(p, 0).Ambiente = 50;
            p.Fazione(Io).Denaro = 1000;
            Avanza(p, 5); // tenuto da 4 settimane intere
            return p;
        }

        [Test]
        public void Richiesta_LaVocePiuLontanaDallaSoglia_SoloDoveSiPuoFare()
        {
            Partita p = ConRichiesta();
            Richiesta r = p.RichiestaAperta(Io);
            Assert.That(r, Is.Not.Null);
            Assert.AreEqual(VoceRichiesta.Ambulatorio, r.Voce);
            Assert.AreEqual(0, r.Isolato);
            Assert.AreEqual(p.SettimanaInCorso + 7, r.Scadenza);
            Assert.That(p.Richieste.Count, Is.EqualTo(1), "una sola richiesta aperta");
        }

        [Test]
        public void Richiesta_Esaudita_PiuOttoLi_PiuQuattroNeiConfinantiNonMiei()
        {
            Partita p = ConRichiesta();
            double vicino = I(p, 1).Abitanti[0].Sostegno(Io), qui = I(p, 0).Abitanti[0].Sostegno(Io);
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioConIVicini, 0));
            Richiesta r = p.Richieste.Single();
            Assert.AreEqual(EsitoRichiesta.Esaudita, r.Esito);
            Assert.AreEqual(qui + 8, I(p, 0).Abitanti[0].Sostegno(Io), 1e-9);
            Assert.AreEqual(vicino + 4, I(p, 1).Abitanti[0].Sostegno(Io), 1e-9);
            Assert.That(p.RichiestaAperta(Io), Is.Null);
        }

        [Test]
        public void Richiesta_Ignorata_MenoOtto_CoesioneMenoCinque_LimitePerOttoSettimane()
        {
            Partita p = ConRichiesta();
            Seguono(p, 0, Io, PerIsolato, 100); // l'isolato resta mio
            int scadenza = p.RichiestaAperta(Io).Scadenza;
            Avanza(p, scadenza - p.SettimanaInCorso + 1);
            Richiesta r = p.Richieste.First();
            Assert.AreEqual(EsitoRichiesta.Ignorata, r.Esito);
            Assert.That(p.Cause.Di(0).Any(v => v.Causa == Causa.Richiesta && v.Quantita == -8), Is.True);
            Assert.AreEqual(80, p.LimiteSostegno(0, Io));
            Assert.AreEqual(scadenza + 8, I(p, 0).LimiteFinoA(Io));
        }

        [Test]
        public void Richiesta_Promessa_QuattroSettimaneInPiu_MancataMenoSedici()
        {
            Partita p = ConRichiesta();
            Seguono(p, 0, Io, PerIsolato, 100); // l'isolato resta mio
            Richiesta r = p.RichiestaAperta(Io);
            int scadenza = r.Scadenza;
            Assert.That(p.Esegui(Azione.Prometti(Io, 0)).Fatta, Is.True);
            Assert.AreEqual(scadenza + 4, r.Scadenza);
            Assert.AreEqual(MotivoRifiuto.GiaPromesso, p.PuoFare(Azione.Prometti(Io, 0)));
            Avanza(p, r.Scadenza - p.SettimanaInCorso + 1);
            Assert.AreEqual(EsitoRichiesta.PromessaMancata, r.Esito);
            Assert.That(p.Cause.Di(0).Any(v => v.Causa == Causa.Richiesta && v.Quantita == -16), Is.True);
            Assert.AreEqual(r.ChiusaIn + 16, I(p, 0).LimiteFinoA(Io));
        }

        [Test]
        public void Richiesta_CantiereDemolitoPrimaDellaFine_ValeComeIgnorata()
        {
            Partita p = ConRichiesta();
            Fai(p, Azione.Costruisci(Io, TipoAzione.AmbulatorioConIVicini, 0));
            Fai(p, Azione.Demolisci(Io, 0, TipoEdificio.Ambulatorio));
            Assert.AreEqual(EsitoRichiesta.Ignorata, p.Richieste.Single().Esito);
        }

        [Test]
        public void Richiesta_SePerdoLIsolatoCadeSenzaEffetti_PoiQuattroSettimaneDiPausa()
        {
            Partita p = ConRichiesta();
            Seguono(p, 0, Io, PerIsolato, 0);
            Mio(p, 0, Lui);
            double coesione = I(p, 0).Coesione;
            Avanza(p, 1);
            Richiesta r = p.Richieste.Single();
            Assert.AreEqual(EsitoRichiesta.Caduta, r.Esito);
            Assert.That(p.Cause.Di(0).Any(v => v.Causa == Causa.Richiesta), Is.False);
            Assert.AreEqual(0, I(p, 0).LimiteFinoA(Io));
            Assert.That(I(p, 0).Coesione, Is.GreaterThanOrEqualTo(coesione - 1e-9));

            Mio(p, 0);
            I(p, 0).Salute = 30;
            Avanza(p, 3);
            Assert.That(p.RichiestaAperta(Io), Is.Null, "tenuto da poco");
        }

        [Test]
        public void Richiesta_DellaQuota_PerUltima_EsauditaAbbassandola()
        {
            Partita p = Nuova(new ParametriSimulazione { AmbulatorioPossibile = false, ScuolaPossibile = false, PoliziaPossibile = false, ParcoPossibile = false });
            Mio(p, 0);
            Seguono(p, 0, Io, PerIsolato, 70);
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Alta));
            Avanza(p, 9);
            Richiesta r = p.RichiestaAperta(Io);
            Assert.That(r, Is.Not.Null);
            Assert.AreEqual(VoceRichiesta.QuotaPiuBassa, r.Voce);
            p.Esegui(Azione.CambiaQuota(Io, 0, Quota.Normale));
            Assert.AreEqual(EsitoRichiesta.Esaudita, r.Esito);
        }

        [Test]
        public void ConTuttoSpento_NienteEdificiNeQuotaNeRichieste()
        {
            Partita p = Ferma(VuotaCon(SenzaParte3()));
            Mio(p, 0);
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.Costruisci(Io, TipoAzione.AmbulatorioAPagamento, 0)));
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.CambiaQuota(Io, 0, Quota.Alta)));
            Assert.AreEqual(MotivoRifiuto.BersaglioNonValido, p.PuoFare(Azione.Demolisci(Io, 0, TipoEdificio.Parco)));
            I(p, 0).Salute = 10;
            Avanza(p, 10);
            Assert.That(p.Richieste, Is.Empty);
        }
    }
}
