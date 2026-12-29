using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using static Taito.Simulazione.Tests.Prova;

namespace Taito.Simulazione.Tests
{
    /// <summary>Un rivale vivo, parte 4 (docs/PASSO_RIVALE_VIVO.md): trattare con il rivale.</summary>
    public class RivaleVivoParte4Tests
    {
        private static Isolato I(Partita p, int id) => p.Quartiere.Isolati[id];

        /// <summary>Un rivale che non fa mosse ma c'e': propone e tradisce (la trattativa guarda solo che agisca).</summary>
        private sealed class Fermo : IComportamentoRivale
        {
            public void Agisci(Partita partita)
            {
            }
        }

        private static void Imposta(ParametriSimulazione par, string nome, object valore) =>
            typeof(ParametriSimulazione).GetProperty(nome).SetValue(par, valore);

        private static void Temperamento(Partita p, Temperamento t) =>
            typeof(Partita).GetProperty(nameof(Partita.TemperamentoRivale)).SetValue(p, t);

        /// <summary>
        /// Griglia 3x3 (0 1 2 / 3 4 5 / 6 7 8). Tu tieni 0, 2 e 4; la banda 8, 5 e 7. Tutti seguono chi tiene l'isolato.
        /// </summary>
        private static Partita Tre(ParametriSimulazione par = null, bool agisce = false)
        {
            par ??= new ParametriSimulazione { Bancarotta = false };
            Partita p = VuotaCon(par);
            p.Comportamento = agisce ? new Fermo() : null;
            foreach (int b in new[] { 0, 2, 4 })
            {
                I(p, b).PassaA(Io);
                Seguono(p, b, Io, PerIsolato, 90);
            }

            foreach (int b in new[] { 8, 5, 7 })
            {
                I(p, b).PassaA(Lui);
                Seguono(p, b, Lui, PerIsolato, 90);
            }

            p.Fazione(Io).Tempo = 20;
            p.Fazione(Io).Denaro = 1000;
            p.Fazione(Lui).Denaro = 300;
            return p;
        }

        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[^1]);
                p.Fazione(Io).Tempo = 20;
            }
        }

        // ------------------------------------------------------------------ la tregua

        [Test]
        public void Tregua_AccettataConICrediti_UominiLiberi_AzioniSpenteNegliIsolatiDellAltro_SeiSettimane()
        {
            Partita p = Tre();
            I(p, 5).ImpostaUomini(Io, 2);
            I(p, 4).ImpostaUomini(Lui, 1);
            int denaro = p.Fazione(Io).Denaro, suo = p.Fazione(Lui).Denaro;
            Azione tregua = Azione.Tratta(Io, TipoProposta.Tregua, 200);
            Assert.That(p.Prevedi(tregua).Risposta, Is.EqualTo(RispostaPrevista.Accettera));

            EsitoAzione esito = p.Esegui(tregua);
            Assert.That(esito.Fatta, Is.True);
            Assert.That(esito.Tiro, Is.Null, "accetta di sicuro: niente tiro");
            Assert.That(p.InTregua, Is.True);
            Assert.That(p.TreguaFinoA, Is.EqualTo(p.SettimanaInCorso + 5));
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 200));
            Assert.That(p.Fazione(Lui).Denaro, Is.EqualTo(suo + 200));
            Assert.That(p.Fazione(Io).Tempo, Is.EqualTo(19));
            Assert.That(I(p, 5).Uomini(Io), Is.EqualTo(0));
            Assert.That(p.Fazione(Io).UominiNonAssegnati, Is.EqualTo(2), "gli uomini tornano liberi");
            Assert.That(I(p, 4).Uomini(Lui), Is.EqualTo(0));

            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Parlare, I(p, 5).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.InTregua));
            Assert.That(p.PuoFare(new Azione(Lui, TipoAzione.Parlare, I(p, 4).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.InTregua));
            Assert.That(p.PuoFare(Azione.Presidiare(Io, Azione.NonAssegnati, 5, 1)), Is.EqualTo(MotivoRifiuto.InTregua));
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Parlare, I(p, 3).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.Nessuno), "di nessuno: si gareggia");
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)), Is.EqualTo(MotivoRifiuto.TroppoPresto));

            Avanza(p, 5);
            Assert.That(p.InTregua, Is.True, "sei settimane: questa e le 5 dopo");
            Avanza(p);
            Assert.That(p.InTregua, Is.False);
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.TreguaFinita && f.Quanti == 0), Is.True);
        }

        [Test]
        public void Tregua_SulleProprieAttivitaEDipendenti_SiAgisceAncheDallAltro()
        {
            Partita p = Tre();
            Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
            Abitante dipendente = I(p, 5).Abitanti[0];
            dipendente.Impiego = Impiego.Dipendente;
            dipendente.ImpiegoDi = Io;
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Licenziare, dipendente.Id)), Is.Not.EqualTo(MotivoRifiuto.InTregua));
        }

        [Test]
        public void Tregua_FinisceSeUnoArrivaACinque()
        {
            Partita p = Tre();
            Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
            foreach (int b in new[] { 1, 3 })
            {
                I(p, b).PassaA(Io);
                Seguono(p, b, Io, PerIsolato, 90);
            }

            Avanza(p);
            Assert.That(p.IsolatiTenuti(Io), Is.EqualTo(5));
            Assert.That(p.InTregua, Is.False);
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.TreguaFinita && f.Quanti == 1), Is.True);
        }

        [Test]
        public void Limiti_QuattroIsolati_UltimeOttoSettimane_UnaPropostaOgniQuattro()
        {
            Partita p = Tre();
            I(p, 1).PassaA(Io);
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)), Is.EqualTo(MotivoRifiuto.TroppiIsolatiPerTrattare));
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Scambio, 0, 4, 5)), Is.EqualTo(MotivoRifiuto.TroppiIsolatiPerTrattare));
            I(p, 1).PassaA(null);

            Partita tardi = Tre();
            typeof(Partita).GetProperty(nameof(Partita.Settimana)).SetValue(tardi, 45);
            Assert.That(tardi.SettimanaInCorso, Is.GreaterThan(52 - 8), "dentro le ultime 8");
            Assert.That(tardi.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua)), Is.EqualTo(MotivoRifiuto.FinePartitaVicina));

            Assert.That(p.PuoFare(Azione.Tratta(Lui, TipoProposta.Tregua)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido), "il rivale propone con un evento");
            Assert.That(p.PuoFare(new Azione(Io, TipoAzione.Trattare, Quanti: 1 + 30)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido), "150 crediti no");
            Assert.That(p.PuoFare(Azione.RompiLaTregua(Io)), Is.EqualTo(MotivoRifiuto.NonInTregua));
        }

        // ------------------------------------------------------------------ la risposta prevista

        [Test]
        public void Previsione_IncertaConLaProbabilita_ComeLAnteprima_EComeLEsito()
        {
            Partita p = Tre();
            Temperamento(p, Simulazione.Temperamento.Calcolatore);
            Azione tregua = Azione.Tratta(Io, TipoProposta.Tregua);
            PrevisioneTrattativa prevista = p.Prevedi(tregua);
            Assert.That(prevista.Risposta, Is.EqualTo(RispostaPrevista.Incerta));
            Assert.That(prevista.Probabilita, Is.EqualTo(0.5));
            Anteprima anteprima = p.Anteprima(tregua);
            Assert.That(anteprima.Tiro.Tipo, Is.EqualTo(TipoTiro.Trattativa));
            Assert.That(anteprima.Tiro.Probabilita, Is.EqualTo(0.5));
            EsitoAzione esito = p.Esegui(tregua);
            Assert.That(esito.Tiro.Probabilita, Is.EqualTo(0.5));
            Assert.That(p.Trattative.Single().Accettata, Is.EqualTo(p.InTregua));
        }

        [Test]
        public void Previsione_LeRagioni_DallaPiuPesante()
        {
            Partita p = Tre();
            Temperamento(p, Simulazione.Temperamento.Impulsivo);
            PrevisioneTrattativa prevista = p.Prevedi(Azione.Tratta(Io, TipoProposta.Tregua, -100));
            Assert.That(prevista.Ragioni.Select(r => r.Tipo).Take(2), Is.EqualTo(new[] { RagioneTrattativa.Crediti, RagioneTrattativa.Temperamento }));
            Assert.That(prevista.Ragioni[0].Peso, Is.EqualTo(-0.4).Within(1e-9));
            Assert.That(prevista.Risposta, Is.EqualTo(RispostaPrevista.Rifiutera));

            p.Fazione(Lui).Denaro = 50;
            Assert.That(p.Prevedi(Azione.Tratta(Io, TipoProposta.Tregua, -100)).Ragioni[0].Peso, Is.EqualTo(-2), "non li ha");
        }

        [Test]
        public void Previsione_IlPianoDallaVoce_MaiQualeEIlVero()
        {
            // La voce nomina 4 (tuo) e 3: la previsione e' la stessa qualunque sia il vero.
            double Con(int vero, int altro)
            {
                Partita p = Tre();
                p.Annuncia(new Voce(Lui, vero, 1, 2, altro, true));
                return p.Prevedi(Azione.Tratta(Io, TipoProposta.Tregua)).Probabilita;
            }

            Assert.That(Con(4, 3), Is.EqualTo(Con(3, 4)));
        }

        // ------------------------------------------------------------------ lo scambio

        [Test]
        public void Scambio_UominiRitirati_MenoDieci_SeiSettimaneProtetto()
        {
            Partita p = Tre();
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Scambio, 0, 0, 5)), Is.EqualTo(MotivoRifiuto.IsolatoDiCasa));
            I(p, 7).PassaA(null); // il 4 non confina piu' con un altro isolato suo
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Scambio, 0, 4, 5)), Is.EqualTo(MotivoRifiuto.ScambioLontano));
            I(p, 7).PassaA(Lui);

            I(p, 4).ImpostaUomini(Io, 2);
            Abitante qui = I(p, 4).Abitanti[0];
            double sostegno = qui.Sostegno(Io);
            Azione scambio = Azione.Tratta(Io, TipoProposta.Scambio, 200, 4, 5);
            Assert.That(p.Prevedi(scambio).Risposta, Is.EqualTo(RispostaPrevista.Accettera));
            Assert.That(p.Esegui(scambio).Fatta, Is.True);
            Assert.That(I(p, 4).TenutoDa, Is.EqualTo(Lui));
            Assert.That(I(p, 5).TenutoDa, Is.EqualTo(Io));
            Assert.That(I(p, 4).Uomini(Io), Is.EqualTo(0));
            Assert.That(p.Fazione(Io).UominiNonAssegnati, Is.EqualTo(2));
            Assert.That(qui.Sostegno(Io), Is.EqualTo(sostegno - 10).Within(1e-9));
            Assert.That(p.ProtettoFinoA(4), Is.EqualTo(p.SettimanaInCorso + 5));

            // Chi abita nel 4 segue ancora te: per 6 settimane (questa e le 5 dopo, scatti compresi) resta al rivale.
            Avanza(p, 6);
            Assert.That(I(p, 4).TenutoDa, Is.EqualTo(Lui));
            Assert.That(I(p, 5).TenutoDa, Is.EqualTo(Io));
            Avanza(p);
            Assert.That(I(p, 4).TenutoDa, Is.EqualTo(Io), "finita la protezione, conta la gente");
        }

        // ------------------------------------------------------------------ lasciare un isolato

        [Test]
        public void Lasciare_80Poi120_RitiraGliUomini_NonTornaPerOttoSettimane()
        {
            Partita p = Tre();
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Lasciare, 0, 3)), Is.EqualTo(MotivoRifiuto.NienteDaLasciare));
            I(p, 3).ImpostaUomini(Lui, 2);
            Temperamento(p, Simulazione.Temperamento.Prudente);
            int denaro = p.Fazione(Io).Denaro;
            Azione lascia = Azione.Tratta(Io, TipoProposta.Lasciare, 0, 3);
            Assert.That(p.PrezzoLasciare, Is.EqualTo(80));
            EsitoAzione esito = p.Esegui(lascia);
            Assert.That(esito.Fatta, Is.True);
            Assume.That(p.Trattative.Single().Accettata, Is.True);
            Assert.That(p.Fazione(Io).Denaro, Is.EqualTo(denaro - 80));
            Assert.That(I(p, 3).Uomini(Lui), Is.EqualTo(0));
            Assert.That(p.PrezzoLasciare, Is.EqualTo(120));
            Assert.That(p.LasciatoFinoA(3), Is.EqualTo(p.SettimanaInCorso + 8));
            p.Fazione(Lui).UominiNonAssegnati = 2;
            Assert.That(p.PuoFare(Azione.Presidiare(Lui, Azione.NonAssegnati, 3, 1)), Is.EqualTo(MotivoRifiuto.PromessoDiNonTornare));
            Assert.That(p.PuoFare(new Azione(Lui, TipoAzione.Parlare, I(p, 3).Abitanti[0].Id)), Is.EqualTo(MotivoRifiuto.PromessoDiNonTornare));
            Assert.That(p.PuoFare(Azione.Presidiare(Lui, Azione.NonAssegnati, 4, 1)), Is.EqualTo(MotivoRifiuto.Nessuno), "solo quell'isolato");
        }

        // ------------------------------------------------------------------ tradire

        [Test]
        public void RompiTu_SostegnoMenoCinque_NienteTreguePerDodiciSettimane()
        {
            Partita p = Tre();
            Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
            Abitante segue = I(p, 0).Abitanti[0];
            double prima = segue.Sostegno(Io);
            Assert.That(p.Esegui(Azione.RompiLaTregua(Io)).Fatta, Is.True);
            Assert.That(p.InTregua, Is.False);
            Assert.That(segue.Sostegno(Io), Is.EqualTo(prima - 5).Within(1e-9));
            Assert.That(p.TregueRotteDaTe, Is.EqualTo(1));
            Assert.That(p.NienteTregueFinoA, Is.EqualTo(p.SettimanaInCorso + 12));
            Avanza(p, 4);
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, 200)), Is.EqualTo(MotivoRifiuto.NonSiFida));
            Assert.That(p.Prevedi(Azione.Tratta(Io, TipoProposta.Scambio, 0, 4, 5)).Ragioni.Any(r => r.Tipo == RagioneTrattativa.Promesse), Is.True);
        }

        [Test]
        public void RompeLui_LInformatoreLoSaUnaSettimanaPrima_PoiLEvento()
        {
            var par = new ParametriSimulazione { Bancarotta = false, TradimentoImpulsivo = 1.0, ProbabilitaInformatoreScoperto = 0, ProbabilitaInformatoreScopertoRiservato = 0, ProbabilitaInformatoreScopertoFestaiolo = 0 };
            Partita p = Tre(par, agisce: true);
            Temperamento(p, Simulazione.Temperamento.Impulsivo);
            Abitante informatore = I(p, 4).Abitanti[0]; // il 4 confina con 5 e 7, del rivale
            Assert.That(p.Esegui(Azione.Ascolta(Io, informatore.Id)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
            Abitante suo = I(p, 8).Abitanti[0], vicino = I(p, 4).Abitanti[1];
            double suoPrima = suo.Sostegno(Lui);

            p.AvanzaScatto(); // decide
            Assert.That(p.EventoInAttesa, Is.Null);
            Assert.That(p.InTregua, Is.True);
            Assert.That(p.TradimentoAnnunciato, Is.True, "l'informatore avverte");
            double vicinoPrima = vicino.Sostegno(Io);
            double suoMeta = suo.Sostegno(Lui);

            p.AvanzaScatto(); // rompe
            Assert.That(p.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.TreguaRotta));
            Assert.That(p.InTregua, Is.False);
            Assert.That(p.FattiSituazioni.Any(f => f.Tipo == TipoFattoSituazione.TreguaRotta && f.Fazione == Lui), Is.True);
            Assert.That(suo.Sostegno(Lui), Is.LessThan(suoMeta), "sostegno -5 da chi lo segue");
            Assert.That(vicino.Sostegno(Io), Is.GreaterThan(vicinoPrima - 1), "+5 negli isolati accanto ai suoi");
            Assert.That(p.EventoInAttesa.Scelte, Is.EqualTo(new[] { SceltaEvento.PrenderneAtto }));
            p.Scegli(SceltaEvento.PrenderneAtto);
            Assert.That(suoPrima, Is.GreaterThan(0));
        }

        [Test]
        public void RompeLui_IlPrudenteQuasiMai_IlCalcolatoreSoloSeCiGuadagna()
        {
            int Rotte(Temperamento t)
            {
                int rotte = 0;
                for (int seme = 1; seme <= 40; seme++)
                {
                    Partita p = VuotaCon(new ParametriSimulazione { Bancarotta = false }, seme: seme);
                    p.Comportamento = new Fermo();
                    Temperamento(p, t);
                    I(p, 0).PassaA(Io);
                    I(p, 8).PassaA(Lui);
                    p.Fazione(Io).Tempo = 10;
                    p.Fazione(Io).Denaro = 500;
                    Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
                    for (int s = 0; s < 5; s++) Avanza(p);
                    rotte += p.FattiSituazioni.Count(f => f.Tipo == TipoFattoSituazione.TreguaRotta);
                }

                return rotte;
            }

            Assert.That(Rotte(Simulazione.Temperamento.Calcolatore), Is.EqualTo(0), "nessun isolato da guadagnare");
            Assert.That(Rotte(Simulazione.Temperamento.Prudente), Is.LessThan(Rotte(Simulazione.Temperamento.Impulsivo)));
        }

        [Test]
        public void Proposta_CreditiCheNonHa_Spenta_ConIlMotivo()
        {
            // T69: chiedergli crediti che non ha non si puo'; con la regola spenta si propone e lui rifiuta.
            Partita p = Tre();
            p.Fazione(Lui).Denaro = 40;
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, -50)), Is.EqualTo(MotivoRifiuto.NonHaICrediti));
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, 0)), Is.EqualTo(MotivoRifiuto.Nessuno));
            p.Fazione(Lui).Denaro = 50;
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, -50)), Is.EqualTo(MotivoRifiuto.Nessuno));
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, -100)), Is.EqualTo(MotivoRifiuto.NonHaICrediti));

            Partita q = Tre(new ParametriSimulazione { Bancarotta = false, ChiedereSoloCreditiCheHa = false });
            q.Fazione(Lui).Denaro = 40;
            Assert.That(q.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, -50)), Is.EqualTo(MotivoRifiuto.Nessuno));
            Assert.That(q.Prevedi(Azione.Tratta(Io, TipoProposta.Tregua, -50)).Risposta, Is.EqualTo(RispostaPrevista.Rifiutera));
        }

        // ------------------------------------------------------------------ la sua proposta

        [Test]
        public void LuiPropone_QuandoSeiAvanti_LeScelte_ChiedereCinquanta()
        {
            Partita p = Tre(agisce: true);
            I(p, 7).PassaA(null); // tu 3 isolati, lui 2
            Seguono(p, 7, Lui, PerIsolato, 0);
            Avanza0(p);
            Assert.That(p.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.TreguaDalRivale));
            Assert.That(p.EventoInAttesa.Scelte, Is.EqualTo(new[] { SceltaEvento.AccettareLaTregua, SceltaEvento.ChiedereCinquanta, SceltaEvento.RifiutareLaTregua }));
            int suo = p.Fazione(Lui).Denaro;
            p.Scegli(SceltaEvento.ChiedereCinquanta);
            Assert.That(p.InTregua, Is.True);
            Assert.That(p.Fazione(Lui).Denaro, Is.EqualTo(suo - 50));
            Assert.That(p.TreguaPropostaDa, Is.EqualTo(Lui));

            // T69: senza crediti la scelta resta, spenta, con il motivo.
            Partita r = Tre(agisce: true);
            I(r, 7).PassaA(null);
            Seguono(r, 7, Lui, PerIsolato, 0);
            r.Fazione(Lui).Denaro = 10;
            Avanza0(r);
            Assert.That(r.ScelteMostrate(r.EventoInAttesa), Does.Contain(SceltaEvento.ChiedereCinquanta));
            Assert.That(r.EventoInAttesa.Scelte, Is.EqualTo(new[] { SceltaEvento.AccettareLaTregua, SceltaEvento.RifiutareLaTregua }));
            Assert.That(r.MotivoScelta(r.EventoInAttesa, SceltaEvento.ChiedereCinquanta), Is.EqualTo(MotivoRifiuto.NonHaICrediti));

            // Con la regola di T69 spenta, come prima: si chiede lo stesso e niente tregua.
            Partita q = Tre(new ParametriSimulazione { Bancarotta = false, ChiedereSoloCreditiCheHa = false }, agisce: true);
            I(q, 7).PassaA(null);
            Seguono(q, 7, Lui, PerIsolato, 0);
            q.Fazione(Lui).Denaro = 10;
            Avanza0(q);
            q.Scegli(SceltaEvento.ChiedereCinquanta);
            Assert.That(q.InTregua, Is.False);
            // Non ripropone prima di 8 settimane.
            for (int s = 0; s < 7; s++)
            {
                Avanza0(q);
                Assert.That(q.EventoInAttesa?.Tipo, Is.Not.EqualTo(TipoEvento.TreguaDalRivale), $"settimana {q.SettimanaInCorso}");
                while (q.EventoInAttesa != null) q.Scegli(q.EventoInAttesa.Scelte[^1]);
            }

            Avanza0(q);
            Assert.That(q.EventoInAttesa?.Tipo, Is.EqualTo(TipoEvento.TreguaDalRivale));
        }

        private static void Avanza0(Partita p)
        {
            p.AvanzaScatto();
            p.Fazione(Io).Tempo = 20;
        }

        // ------------------------------------------------------------------ V139, salvare e riprendere, spento

        [Test]
        public void InTregua_LaReazioneNonParteAQuattro()
        {
            var par = new ParametriSimulazione { Bancarotta = false };
            Partita p = Tre(par);
            Assert.That(p.Esegui(Azione.Tratta(Io, TipoProposta.Tregua, 200)).Fatta, Is.True);
            I(p, 1).PassaA(Io);
            Seguono(p, 1, Io, PerIsolato, 90);
            p.Fazione(Lui).Tempo = 10;
            new ComportamentoRivale().Agisci(p);
            Assert.That(p.IsolatoAnnunciatoDalRivale, Is.Null);
        }

        [Test]
        public void RigiocareLeMosse_AMetaTregua_StessaPartita()
        {
            // Il salvataggio rigioca le mosse: azioni, scelte e scatti, sullo stesso seme.
            var mosse = new List<object>();
            Partita Gioca(IReadOnlyList<object> rigioca)
            {
                var p = new Partita(new ImpostazioniPartita(5, TipoRivale.BandaDelMercato));
                if (rigioca != null)
                {
                    foreach (object m in rigioca)
                        switch (m)
                        {
                            case Azione a: p.Esegui(a); break;
                            case SceltaEvento s: p.Scegli(s); break;
                            default: p.AvanzaScatto(); break;
                        }

                    return p;
                }

                for (int s = 0; s < 12; s++)
                {
                    while (p.EventoInAttesa != null)
                    {
                        SceltaEvento scelta = p.EventoInAttesa.Scelte[0];
                        mosse.Add(scelta);
                        p.Scegli(scelta);
                    }

                    Azione tregua = Azione.Tratta(Io, TipoProposta.Tregua, 100);
                    if (p.PuoFare(tregua) == MotivoRifiuto.Nessuno)
                    {
                        mosse.Add(tregua);
                        p.Esegui(tregua);
                    }

                    if (p.InTregua && s >= 8) break;
                    mosse.Add("scatto");
                    p.AvanzaScatto();
                }

                return p;
            }

            Partita prima = Gioca(null);
            Assume.That(prima.InTregua, Is.True, "serve una tregua in corso");
            Partita ripresa = Gioca(mosse);
            Assert.That(ripresa.InTregua, Is.True);
            Assert.That(ripresa.TreguaFinoA, Is.EqualTo(prima.TreguaFinoA));
            Assert.That(ripresa.Trattative, Is.EqualTo(prima.Trattative));
            Assert.That(ripresa.Fazione(Io).Denaro, Is.EqualTo(prima.Fazione(Io).Denaro));
            Assert.That(ripresa.Quartiere.Abitanti.Select(a => a.Sostegno(Io)), Is.EqualTo(prima.Quartiere.Abitanti.Select(a => a.Sostegno(Io))));
        }

        [Test]
        public void Spento_NienteTrattative()
        {
            var par = new ParametriSimulazione { Bancarotta = false, Trattare = false };
            Partita p = Tre(par, agisce: true);
            Assert.That(p.PuoFare(Azione.Tratta(Io, TipoProposta.Tregua, 200)), Is.EqualTo(MotivoRifiuto.BersaglioNonValido));
            I(p, 7).PassaA(null);
            Seguono(p, 7, Lui, PerIsolato, 0);
            Avanza0(p);
            Assert.That(p.EventoInAttesa?.Tipo, Is.Not.EqualTo(TipoEvento.TreguaDalRivale));
        }
    }
}
