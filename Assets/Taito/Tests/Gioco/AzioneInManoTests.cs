using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>L'azione in mano (T19): bersagli da PuoFare, resta in mano, si posa, aspetta, non ripete il doppio clic.</summary>
    public sealed class AzioneInManoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>Una partita giocata qualche settimana, senza evento in attesa, all'inizio di una settimana.</summary>
        private static Giocata Avviata(int seme, TipoRivale rivale, int settimane, bool banda = false)
        {
            var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null);
            g.Gioca(banda ? x => Banda(x, true) : Attivista, Prima, settimane);
            while (g.P.EventoInAttesa != null) g.Scegli(Prima(g.P.EventoInAttesa));
            Assert.That(g.P.Esito, Is.EqualTo(EsitoPartita.InCorso), "la partita di prova deve essere ancora in corso");
            return g;
        }

        private static int UnoValido(Partita p, TipoAzione tipo)
        {
            List<int> bersagli = ElencoAzioni.Bersagli(p, tipo);
            Assert.That(bersagli, Is.Not.Empty, $"serve almeno un bersaglio valido per {tipo}");
            return bersagli[0];
        }

        private static string Fotografia(Partita p) => RegistroPartita.Stato(p) + $" azioni {p.Azioni.Count}";

        // ---------------------------------------------------------------- bersagli

        [TestCase(1, TipoRivale.BandaDelMercato, false)]
        [TestCase(2, TipoRivale.AttivistaRivale, false)]
        [TestCase(3, TipoRivale.BandaDelMercato, true)]
        [TestCase(4, TipoRivale.AttivistaRivale, true)]
        public void Bersagli_UgualiAPuoFare_PerOgniAzione(int seme, TipoRivale rivale, bool banda)
        {
            Giocata g = Avviata(seme, rivale, 6, banda);
            // Due momenti: a inizio settimana e dopo meta' delle mosse della banda.
            for (int momento = 0; momento < 2; momento++)
            {
                Partita p = g.P;
                foreach (TipoAzione tipo in ElencoAzioni.Tutte)
                {
                    if (ElencoAzioni.SenzaBersaglioDa(tipo))
                    {
                        Assert.That(ElencoAzioni.Bersagli(p, tipo), Is.Empty);
                        Assert.That(ElencoAzioni.MotivoDelPulsante(p, tipo), Is.EqualTo(p.PuoFare(new Azione(Tu, tipo))));
                        continue;
                    }

                    bool suIsolato = ElencoAzioni.SuIsolatoDa(tipo);
                    int quanti = suIsolato ? p.Quartiere.Isolati.Count : p.Quartiere.Abitanti.Count;
                    var attesi = new List<int>();
                    for (int id = 0; id < quanti; id++)
                    {
                        Azione azione = tipo == TipoAzione.Presidiare
                            ? Azione.Presidiare(Tu, Azione.NonAssegnati, id, 1)
                            : new Azione(Tu, tipo, id);
                        if (p.PuoFare(azione) == MotivoRifiuto.Nessuno) attesi.Add(id);
                    }

                    Assert.That(ElencoAzioni.Bersagli(p, tipo), Is.EqualTo(attesi), $"{tipo}, momento {momento}");
                    Assert.That(ElencoAzioni.Candidati(p, tipo), Has.Count.EqualTo(quanti));
                    Assert.That(ElencoAzioni.MotivoDelPulsante(p, tipo) == MotivoRifiuto.Nessuno, Is.EqualTo(attesi.Count > 0), tipo.ToString());

                    var mano = new AzioneInMano();
                    var dallaMano = new List<int>();
                    if (mano.Prendi(p, tipo))
                    {
                        Assert.That(mano.Stato(p, out _, dallaMano), Is.EqualTo(StatoMano.Attiva));
                        Assert.That(dallaMano, Is.EqualTo(attesi), $"la mano vede gli stessi bersagli: {tipo}");
                    }
                    else
                    {
                        Assert.That(attesi, Is.Empty, $"si prende quando c'e' un bersaglio: {tipo}");
                    }
                }

                Banda(g, false);
            }
        }

        [Test]
        public void SuIsolato_EPresidiare_SonoSugliIsolati()
        {
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.Assemblea), Is.True);
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.OrganizzareLaDifesa), Is.True);
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.ChiedereIlPizzo), Is.True);
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.Presidiare), Is.True);
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.Parlare), Is.False);
            Assert.That(ElencoAzioni.Tutte, Has.Length.EqualTo(13));
        }

        // ---------------------------------------------------------------- prendere, usare, posare

        [Test]
        public void RestaInMano_DopoLUso_ECinquePersone()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 3).P;
            var mano = new AzioneInMano();
            Assert.That(mano.Prendi(p, TipoAzione.Parlare), Is.True);

            for (int i = 0; i < 5; i++)
            {
                int id = UnoValido(p, TipoAzione.Parlare);
                ClicMano clic = mano.Clic(p, id, null, i);
                Assert.That(clic.Azione, Is.EqualTo(Azione.Parlare(Tu, id)));
                Assert.That(p.Esegui(clic.Azione).Fatta, Is.True);
                Assert.That(mano.Controlla(p), Is.False);
                Assert.That(mano.Tipo, Is.EqualTo(TipoAzione.Parlare));
            }
        }

        [Test]
        public void SiPosa_ConEsc_StessoPulsante_ClicDestro()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 3).P;
            var mano = new AzioneInMano();

            mano.Prendi(p, TipoAzione.Parlare);
            mano.Posa(); // Esc o clic destro: tutti e due chiamano Posa
            Assert.That(mano.Tipo, Is.Null);

            mano.Prendi(p, TipoAzione.Parlare);
            Assert.That(mano.Prendi(p, TipoAzione.Parlare), Is.False, "lo stesso pulsante la posa");
            Assert.That(mano.Tipo, Is.Null);

            mano.Prendi(p, TipoAzione.Parlare);
            Assert.That(mano.Prendi(p, TipoAzione.Aiutare), Is.True, "un altro pulsante cambia azione");
            Assert.That(mano.Tipo, Is.EqualTo(TipoAzione.Aiutare));
        }

        [Test]
        public void SenzaBersaglio_NonSiPrende()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 1).P;
            var mano = new AzioneInMano();
            Assert.That(mano.Prendi(p, TipoAzione.Reclutare), Is.False);
            Assert.That(mano.Prendi(p, TipoAzione.ComprareIlSilenzio), Is.False);
            Assert.That(mano.Tipo, Is.Null);
        }

        [Test]
        public void SiPosa_QuandoSiApreUnEvento()
        {
            Giocata g = Avviata(2, TipoRivale.BandaDelMercato, 1);
            var mano = new AzioneInMano();
            mano.Prendi(g.P, TipoAzione.Parlare);
            while (g.P.EventoInAttesa == null && g.P.Esito == EsitoPartita.InCorso)
            {
                g.Scatto();
                if (g.P.EventoInAttesa == null) Assert.That(mano.Controlla(g.P), Is.False);
            }

            Assert.That(g.P.EventoInAttesa, Is.Not.Null, "serve un evento");
            Assert.That(mano.Controlla(g.P), Is.True);
            Assert.That(mano.Tipo, Is.Null);
            Assert.That(mano.Prendi(g.P, TipoAzione.Parlare), Is.False, "durante l'evento i pulsanti sono spenti");
        }

        [Test]
        public void SiPosa_QuandoFinisceLaPartita()
        {
            var g = new Giocata(new ImpostazioniPartita(SemeFinePerAzione, TipoRivale.AttivistaRivale, 26), null);
            var mano = new AzioneInMano();
            mano.Prendi(g.P, TipoAzione.Parlare);
            Assert.That(mano.Tipo, Is.Not.Null);
            g.Gioca(x => Banda(x, false), Prima);

            Assert.That(g.P.Esito, Is.Not.EqualTo(EsitoPartita.InCorso));
            Assert.That(mano.Controlla(g.P), Is.True);
            Assert.That(mano.Tipo, Is.Null);
        }

        [Test]
        public void SiPosa_SenzaBersagli_PerUnMotivoCheNonELeRisorse()
        {
            // Una denuncia ogni qualche settimana: dopo la prima nessun testimone vale, ma tempo e crediti ci sono.
            Partita p = Avviata(2, TipoRivale.BandaDelMercato, 8).P;
            var mano = new AzioneInMano();
            Assert.That(mano.Prendi(p, TipoAzione.Denunciare), Is.True, "serve un testimone valido");
            ClicMano clic = mano.Clic(p, UnoValido(p, TipoAzione.Denunciare), null, 0);
            p.Esegui(clic.Azione);

            Assert.That(ElencoAzioni.Bersagli(p, TipoAzione.Denunciare), Is.Empty);
            Assert.That(mano.Controlla(p), Is.True);
            Assert.That(mano.Tipo, Is.Null);
        }

        // ---------------------------------------------------------------- in attesa

        [Test]
        public void TempoFinito_InAttesa_PoiTornaAttivaLaSettimanaDopo()
        {
            Giocata g = Avviata(1, TipoRivale.BandaDelMercato, 3);
            Partita p = g.P;
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.Parlare);
            double t = 0;
            while (p.Fazione(Tu).Tempo > 0)
            {
                ClicMano clic = mano.Clic(p, UnoValido(p, TipoAzione.Parlare), null, t += 1);
                p.Esegui(clic.Azione);
            }

            Assert.That(mano.Stato(p, out MotivoRifiuto motivo), Is.EqualTo(StatoMano.InAttesa));
            Assert.That(motivo, Is.EqualTo(MotivoRifiuto.TempoInsufficiente));
            Assert.That(mano.Controlla(p), Is.False, "resta in mano");
            Assert.That(mano.Tipo, Is.EqualTo(TipoAzione.Parlare));
            Assert.That(Frasi.InAttesa(TipoAzione.Parlare, motivo, p), Does.Contain("Tempo finito: riprendi la prossima settimana"));

            g.Scatto();
            Assert.That(p.EventoInAttesa, Is.Null, "il seme non deve aprire un evento qui");
            Assert.That(mano.Controlla(p), Is.False);
            Assert.That(mano.Stato(p, out _), Is.EqualTo(StatoMano.Attiva), "torna attiva da sola");
        }

        [Test]
        public void Presidiare_UnUomoPerClic_SenzaUominiLiberi_InAttesa_PoiAttiva()
        {
            Partita p = Avviata(3, TipoRivale.BandaDelMercato, 1).P;
            Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            var mano = new AzioneInMano();
            Assert.That(mano.Prendi(p, TipoAzione.Presidiare), Is.True);

            int isolato = UnoValido(p, TipoAzione.Presidiare);
            ClicMano clic = mano.Clic(p, null, isolato, 0);
            Assert.That(clic.Azione, Is.EqualTo(Azione.Presidiare(Tu, Azione.NonAssegnati, isolato, 1)));
            int prima = p.Quartiere.Isolati[isolato].Uomini(Tu);
            p.Esegui(clic.Azione);
            Assert.That(p.Quartiere.Isolati[isolato].Uomini(Tu), Is.EqualTo(prima + 1));

            Assert.That(mano.Stato(p, out MotivoRifiuto motivo), Is.EqualTo(StatoMano.InAttesa));
            Assert.That(motivo, Is.EqualTo(MotivoRifiuto.UominiInsufficienti));
            Assert.That(mano.Controlla(p), Is.False);
            Assert.That(Frasi.InAttesa(TipoAzione.Presidiare, motivo, p), Does.Contain("Nessun uomo libero"));

            Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            Assert.That(mano.Stato(p, out _), Is.EqualTo(StatoMano.Attiva));
        }

        // ---------------------------------------------------------------- clic

        [Test]
        public void DoppioClic_StessoBersaglio_NonRipete_BersagliDiversiSi()
        {
            Partita p = Avviata(3, TipoRivale.BandaDelMercato, 1).P;
            for (int i = 0; i < 3; i++) Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.Presidiare);
            List<int> isolati = ElencoAzioni.Bersagli(p, TipoAzione.Presidiare);
            int a = isolati[0], b = isolati[1];

            p.Esegui(mano.Clic(p, null, a, 10.0).Azione);
            ClicMano doppio = mano.Clic(p, null, a, 10.1);
            Assert.That(doppio.Ignorato, Is.True);
            Assert.That(doppio.Azione, Is.Null);

            ClicMano altro = mano.Clic(p, null, b, 10.15);
            Assert.That(altro.Azione, Is.Not.Null, "clic veloci su bersagli diversi valgono tutti");
            p.Esegui(altro.Azione);

            ClicMano dopo = mano.Clic(p, null, b, 10.15 + AzioneInMano.SecondiStessoBersaglio + 0.01);
            Assert.That(dopo.Azione, Is.Not.Null, "passato il tempo, lo stesso bersaglio vale di nuovo");
        }

        [Test]
        public void DoppioClic_SuUnaPersona_NonDiceGiaParlato()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 3).P;
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.Parlare);
            int id = UnoValido(p, TipoAzione.Parlare);
            p.Esegui(mano.Clic(p, id, null, 5.0).Azione);

            ClicMano doppio = mano.Clic(p, id, null, 5.2);
            Assert.That(doppio.Ignorato, Is.True);
            Assert.That(doppio.Motivo, Is.EqualTo(MotivoRifiuto.Nessuno), "nessun rifiuto da mostrare per un doppio clic");
        }

        [Test]
        public void ClicNonValido_LaPartitaNonCambia_LAzioneResta()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 3).P;
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.Parlare);
            int id = UnoValido(p, TipoAzione.Parlare);
            p.Esegui(mano.Clic(p, id, null, 0).Azione);

            string prima = Fotografia(p);
            ClicMano clic = mano.Clic(p, id, null, 2.0);
            Assert.That(clic.Azione, Is.Null);
            Assert.That(clic.Motivo, Is.EqualTo(MotivoRifiuto.GiaParlatoQuestaSettimana));
            Assert.That(clic.SuAbitante, Is.True);
            Assert.That(clic.Id, Is.EqualTo(id));
            Assert.That(Fotografia(p), Is.EqualTo(prima), "il clic non valido non tocca la partita");
            Assert.That(mano.Tipo, Is.EqualTo(TipoAzione.Parlare));
        }

        [Test]
        public void ConUnAzioneSullIsolato_IlClicSuUnaPersonaValePerIlSuoIsolato()
        {
            Partita p = Avviata(3, TipoRivale.BandaDelMercato, 1).P;
            p.Esegui(Azione.Reclutare(Tu));
            var mano = new AzioneInMano();
            mano.Prendi(p, TipoAzione.Presidiare);
            int isolato = UnoValido(p, TipoAzione.Presidiare);
            int persona = p.Quartiere.Isolati[isolato].Abitanti[0].Id;

            ClicMano clic = mano.Clic(p, persona, null, 0);
            Assert.That(clic.SuAbitante, Is.False);
            Assert.That(clic.Id, Is.EqualTo(isolato));
            Assert.That(clic.Azione.Bersaglio, Is.EqualTo(isolato));

            var parlare = new AzioneInMano();
            parlare.Prendi(p, TipoAzione.Parlare);
            Assert.That(parlare.Clic(p, null, isolato, 0), Is.Null, "con un'azione sulla persona il clic su un blocco non fa niente");
        }

        // ---------------------------------------------------------------- riquadro

        [Test]
        public void Soglia_PiuVicina_ETesto()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 6).P;
            ParametriSimulazione par = p.Parametri;
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                if (a.Sostegno(IdFazione.Giocatore) == 0 && a.Paura(IdFazione.Giocatore) == 0
                    && a.Sostegno(IdFazione.Rivale) == 0 && a.Paura(IdFazione.Rivale) == 0) continue; // vedi Soglia_TuttiAZero
                SogliaVicina s = DescriviBersaglio.PiuVicina(a, par);
                double distanza = System.Math.Abs(s.Valore - s.Soglia);
                foreach (IdFazione f in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                {
                    Assert.That(distanza, Is.LessThanOrEqualTo(System.Math.Abs(a.Sostegno(f) - par.SogliaSegue)));
                    Assert.That(distanza, Is.LessThanOrEqualTo(System.Math.Abs(a.Paura(f) - par.SogliaSiPiega)));
                }
            }

            Assert.That(Frasi.Soglia(new SogliaVicina(Grandezza.Sostegno, Tu, 50, 60), TipoRivale.BandaDelMercato),
                Is.EqualTo("Sostegno 50 (ti segue a 60)"));
            Assert.That(Frasi.Soglia(new SogliaVicina(Grandezza.Paura, IdFazione.Rivale, 55, 50), TipoRivale.BandaDelMercato),
                Is.EqualTo("Paura della banda 55 (sopra 50: si piega alla banda)"));
            Assert.That(Frasi.Soglia(new SogliaVicina(Grandezza.Sostegno, IdFazione.Rivale, 41.6, 60), TipoRivale.AttivistaRivale),
                Is.EqualTo("Sostegno all'attivista rivale 42 (segue l'attivista rivale a 60)"));
        }

        [Test]
        public void Riquadro_ConAzioneInMano_EffettoORifiuto()
        {
            Partita p = Avviata(1, TipoRivale.BandaDelMercato, 3).P;
            int valido = UnoValido(p, TipoAzione.Parlare);
            Descrizione d = DescriviBersaglio.Di(p, valido, null, null, TipoAzione.Parlare);
            // T29: il totale dell'anteprima esatta, non piu' l'effetto a parole; T69: la riga di chi hai sentito da poco.
            Anteprima a = p.Anteprima(Azione.Parlare(Tu, valido));
            string daPoco = Frasi.ParlareDaPoco(p, new[] { valido });
            Assert.That(d.Effetto, Is.EqualTo(Frasi.TotaleAnteprima(a, Azione.Parlare(Tu, valido), p) + (daPoco != null ? "\n" + daPoco : "")));
            Assert.That(d.Anteprima.Variazioni, Is.EqualTo(a.Variazioni));
            Assert.That(d.Rifiuto, Is.Null);

            p.Esegui(Azione.Parlare(Tu, valido));
            d = DescriviBersaglio.Di(p, valido, null, null, TipoAzione.Parlare);
            Assert.That(d.Effetto, Is.Null);
            Assert.That(d.Rifiuto, Is.EqualTo(Frasi.RifiutoAzione(TipoAzione.Parlare, MotivoRifiuto.GiaParlatoQuestaSettimana, p)));
            StringAssert.StartsWith(Frasi.Rifiuto(MotivoRifiuto.GiaParlatoQuestaSettimana, p), d.Rifiuto);

            int isolato = p.Quartiere.Abitanti[valido].Isolato;
            d = DescriviBersaglio.Di(p, valido, null, null, TipoAzione.Assemblea);
            Assert.That(d.Titolo, Does.StartWith($"Isolato {isolato} · "), "con un'azione sull'isolato vale il suo isolato");

            d = DescriviBersaglio.Di(p, valido, null, null, null);
            Assert.That(d.Effetto, Is.Null);
            Assert.That(d.Righe.Count, Is.EqualTo(1));
        }
    }
}
