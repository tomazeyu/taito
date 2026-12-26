using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;
using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo D, parte 2 (T27): storia della partita, momenti decisivi, resa delle azioni, avviso del conto.</summary>
    public sealed class StoriaDellaPartitaTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;
        private const IdFazione Lui = IdFazione.Rivale;

        /// <summary>Una partita in cui il giocatore non fa niente e la banda vince per controllo (il primo seme che va cosi').</summary>
        private static (Giocata G, StoriaDellaPartita S, List<(int Settimana, int Tuoi, int Suoi)> Veri, List<Conto> Conti) BandaCheVince()
        {
            for (int seme = 1; seme <= 30; seme++)
            {
                var g = new Giocata(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), null);
                var s = new StoriaDellaPartita();
                s.Osserva(g.P);
                var veri = new List<(int, int, int)> { (g.P.SettimanaInCorso - 1, g.P.IsolatiTenuti(Tu), g.P.IsolatiTenuti(Lui)) };
                var conti = new List<Conto>();
                int settimana = g.P.SettimanaInCorso;
                g.DopoOgniPasso = p =>
                {
                    s.Osserva(p);
                    s.Osserva(p); // osservare due volte non aggiunge niente
                    if (p.SettimanaInCorso != settimana)
                    {
                        settimana = p.SettimanaInCorso;
                        veri.Add((p.SettimanaInCorso - 1, p.IsolatiTenuti(Tu), p.IsolatiTenuti(Lui)));
                    }

                    Conto c = ContoDellaVittoria.Di(p);
                    if (c != null) conti.Add(c);
                };
                g.Gioca(_ => { }, Prima);
                if (g.P.Esito == EsitoPartita.BattutoDalRivale) return (g, s, veri, conti);
            }

            Assert.Fail("nessun seme da 1 a 30 in cui la banda vince da sola");
            return default;
        }

        [Test]
        public void Settimane_ComeGliIsolatiVeri_EPassaggiCoerenti()
        {
            (Giocata g, StoriaDellaPartita s, var veri, _) = BandaCheVince();
            Assert.That(s.Settimane.Select(x => (x.Settimana, x.Tuoi, x.DelRivale)), Is.EqualTo(veri));

            // Ogni passaggio "preso" dice quanti isolati ha chi lo prende subito dopo; l'ultimo stato coincide con la partita.
            foreach (PassaggioDiMano m in s.Passaggi.Where(m => m.Preso))
            {
                IsolatiDellaSettimana dopo = s.Settimane.First(x => x.Settimana == m.Settimana);
                Assert.That(m.Dopo, Is.EqualTo(m.Chi == Tu ? dopo.Tuoi : dopo.DelRivale), $"settimana {m.Settimana}");
                IsolatiDellaSettimana prima = s.Settimane.Last(x => x.Settimana < m.Settimana);
                int soglia = g.P.Parametri.IsolatiPerVittoria;
                Assert.That(m.ParteIlConto, Is.EqualTo((m.Chi == Tu ? prima.Tuoi : prima.DelRivale) < soglia && m.Dopo >= soglia));
            }

            for (int i = 0; i < g.P.Quartiere.Isolati.Count; i++)
            {
                PassaggioDiMano ultimo = s.Passaggi.LastOrDefault(m => m.Isolato == i);
                if (ultimo == null) continue;
                // Nello stesso scatto prima si perde, poi si prende: l'ultimo passaggio dice chi lo tiene.
                IdFazione? atteso = ultimo.Preso ? ultimo.Chi : (IdFazione?)null;
                Assert.That(g.P.Quartiere.Isolati[i].TenutoDa, Is.EqualTo(atteso), $"isolato {i}");
            }
        }

        [Test]
        public void MomentiDecisivi_AlPiuTre_ConIlConto_EVociVere()
        {
            (Giocata g, StoriaDellaPartita s, _, _) = BandaCheVince();
            List<PassaggioDiMano> momenti = s.MomentiDecisivi(g.P);
            Assert.That(momenti.Count, Is.InRange(1, 3));
            Assert.That(momenti.Select(m => m.Settimana), Is.Ordered);
            Assert.That(momenti.Any(m => m.Chi == Lui && m.Preso && m.ParteIlConto), "c'e' il passaggio che ha fatto partire il conto");

            foreach (PassaggioDiMano m in momenti)
            {
                if (m.VoceDalla.HasValue)
                    Assert.That(g.P.Voci.Any(v => v.Fazione == m.Chi && v.Isolato == m.Isolato && v.Settimana == m.VoceDalla.Value));
                string frase = Frasi.Momento(m, g.P.Rivale, g.P.Parametri.SettimanePerVittoria);
                StringAssert.StartsWith($"Settimana {m.Settimana}. ", frase);
                StringAssert.Contains($"l'isolato {m.Isolato}", frase);
            }
        }

        [Test]
        public void Conto_DelRivale_SettimaneGiuste_EIsolatoPiuDebole()
        {
            (Giocata g, _, _, List<Conto> conti) = BandaCheVince();
            Assert.That(conti.Count, Is.GreaterThan(0), "l'avviso deve comparire prima della sconfitta");
            foreach (Conto c in conti)
            {
                Assert.That(c.Fazione, Is.EqualTo(Lui));
                Assert.That(c.Isolati, Is.GreaterThanOrEqualTo(g.P.Parametri.IsolatiPerVittoria));
                Assert.That(c.Servono, Is.EqualTo(g.P.Parametri.SettimanePerVittoria));
                Assert.That(c.Mancano, Is.EqualTo(System.Math.Max(1, c.Servono - c.DiFila)));
                Assert.That(c.IsolatoDebole.HasValue);
                StringAssert.StartsWith($"La banda ha {c.Isolati} isolati: tra {c.Mancano} settiman", c.Titolo);
                Assert.That(c.Riga, Is.EqualTo("Toglile un isolato per fermare il conto."));
            }

            // A partita finita l'avviso non c'e' piu'.
            Assert.That(ContoDellaVittoria.Di(g.P), Is.Null);
        }

        [Test]
        public void Conto_IsolatoPiuDebole_QuotaPiuBassa()
        {
            var g = new Giocata(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), null);
            int controllati = 0;
            g.DopoOgniPasso = p =>
            {
                int? debole = ContoDellaVittoria.PiuDebole(p, Lui);
                var suoi = p.Quartiere.Isolati.Where(i => i.TenutoDa == Lui).ToList();
                if (suoi.Count == 0)
                {
                    Assert.That(debole, Is.Null);
                    return;
                }

                double Quota(Isolato i) => (double)i.Abitanti.Count(a => p.PosizioneDi(a).StaCon(Lui)) / i.Abitanti.Count;
                double minima = suoi.Min(Quota);
                Assert.That(Quota(p.Quartiere.Isolati[debole.Value]), Is.EqualTo(minima));
                Assert.That(debole, Is.EqualTo(suoi.First(i => Quota(i) == minima).Id));
                controllati++;
            };
            g.Gioca(_ => { }, Prima, 30);
            Assert.That(controllati, Is.GreaterThan(0));
        }

        [Test]
        public void Resa_DalleVariazioniVere_SoloAzioniFatte()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), RegoleDiPrima());
            var s = new StoriaDellaPartita();
            s.Osserva(p);
            var sostegno = new Dictionary<TipoAzione, double>();
            var volte = new Dictionary<TipoAzione, int>();
            for (int settimana = 0; settimana < 8 && p.Esito == EsitoPartita.InCorso; settimana++)
            {
                var richieste = new List<Azione>();
                foreach (Abitante a in p.Quartiere.Abitanti)
                    richieste.Add(new Azione(Tu, TipoAzione.ChiedereAUnMilitante, a.Id));
                richieste.Add(new Azione(Tu, TipoAzione.Assemblea, settimana % p.Quartiere.Isolati.Count));
                foreach (Abitante a in p.Quartiere.Abitanti.Take(6))
                    richieste.Add(new Azione(Tu, TipoAzione.Parlare, a.Id));
                richieste.Add(new Azione(Tu, TipoAzione.Intimidire, 0)); // non conta: non convince
                foreach (Azione azione in richieste)
                {
                    EsitoAzione esito = p.Esegui(azione);
                    s.Azione(p, azione, esito);
                    s.Osserva(p);
                    if (!esito.Fatta || !StoriaDellaPartita.AzioniCheConvincono.Contains(azione.Tipo)) continue;
                    volte[azione.Tipo] = volte.GetValueOrDefault(azione.Tipo) + 1;
                    sostegno[azione.Tipo] = sostegno.GetValueOrDefault(azione.Tipo)
                                            + esito.Variazioni.Where(v => v.Fazione == Tu && v.Grandezza == Grandezza.Sostegno).Sum(v => v.Quantita);
                }

                while (p.EventoInAttesa != null) p.Scegli(Prima(p.EventoInAttesa));
                p.AvanzaScatto();
                s.Osserva(p);
            }

            List<Resa> rese = s.Rese();
            Assert.That(rese.Select(r => r.Tipo), Is.EqualTo(StoriaDellaPartita.AzioniCheConvincono.Where(volte.ContainsKey)));
            Assert.That(rese.Select(r => r.Tipo), Does.Contain(TipoAzione.Parlare));
            foreach (Resa r in rese)
            {
                Assert.That(r.Volte, Is.EqualTo(volte[r.Tipo]), r.Tipo.ToString());
                Assert.That(r.MezzeGiornate, Is.EqualTo(volte[r.Tipo] * p.CostoDi(r.Tipo).Tempo), r.Tipo.ToString());
                Assert.That(r.Sostegno, Is.EqualTo(sostegno[r.Tipo]).Within(1e-9), r.Tipo.ToString());
                Assert.That(r.PerMezzaGiornata, Is.EqualTo(r.Sostegno / r.MezzeGiornate).Within(1e-9));
            }
        }

        [Test]
        public void Frasi_Momento_ComeNellEsempio()
        {
            var m = new PassaggioDiMano(41, 1, Lui, true, 5, true, false, 34);
            Assert.That(Frasi.Momento(m, TipoRivale.BandaDelMercato, 4),
                Is.EqualTo("Settimana 41. La banda prende l'isolato 1, il quinto. Parte il conto delle 4 settimane. Ne girava voce dalla settimana 34."));
            Assert.That(Frasi.Momento(new PassaggioDiMano(30, 2, Tu, false, 4, false, true, null), TipoRivale.BandaDelMercato, 4),
                Is.EqualTo("Settimana 30. Perdi l'isolato 2: ne restano 4. Il conto si ferma."));
            Assert.That(Frasi.Momento(new PassaggioDiMano(9, 3, Lui, false, 1, false, false, null), TipoRivale.AttivistaRivale, 4),
                Is.EqualTo("Settimana 9. L'attivista rivale perde l'isolato 3: ne resta 1."));
            Assert.That(Frasi.Isolati(1), Is.EqualTo("1 isolato"));
            Assert.That(Frasi.TraSettimane(1), Is.EqualTo("tra 1 settimana"));
            Assert.That(Frasi.TraSettimane(3), Is.EqualTo("tra 3 settimane"));
        }
    }
}
