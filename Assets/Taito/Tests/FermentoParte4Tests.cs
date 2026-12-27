using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Fermento, parte 4: ritmo degli eventi, situazioni nuove, corrompere, riparare, elezioni e storie.</summary>
    public class FermentoParte4Tests
    {
        private const double Tolleranza = 1e-9;

        private static Partita Vuota4(ParametriSimulazione par = null, TipoRivale rivale = TipoRivale.BandaDelMercato,
            int durata = 52, params (int, int)[] legami)
        {
            Partita p = VuotaCon(par ?? new ParametriSimulazione(), rivale, durata, legami: legami);
            p.Comportamento = null;
            p.Fazione(Io).Denaro = 1000;
            p.Fazione(Io).Tempo = 20;
            return p;
        }

        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];
        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static void Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
        }

        private static void Scegli(Partita p, SceltaEvento scelta)
        {
            Assert.That(p.EventoInAttesa, Is.Not.Null);
            Assert.That(p.EventoInAttesa.Scelte, Has.Member(scelta), $"{scelta} fra {string.Join(", ", p.EventoInAttesa.Mostrate)}");
            Assert.That(p.Scegli(scelta).Fatta, Is.True);
        }

        /// <summary>Un posto di polizia aperto nell'isolato 4, che tengo io.</summary>
        private static Partita ConPolizia(ParametriSimulazione par = null)
        {
            par ??= new ParametriSimulazione();
            Partita p = Vuota4(new ParametriSimulazione { SettimanePolizia = 1, ProbabilitaCorruzioneScoperta = par.ProbabilitaCorruzioneScoperta });
            I(p, 4).PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 4, Io, PerIsolato);
            foreach (Abitante a in I(p, 4).Abitanti) a.Incontra(Io);
            Fai(p, Azione.Costruisci(Io, TipoAzione.PostoDiPolizia, 4));
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.True);
            return p;
        }

        // --- ritmo ---

        [Test]
        public void Ritmo_UnoASettimana_NessunoNelleUltimeTre_IntervalloDa4A6()
        {
            int aperti = 0;
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 10; seme++)
                {
                    var p = new Partita(new ImpostazioniPartita(seme, rivale, 52));
                    var settimane = new List<int>();
                    while (p.Esito == EsitoPartita.InCorso)
                    {
                        int quanti = 0;
                        while (p.EventoInAttesa != null && p.Esito == EsitoPartita.InCorso)
                        {
                            Evento e = p.EventoInAttesa;
                            quanti++;
                            if (e.Tipo != TipoEvento.Retata && e.Tipo != TipoEvento.AssembleaDelRivale) settimane.Add(e.Settimana);
                            Assert.That(e.Scelte, Is.Not.Empty, $"{e.Tipo}: almeno una scelta");
                            p.Scegli(Gratuita(e));
                        }

                        Assert.That(quanti, Is.LessThanOrEqualTo(1), $"seme {seme}, settimana {p.SettimanaInCorso}: un evento solo");
                        if (p.Esito == EsitoPartita.InCorso) p.AvanzaScatto();
                    }

                    aperti += settimane.Count;
                    Assert.That(settimane.Where(s => s > 52 - 3), Is.Empty, $"seme {seme}: niente nelle ultime 3");
                }

            Assert.That(aperti, Is.GreaterThan(0));
        }

        [Test]
        public void Ritmo_SenzaEventiFitti_GliIntervalliRestano6_8()
        {
            var par = SenzaParte4();
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), par);
            var settimane = new List<int>();
            while (p.Esito == EsitoPartita.InCorso)
            {
                while (p.EventoInAttesa != null && p.Esito == EsitoPartita.InCorso)
                {
                    if (p.EventoInAttesa.Tipo != TipoEvento.Retata && p.EventoInAttesa.Tipo != TipoEvento.AssembleaDelRivale)
                        settimane.Add(p.EventoInAttesa.Settimana);
                    p.Scegli(Gratuita(p.EventoInAttesa));
                }

                if (p.Esito == EsitoPartita.InCorso) p.AvanzaScatto();
            }

            for (int i = 1; i < settimane.Count; i++)
                Assert.That(settimane[i] - settimane[i - 1], Is.GreaterThanOrEqualTo(6));
        }

        // --- situazioni ---

        [Test]
        public void Influenza_CurareConAmbulatorioCostaMeno_AspettareContagiaIConfinantiDeboli()
        {
            Partita p = Vuota4();
            I(p, 4).Salute = 30;
            I(p, 1).Salute = 40;
            I(p, 3).Salute = 60;
            p.ApriEvento(TipoEvento.Influenza);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Isolati[0], Is.EqualTo(4));
            Assert.That(p.CostoScelta(e, SceltaEvento.CurareTutti), Is.EqualTo((0, 40)));
            int denaro = p.Fazione(Io).Denaro;
            Scegli(p, SceltaEvento.Aspettare);
            Assert.AreEqual(20, I(p, 4).Salute, Tolleranza);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro));
            double prima = I(p, 1).Salute;
            p.AvanzaScatto();
            Assert.That(I(p, 1).Salute, Is.GreaterThan(prima - 10 + Tolleranza), "non ancora");
            p.AvanzaScatto();
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.Contagio), Is.True);
            Assert.That(I(p, 1).Salute, Is.LessThan(40 - 5), "il confinante debole si ammala");
        }

        [Test]
        public void Influenza_CurareTutti_Salute15_ChiedereAiVicini_Salute8Coesione3()
        {
            Partita p = Vuota4();
            I(p, 0).Salute = 20;
            p.ApriEvento(TipoEvento.Influenza);
            Scegli(p, SceltaEvento.CurareTutti);
            Assert.AreEqual(35, I(p, 0).Salute, Tolleranza);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(960));

            I(p, 0).Salute = 20;
            double coesione = I(p, 0).Coesione;
            p.ApriEvento(TipoEvento.Influenza);
            Scegli(p, SceltaEvento.ChiedereAiVicini);
            Assert.AreEqual(28, I(p, 0).Salute, Tolleranza);
            Assert.AreEqual(coesione + 3, I(p, 0).Coesione, Tolleranza);
        }

        [Test]
        public void Incendio_ChiudeLEdificio_RiparareCosta40PerCento_ERiapre()
        {
            Partita p = ConPolizia();
            Edificio posto = I(p, 4).Edificio(TipoEdificio.Polizia);
            p.ApriEvento(TipoEvento.Incendio);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Edificio, Is.EqualTo(posto.Id));
            Assert.That(posto.Incendiato, Is.True);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.False);
            int costo = (int)System.Math.Round(p.Parametri.CostoPolizia * 0.4, System.MidpointRounding.AwayFromZero);
            Assert.That(p.CostoScelta(e, SceltaEvento.RiparareSubito), Is.EqualTo((0, costo)));
            Assert.That(e.Scelte, Has.Member(SceltaEvento.RiparareConIVicini), "10 persone ti seguono li'");
            Scegli(p, SceltaEvento.LasciarloChiuso);
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.False, "resta chiuso");
            Anteprima anteprima = p.Anteprima(Azione.RiparaEdificio(Io, 4, TipoEdificio.Polizia));
            Assert.That(anteprima.Possibile, Is.True);
            Assert.That(anteprima.Denaro, Is.EqualTo(costo));
            int denaro = p.Fazione(Io).Denaro;
            Fai(p, Azione.RiparaEdificio(Io, 4, TipoEdificio.Polizia));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - costo));
            Assert.That(posto.Incendiato, Is.False);
            Avanza(p, 1);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.True);
            Assert.That(p.Esegui(Azione.RiparaEdificio(Io, 4, TipoEdificio.Polizia)).Motivo, Is.EqualTo(MotivoRifiuto.NienteDaRiparare));
        }

        [Test]
        public void Blackout_TuttoChiusoEAmbienteMeno10_LaSquadraPrivataRiaccendeSubito()
        {
            Partita p = ConPolizia();
            double ambiente = I(p, 4).Ambiente;
            p.ApriEvento(TipoEvento.Blackout);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Isolati, Has.Member(4));
            Assert.That(e.Isolati.Count, Is.EqualTo(2));
            Assert.That(Rete.Confinanti(e.Isolati[0], e.Isolati[1]), Is.True);
            Assert.That(p.AlBuio(4), Is.True);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.False);
            Assert.AreEqual(ambiente - 10, I(p, 4).Ambiente, Tolleranza);
            Scegli(p, SceltaEvento.SquadraPrivata);
            Assert.That(p.AlBuio(4), Is.False);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.True);
            Assert.AreEqual(ambiente, I(p, 4).Ambiente, Tolleranza);
        }

        [Test]
        public void Blackout_Aspettare_DueSettimaneAlBuio_SostegnoMeno3()
        {
            Partita p = ConPolizia();
            p.ApriEvento(TipoEvento.Blackout);
            double prima = I(p, 4).Abitanti[0].Sostegno(Io);
            Scegli(p, SceltaEvento.AspettareLaLuce);
            Assert.AreEqual(prima - 3, I(p, 4).Abitanti[0].Sostegno(Io), Tolleranza);
            Avanza(p, 1);
            Assert.That(p.AlBuio(4), Is.True, "seconda settimana");
            Avanza(p, 1);
            Assert.That(p.AlBuio(4), Is.False);
            Assert.That(p.Aperto(I(p, 4), TipoEdificio.Polizia), Is.True, "riapre (pagato per la settimana dopo il buio)");
        }

        [Test]
        public void LottoConteso_NegozioSubito_OParcoAMetaPrezzo()
        {
            var par = new ParametriSimulazione { SettimaneBancarella = 0 };
            Partita p = Vuota4(par);
            I(p, 2).PassaA(Io, p.SettimanaInCorso);
            p.ApreUnaBancarellaIndipendente(2);
            p.ApriEvento(TipoEvento.LottoConteso);
            Evento e = p.EventoInAttesa;
            Assert.That(p.CostoScelta(e, SceltaEvento.ParcoAMetaPrezzo).Denaro,
                Is.EqualTo((int)System.Math.Round(p.Parametri.CostoParcoPagato * 0.5, System.MidpointRounding.AwayFromZero)));
            Scegli(p, SceltaEvento.NegozioSubito);
            Attivita negozio = I(p, 2).Attivita.Single();
            Assert.That(negozio.Livello, Is.EqualTo(2));
            Assert.That(negozio.Indipendente, Is.True);
        }

        [Test]
        public void Negozianti_DopoIlSupermercato_LAccordoRendeUnQuartoInMenoENonSoffoca()
        {
            var par = new ParametriSimulazione
            {
                SettimanePerIlSecondo = 0, SettimanePerIlTerzo = 0, SettimaneBancarella = 0, SettimaneNegozio = 0, SettimaneSupermercato = 0,
                CasellePerIsolato = 12
            };
            Partita p = Vuota4(par);
            I(p, 0).PassaA(Io, p.SettimanaInCorso);
            p.ApreUnaBancarellaIndipendente(1);
            Fai(p, Azione.ApriBancarella(Io, 0));
            Avanza(p, 1);
            Attivita mia = I(p, 0).Attivita.Single(a => a.Di == Io);
            Fai(p, Azione.Ingrandisci(Io, 0, mia.Id));
            Avanza(p, 1);
            Fai(p, Azione.Ingrandisci(Io, 0, mia.Id));
            p.AvanzaScatto();
            Evento e = p.EventoInAttesa;
            Assert.That(e?.Tipo, Is.EqualTo(TipoEvento.NegoziantiControIlSupermercato));
            Assert.That(p.CostoScelta(e, SceltaEvento.ComprareILoroNegozi), Is.EqualTo((0, 60)));
            Scegli(p, SceltaEvento.Accordo);
            Attivita bancarella = I(p, 1).Attivita.Single();
            Assert.That(p.Soffocata(bancarella, p.SettimanaInCorso), Is.False);
            Assert.That(mia.Accordo, Is.True);
        }

        // --- corrompere e il poliziotto ---

        [Test]
        public void Corrompere_ServonoDueUomini_PoiLaPoliziaNonFaEffettoControDiTe()
        {
            Partita p = ConPolizia(new ParametriSimulazione { ProbabilitaCorruzioneScoperta = 0 });
            Assert.That(p.Esegui(Azione.Corrompere(Io)).Motivo, Is.EqualTo(MotivoRifiuto.UominiInsufficienti));
            I(p, 4).ImpostaUomini(Io, 2);
            int denaro = p.Fazione(Io).Denaro;
            Fai(p, Azione.Corrompere(Io));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 80));
            Assert.That(p.PoliziaCorrottaDa, Is.EqualTo(Io));
            Temono(p, 4, Io, 1, 50);
            Temono(p, 4, Lui, 1, 50);
            Avanza(p, 1);
            Assert.That(I(p, 4).Abitanti[0].Paura(Io), Is.GreaterThanOrEqualTo(50), "la paura di te non cala");
            Assert.That(I(p, 4).Abitanti[0].Paura(Lui), Is.LessThan(48), "quella del rivale si'");
            Avanza(p, 7);
            Assert.That(p.PoliziaCorrottaDa, Is.Null, "dopo 8 settimane torna pulito");
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.CorruzioneFinita), Is.True);
        }

        [Test]
        public void Corrompere_Scoperto_Sospetto20_PostoPulito()
        {
            Partita p = ConPolizia(new ParametriSimulazione { ProbabilitaCorruzioneScoperta = 1 });
            I(p, 4).ImpostaUomini(Io, 2);
            double sospetto = p.Fazione(Io).Sospetto;
            Fai(p, Azione.Corrompere(Io));
            p.AvanzaScatto();
            Assert.That(p.PoliziaCorrottaDa, Is.Null);
            Assert.That(p.Fazione(Io).Sospetto, Is.GreaterThanOrEqualTo(sospetto + 20 - 5), "+20, meno il calo della settimana");
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.CorruzioneScoperta), Is.True);
        }

        [Test]
        public void Poliziotto_DueSettimaneDopoLaBanda_PagareDiPiuPulisceIlPosto()
        {
            Partita p = ConPolizia(new ParametriSimulazione { ProbabilitaCorruzioneScoperta = 0 });
            I(p, 4).ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Tempo = 10;
            p.Fazione(Lui).Denaro = 200;
            Assert.That(p.Esegui(Azione.Corrompere(Lui)).Fatta, Is.True);
            p.AvanzaScatto();
            Assert.That(p.EventoInAttesa, Is.Null);
            p.AvanzaScatto();
            Evento e = p.EventoInAttesa;
            Assert.That(e?.Tipo, Is.EqualTo(TipoEvento.PoliziottoChiudeUnOcchio));
            Assert.That(e.Scelte, Has.Member(SceltaEvento.DenunciareIlPoliziotto), "chi ti segue nell'isolato 4 non teme la banda");
            Scegli(p, SceltaEvento.PagareDiPiu);
            Assert.That(p.PoliziaCorrottaDa, Is.Null);
        }

        // --- elezioni ---

        [Test]
        public void Elezioni_AMetaPartita_ChiVinceHa100Crediti_EdificiAMetaPer8Settimane()
        {
            Partita p = Vuota4(durata: 26);
            void Tieni(int settimane)
            {
                for (int i = 0; i < settimane; i++)
                {
                    Seguono(p, 0, Io, PerIsolato, 70);
                    Seguono(p, 1, Lui, 3, 70);
                    Avanza(p, 1);
                }
            }

            Seguono(p, 0, Io, PerIsolato, 70);
            Seguono(p, 1, Lui, 3, 70);
            Assert.That(p.SettimanaDelVoto, Is.EqualTo(13));
            Tieni(7);
            Assert.That(p.CampagnaElettorale, Is.False);
            Tieni(1);
            Assert.That(p.CampagnaElettorale, Is.True, "settimana 9: annunciate");
            Assert.That(p.StimaDelVoto().Tu, Is.EqualTo(PerIsolato));
            int denaro = p.Fazione(Io).Denaro;
            int costo = p.CostoDi(Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0)).Denaro;
            while (p.SettimanaInCorso < 13) Tieni(1);
            Assert.That(p.Elezioni, Is.Not.Null);
            Assert.That(p.Elezioni.Vincitore, Is.EqualTo(Io));
            Assert.That(p.Elezioni.Voti(0, Io), Is.EqualTo(PerIsolato));
            Assert.That(p.Elezioni.Voti(1, Lui), Is.EqualTo(3));
            Assert.That(p.CampagnaElettorale, Is.False);
            Assert.That(p.Fazione(Io).Denaro, Is.GreaterThanOrEqualTo(denaro + 100 - 30));
            Assert.That(p.CostoDi(Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0)).Denaro, Is.EqualTo((costo + 1) / 2));
            Tieni(8);
            Assert.That(p.CostoDi(Azione.Costruisci(Io, TipoAzione.ScuolaAPagamento, 0)).Denaro, Is.EqualTo(costo),
                $"settimana {p.SettimanaInCorso}, {p.Esito}");
        }

        [Test]
        public void Elezioni_APariVotiNonVinceNessuno()
        {
            Partita p = Vuota4(durata: 26);
            Seguono(p, 0, Io, 2, 70);
            Seguono(p, 1, Lui, 2, 70);
            int[] denaro = { p.Fazione(Io).Denaro, p.Fazione(Lui).Denaro };
            while (p.SettimanaInCorso < 13) Avanza(p, 1);
            Assert.That(p.Elezioni.Vincitore, Is.Null);
            Assert.That(p.Elezioni.TotaleTu, Is.EqualTo(p.Elezioni.TotaleRivale));
        }

        [Test]
        public void Voto_IndecisiSopra30PerChiSostengonoDiPiu_AltrimentiAstenuti_PiegatiLiberiConLaPolizia()
        {
            Partita p = ConPolizia();
            Abitante indeciso = A(p, 0);
            indeciso.Imposta(Grandezza.Sostegno, Io, 35);
            indeciso.Imposta(Grandezza.Sostegno, Lui, 20);
            Assert.That(p.Voto(indeciso), Is.EqualTo(Io));
            indeciso.Imposta(Grandezza.Sostegno, Io, 25);
            Assert.That(p.Voto(indeciso), Is.Null);

            Abitante piegato = I(p, 4).Abitanti[0];
            piegato.Imposta(Grandezza.Sostegno, Io, 0);
            piegato.Imposta(Grandezza.Paura, Lui, 90);
            Assume.That(p.PosizioneDi(piegato).SiPiega(Lui), Is.True);
            Assert.That(p.Voto(piegato), Is.Null, "con la polizia aperta vota libero (e non sostiene nessuno)");
            Abitante altrove = I(p, 5).Abitanti[0];
            altrove.Imposta(Grandezza.Paura, Lui, 90);
            Assume.That(p.PosizioneDi(altrove).SiPiega(Lui), Is.True);
            Assert.That(p.Voto(altrove), Is.EqualTo(Lui));
        }

        [Test]
        public void Campagna_AssembleeValgonoMetaInPiu()
        {
            double Guadagno(bool campagna)
            {
                Partita p = Vuota4(durata: 26);
                if (campagna) while (p.SettimanaInCorso < 9) Avanza(p, 1);
                Seguono(p, 0, Io, 4, 70);
                foreach (Abitante a in I(p, 0).Abitanti) a.Incontra(Io);
                double prima = I(p, 0).Abitanti[5].Sostegno(Io);
                Fai(p, Azione.Assemblea(Io, 0));
                return I(p, 0).Abitanti[5].Sostegno(Io) - prima;
            }

            Assert.AreEqual(Guadagno(false) * 1.5, Guadagno(true), 1e-6);
        }

        // --- storie ---

        private static IEnumerable<(TipoEvento Storia, int Momento, FineStoria Fine)> TuttiIMomenti()
        {
            foreach (int m in new[] { 1, 2 })
            {
                yield return (TipoEvento.StoriaNegoziante, m, FineStoria.Nessuna);
                yield return (TipoEvento.StoriaFamiglie, m, FineStoria.Nessuna);
                yield return (TipoEvento.StoriaLavoro, m, FineStoria.Nessuna);
            }

            foreach (FineStoria f in new[] { FineStoria.Testimonia, FineStoria.Cede, FineStoria.Chiude })
                yield return (TipoEvento.StoriaNegoziante, 3, f);
            foreach (FineStoria f in new[] { FineStoria.Pace, FineStoria.SiIgnorano, FineStoria.PassaDallAltraParte })
                yield return (TipoEvento.StoriaFamiglie, 3, f);
            yield return (TipoEvento.StoriaLavoro, 3, FineStoria.Nessuna);
        }

        [Test]
        public void Storie_OgniMomentoHaTreScelteEAlmenoUnaGratuitaEPossibile_AncheSenzaSoldiNeTempo()
        {
            foreach ((TipoEvento storia, int momento, FineStoria fine) in TuttiIMomenti())
            {
                Partita p = Vuota4(legami: (0, 1));
                p.Fazione(Io).Denaro = 0;
                p.Fazione(Io).Tempo = 0;
                Evento e = p.MomentoPerProva(storia, momento, fine, abitante: 0, secondo: 1);
                Assert.That(e.Mostrate.Count, Is.InRange(storia == TipoEvento.StoriaLavoro && momento == 3 ? 1 : 3, 3), $"{storia} {momento} {fine}");
                Assert.That(e.Mostrate.Any(s => p.CostoScelta(e, s) == (0, 0) && e.Scelte.Contains(s)), Is.True, $"{storia} {momento} {fine}");
            }
        }

        [Test]
        public void StoriaNegoziante_DueAiuti_Testimonia_DenunciareSubitoAncheSeHaiDenunciatoDaPoco()
        {
            Partita p = StoriaDelNegoziante();
            Scegli(p, SceltaEvento.StargliVicino);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Assert.That(p.EventoInAttesa.Momento, Is.EqualTo(2));
            Scegli(p, SceltaEvento.RipagareLaVetrina);
            p.Fazione(Io).UltimaDenuncia = p.SettimanaInCorso; // appena denunciato
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Variante, Is.EqualTo(FineStoria.Testimonia));
            double sospetto = p.Fazione(Lui).Sospetto;
            Scegli(p, SceltaEvento.DenunciareSubito);
            Assert.That(p.Fazione(Lui).Sospetto, Is.GreaterThan(sospetto));
            Assert.That(p.Fazione(Io).UltimaDenuncia, Is.EqualTo(p.SettimanaInCorso), "le 4 settimane ripartono");
            Assert.That(p.StoriaAperta, Is.Null, "finita");
            Assert.That(p.RicordiDi(e.Abitante.Value).Count, Is.EqualTo(3));
        }

        [Test]
        public void StoriaNegoziante_TenerloComeTestimone_LaDenunciaValeAncheSeNonTiSegue()
        {
            Partita p = StoriaDelNegoziante();
            int negoziante = p.EventoInAttesa.Abitante.Value;
            Scegli(p, SceltaEvento.StargliVicino);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Scegli(p, SceltaEvento.RipagareLaVetrina);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Scegli(p, SceltaEvento.TenerloComeTestimone);
            A(p, negoziante).Imposta(Grandezza.Sostegno, Io, 0);
            p.Fazione(Io).UltimaDenuncia = p.SettimanaInCorso;
            Fai(p, Azione.Denunciare(Io, negoziante));
        }

        [Test]
        public void StoriaNegoziante_NessunAiuto_ChiudeIlNegozio_EAiutarloARipartire()
        {
            Partita p = StoriaDelNegoziante();
            int negoziante = p.EventoInAttesa.Abitante.Value;
            int isolato = p.EventoInAttesa.Isolati[0];
            Scegli(p, SceltaEvento.NonImmischiarti);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Scegli(p, SceltaEvento.LasciarStare);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Assert.That(p.EventoInAttesa.Variante, Is.EqualTo(FineStoria.Chiude));
            Assert.That(I(p, isolato).Attivita.Any(a => a.Gestore == negoziante), Is.False, "ha chiuso");
            Scegli(p, SceltaEvento.AiutarloARipartire);
            Assert.That(I(p, isolato).Attivita.Single(a => a.Gestore == negoziante).Livello, Is.EqualTo(1));
        }

        [Test]
        public void StoriaNegoziante_SeIlNegozioSparisceSiChiudeConUnFatto()
        {
            Partita p = StoriaDelNegoziante();
            Scegli(p, SceltaEvento.NonImmischiarti);
            int attivita = p.Ricordi[0].Abitante;
            foreach (Isolato b in p.Quartiere.Isolati)
                foreach (Attivita a in b.Attivita.ToList())
                    if (a.Gestore == attivita) p.ChiudePerProva(a);
            Assert.That(() => p.ApriEvento(TipoEvento.StoriaNegoziante), Throws.InvalidOperationException);
            Assert.That(p.StoriaAperta, Is.Null);
            Assert.That(p.FattiSituazioni.Last().Quanti, Is.EqualTo((int)FineStoria.NegozioSparito));
        }

        /// <summary>Banda nell'isolato 0, negozio indipendente nel confinante 1, il primo momento aperto.</summary>
        private static Partita StoriaDelNegoziante()
        {
            Partita p = Vuota4(new ParametriSimulazione { SettimaneBancarella = 0 });
            I(p, 0).PassaA(Lui, p.SettimanaInCorso);
            I(p, 1).PassaA(Io, p.SettimanaInCorso);
            Seguono(p, 1, Io, 3, 70);
            p.ApreUnaBancarellaIndipendente(1);
            p.ApriEvento(TipoEvento.StoriaNegoziante);
            Assert.That(p.EventoInAttesa.Momento, Is.EqualTo(1));
            return p;
        }

        [Test]
        public void StoriaFamiglie_PaciereEAssemblea_Pace_IlLegameResta_DareRagioneESchierarsi_SiRompe()
        {
            foreach (bool pace in new[] { true, false })
            {
                Partita p = Vuota4(legami: (3, 4));
                I(p, 0).PassaA(Io, p.SettimanaInCorso);
                p.ApriEvento(TipoEvento.StoriaFamiglie);
                Evento e = p.EventoInAttesa;
                Assert.That(new[] { e.Abitante.Value, e.Secondo.Value }, Is.EquivalentTo(new[] { 3, 4 }));
                Scegli(p, pace ? SceltaEvento.Paciere : SceltaEvento.DareRagione);
                p.ApriEvento(TipoEvento.StoriaFamiglie);
                Scegli(p, pace ? SceltaEvento.AssembleaDiRiconciliazione : SceltaEvento.Schierarsi);
                p.ApriEvento(TipoEvento.StoriaFamiglie);
                Assert.That(p.EventoInAttesa.Variante, Is.EqualTo(pace ? FineStoria.Pace : FineStoria.PassaDallAltraParte));
                Scegli(p, SceltaEvento.NienteAlleFamiglie);
                Assert.That(p.Quartiere.Rete.SiConoscono(3, 4), Is.EqualTo(pace));
            }
        }

        [Test]
        public void StoriaLavoro_AlTerzoMomento_LeSceltePossibili_OLasciarlaAndare_EMilitantePiu15()
        {
            Partita p = Vuota4();
            I(p, 0).PassaA(Io, p.SettimanaInCorso);
            p.ApriEvento(TipoEvento.StoriaLavoro);
            int id = p.EventoInAttesa.Abitante.Value;
            Scegli(p, SceltaEvento.NonAdesso);
            p.ApriEvento(TipoEvento.StoriaLavoro);
            Scegli(p, SceltaEvento.LasciarlaScegliere);
            p.ApriEvento(TipoEvento.StoriaLavoro);
            Evento e = p.EventoInAttesa;
            Assert.That(e.Mostrate, Is.EqualTo(new[] { SceltaEvento.LasciarlaAndare }), "mai avuti uomini, nessun posto, non ti segue");
            p.Scegli(SceltaEvento.LasciarlaAndare);

            Partita q = Vuota4();
            q.ApriEvento(TipoEvento.StoriaLavoro);
            id = q.EventoInAttesa.Abitante.Value;
            Scegli(q, SceltaEvento.AiutarlaSubito);
            q.ApriEvento(TipoEvento.StoriaLavoro);
            Scegli(q, SceltaEvento.Controfferta);
            A(q, id).Imposta(Grandezza.Sostegno, Io, 70);
            Assume.That(q.PosizioneDi(A(q, id)).Segue(Io), Is.True);
            q.ApriEvento(TipoEvento.StoriaLavoro);
            Assert.That(q.EventoInAttesa.Mostrate, Is.EqualTo(new[] { SceltaEvento.FarneUnaMilitante, SceltaEvento.LasciarlaAndare }));
            Scegli(q, SceltaEvento.FarneUnaMilitante);
            Assert.AreEqual(85, A(q, id).Sostegno(Io), 1e-6, "70 + 15");
        }

        [Test]
        public void Storie_SenzaInterruttore_NonCominciano()
        {
            Partita p = Vuota4(new ParametriSimulazione { StoriePossibili = false });
            Assert.Throws<System.InvalidOperationException>(() => p.ApriEvento(TipoEvento.StoriaFamiglie));
            var q = new Partita(new ImpostazioniPartita(5, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione { StoriePossibili = false });
            while (q.Esito == EsitoPartita.InCorso)
            {
                while (q.EventoInAttesa != null && q.Esito == EsitoPartita.InCorso)
                {
                    Assert.That(Partita.EStoria(q.EventoInAttesa.Tipo), Is.False);
                    q.Scegli(Gratuita(q.EventoInAttesa));
                }

                if (q.Esito == EsitoPartita.InCorso) q.AvanzaScatto();
            }
        }
    }
}
