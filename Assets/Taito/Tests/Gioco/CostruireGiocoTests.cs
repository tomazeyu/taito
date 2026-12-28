using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Parte 4 (T40): il menu dei lotti, il bilancio, la vista Soldi, la cronaca, i movimenti e la storia con gli edifici.
    /// Partite vere con le regole del gioco; gli edifici costano zero crediti, cosi' il giocatore puo' costruire subito.
    /// </summary>
    public class CostruireGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Fermento 1: questi test sono dei 2 lotti, scritti prima delle caselle: girano con il fermento spento.</summary>
        private static ParametriSimulazione Gratis() => Prova.SenzaFermento(new ParametriSimulazione
        {
            CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, CostoPolizia = 0, CostoParcoPagato = 0, CostoClinicaPagata = 0
        });

        /// <summary>Una partita in cui l'isolato di partenza e' gia' tuo (se no il test non vale).</summary>
        private static Partita Nuova(ParametriSimulazione parametri = null, int seme = 3)
        {
            var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), parametri ?? Gratis());
            int casa = Mio(p);
            // Si parla con chi non segue ancora e si fa l'assemblea, finche' l'isolato di partenza diventa tuo.
            for (int s = 0; s < 12 && p.Quartiere.Isolati[casa].TenutoDa != Tu && p.Esito == EsitoPartita.InCorso; s++)
            {
                p.Esegui(new Azione(Tu, TipoAzione.Assemblea, casa));
                foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
                    if (!p.PosizioneDi(a).Segue(Tu)) p.Esegui(Azione.Parlare(Tu, a.Id));
                Avanza(p);
            }

            Assume.That(p.Quartiere.Isolati[casa].TenutoDa, Is.EqualTo(Tu), "l'isolato di partenza e' tuo");
            return p;
        }

        private static int Mio(Partita p) => p.Fazione(Tu).IsolatoDiPartenza;

        /// <summary>Uno scatto; se arriva un evento, la prima scelta.</summary>
        private static void Avanza(Partita p, int volte = 1)
        {
            for (int i = 0; i < volte && p.Esito == EsitoPartita.InCorso; i++)
            {
                p.AvanzaScatto();
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            }
        }

        private static VoceLotto Voce(ContenutoLotto menu, TipoAzione tipo) => menu.Tutte.First(v => v.Voce.Tipo == tipo);

        [Test]
        public void LottoLibero_SetteVoci_ComeDicePuoFare_ConIlLotto()
        {
            Partita p = Nuova();
            int mio = Mio(p);
            ContenutoLotto menu = MenuDelLotto.Di(p, mio, 1);
            CollectionAssert.AreEqual(MenuDelLotto.DaCostruire.Where(t => ElencoAzioni.Accesa(p.Parametri, t)).ToArray(),
                menu.Tutte.Select(v => v.Voce.Tipo).ToArray());
            foreach (VoceLotto v in menu.Tutte)
            {
                Assert.AreEqual(p.PuoFare(v.Voce.Azione), v.Voce.Motivo, v.Nome);
                Assert.AreEqual(2, v.Voce.Azione.Quanti, "lotto 2 (Quanti = lotto + 1)");
                Assert.That(v.Settimane, Is.GreaterThan(0));
                Assert.That(v.Effetto, Is.Not.Empty);
            }

            Assert.That(menu.Titolo, Does.StartWith("Lotto libero"));
            Assert.AreEqual(p.Parametri.MantenimentoScuola, Voce(menu, TipoAzione.ScuolaAPagamento).Mantenimento);
            Assert.AreEqual(0, Voce(menu, TipoAzione.ParcoAPagamento).Mantenimento);
        }

        [Test]
        public void CostruireNelLotto2_PoiIlMenuDiceCheCosaCe_ChiudereSpentoInCantiere_DemolireConConferma()
        {
            Partita p = Nuova();
            int mio = Mio(p);
            Assert.That(p.Esegui(Voce(MenuDelLotto.Di(p, mio, 1), TipoAzione.AmbulatorioAPagamento).Voce.Azione).Fatta, Is.True);
            Assert.AreEqual(1, p.Quartiere.Isolati[mio].Edificio(TipoEdificio.Ambulatorio).Lotto);

            ContenutoLotto menu = MenuDelLotto.Di(p, mio, 1);
            Assert.That(menu.Titolo, Does.StartWith("Ambulatorio"));
            Assert.That(menu.Righe[0], Does.StartWith("In cantiere"));
            Assert.AreEqual(MotivoRifiuto.EdificioInCantiere, Voce(menu, TipoAzione.ChiudereEdificio).Voce.Motivo);
            VoceLotto demolire = Voce(menu, TipoAzione.Demolire);
            Assert.That(demolire.Conferma && demolire.Voce.Possibile, Is.True);
            Assert.That(menu.Tutte.Any(v => v.Voce.Tipo == TipoAzione.ClinicaAPagamento && !v.Voce.Possibile), Is.True,
                "la clinica c'e', spenta con il motivo");

            Assert.That(MenuDelLotto.Di(p, mio, 0).Tutte.Count(), Is.EqualTo(7), "l'altro lotto e' ancora libero");
        }

        [Test]
        public void SenzaEdifici_SoloIlParco()
        {
            var par = Prova.SenzaFermento(new ParametriSimulazione { AmbulatorioPossibile = false, ScuolaPossibile = false, PoliziaPossibile = false });
            Partita p = Nuova(par);
            CollectionAssert.AreEqual(new[] { TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento },
                MenuDelLotto.Di(p, Mio(p), 0).Tutte.Select(v => v.Voce.Tipo).ToArray());
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(7)]
        public void Bilancio_LeRigheSommanoLaPrevisione(int seme)
        {
            Partita p = Nuova(seme: seme);
            int mio = Mio(p);
            p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio));
            for (int settimana = 0; settimana < 12 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
                ContenutoBilancio b = Bilancio.Di(prev, new List<Movimento>(), p);
                Assert.AreEqual(prev.Entrate, b.Entrate.Sum(r => r.Quanto), $"settimana {p.SettimanaInCorso}: entrate");
                Assert.AreEqual(-(prev.Stipendi + prev.Mantenimento), b.Uscite.Sum(r => r.Quanto), "uscite");
                Assert.AreEqual(prev.Saldo, b.Saldo);
                Assert.AreEqual(4 * prev.Saldo, b.SaldoMese);
                Assert.AreEqual(System.Math.Max(0, prev.DenaroOra + 4 * prev.Saldo), b.TraQuattro);
                Assert.That(b.Entrate.Where(r => r.Isolato.HasValue).All(r => p.Quartiere.Isolati[r.Isolato.Value].TenutoDa == Tu || r.Quanto > 0));
                Avanza(p);
            }
        }

        [Test]
        public void Bilancio_AvvisaQualeEdificioChiude()
        {
            Partita p = Nuova(Prova.SenzaFermento(new ParametriSimulazione
            {
                CostoAmbulatorioPagato = 0, CostoScuolaPagata = 0, SettimaneAmbulatorio = 1, SettimaneScuola = 1,
                MantenimentoAmbulatorio = 500, MantenimentoScuola = 1
            }));
            int mio = Mio(p);
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.AmbulatorioAPagamento, mio)).Fatta, Is.True);
            Avanza(p);
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
            Assume.That(p.Quartiere.Isolati[mio].TenutoDa, Is.EqualTo(Tu));
            ContenutoBilancio b = Bilancio.Di(prev, new List<Movimento>(), p);
            Assert.That(b.Avvisi.Any(a => a.Contains("ambulatorio") && a.Contains("chiude")), Is.True, string.Join(" | ", b.Avvisi));
            Assert.That(b.Uscite.Single(r => r.Voce.StartsWith("Ambulatorio")).Spenta, Is.True);
            Assert.That(b.Uscite.Single(r => r.Voce.StartsWith("Scuola")).Spenta, Is.False);
        }

        [Test]
        public void VistaSoldi_NonMioGrigio_ConQuotaNessunaEUnEdificioAperto_Costa()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 1 });
            int mio = Mio(p);
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.AmbulatorioAPagamento, mio)).Fatta, Is.True);
            Assert.That(p.Esegui(Azione.CambiaQuota(Tu, mio, Quota.Nessuna)).Fatta, Is.True);
            Avanza(p, 2);
            Assume.That(p.Quartiere.Isolati[mio].TenutoDa, Is.EqualTo(Tu));
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
            int altro = p.Quartiere.Isolati.First(b => b.TenutoDa != Tu).Id;
            Assert.AreEqual(StatoSoldi.NonMio, DatiViste.Soldi(p, prev, altro));
            (int entrate, int uscite) = DatiViste.SoldiDi(prev, mio);
            Assert.AreEqual(p.Parametri.MantenimentoAmbulatorio, uscite);
            Assert.AreEqual(entrate > uscite ? StatoSoldi.Rende : entrate == uscite ? StatoSoldi.InPari : StatoSoldi.Costa,
                DatiViste.Soldi(p, prev, mio));
            Assert.AreEqual($"{Frasi.Segno(entrate - uscite)} cr", DatiViste.SullaTarga(p, mio, Vista.Soldi, prev).Valore);
            Assert.AreEqual("", DatiViste.SullaTarga(p, altro, Vista.Soldi, prev).Valore);
        }

        [Test]
        public void Cronaca_CantiereCominciato_PoiPronto()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoScuolaPagata = 0 });
            int mio = Mio(p);
            var cronaca = new Cronaca();
            cronaca.Osserva(p);
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio)).Fatta, Is.True);
            cronaca.Osserva(p);
            Assert.That(cronaca.Fatti.Any(f => f.Genere == GenereFatto.EdificioCominciato && f.Isolato == mio && f.Fazione == Tu), Is.True);
            for (int i = 0; i < p.Parametri.SettimaneScuola; i++)
            {
                Avanza(p);
                cronaca.Osserva(p);
            }

            Assert.That(cronaca.Fatti.Count(f => f.Genere == GenereFatto.EdificioPronto && f.Isolato == mio), Is.EqualTo(1),
                string.Join(" | ", cronaca.Fatti.Select(f => f.Testo)));
        }

        [Test]
        public void Movimenti_LaSpesaDiUnEdificio_EUnaTantum_IlMantenimentoSiPagaAlloScatto()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoScuolaPagata = 30, SettimaneScuola = 1 });
            int mio = Mio(p);
            var movimenti = new MovimentiDeiCrediti(p);
            Assert.That(p.Esegui(Azione.Costruisci(Tu, TipoAzione.ScuolaAPagamento, mio)).Fatta, Is.True);
            movimenti.Dopo(p, "Scuola a pagamento");
            Assert.That(movimenti.UnaTantum(p.SettimanaInCorso, 4).Single().Quanto, Is.EqualTo(-30));

            for (int i = 0; i < 3; i++)
            {
                PrevisioneCrediti prima = movimenti.Previsione;
                Avanza(p);
                movimenti.DopoLoScatto(p);
                if (prima.Mantenimento > 0 && p.Fazione(Tu).Denaro - prima.DenaroOra == prima.Saldo)
                    Assert.That(movimenti.Tutti.Any(m => m.AlloScatto && m.Quanto == -prima.Mantenimento), Is.True, "il mantenimento");
            }

            Assert.That(movimenti.UnaTantum(p.SettimanaInCorso, 4).All(m => !m.AlloScatto), Is.True);
        }

        [Test]
        public void Storia_SegnaGliEdificiPronti()
        {
            Partita p = Nuova(new ParametriSimulazione { CostoAmbulatorioPagato = 0, SettimaneAmbulatorio = 2 });
            int mio = Mio(p);
            var storia = new StoriaDellaPartita();
            storia.Osserva(p);
            p.Esegui(Azione.Costruisci(Tu, TipoAzione.AmbulatorioAPagamento, mio));
            for (int i = 0; i < 3; i++)
            {
                Avanza(p);
                storia.Osserva(p);
            }

            IReadOnlyList<IsolatoNellaSettimana> righe = storia.DellIsolato(mio);
            Assert.That(righe.First().Ha(TipoEdificio.Ambulatorio), Is.False);
            Assert.That(righe.Last().Ha(TipoEdificio.Ambulatorio), Is.True);
        }

        [Test]
        public void SegnoDellaRichiesta_SettimaneCheRestano()
        {
            Partita p = Nuova(new ParametriSimulazione { SogliaRichiesta = 100 }); // manca sempre qualcosa
            Richiesta r = null;
            int casa = Mio(p);
            for (int i = 0; i < 30 && r == null && p.Esito == EsitoPartita.InCorso; i++)
            {
                foreach (Abitante a in p.Quartiere.Isolati[casa].Abitanti)
                    if (!p.PosizioneDi(a).Segue(Tu)) p.Esegui(Azione.Parlare(Tu, a.Id));
                Avanza(p);
                r = p.RichiestaAperta(Tu);
            }

            Assume.That(r, Is.Not.Null, "in 30 settimane arriva una richiesta");
            Assert.AreEqual(r.Scadenza - p.SettimanaInCorso + 1, Frasi.SettimanePerRispondere(p, r));
            Assert.That(Frasi.SegnoRichiesta(p, r), Is.EqualTo(Frasi.SettimanePerRispondere(p, r) + " sett.")); // T59: accanto all'icona
        }
    }
}
