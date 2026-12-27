using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Le viste della mappa (parte 1): frecce, cause del consenso, cerchi e stelle del passaparola, paura, quota del parco
    /// in cronaca. Partite vere con le regole del gioco; i dati delle viste si leggono soltanto.
    /// </summary>
    public sealed class VisteTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static IEnumerable<(int Seme, TipoRivale Rivale)> Partite()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 3; seme++)
                    yield return (seme, rivale);
        }

        /// <summary>Una partita con parchi; dopo ogni scatto si chiama <paramref name="dopoLoScatto"/>.</summary>
        private static Giocata Gioca(int seme, TipoRivale rivale, Action<Partita> dopoLoScatto, int settimane = int.MaxValue,
            Action<Giocata> turno = null)
        {
            var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, DelGioco);
            g.P.IncertiNascosti = false; // fermento 3c: qui si guardano i valori veri
            int ultima = g.P.Settimana;
            g.DopoOgniPasso = p =>
            {
                if (p.Settimana == ultima) return;
                ultima = p.Settimana;
                dopoLoScatto(p);
            };
            return g.Gioca(turno ?? AttivistaConParchi, Prima, settimane);
        }

        // ---------------------------------------------------------------- frecce

        [Test]
        public void Frecce_TraIsolatiDiversi_ConLaVoceDeiParchiEsatta()
        {
            int frecceDelParco = 0, altre = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
                Gioca(seme, rivale, p =>
                {
                    List<Freccia> frecce = DatiViste.Frecce(p, p.Settimana);
                    foreach (Freccia f in frecce)
                    {
                        Assert.That(f.Da, Is.Not.EqualTo(f.A));
                        Assert.That(f.Totale, Is.GreaterThan(0));
                        Assert.That(f.Parti.Select(x => x.Tipo).Distinct().Count(), Is.EqualTo(f.Parti.Count));
                    }

                    double parco = frecce.Sum(f => f.Parti.Where(x => x.Tipo == TipoSpinta.Parco).Sum(x => x.Sostegno));
                    double voci = p.VociDelParco.Where(v => v.Settimana == p.Settimana).Sum(v => v.SostegnoArrivato);
                    Assert.That(parco, Is.EqualTo(voci).Within(1e-9));
                    frecceDelParco += frecce.Count(f => f.Parti.Any(x => x.Tipo == TipoSpinta.Parco));
                    altre += frecce.Count(f => f.Parti.Any(x => x.Tipo != TipoSpinta.Parco));
                });

            Assert.That(frecceDelParco, Is.GreaterThan(0), "nessuna voce di parco in 6 partite");
            Assert.That(altre, Is.GreaterThan(0), "nessun passaparola tra isolati in 6 partite");
        }

        /// <summary>Un aiuto a chi conosce gente di un altro isolato: la freccia dell'aiuto e' la somma esatta.</summary>
        [Test]
        public void Frecce_AiutoAiConoscentiDiUnAltroIsolato()
        {
            var g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), null, DelGioco);
            Partita p = g.P;
            Abitante aiutato = p.Quartiere.Abitanti.First(a =>
                p.Quartiere.Rete.Conoscenti(a.Id).Any(c => p.Quartiere.Abitanti[c].Isolato != a.Isolato)
                && p.PuoFare(ElencoAzioni.AzioneSu(TipoAzione.Aiutare, a.Id)) == MotivoRifiuto.Nessuno);
            g.Esegui(ElencoAzioni.AzioneSu(TipoAzione.Aiutare, aiutato.Id));

            List<Freccia> frecce = DatiViste.Frecce(p, p.SettimanaInCorso);
            foreach (int altro in p.Quartiere.Rete.Conoscenti(aiutato.Id).Select(c => p.Quartiere.Abitanti[c].Isolato).Distinct()
                         .Where(i => i != aiutato.Isolato))
            {
                double atteso = p.Quartiere.Isolati[altro].Abitanti.SelectMany(a => p.Cause.Di(a.Id))
                    .Where(v => v.Causa == Causa.Aiutare && v.IdOrigine == aiutato.Id && v.Grandezza == Grandezza.Sostegno && v.Quantita > 0)
                    .Sum(v => v.Quantita);
                Freccia f = frecce.Single(x => x.Da == aiutato.Isolato && x.A == altro && x.Chi == Tu);
                Assert.That(f.Parti.Single(x => x.Tipo == TipoSpinta.Aiuto).Sostegno, Is.EqualTo(atteso).Within(1e-9));
                StringAssert.Contains("aiuto +", Frasi.EtichettaFreccia(f));
            }
        }

        [Test]
        public void Freccia_ConIlPassaparola_DiceCheEUnApprossimazione()
        {
            var f = new Freccia(1, 2, Tu, new List<(TipoSpinta, double)> { (TipoSpinta.Parco, 7.4), (TipoSpinta.Passaparola, 2.2) });
            Assert.That(Frasi.EtichettaFreccia(f), Is.EqualTo("parco +7 · passaparola +2"));
            StringAssert.Contains("approssimazione", Frasi.SpiegaFreccia(f, 5, TipoRivale.BandaDelMercato));
            var soloParco = new Freccia(1, 2, Tu, new List<(TipoSpinta, double)> { (TipoSpinta.Parco, 0.3) });
            Assert.That(Frasi.EtichettaFreccia(soloParco), Is.EqualTo("parco +<1"));
            StringAssert.DoesNotContain("approssimazione", Frasi.SpiegaFreccia(soloParco, 5, TipoRivale.BandaDelMercato));
        }

        [Test]
        public void PauraDegliUomini_ESommaDelPresidio()
        {
            bool vista = false;
            Gioca(1, TipoRivale.BandaDelMercato, p =>
            {
                for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
                {
                    double paura = DatiViste.PauraDegliUomini(p, i, IdFazione.Rivale, p.Settimana);
                    double attesa = p.Quartiere.Isolati[i].Abitanti.SelectMany(a => p.Cause.Di(a.Id))
                        .Where(v => v.Settimana == p.Settimana && v.Causa == Causa.Presidio && v.Grandezza == Grandezza.Paura
                                    && v.Fazione == IdFazione.Rivale)
                        .Sum(v => v.Quantita);
                    Assert.That(paura, Is.EqualTo(attesa).Within(1e-9));
                    vista |= paura > 0;
                }
            });
            Assert.That(vista, Is.True, "la banda non ha mai presidiato");
        }

        // ---------------------------------------------------------------- consenso

        /// <summary>Le cause di ogni settimana, sommate, danno esattamente quanto e' cambiato il sostegno medio.</summary>
        [Test]
        public void CauseDelConsenso_SommateDannoLaVariazione()
        {
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, DelGioco);
                g.P.IncertiNascosti = false; // fermento 3c: la media vera
                int isolati = g.P.Quartiere.Isolati.Count;
                double[] inizio = Enumerable.Range(0, isolati).Select(i => DatiViste.Media(g.P, i, Tu, Grandezza.Sostegno)).ToArray();
                g.Gioca(AttivistaConParchi, Prima, 30);
                Partita p = g.P;
                for (int i = 0; i < isolati; i++)
                {
                    double somma = 0;
                    for (int w = 0; w <= p.SettimanaInCorso; w++)
                    {
                        List<(Causa Causa, double PerPersona)> cause = DatiViste.CauseDelConsenso(p, i, w);
                        Assert.That(cause.Sum(x => x.PerPersona), Is.EqualTo(DatiViste.VariazioneDelConsenso(p, i, w)).Within(1e-9));
                        somma += cause.Sum(x => x.PerPersona);
                    }

                    Assert.That(inizio[i] + somma, Is.EqualTo(DatiViste.Media(p, i, Tu, Grandezza.Sostegno)).Within(1e-9),
                        $"seme {seme}, {rivale}, isolato {i}");
                }
            }
        }

        [Test]
        public void ArrotondaASomma_LePartiSommanoIlTotaleArrotondato()
        {
            var caso = new Random(5);
            for (int prova = 0; prova < 500; prova++)
            {
                double[] parti = Enumerable.Range(0, caso.Next(1, 7)).Select(_ => (caso.NextDouble() - 0.5) * 8).ToArray();
                double[] arrotondate = DatiViste.ArrotondaASomma(parti);
                Assert.That(arrotondate.Sum(), Is.EqualTo(Math.Round(parti.Sum(), 1, MidpointRounding.AwayFromZero)).Within(1e-9));
                for (int i = 0; i < parti.Length; i++)
                    Assert.That(Math.Abs(arrotondate[i] - parti[i]), Is.LessThan(0.1 + 1e-9));
            }
        }

        [Test]
        public void Avviso_SoloSuiTuoiIsolati_VicinoEntroDieciPunti()
        {
            bool vicino = false;
            // Rivale vivo: anche i semi 4-6, se nei primi non capita un isolato vicino alla soglia.
            foreach ((int seme, TipoRivale rivale) in Partite().Concat(new[] { 4, 5, 6 }.SelectMany(s =>
                         new[] { (s, TipoRivale.BandaDelMercato), (s, TipoRivale.AttivistaRivale) })))
            {
                if (vicino && seme > 3) break;
                Gioca(seme, rivale, p =>
                {
                    foreach (Isolato b in p.Quartiere.Isolati)
                    {
                        AvvisoConsenso avviso = DatiViste.Avviso(p, b.Id);
                        if (b.TenutoDa != Tu)
                        {
                            Assert.That(avviso, Is.EqualTo(AvvisoConsenso.Nessuno));
                            continue;
                        }

                        double quota = 100.0 * b.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Tu)) / b.Abitanti.Count;
                        Assert.That(avviso == AvvisoConsenso.VicinoAllaSoglia, Is.EqualTo(quota < p.Parametri.PercentualePerdita + 10));
                        vicino |= avviso == AvvisoConsenso.VicinoAllaSoglia;
                    }
                });
            }

            Assert.That(vicino, Is.True, "mai un isolato vicino alla soglia");
        }

        // ---------------------------------------------------------------- legami

        /// <summary>Chi ha il cerchio prende davvero il passaparola verso di te nello scatto dopo (stessa soglia).</summary>
        [Test]
        public void Cerchio_IlPassaparolaArrivaDavveroNelloScatto()
        {
            int cerchi = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, DelGioco);
                Partita p = g.P;
                while (p.Esito == EsitoPartita.InCorso && p.SettimanaInCorso <= 25)
                {
                    if (p.EventoInAttesa != null)
                    {
                        g.Scegli(Prima(p.EventoInAttesa));
                        continue;
                    }

                    AttivistaConParchi(g);
                    if (p.Esito != EsitoPartita.InCorso || p.EventoInAttesa != null) continue;
                    var conCerchio = p.Quartiere.Abitanti.Where(a => DatiViste.PassaparolaGiaArriva(p, a.Id) && a.Sostegno(Tu) < 100)
                        .Select(a => a.Id).ToList();
                    var senza = p.Quartiere.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Tu)
                                                                && DatiViste.ConoscentiCheSeguono(p, a.Id, Tu) < p.Parametri.ConoscentiPerContagio)
                        .Select(a => a.Id).ToList();
                    int settimana = p.SettimanaInCorso;
                    g.Scatto();
                    foreach (int id in conCerchio)
                        Assert.That(p.Cause.Di(id).Any(v => v.Settimana == settimana && v.Causa == Causa.Contagio && v.Fazione == Tu), Is.True,
                            $"seme {seme}, {rivale}, abitante {id}, settimana {settimana}");
                    foreach (int id in senza)
                        Assert.That(p.Cause.Di(id).Any(v => v.Settimana == settimana && v.Causa == Causa.Contagio && v.Fazione == Tu), Is.False);
                    cerchi += conCerchio.Count;
                }
            }

            Assert.That(cerchi, Is.GreaterThan(0));
        }

        [Test]
        public void Stella_LaPersonaCheNePortaDiPiu_MaiNeiTuoiIsolati()
        {
            int stelle = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
                Gioca(seme, rivale, p =>
                {
                    int soglia = p.Parametri.ConoscentiPerContagio;
                    foreach (Isolato b in p.Quartiere.Isolati)
                    {
                        (int Abitante, int Altri)? stella = DatiViste.Stella(p, b.Id);
                        if (b.TenutoDa == Tu)
                        {
                            Assert.That(stella, Is.Null);
                            continue;
                        }

                        int meglio = b.Abitanti.Max(a => DatiViste.PortaIlPassaparola(p, a.Id));
                        if (meglio == 0)
                        {
                            Assert.That(stella, Is.Null);
                            continue;
                        }

                        Assert.That(stella.Value.Altri, Is.EqualTo(meglio));
                        Assert.That(p.PosizioneDi(p.Quartiere.Abitanti[stella.Value.Abitante]).Segue(Tu), Is.False);
                        // Quelli a cui arriverebbe: conoscenti che non ti seguono, con un seguace in meno della soglia.
                        int pronti = p.Quartiere.Rete.Conoscenti(stella.Value.Abitante).Count(c =>
                            !p.PosizioneDi(p.Quartiere.Abitanti[c]).Segue(Tu) && DatiViste.ConoscentiCheSeguono(p, c, Tu) == soglia - 1);
                        Assert.That(pronti, Is.EqualTo(stella.Value.Altri));
                        stelle++;
                    }
                }, 20);
            Assert.That(stelle, Is.GreaterThan(0));
            Assert.That(Frasi.SeLaConvinci("Irma", 3), Is.EqualTo("Se convinci Irma, il passaparola arriva ad altre 3 persone."));
        }

        [Test]
        public void Legami_PonteVersoGliAltriIsolati()
        {
            Partita p = new Giocata(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52), null, DelGioco).P;
            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                (int conosce, int tiSeguono, List<int> ponte) = DatiViste.Legami(p, a.Id);
                Assert.That(conosce, Is.EqualTo(p.Quartiere.Rete.Conoscenti(a.Id).Count));
                Assert.That(tiSeguono, Is.LessThanOrEqualTo(conosce));
                Assert.That(ponte.Contains(a.Isolato), Is.False);
                Assert.That(ponte, Is.Ordered);
            }

            Assert.That(Frasi.LegamiDi(5, 2, new List<int> { 3, 4 }), Is.EqualTo("Conosce 5 persone: 2 ti seguono. Fa da ponte con gli isolati 3 e 4."));
        }

        // ---------------------------------------------------------------- paura

        [Test]
        public void Paura_ControLAttivista_NessunoFaPauraAllInizio()
        {
            Partita p = new Giocata(new ImpostazioniPartita(1, TipoRivale.AttivistaRivale, 52), null, DelGioco).P;
            Assert.That(DatiViste.NessunoFaPaura(p), Is.True);
            StringAssert.Contains("nessuno fa paura", Frasi.SpiegaVista(Vista.Paura, p));
        }

        [Test]
        public void Paura_AColoriSoloChiSiPiegaOEDivisoPerPaura()
        {
            int aColori = 0;
            Gioca(1, TipoRivale.BandaDelMercato, p =>
            {
                foreach (Abitante a in p.Quartiere.Abitanti)
                {
                    Posizione pos = p.PosizioneDi(a);
                    bool colore = DatiViste.PerPaura(p, a);
                    if (pos.Tipo == TipoPosizione.SiPiega) Assert.That(colore, Is.True);
                    if (pos.Tipo == TipoPosizione.Segue || pos.Tipo == TipoPosizione.Nessuno) Assert.That(colore, Is.False);
                    if (colore) aColori++;
                }
            });
            Assert.That(aColori, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- terreni

        [Test]
        public void Terreni_CinqueGradiniDaVenti()
        {
            Assert.That(DatiViste.Gradino(0), Is.EqualTo(0));
            Assert.That(DatiViste.Gradino(19.4), Is.EqualTo(0));
            Assert.That(DatiViste.Gradino(19.6), Is.EqualTo(1));
            Assert.That(DatiViste.Gradino(100), Is.EqualTo(4));
            Assert.That(DatiViste.Etichetta(4), Is.EqualTo("80–100"));
            Assert.That(DatiViste.TerrenoConsenso.Length, Is.EqualTo(5));
            Assert.That(DatiViste.TerrenoPaura.Length, Is.EqualTo(5));
        }

        // ---------------------------------------------------------------- cronaca e parco

        [Test]
        public void QuotaDelParco_TraZeroEUno_ECronacaSoloDaUnDecimo()
        {
            int conFrase = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, DelGioco);
                var c = new Cronaca();
                c.Osserva(g.P);
                g.DopoOgniPasso = x => c.Osserva(x);
                g.Gioca(AttivistaConParchi, Prima);
                foreach (FattoCronaca f in c.Fatti.Where(f => f.Genere == GenereFatto.IsolatoPreso))
                    if (f.Testo.Contains("voce del parco")) conFrase++;
                for (int i = 0; i < g.P.Quartiere.Isolati.Count; i++)
                    foreach (IdFazione chi in new[] { Tu, IdFazione.Rivale })
                    {
                        (double Quota, int Parco)? q = DatiViste.QuotaDelParco(g.P, i, chi);
                        if (!q.HasValue) continue;
                        Assert.That(q.Value.Quota, Is.InRange(0.0, 1.0));
                        Assert.That(Rete.Confinanti(i, q.Value.Parco), Is.True);
                    }
            }

            Assert.That(conFrase, Is.GreaterThan(0), "nessuna presa spinta dal parco in 6 partite");
            Assert.That(Frasi.Frazione(0.34), Is.EqualTo("circa un terzo"));
            Assert.That(Frasi.SpintaDalParco(0.34, 3, Tu, TipoRivale.BandaDelMercato),
                Is.EqualTo("Lì circa un terzo della tua spinta veniva dalla voce del parco dell'isolato 3."));
        }

        [Test]
        public void DalParco_FinoraESettimana()
        {
            Gioca(1, TipoRivale.AttivistaRivale, p =>
            {
                foreach (Isolato b in p.Quartiere.Isolati)
                    foreach (IdFazione chi in new[] { Tu, IdFazione.Rivale })
                    {
                        (double finora, double settimana) = DatiViste.DalParco(p, b.Id, chi);
                        Assert.That(finora, Is.EqualTo(p.VociDelParco.Where(v => v.Parco == b.Id && v.Chi == chi).Sum(v => v.SostegnoArrivato)).Within(1e-9));
                        Assert.That(settimana, Is.LessThanOrEqualTo(finora + 1e-9));
                    }
            });
        }

        // ---------------------------------------------------------------- sola lettura

        /// <summary>Calcolare tutte le viste a ogni passo non cambia la partita: si rigioca identica.</summary>
        [TestCase(2, TipoRivale.BandaDelMercato)]
        [TestCase(3, TipoRivale.AttivistaRivale)]
        public void ConLeVisteAccese_LaPartitaEIdentica(int seme, TipoRivale rivale)
        {
            var impostazioni = new ImpostazioniPartita(seme, rivale, 52);
            var con = new Giocata(impostazioni, null, DelGioco) { DopoOgniPasso = TutteLeViste };
            con.Gioca(AttivistaConParchi, Prima);
            var senza = new Giocata(impostazioni, null, DelGioco).Gioca(AttivistaConParchi, Prima);
            Assert.That(RegistroPartita.Stato(con.P).ToString(), Is.EqualTo(RegistroPartita.Stato(senza.P).ToString()));
            Assert.That(con.P.Azioni.Count, Is.EqualTo(senza.P.Azioni.Count));
            Assert.That(con.P.Esito, Is.EqualTo(senza.P.Esito));
        }

        private static void TutteLeViste(Partita p)
        {
            DatiViste.Frecce(p, p.Settimana);
            DatiViste.Frecce(p, p.SettimanaInCorso);
            for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
            {
                DatiViste.Media(p, i, Tu, Grandezza.Sostegno);
                DatiViste.Media(p, i, IdFazione.Rivale, Grandezza.Paura);
                DatiViste.CauseDelConsenso(p, i, p.Settimana);
                DatiViste.Avviso(p, i);
                DatiViste.Stella(p, i);
                DatiViste.VociArrivateQui(p, i);
                DatiViste.DalParco(p, i, Tu);
                DatiViste.QuotaDelParco(p, i, Tu);
                DatiViste.PauraDegliUomini(p, i, IdFazione.Rivale, p.Settimana);
            }

            foreach (Abitante a in p.Quartiere.Abitanti)
            {
                DatiViste.PassaparolaGiaArriva(p, a.Id);
                DatiViste.Legami(p, a.Id);
                DatiViste.PerPaura(p, a);
            }

            foreach (Vista v in Enum.GetValues(typeof(Vista)))
            {
                Frasi.DomandaVista(v, p);
                Frasi.SpiegaVista(v, p);
            }
        }
    }
}
