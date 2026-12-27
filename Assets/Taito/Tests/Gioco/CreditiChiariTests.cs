using System;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo D, parte 3 (T28): saldo, movimenti, motivi delle azioni spente.</summary>
    public sealed class CreditiChiariTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        [Test]
        public void Movimenti_AzioniEScatto_TornanoConICreditiVeri()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), null);
            Partita p = g.P;
            var m = new MovimentiDeiCrediti(p);
            int denaro = p.Fazione(Tu).Denaro;
            int controllati = 0;
            for (int settimana = 0; settimana < 12 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                while (p.EventoInAttesa != null)
                {
                    SceltaEvento scelta = p.EventoInAttesa.Scelte[0];
                    p.Scegli(scelta);
                    m.Dopo(p, Frasi.Scelta(scelta));
                }

                if (p.Esegui(Azione.Reclutare(Tu)).Fatta)
                {
                    m.Dopo(p, Frasi.NomeBreve(TipoAzione.Reclutare));
                    Assert.That(m.Ultimi(1)[0], Is.EqualTo(new Movimento(p.SettimanaInCorso, -p.Parametri.CostoUomo, "Reclutare")));
                }

                PrevisioneCrediti prima = m.Previsione;
                g.Scatto();
                m.DopoLoScatto(p);
                Assert.That(p.Fazione(Tu).Denaro - prima.DenaroOra, Is.EqualTo(prima.Saldo));
                if (prima.Stipendi > 0)
                {
                    Assert.That(m.Ultimi(1)[0], Is.EqualTo(new Movimento(p.SettimanaInCorso - 1, -prima.Stipendi, Frasi.StipendiDi(prima.Pagati), true)));
                    controllati++;
                }
            }

            Assert.That(controllati, Is.GreaterThan(0));
            Assert.That(denaro + m.Tutti.Sum(x => x.Quanto), Is.EqualTo(p.Fazione(Tu).Denaro), "i movimenti sommano ai crediti veri");
        }

        [Test]
        public void Barra_ESaldoZero_AspettandoNonArrivano()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            int lavoro = p.Parametri.CreditiLavoro, stipendio = p.Parametri.StipendioUomo;
            Assume.That(lavoro % stipendio, Is.EqualTo(0), "servono uomini che consumano tutto il lavoro");

            // Recluta finche' gli stipendi si mangiano tutto il lavoro (come nella partita di Tommaso: 2 uomini, 10 e 10).
            while (p.PrevisioneCrediti(Tu).Saldo > 0 && p.Esegui(Azione.Reclutare(Tu)).Fatta) { }
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
            Assume.That(prev.Saldo, Is.LessThanOrEqualTo(0));

            Assert.That(Frasi.DenaroInBarra(prev), Is.EqualTo($"{Frasi.Crediti(prev.DenaroOra)} ({Frasi.Segno(prev.Saldo)} a settimana)"));
            string mancanti = Frasi.CreditiMancanti(p, prev.DenaroOra + 20);
            StringAssert.Contains("aspettando non arriveranno", mancanti);
            StringAssert.Contains("stipend", mancanti);
            StringAssert.DoesNotContain("quando ne avrai abbastanza", Frasi.InAttesa(TipoAzione.Reclutare, MotivoRifiuto.DenaroInsufficiente, p));
            StringAssert.Contains("aspettando non arriveranno", Frasi.InAttesa(TipoAzione.Reclutare, MotivoRifiuto.DenaroInsufficiente, p));
            StringAssert.Contains("Come guadagnare", Frasi.DettaglioCrediti(prev, Array.Empty<Movimento>(), p.Parametri));
        }

        [Test]
        public void Crediti_ConSaldoPositivo_TraQuanteSettimane()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);
            Assume.That(prev.Saldo, Is.GreaterThan(0));
            int costo = prev.DenaroOra + 2 * prev.Saldo + 1; // mancano 2 settimane e un po': tre
            StringAssert.Contains("tra 3 settimane", Frasi.CreditiMancanti(p, costo));
        }

        [Test]
        public void Reclutare_SaldoPrimaEDopo()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            PrevisioneCrediti ora = p.PrevisioneCrediti(Tu);
            string testo = Frasi.SaldoConUominiInPiu(p, 1, p.CostoDi(TipoAzione.Reclutare).Denaro, out bool rischio);
            int dopo = ora.Saldo - p.Parametri.StipendioUomo;
            Assert.That(testo, Does.StartWith($"Il saldo passa da {Frasi.Segno(ora.Saldo)} a {Frasi.Segno(dopo)} a settimana."));
            Assert.That(rischio, Is.EqualTo(dopo <= 0));

            // Senza crediti per reclutare il saldo dopo non si dice: la spesa non si puo' fare.
            Assert.That(Frasi.SaldoConUominiInPiu(p, 1, ora.DenaroOra + 1, out bool r2), Is.Empty);
            Assert.That(r2, Is.False);
        }

        [Test]
        public void OgniMotivo_HaUnaFraseBreve_EUnaSpiegazione()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            foreach (MotivoRifiuto motivo in Enum.GetValues(typeof(MotivoRifiuto)))
            {
                if (motivo == MotivoRifiuto.Nessuno) continue;
                foreach (TipoAzione tipo in Enum.GetValues(typeof(TipoAzione)))
                {
                    string breve = Frasi.MotivoBreve(tipo, motivo, p);
                    Assert.That(breve, Is.Not.Empty, $"{tipo} {motivo}");
                    Assert.That(breve.Length, Is.LessThanOrEqualTo(22), $"sul pulsante: {breve}");
                    Assert.That(Frasi.RifiutoAzione(tipo, motivo, p), Is.Not.Empty.And.Not.EqualTo(motivo.ToString()), $"{tipo} {motivo}");
                }
            }

            Assert.That(Frasi.MotivoBreve(TipoAzione.Intimidire, MotivoRifiuto.NessunUomoNellIsolato, p), Is.EqualTo("serve 1 uomo lì"));
            Assert.That(Frasi.MotivoBreve(TipoAzione.Parlare, MotivoRifiuto.TempoInsufficiente, p), Is.EqualTo("tempo finito"));
            Assert.That(Frasi.MotivoBreve(TipoAzione.Reclutare, MotivoRifiuto.DenaroInsufficiente, p),
                Is.EqualTo($"servono {p.Parametri.CostoUomo} crediti"));
        }

        [Test]
        public void Pizzo_PrimaDelClic_QuantoRenderebbe()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            foreach (Isolato i in p.Quartiere.Isolati)
            {
                int crediti = p.PizzoCheRenderebbe(i.Id, Tu);
                string frase = Frasi.PizzoQui(p, i.Id);
                if (crediti == 0) Assert.That(frase, Is.EqualTo("Qui non si piega nessuno: renderebbe 0 crediti."));
                else StringAssert.Contains($"renderebbe {crediti} crediti a settimana", frase);
            }
        }

        // ---------------------------------------------------------------- T31: congedo e contributi

        /// <summary>3 uomini e crediti che finiscono: alla terza settimana gli stipendi non bastano per tutti.</summary>
        private static Partita ConStipendiScoperti()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), null);
            Partita p = g.P;
            while (p.EventoInAttesa != null) g.Scegli(Prima(p.EventoInAttesa));
            while (p.Esegui(Azione.Reclutare(Tu)).Fatta) { }
            for (int i = 0; i < 10 && p.PrevisioneCrediti(Tu).NonPagati == 0 && p.Esito == EsitoPartita.InCorso; i++)
            {
                g.Scatto();
                while (p.EventoInAttesa != null) g.Scegli(Ultima(p.EventoInAttesa));
            }

            Assume.That(p.PrevisioneCrediti(Tu).NonPagati, Is.GreaterThan(0), "servono stipendi scoperti");
            Assume.That(p.Fazione(Tu).UominiNonAssegnati, Is.GreaterThan(0));
            return p;
        }

        [Test]
        public void StipendiScoperti_SaldoNonTranquillo_UominiEPagati_Congedo()
        {
            Partita p = ConStipendiScoperti();
            PrevisioneCrediti prev = p.PrevisioneCrediti(Tu);

            StringAssert.Contains("un uomo se ne va", Frasi.DenaroInBarra(prev));
            string mancanti = Frasi.CreditiMancanti(p, prev.DenaroOra + 30);
            StringAssert.Contains($"hai {Frasi.Uomini(prev.Uomini)} e i crediti bastano per {prev.Pagati}", mancanti);
            StringAssert.Contains("congeda un uomo libero", mancanti);
            StringAssert.Contains("«Congeda»", Frasi.StipendiNonPagabili(prev, p.Fazione(Tu).UominiNonAssegnati));

            PrevisioneCrediti dopo = p.PrevisioneCrediti(Tu, -1);
            string congedo = Frasi.Congedo(p);
            StringAssert.Contains($"Il saldo passa da {Frasi.Segno(prev.Saldo)} a {Frasi.Segno(dopo.Saldo)} a settimana.", congedo);

            // Il congedo vero cambia il saldo come detto.
            Assert.That(p.Esegui(Azione.Congedare(Tu)).Fatta, Is.True);
            Assert.That(p.PrevisioneCrediti(Tu).Saldo, Is.EqualTo(dopo.Saldo));
        }

        [Test]
        public void Congedo_SenzaUominiLiberi_DicePerche()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
            Assert.That(Frasi.MotivoBreve(TipoAzione.Congedare, MotivoRifiuto.UominiInsufficienti, p), Is.EqualTo("nessun uomo libero"));
            StringAssert.Contains("Non hai uomini da congedare", Frasi.Congedo(p));
            StringAssert.DoesNotContain("congeda", Frasi.StradePerICrediti(p, p.PrevisioneCrediti(Tu)));
        }

        [Test]
        public void Contributi_NelDettaglio_NeiMovimenti_NellaScheda()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale, 52), null);
            Partita p = g.P;
            var m = new MovimentiDeiCrediti(p);
            bool visti = false;
            for (int settimana = 0; settimana < 30 && p.Esito == EsitoPartita.InCorso && !visti; settimana++)
            {
                while (p.EventoInAttesa != null) { g.Scegli(Prima(p.EventoInAttesa)); m.Dopo(p, "evento"); }
                Attivista(g);
                m.Dopo(p, "azioni");
                if (p.Esito != EsitoPartita.InCorso) break;
                PrevisioneCrediti prima = m.Previsione;
                if (prima.Contributi > 0)
                {
                    visti = true;
                    StringAssert.Contains($"Contributi {Frasi.Segno(prima.Contributi)}", Frasi.DettaglioCrediti(prima, m.Ultimi(5), p.Parametri));
                    Isolato suo = p.Quartiere.Isolati.First(i => p.ContributoCheRenderebbe(i.Id, Tu) > 0);
                    StringAssert.StartsWith($"{Frasi.Segno(p.Parametri.CreditiContributo)} a settimana a te", Frasi.ContributiQui(p, suo.Id));
                    Assert.That(prima.Contributi, Is.EqualTo(p.Quartiere.Isolati.Sum(i => p.ContributoCheRenderebbe(i.Id, Tu))));
                }

                g.Scatto();
                m.DopoLoScatto(p);
                if (visti)
                    Assert.That(m.Tutti.Any(x => x.Motivo == Frasi.ContributiDa(prima.IsolatiCheContribuiscono) && x.Quanto == prima.Contributi));
            }

            Assert.That(visti, Is.True, "in 30 settimane da attivista qualche isolato deve dare i contributi");
        }
    }
}
