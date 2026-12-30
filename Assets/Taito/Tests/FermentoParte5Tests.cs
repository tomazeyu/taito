using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Fermento, parte 5: uomini legati agli isolati, la reazione piu' forte del rivale, il rivale usa le novita'.</summary>
    public class FermentoParte5Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];
        private static Abitante A(Partita p, int id) => p.Quartiere.Abitanti[id];

        private static List<AzioneFatta> DelRivale(Partita p) => p.Azioni.Where(a => a.Azione.Chi == Lui).ToList();

        private static Partita Vuota5(TipoRivale rivale = TipoRivale.BandaDelMercato, ParametriSimulazione par = null)
        {
            Partita p = VuotaCon(par ?? new ParametriSimulazione(), rivale);
            p.Comportamento = null;
            p.Fazione(Io).Denaro = 1000;
            p.Fazione(Io).Tempo = 20;
            return p;
        }

        private static void Fai(Partita p, Azione azione)
        {
            p.Fazione(Io).Tempo = 20;
            EsitoAzione esito = p.Esegui(azione);
            Assert.That(esito.Fatta, Is.True, $"{azione}: {esito.Motivo}");
        }

        private static void Tieni(Partita p, params int[] isolati)
        {
            foreach (int b in isolati)
            {
                I(p, b).PassaA(Io, p.SettimanaInCorso);
                Seguono(p, b, Io, 8);
                foreach (Abitante a in I(p, b).Abitanti) a.Incontra(Io);
            }
        }

        /// <summary>Le settimane passano e gli isolati dati restano tuoi.</summary>
        private static void Settimane(Partita p, int n, params int[] tenuti)
        {
            for (int i = 0; i < n; i++)
            {
                foreach (int b in tenuti) Seguono(p, b, Io, 8);
                Avanza(p, 1);
            }

            Assert.AreEqual(EsitoPartita.InCorso, p.Esito);
        }

        /// <summary>La banda tiene l'isolato 8 (confina con 5 e 7) con un uomo.</summary>
        private static Partita Banda(ParametriSimulazione par = null)
        {
            Partita p = Vuota5(TipoRivale.BandaDelMercato, par);
            I(p, 8).PassaA(Lui);
            I(p, 8).ImpostaUomini(Lui, 1);
            Temono(p, 8, Lui, 10);
            return p;
        }

        /// <summary>L'attivista rivale tiene l'isolato 8 con 7 seguaci.</summary>
        private static Partita Attivista(ParametriSimulazione par = null)
        {
            Partita p = Vuota5(TipoRivale.AttivistaRivale, par);
            I(p, 8).PassaA(Lui);
            Seguono(p, 8, Lui, 7);
            foreach (Abitante a in I(p, 8).Abitanti) a.Incontra(Lui);
            return p;
        }

        /// <summary>Tieni gli isolati da 0 a "fino" (nessuno confina con l'8): l'ultimo, con 5 seguaci su 10, e' il piu' debole.</summary>
        private static void IsolatiTuoi(Partita p, int fino)
        {
            for (int b = 0; b <= fino; b++)
            {
                I(p, b).PassaA(Io);
                Seguono(p, b, Io, b == fino ? 5 : 8);
            }
        }

        // --- 5a: uomini legati agli isolati ---

        [Test]
        public void Limite_TreDiBase_TrePerIsolato_DueConIlCampo_TreInPiuConIlCovo()
        {
            Partita p = Vuota5();
            Assert.AreEqual(3, p.LimiteUomini(Io));
            Tieni(p, 0, 1);
            Assert.AreEqual(9, p.LimiteUomini(Io));

            Fai(p, Azione.Costruisci(Io, TipoAzione.CampoSportivoAPagamento, 0));
            Settimane(p, 3, 0, 1);
            Assert.That(p.Aperto(I(p, 0), TipoEdificio.CampoSportivo), Is.True);
            Assert.AreEqual(8, p.LimiteUomini(Io), "dove c'e' un campo sportivo, 2");

            I(p, 1).ImpostaUomini(Io, 2);
            Fai(p, Azione.Costruisci(Io, TipoAzione.Covo, 1));
            Settimane(p, 2, 0, 1);
            Assert.That(p.Aperto(I(p, 1), TipoEdificio.Covo), Is.True);
            Assert.AreEqual(11, p.LimiteUomini(Io), "3 in piu' con il covo");

            Partita senza = Vuota5(par: new ParametriSimulazione { UominiLegatiAgliIsolati = false });
            Assert.AreEqual(int.MaxValue, senza.LimiteUomini(Io), "spenta: nessun limite");
        }

        [Test]
        public void Reclutare_OltreIlLimite_Rifiutato()
        {
            Partita p = Vuota5();
            p.Fazione(Io).UominiNonAssegnati = 3;
            Assert.AreEqual(MotivoRifiuto.TroppiUomini, p.PuoFare(Azione.Reclutare(Io)));
            p.Fazione(Io).UominiNonAssegnati = 2;
            Fai(p, Azione.Reclutare(Io));

            Partita senza = Vuota5(par: new ParametriSimulazione { UominiLegatiAgliIsolati = false });
            senza.Fazione(Io).UominiNonAssegnati = 3;
            Assert.AreEqual(MotivoRifiuto.Nessuno, senza.PuoFare(Azione.Reclutare(Io)));
        }

        [Test]
        public void OltreIlLimite_PerdeUnUomoASettimana_PrimaQuelliLiberi()
        {
            Partita p = Vuota5();
            Tieni(p, 0);
            I(p, 0).ImpostaUomini(Io, 3);
            p.Fazione(Io).UominiNonAssegnati = 5; // 8 su 6
            Settimane(p, 1, 0);
            Assert.AreEqual(4, p.Fazione(Io).UominiNonAssegnati, "prima uno libero");
            Assert.AreEqual(3, I(p, 0).Uomini(Io));
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.UomoOltreIlLimite && f.Fazione == Io && f.Quanti == 6),
                Is.True, "in cronaca, con il limite");

            Settimane(p, 1, 0);
            Assert.AreEqual(6, p.UominiTotali(Io), "uno a settimana");
            Settimane(p, 1, 0);
            Assert.AreEqual(6, p.UominiTotali(Io), "al limite si ferma");
        }

        [TestCase(8, 8)]
        [TestCase(10, 4)]
        [TestCase(12, 2)]
        public void Banda_Recluta_SeLeRestanoGliStipendiDelleSettimane(int tempoRivale, int settimane)
        {
            var par = new ParametriSimulazione { RivaleUsaLeNovita = false, RivaleUsaICrediti = false };
            int serve = par.CostoUomo + 2 * par.StipendioUomo * settimane;
            foreach (int denaro in new[] { serve, serve - 1 })
            {
                Partita p = VuotaCon(par, TipoRivale.BandaDelMercato, tempoRivale: tempoRivale);
                p.Comportamento = null;
                I(p, 8).PassaA(Lui);
                I(p, 8).ImpostaUomini(Lui, 1);
                Temono(p, 8, Lui, 10);
                p.Fazione(Lui).Denaro = denaro;
                new ComportamentoRivale().Agisci(p);
                Assert.AreEqual(denaro == serve ? 2 : 1, p.UominiTotali(Lui), $"{denaro} crediti, {settimane} settimane");
            }
        }

        [Test]
        public void Banda_AlLimite_NonRecluta()
        {
            Partita p = Banda(new ParametriSimulazione { RivaleUsaLeNovita = false, Rinforzi = false }); // rinforzi: RivaleVivoTests
            p.Fazione(Lui).UominiNonAssegnati = 5; // 6 su 6
            p.Fazione(Lui).Denaro = 5000;
            new ComportamentoRivale().Agisci(p);
            Assert.AreEqual(6, p.UominiTotali(Lui));
            Assert.That(DelRivale(p).Any(a => a.Azione.Tipo == TipoAzione.Reclutare && a.Fatta), Is.False);
        }

        // --- 5b: la reazione piu' forte ---

        [Test]
        public void Reazione_AQuattroLAnnuncia_ACinqueComincia()
        {
            Partita p = Banda();
            IsolatiTuoi(p, 3);
            var banda = new ComportamentoRivale();
            banda.Agisci(p);
            Assert.AreEqual(3, p.IsolatoAnnunciatoDalRivale, "il tuo isolato piu' debole");
            Assert.IsNull(p.IsolatoDellaReazione);
            Assert.That(p.Voci.Any(v => v.Isolato == 3), Is.True, "una voce");
            Assert.That(p.FattiSituazioni.Count(f => f.Tipo == TipoFattoSituazione.ReazioneAnnunciata && f.Isolato == 3), Is.EqualTo(1));

            I(p, 4).PassaA(Io);
            Seguono(p, 4, Io, 8);
            banda.Agisci(p);
            Assert.AreEqual(3, p.IsolatoDellaReazione, "resta lo stesso");
            Assert.IsNull(p.IsolatoAnnunciatoDalRivale);
            Assert.That(p.FattiSituazioni.Count(f => f.Tipo == TipoFattoSituazione.ReazioneForte && f.Isolato == 3), Is.EqualTo(1));

            Partita senza = Banda(new ParametriSimulazione { ReazioneForte = false });
            IsolatiTuoi(senza, 3);
            new ComportamentoRivale().Agisci(senza);
            Assert.IsNull(senza.IsolatoAnnunciatoDalRivale);
        }

        [Test]
        public void Reazione_Banda_UominiEUnaPunizioneSulTuoIsolatoPiuDebole()
        {
            Partita p = Banda(new ParametriSimulazione { RivaleUsaLeNovita = false, ReazioneMisurataBanda = false }); // quella di prima di T73
            p.Fazione(Lui).UominiNonAssegnati = 3;
            p.Fazione(Lui).Denaro = 1000;
            IsolatiTuoi(p, 4);
            new ComportamentoRivale().Agisci(p);

            Assert.AreEqual(4, p.IsolatoDellaReazione);
            Assert.That(I(p, 4).Uomini(Lui), Is.GreaterThanOrEqualTo(3), "tutti gli uomini liberi");
            Assert.That(DelRivale(p).Count(a => a.Fatta && a.Azione.Tipo == TipoAzione.PunizioneEsemplare
                                                && A(p, a.Azione.Bersaglio).Isolato == 4), Is.EqualTo(1), "una punizione");
            Assert.That(DelRivale(p).Count(a => a.Fatta && a.Azione.Tipo == TipoAzione.Intimidire && A(p, a.Azione.Bersaglio).Isolato == 4),
                Is.GreaterThan(p.Parametri.IntimidazioniPerAllargarsi), "intimidazioni finche' ha tempo");
            Assert.That(p.Fazione(Lui).Tempo, Is.LessThan(p.Parametri.TempoAzione), "niente tempo regalato: lo usa tutto");
        }

        [Test]
        public void Reazione_Attivista_AssembleaPoiFestaOVolantiniPoiParla()
        {
            Partita p = Attivista(new ParametriSimulazione { RivaleUsaLeNovita = false, ReazioneMisurataAttivista = false }); // quella di prima di T73
            p.Fazione(Lui).Denaro = 1000;
            IsolatiTuoi(p, 4);
            foreach (Abitante a in I(p, 4).Abitanti) a.Incontra(Lui);
            for (int i = 5; i < 8; i++) I(p, 4).Abitanti[i].Imposta(Grandezza.Sostegno, Lui, p.Parametri.SogliaSostegnoAssemblea);
            new ComportamentoRivale().Agisci(p);

            List<AzioneFatta> sue = DelRivale(p);
            Assert.AreEqual(TipoAzione.Assemblea, sue[0].Azione.Tipo, "prima l'assemblea");
            Assert.AreEqual(4, sue[0].Azione.Bersaglio);
            Assert.That(new[] { TipoAzione.FestaDiQuartiere, TipoAzione.Volantini }, Has.Member(sue[1].Azione.Tipo));
            Assert.AreEqual(4, sue[1].Azione.Bersaglio);
            Assert.That(sue.Count(a => a.Fatta && a.Azione.Tipo == TipoAzione.Parlare && A(p, a.Azione.Bersaglio).Isolato == 4),
                Is.GreaterThan(0), "poi parla");
        }

        // --- 5c: il rivale usa le novita' ---

        [Test]
        public void Sindacato_LAssembleaDellAttivistaDoveHaiDipendenti_RancoreVersoDiTe()
        {
            double Rancore(bool acceso)
            {
                Partita p = Attivista(new ParametriSimulazione { RivaleUsaLeNovita = acceso, SindacatoPerTutti = acceso });
                Abitante dipendente = I(p, 5).Abitanti[9];
                dipendente.Impiego = Impiego.Dipendente;
                dipendente.ImpiegoDi = Io;
                Abitante viene = I(p, 5).Abitanti[0];
                viene.Imposta(Grandezza.Sostegno, Lui, 80);
                viene.Incontra(Lui);
                p.Fazione(Lui).Tempo = 20;
                Assert.That(p.Esegui(Azione.Assemblea(Lui, 5)).Fatta, Is.True);
                Assert.That(p.Assemblee.Last().Partecipanti, Has.Member(viene.Id));
                return viene.Rancore(Io);
            }

            Assert.AreEqual(Rancore(false) + new ParametriSimulazione().RancoreSindacato, Rancore(true), 1e-9);
        }

        [Test]
        public void Attivista_FaLaFestaQuandoHaICrediti_ETiPortaViaUnUomo()
        {
            Partita p = Attivista();
            p.Fazione(Lui).Denaro = 1000;
            new ComportamentoRivale().Agisci(p);
            Assert.That(DelRivale(p).Any(a => a.Fatta && a.Azione.Tipo == TipoAzione.FestaDiQuartiere && a.Azione.Bersaglio == 8),
                Is.True, "la festa nel suo isolato");

            Partita conUomo = Attivista();
            conUomo.Fazione(Lui).Denaro = 1000;
            I(conUomo, 8).ImpostaUomini(Io, 1);
            new ComportamentoRivale().Agisci(conUomo);
            Assert.That(DelRivale(conUomo).Any(a => a.Fatta && a.Azione.Tipo == TipoAzione.PortareViaUnUomo && a.Azione.Bersaglio == 8),
                Is.True, "prima ti porta via l'uomo dove lo seguono");

            // Senza i crediti che avanzano (rivale vivo 1c), conta solo la soglia di 5c.
            Partita povero = Attivista(new ParametriSimulazione { RivaleUsaICrediti = false });
            povero.Fazione(Lui).Denaro = povero.Parametri.CostoFesta + povero.Parametri.CreditiRestantiNovitaRivale - 1;
            new ComportamentoRivale().Agisci(povero);
            Assert.That(DelRivale(povero).Any(a => a.Azione.Tipo == TipoAzione.FestaDiQuartiere), Is.False, "senza i crediti, niente festa");
        }

        [Test]
        public void Banda_CostruisceIlCovo_EApreUnaCopertura()
        {
            Partita p = Banda();
            I(p, 8).ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Denaro = 1000;
            var banda = new ComportamentoRivale();
            banda.Agisci(p);
            Assert.That(DelRivale(p).Any(a => a.Fatta && a.Azione.Tipo == TipoAzione.Covo && a.Azione.Bersaglio == 8), Is.True, "il covo");
            Assert.That(DelRivale(p).Any(a => a.Fatta && (a.Azione.Tipo == TipoAzione.ApriBancarella || a.Azione.Tipo == TipoAzione.ApriBottega)),
                Is.True, "una bancarella o una bottega");
        }

        [Test]
        public void Spente_IlRivaleNonUsaLeNovita()
        {
            Partita p = Banda(new ParametriSimulazione { RivaleUsaLeNovita = false });
            I(p, 8).ImpostaUomini(Lui, 2);
            p.Fazione(Lui).Denaro = 1000;
            new ComportamentoRivale().Agisci(p);
            Assert.That(DelRivale(p).Any(a => a.Azione.Tipo == TipoAzione.Covo || a.Azione.Tipo == TipoAzione.ApriBancarella
                                              || a.Azione.Tipo == TipoAzione.CorrompereLaPolizia), Is.False);
        }
    }
}
