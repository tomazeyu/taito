using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Passo "Quartiere in fermento", parte 4 nel gioco: le scelte degli eventi nuovi dal nucleo (testi, costi, motivi),
    /// riparare nel menu del lotto, corrompere nella barra, i voti sulle targhe, la cronaca, i ricordi, la guida.
    /// </summary>
    public class FermentoParte4GiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        /// <summary>
        /// Gioca le partite dei semi dati con le regole del gioco e il copione del costruttore; a ogni evento chiama
        /// <paramref name="evento"/> e sceglie quello che restituisce (null: ha gia' scelto lui).
        /// </summary>
        private static void Gioca(int semi, Func<Partita, Evento, SceltaEvento?> evento, Action<Partita> settimana = null)
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= semi; seme++)
                {
                    var g = new RegistroTests.Giocata(new ImpostazioniPartita(seme, rivale, 52), null, new ParametriSimulazione());
                    int ultima = -1;
                    while (g.P.Esito == EsitoPartita.InCorso)
                    {
                        if (g.P.EventoInAttesa is Evento e)
                        {
                            if (evento(g.P, e) is SceltaEvento s)
                            {
                                Assert.That(e.Scelte, Has.Member(s), e.Tipo.ToString());
                                g.Scegli(s);
                            }
                        }
                        else if (g.P.SettimanaInCorso != ultima)
                        {
                            ultima = g.P.SettimanaInCorso;
                            settimana?.Invoke(g.P);
                            RegistroTests.AttivistaCostruttore(g);
                        }
                        else g.Scatto();
                    }
                }
        }

        [Test]
        public void Scelte_DegliEventiNuovi_DalNucleo_ConTestiCostiEMotivi()
        {
            var tipi = new HashSet<TipoEvento>();
            int turno = 0, spente = 0;
            Gioca(4, (p, e) =>
            {
                if (p.ScelteMostrate(e) is not IReadOnlyList<SceltaEvento> mostrate) return e.Scelte[0];
                string[] nomi = Nomi.Assegna(1, p.Quartiere.Abitanti.Count);
                tipi.Add(e.Tipo);
                Assert.That(Frasi.TitoloEvento(e.Tipo), Does.Not.Match("[a-z][A-Z]"), "un titolo, non il nome nel codice");
                Assert.That(Frasi.DescrizioneEvento(e, p, nomi), Is.Not.Empty, e.Tipo.ToString());

                List<VoceScelta> voci = ElencoAzioni.Scelte(p);
                Assert.That(voci.Select(v => v.Scelta), Is.EqualTo(mostrate));
                Assert.That(voci.Where(v => v.Possibile).Select(v => v.Scelta), Is.EquivalentTo(e.Scelte));
                Assert.That(voci.Any(v => v.Possibile && v.Tempo == 0 && v.Denaro == 0), Is.True, $"{e.Tipo}: una scelta gratuita");
                foreach (VoceScelta v in voci)
                {
                    Assert.That(Frasi.Scelta(v.Scelta), Does.Not.Match("[a-z][A-Z]"), "un testo, non il nome nel codice");
                    Assert.That(Frasi.EffettoSceltaSituazione(e, v.Scelta, p, nomi), Is.Not.Empty, v.Scelta.ToString());
                    if (v.Possibile) continue;
                    spente++;
                    Assert.That(v.Motivo, Is.Not.EqualTo(MotivoRifiuto.Nessuno), v.Scelta.ToString());
                    Assert.That(Frasi.RifiutoSceltaSituazione(v, p), Is.Not.Empty, v.Scelta.ToString());
                }

                // Il costo della voce e' quello che si paga davvero.
                VoceScelta voce = voci.Where(v => v.Possibile).ElementAt(turno++ % e.Scelte.Count);
                Fazione io = p.Fazione(Tu);
                (int tempo, int denaro) = (io.Tempo, io.Denaro);
                Assert.That(p.Scegli(voce.Scelta).Fatta, Is.True);
                Assert.AreEqual(voce.Tempo, tempo - io.Tempo, voce.Scelta.ToString());
                // Rivale vivo 4b: «Chiedere 50 crediti in più» non costa, porta 50 crediti se lui li ha.
                if (voce.Scelta == SceltaEvento.ChiedereCinquanta)
                    Assert.That(denaro - io.Denaro, Is.EqualTo(0).Or.EqualTo(-p.Parametri.CreditiInPiuChiesti));
                // T64: l'investitore e il fornitore a credito portano crediti.
                else if (voce.Scelta == SceltaEvento.VendereLaCasella) Assert.That(denaro - io.Denaro, Is.EqualTo(-p.Parametri.CreditiInvestitore));
                else if (voce.Scelta == SceltaEvento.ComprareACredito) Assert.That(denaro - io.Denaro, Is.EqualTo(-p.Parametri.CreditiACredito));
                else Assert.AreEqual(voce.Denaro, denaro - io.Denaro, voce.Scelta.ToString());
                return null;
            });

            Assert.That(tipi.Count, Is.GreaterThanOrEqualTo(3), string.Join(", ", tipi));
            // Le scelte spente sono rare in queste partite: i motivi del nucleo si provano anche uno per uno.
            var partita = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            foreach (MotivoRifiuto m in new[]
                     {
                         MotivoRifiuto.DenaroInsufficiente, MotivoRifiuto.TempoInsufficiente, MotivoRifiuto.PocheConTe,
                         MotivoRifiuto.TestimoneNonValido, MotivoRifiuto.NessunPosto, MotivoRifiuto.NonTiSegue,
                         MotivoRifiuto.MaiAvutoUomini, MotivoRifiuto.SceltaNonPossibile
                     })
                Assert.That(Frasi.RifiutoSceltaSituazione(new VoceScelta(SceltaEvento.CurareTutti, false, 1, 40, m), partita), Is.Not.Empty, m.ToString());
            TestContext.WriteLine($"scelte spente viste: {spente}");
        }

        [Test]
        public void Incendio_LasciatoChiuso_RiparaNelMenuDelLotto_ColCostoDelNucleo()
        {
            int viste = 0;
            Gioca(6, (p, e) =>
            {
                if (e.Tipo != TipoEvento.Incendio || !e.Scelte.Contains(SceltaEvento.LasciarloChiuso)) return Ultima(e);
                return SceltaEvento.LasciarloChiuso;
            }, p =>
            {
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    foreach (Edificio ed in i.Edifici.Where(x => x.Incendiato && x.Di == Tu))
                    {
                        VoceLotto v = MenuDelLotto.Di(p, i.Id, ed.Lotto).Voci.Single(x => x.Voce.Tipo == TipoAzione.Riparare);
                        Assert.AreEqual(p.CostoRiparare(ed), v.Voce.Denaro);
                        viste++;
                    }

                    foreach (Attivita a in i.Attivita.Where(x => x.Incendiata && x.Di == Tu))
                    {
                        VoceLotto v = MenuDelLotto.Di(p, i.Id, MenuDelLotto.LottoDellAttivita(a.Id)).Voci
                            .Single(x => x.Voce.Tipo == TipoAzione.Riparare);
                        Assert.AreEqual(p.CostoRiparare(a), v.Voce.Denaro);
                        StringAssert.Contains("bruciat", string.Join(" ", Frasi.StatoAttivita(p, a)));
                        viste++;
                    }
                }
            });

            Assume.That(viste, Is.GreaterThan(0), "nessun incendio lasciato chiuso nei semi provati");
        }

        /// <summary>L'ultima scelta possibile: di solito quella gratuita.</summary>
        private static SceltaEvento Ultima(Evento e) => e.Scelte[e.Scelte.Count - 1];

        [Test]
        public void Corrompere_NellaBarra_GruppoUomini_SenzaBersaglio_ESpentoConLaRegola()
        {
            var par = new ParametriSimulazione();
            Assert.That(ElencoAzioni.DellaBarra(par), Has.Member(TipoAzione.CorrompereLaPolizia));
            Assert.That(ElencoAzioni.SenzaBersaglioDa(TipoAzione.CorrompereLaPolizia), Is.True);
            Assert.That(ElencoAzioni.DellaBarra(new ParametriSimulazione { CorromperePossibile = false }),
                Has.No.Member(TipoAzione.CorrompereLaPolizia));
            StringAssert.Contains(par.SettimaneCorrotto.ToString(), Frasi.Effetto(TipoAzione.CorrompereLaPolizia, par));
            Assert.That(Frasi.Rifiuto(MotivoRifiuto.NessunaPolizia, new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52))),
                Is.Not.Empty);
        }

        [Test]
        public void Elezioni_VotiSulleTargheInCampagna_PoiIlRisultato_ELaCronaca()
        {
            bool campagna = false, dopo = false;
            var g = new RegistroTests.Giocata(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale, 52), null, new ParametriSimulazione());
            Partita p = g.P;
            var cronaca = new Cronaca { Nomi = Nomi.Assegna(2, p.Quartiere.Abitanti.Count) };
            cronaca.Osserva(p);
            g.DopoOgniPasso = x =>
            {
                cronaca.Osserva(x);
                DatiTarga d = Targhe.Di(p, 0, 0);
                if (p.CampagnaElettorale)
                {
                    campagna = true;
                    StringAssert.StartsWith("voti ", d.Voti);
                    StringAssert.Contains("Elezioni", Frasi.Elezioni(p));
                }
                else if (p.Elezioni != null)
                {
                    dopo = true;
                    StringAssert.StartsWith("votato ", d.Voti);
                    Assert.That(Frasi.Elezioni(p), Is.Not.Empty);
                }
                else Assert.That(d.Voti, Is.Null);
            };
            g.Gioca(RegistroTests.AttivistaCostruttore, Ultima, p.SettimanaDelVoto + 1);

            Assume.That(p.Elezioni, Is.Not.Null, "partita finita prima del voto");
            Assert.That(campagna && dopo, Is.True);
            Assert.That(cronaca.Fatti.Count(f => f.Genere == GenereFatto.Situazioni && f.Settimana == p.Elezioni.Settimana), Is.EqualTo(1));
        }

        [Test]
        public void Elezioni_Spente_NienteVotiNeAvviso()
        {
            var g = new RegistroTests.Giocata(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale, 52), null,
                new ParametriSimulazione { ElezioniPossibili = false });
            g.DopoOgniPasso = x => Assert.That(Targhe.Di(x, 0, 0).Voti, Is.Null);
            g.Gioca(RegistroTests.AttivistaCostruttore, Ultima, g.P.SettimanaDelVoto + 1);
            Assert.That(g.P.SettimanaInCorso, Is.GreaterThan(g.P.SettimanaDelVoto));
            Assert.That(g.P.Elezioni, Is.Null);
        }

        [Test]
        public void Storie_ITitoliConIlMomento_EIRicordiNellaScheda()
        {
            var ricordi = new List<Ricordo>();
            Gioca(3, (p, e) =>
            {
                if (!Partita.EStoria(e.Tipo)) return Ultima(e);
                StringAssert.EndsWith($"({e.Momento} di 3)", Frasi.TitoloEvento(e.Tipo) + Frasi.MomentoDellaStoria(e));
                return e.Scelte[0];
            }, p =>
            {
                foreach (Ricordo r in p.Ricordi.Except(ricordi).ToList())
                {
                    ricordi.Add(r);
                    string testo = Frasi.Ricordo(r);
                    StringAssert.Contains($"Settimana {r.Settimana}", testo);
                    StringAssert.Contains(Frasi.Scelta(r.Scelta), testo);
                }
            });

            Assume.That(ricordi, Is.Not.Empty, "nessuna storia nei semi provati");
        }

        [Test]
        public void Guida_LeSituazioni_ConINumeriDeiParametri_SpenteSenzaRighe()
        {
            var par = new ParametriSimulazione();
            string guida = string.Join("\n", Frasi.GuidaSituazioniBasi(par));
            StringAssert.Contains(par.PremioElezioni.ToString(), guida);
            StringAssert.Contains(par.SettimaneFinaliSenzaEventi.ToString(), guida);
            Assert.That(Frasi.GuidaSituazioniSimboli(par), Has.Count.EqualTo(4)); // T70: i cartelli di legno

            var spenti = new ParametriSimulazione
            {
                EventiPiuFitti = false, ElezioniPossibili = false, StoriePossibili = false, CorromperePossibile = false,
                IncendioPossibile = false, BlackoutPossibile = false, InfluenzaPossibile = false, Scioperi = false
            };
            Assert.That(Frasi.GuidaSituazioniBasi(spenti), Is.Empty);
            Assert.That(Frasi.GuidaSituazioniSimboli(spenti), Is.Empty);
        }
    }
}
