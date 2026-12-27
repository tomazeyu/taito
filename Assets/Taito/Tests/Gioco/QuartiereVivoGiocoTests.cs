using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;
using static Taito.Gioco.Tests.RegistroTests;

namespace Taito.Gioco.Tests
{
    /// <summary>
    /// Quartiere vivo, seconda parte (T35): cronaca, targa, frasi della scheda e dell'anteprima, "Perche' e' cambiata".
    /// Partite vere con le regole del gioco; i numeri delle frasi vengono dal nucleo e da Parametri.
    /// </summary>
    public sealed class QuartiereVivoGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private static (Giocata G, Cronaca C) ConCronaca(int seme, TipoRivale rivale, ParametriSimulazione parametri = null,
            Action<Partita, Cronaca> dopo = null, int settimane = int.MaxValue)
        {
            var g = new Giocata(new ImpostazioniPartita(seme, rivale, 52), null, parametri ?? DelGioco);
            var c = new Cronaca();
            c.Osserva(g.P);
            g.DopoOgniPasso = x =>
            {
                c.Osserva(x);
                c.Osserva(x); // osservare due volte non aggiunge niente
                dopo?.Invoke(x, c);
            };
            g.Gioca(AttivistaConParchi, Prima, settimane);
            return (g, c);
        }

        private static IEnumerable<(int Seme, TipoRivale Rivale)> Partite()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
                for (int seme = 1; seme <= 3; seme++)
                    yield return (seme, rivale);
        }

        // ---------------------------------------------------------------- frasi delle azioni sugli isolati

        /// <summary>Il primo isolato dove l'azione si puo' fare; giocando la partita finche' c'e' (al massimo 30 settimane).</summary>
        private static (Partita P, Azione Azione) PrimaPossibile(TipoAzione tipo, ParametriSimulazione parametri = null)
        {
            var g = new Giocata(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato, 52), null, parametri ?? DelGioco);
            Azione trovata = null;
            g.DopoOgniPasso = x =>
            {
                if (trovata != null || x.Settimana < 1) return;
                trovata = x.Quartiere.Isolati.Select(i => ElencoAzioni.AzioneSu(tipo, i.Id)).FirstOrDefault(a => x.PuoFare(a) == MotivoRifiuto.Nessuno);
                if (trovata != null) throw new Trovata();
            };
            try { g.Gioca(AttivistaConParchi, Prima, 30); }
            catch (Trovata) { }
            Assert.That(trovata, Is.Not.Null, $"{tipo}: nessun isolato possibile in 30 settimane");
            return (g.P, trovata);
        }

        private sealed class Trovata : Exception { }

        [Test]
        public void Reazioni_OgniAzioneSugliIsolati_LaSuaFrase()
        {
            var frasi = new Dictionary<TipoAzione, string>();
            foreach (TipoAzione tipo in ElencoAzioni.SuIsolato)
            {
                (Partita p, Azione azione) = PrimaPossibile(tipo);
                EsitoAzione esito = p.Esegui(azione);
                Assert.That(esito.Fatta, Is.True, tipo.ToString());
                List<Reazione> reazioni = ElencoReazioni.DopoLAzione(p, azione, esito);
                Reazione sopra = reazioni.First(r => !r.SuAbitante && r.Id == azione.Bersaglio);
                Assert.That(sopra.Frase, Is.EqualTo(ElencoReazioni.FraseSuIsolato(p, azione, esito)), tipo.ToString());
                frasi[tipo] = sopra.Frase;
            }

            Assert.That(frasi[TipoAzione.Assemblea], Does.EndWith("all'assemblea"));
            Assert.That(frasi[TipoAzione.ChiedereIlPizzo], Is.EqualTo("Da ora qui si paga il pizzo"));
            Assert.That(frasi[TipoAzione.ParcoConIVicini], Is.EqualTo("Qui nasce un parco: pronto tra 3 settimane"));
            Assert.That(frasi[TipoAzione.ParcoAPagamento], Is.EqualTo("Qui nasce un parco: pronto tra 3 settimane"));
            foreach (KeyValuePair<TipoAzione, string> kv in frasi)
                if (kv.Key != TipoAzione.ChiedereIlPizzo) Assert.That(kv.Value, Does.Not.Contain("pizzo"), kv.Key.ToString());

            // Il numero viene da SettimaneParco; un'azione senza frase propria dice solo il suo nome, mai quella del pizzo.
            Assert.That(Frasi.ReazioneParco(new ParametriSimulazione { SettimaneParco = 1 }), Is.EqualTo("Qui nasce un parco: pronto tra 1 settimana"));
            var nuova = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), DelGioco);
            EsitoAzione qualunque = nuova.Esegui(ElencoAzioni.PerAbitante(nuova, 0).First(v => v.Possibile).Azione);
            Assert.That(ElencoReazioni.FraseSuIsolato(nuova, new Azione(Tu, TipoAzione.Intimidire, 0), qualunque),
                Is.EqualTo(Frasi.NomeAzione(TipoAzione.Intimidire)));
        }

        [Test]
        public void Rifiuto_IsolatoNonTuo_DipendeDallAzione()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), DelGioco);
            foreach (TipoAzione tipo in ElencoAzioni.SuIsolato)
            {
                string testo = Frasi.RifiutoAzione(tipo, MotivoRifiuto.IsolatoNonTuo, p);
                if (tipo == TipoAzione.ChiedereIlPizzo) StringAssert.StartsWith("Il pizzo si chiede solo dove comandi tu.", testo);
                else if (ElencoAzioni.Parchi.Contains(tipo)) StringAssert.StartsWith("Il parco si fa solo in un isolato tuo.", testo);
                else Assert.That(testo, Does.Not.Contain("pizzo").And.Not.Contain("parco"), tipo.ToString());
            }

            // Nel riquadro sulla mappa: il parco su un isolato non tuo.
            Isolato altrui = p.Quartiere.Isolati.First(i => i.TenutoDa != Tu);
            Assert.That(p.PuoFare(new Azione(Tu, TipoAzione.ParcoAPagamento, altrui.Id)), Is.EqualTo(MotivoRifiuto.IsolatoNonTuo));
        }

        /// <summary>Le azioni il cui pulsante puo' dire "isolato non tuo" o "c'e' gia'".</summary>
        private static readonly TipoAzione[] SuUnIsolatoTuo = { TipoAzione.ChiedereIlPizzo, TipoAzione.ParcoConIVicini, TipoAzione.ParcoAPagamento };

        [Test]
        public void PulsanteSpento_IlMotivoVieneDaiTuoiIsolati()
        {
            var visti = new HashSet<(TipoAzione, MotivoRifiuto)>();
            foreach ((int seme, TipoRivale rivale) in Partite())
                ConCronaca(seme, rivale, dopo: (p, _) => ControllaIPulsanti(p, visti));
            // Partita in cui il parco con i vicini non si puo' mai fare per i seguaci: il motivo e' quello.
            ConCronaca(1, TipoRivale.BandaDelMercato, new ParametriSimulazione { SeguaciParcoVicini = 1000 },
                (p, _) => ControllaIPulsanti(p, visti), 20);

            Assert.That(visti, Does.Contain((TipoAzione.ParcoConIVicini, MotivoRifiuto.IsolatoNonTuo)));
            Assert.That(visti, Does.Contain((TipoAzione.ParcoConIVicini, MotivoRifiuto.SeguaciInsufficienti)));
            Assert.That(visti, Does.Contain((TipoAzione.ParcoAPagamento, MotivoRifiuto.ParcoGiaPresente)));
            Assert.That(visti, Does.Contain((TipoAzione.ChiedereIlPizzo, MotivoRifiuto.IsolatoNonTuo)));

            var nuova = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato), DelGioco);
            Assert.That(Frasi.MotivoBreve(TipoAzione.ParcoAPagamento, MotivoRifiuto.ParcoGiaPresente, nuova), Is.EqualTo("parco già fatto"));
            Assert.That(Frasi.MotivoBreve(TipoAzione.ParcoConIVicini, MotivoRifiuto.SeguaciInsufficienti, nuova), Is.EqualTo("servono 3 seguaci"));
            Assert.That(Frasi.MotivoBreve(TipoAzione.ParcoConIVicini, MotivoRifiuto.IsolatoNonTuo, nuova), Is.EqualTo("serve un isolato tuo"));
        }

        private static void ControllaIPulsanti(Partita p, HashSet<(TipoAzione, MotivoRifiuto)> visti)
        {
            if (p.Esito != EsitoPartita.InCorso || p.EventoInAttesa != null) return;
            List<Isolato> tuoi = p.Quartiere.Isolati.Where(i => i.TenutoDa == Tu).ToList();
            foreach (TipoAzione tipo in SuUnIsolatoTuo)
            {
                MotivoRifiuto motivo = ElencoAzioni.MotivoDelPulsante(p, tipo);
                visti.Add((tipo, motivo));
                string dove = $"settimana {p.Settimana}, {tipo}, tuoi {tuoi.Count}: {motivo}";
                if (motivo == MotivoRifiuto.IsolatoNonTuo) Assert.That(tuoi, Is.Empty, dove);
                if (tuoi.Count == 0) Assert.That(motivo, Is.EqualTo(MotivoRifiuto.IsolatoNonTuo), dove);
                if (motivo == MotivoRifiuto.ParcoGiaPresente)
                    Assert.That(tuoi.All(i => i.Parco(p.SettimanaInCorso) != StatoParco.Nessuno), dove);
                if (motivo == MotivoRifiuto.PizzoGiaAttivo) Assert.That(tuoi.All(i => i.PizzoAttivo), dove);
                if (tipo == TipoAzione.ParcoConIVicini && motivo == MotivoRifiuto.SeguaciInsufficienti)
                    Assert.That(tuoi.Any(i => i.Parco(p.SettimanaInCorso) == StatoParco.Nessuno), dove);
            }
        }

        // ---------------------------------------------------------------- cronaca

        [Test]
        public void Cronaca_ParchiCominciatiEFiniti_VoceSoloLaPrimaVolta()
        {
            int cominciati = 0, finiti = 0, voci = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                (Giocata g, Cronaca c) = ConCronaca(seme, rivale);
                Partita p = g.P;
                string dove = $"seme {seme}, {rivale}";

                List<AzioneFatta> parchi = p.Azioni.Where(a => a.Fatta && ElencoAzioni.Parchi.Contains(a.Azione.Tipo)).ToList();
                List<FattoCronaca> fattiCominciati = c.Fatti.Where(f => f.Genere == GenereFatto.ParcoCominciato).ToList();
                Assert.That(fattiCominciati.Select(f => (f.Settimana, f.Fazione, f.Isolato.Value)),
                    Is.EquivalentTo(parchi.Select(a => (a.Settimana, a.Azione.Chi, a.Azione.Bersaglio))), dove);
                foreach (FattoCronaca f in fattiCominciati)
                    Assert.That(f.Testo, Does.Contain(Frasi.TraSettimane(p.Parametri.SettimaneParco))
                        .Or.Contain(Frasi.TraSettimane((p.Parametri.SettimaneParco + 1) / 2)), "intero o piccolo");
                Assert.That(c.Fatti.Where(f => f.Genere == GenereFatto.AzioneDelRivale && ElencoAzioni.Parchi.Contains(f.Azione ?? TipoAzione.Parlare)),
                    Is.Empty, "il parco del rivale una volta sola");

                List<Isolato> pronti = p.Quartiere.Isolati.Where(b => b.Parco(p.SettimanaInCorso) == StatoParco.Pronto).ToList();
                List<FattoCronaca> fattiFiniti = c.Fatti.Where(f => f.Genere == GenereFatto.ParcoFinito).ToList();
                Assert.That(fattiFiniti.Select(f => f.Isolato.Value), Is.EquivalentTo(pronti.Select(b => b.Id)), dove);
                foreach (FattoCronaca f in fattiFiniti)
                    Assert.AreEqual(p.Quartiere.Isolati[f.Isolato.Value].ParcoProntoDa - 1, f.Settimana, "la settimana che si chiude");

                var coppie = new HashSet<(int, int, IdFazione)>(p.VociDelParco.Select(v => (v.Parco, v.Isolato, v.Chi)));
                List<FattoCronaca> fattiVoce = c.Fatti.Where(f => f.Genere == GenereFatto.VoceDelParco).ToList();
                Assert.AreEqual(coppie.Count, fattiVoce.Count, $"{dove}: una riga per parco e isolato, solo la prima volta");
                Assert.That(fattiVoce.Select(f => f.Testo).Distinct().Count(), Is.EqualTo(fattiVoce.Count));

                cominciati += fattiCominciati.Count;
                finiti += fattiFiniti.Count;
                voci += fattiVoce.Count;
            }

            Assert.That(cominciati, Is.GreaterThan(0));
            Assert.That(finiti, Is.GreaterThan(0));
            Assert.That(voci, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- targa

        [Test]
        public void Targa_LaFrecciaDellaQualita_SoloSeCambiaIlNumeroScritto()
        {
            int accese = 0, spente = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                int[] prima = null;
                int settimana = -1;
                ConCronaca(seme, rivale, dopo: (p, c) =>
                {
                    int[] ora = p.Quartiere.Isolati.Select(b => Frasi.QualitaIntera(b.Qualita)).ToArray();
                    if (prima != null && p.SettimanaInCorso != settimana)
                        for (int i = 0; i < ora.Length; i++)
                        {
                            DatiTarga d = Targhe.Di(p, i, c.Differenza(i), c.CambioQualita(i));
                            Assert.AreEqual(ora[i], d.Qualita);
                            Assert.AreEqual(Math.Sign(ora[i] - prima[i]), d.CambioQualita, $"isolato {i} settimana {p.SettimanaInCorso}");
                            if (d.CambioQualita != 0) accese++;
                            else spente++;
                        }

                    // Fermento 4: una scelta (blackout, influenza) puo' cambiare la qualita' a meta' settimana: si confronta
                    // con l'ultima osservazione, come fa la cronaca.
                    prima = ora;
                    settimana = p.SettimanaInCorso;
                });
            }

            Assert.That(accese, Is.GreaterThan(0));
            Assert.That(spente, Is.GreaterThan(accese), "la salute si muove ogni settimana, ma il numero scritto no");
        }

        [Test]
        public void Targa_SenzaLaRegola_NienteQualita()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), Prova.RegoleDiPrima());
            DatiTarga d = Targhe.Di(p, 4, 0, 1);
            Assert.That(d.Qualita, Is.Null);
            Assert.AreEqual(0, d.CambioQualita);
        }

        // ---------------------------------------------------------------- scheda

        [Test]
        public void Scheda_LeTreVociIlMeritoEIlParco_DaiNumeriDelNucleo()
        {
            var par = new ParametriSimulazione { AmbienteParco = 30, AmbienteParcoVicino = 7 };
            bool conParco = false, conVicino = false, diNessuno = false, conMerito = false;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                (Giocata g, _) = ConCronaca(seme, rivale, par, settimane: 30);
                Partita p = g.P;
                foreach (Isolato b in p.Quartiere.Isolati)
                {
                    Dictionary<string, string> righe = Frasi.QualitaDellIsolato(p, b.Id).ToDictionary(r => r.Voce, r => r.Valore);
                    StringAssert.StartsWith(Frasi.QualitaIntera(b.Qualita) + ":", righe["Qualità"]);
                    StringAssert.Contains(Frasi.Intero(b.Ambiente), righe["Ambiente"]);
                    if (b.Parco(p.SettimanaInCorso) == StatoParco.Pronto)
                    {
                        conParco = true;
                        StringAssert.Contains($"{Frasi.Intero(b.AmbienteIniziale)} → {Frasi.Intero(b.Ambiente)}: parco +30", righe["Ambiente"]);
                    }

                    if (p.ParcoProntoAccanto(b.Id))
                    {
                        conVicino = true;
                        StringAssert.Contains("parco accanto +7", righe["Ambiente"]);
                    }

                    StringAssert.StartsWith(Frasi.Intero(b.Ricchezza), righe["Ricchezza"]);
                    StringAssert.StartsWith(Frasi.Intero(b.Salute), righe["Salute"]);
                    if (b.TenutoDa == null)
                    {
                        diNessuno = true;
                        Assert.AreEqual("non c'è: nessuno tiene l'isolato", righe["Merito"]);
                        Assert.That(righe.ContainsKey("Effetto"), Is.False);
                    }
                    else
                    {
                        conMerito = true;
                        StringAssert.StartsWith(Frasi.ConSegno(Math.Round(b.Merito.Value)) + ":", righe["Merito"]);
                        Assert.AreEqual(Frasi.EffettoDelMerito(p, b.TenutoDa.Value, b.Merito.Value), righe["Effetto"]);
                        if (Math.Abs(p.SostegnoDalMerito(b.Merito.Value)) >= 0.05)
                            StringAssert.Contains(Frasi.ConSegno(p.SostegnoDalMerito(b.Merito.Value)) + " a persona", righe["Effetto"]);
                    }
                }
            }

            Assert.That(conParco && conVicino && diNessuno && conMerito, Is.True, "le partite devono mostrare tutti i casi");
            Assert.That(Frasi.QualitaDellIsolato(new Partita(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), Prova.RegoleDiPrima()), 4),
                Is.Empty, "regola spenta");
        }

        [Test]
        public void Scheda_LaVoce_ComeLaPrevisioneDelNucleo()
        {
            int arriva = 0, ricevuta = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                (Giocata g, _) = ConCronaca(seme, rivale, settimane: 35);
                Partita p = g.P;
                foreach (Isolato b in p.Quartiere.Isolati)
                {
                    PrevisioneVoce pv = p.DoveArrivaLaVoce(b.Id);
                    List<string> daQui = Frasi.VoceDaQui(p, b.Id);
                    if (pv.Motivo == MotivoVoce.ParcoNonPronto || pv.Motivo == MotivoVoce.RegolaSpenta) Assert.That(daQui, Is.Empty);
                    if (pv.Motivo == MotivoVoce.MeritoNonPositivo) StringAssert.Contains("serve un merito positivo", daQui.Single());
                    foreach (VoceVerso v in pv.Vicini.Where(v => v.Motivo == MotivoVoce.Arriva))
                    {
                        arriva++;
                        StringAssert.Contains($"+{Frasi.Numero(v.SostegnoPrevisto)} a settimana a persona", daQui[0]);
                        string chi = pv.Chi == Tu ? "di te" : (p.Rivale == TipoRivale.BandaDelMercato ? "della banda" : "dell'attivista rivale");
                        Assert.That(Frasi.VoceVersoQui(p, v.Isolato),
                            Has.Member($"Il parco dell'isolato {b.Id} fa parlare bene {chi}: fino a +{Frasi.Numero(v.SostegnoPrevisto)} a settimana a persona."));
                        ricevuta++;
                    }

                    foreach (VoceVerso v in pv.Vicini.Where(v => v.Motivo == MotivoVoce.ArrivaDaUnAltroParco))
                        Assert.That(daQui, Has.Member($"Nell'isolato {v.Isolato} arriva già la voce del parco dell'isolato {v.Parco}."));
                }
            }

            Assert.That(arriva, Is.GreaterThan(0));
            Assert.AreEqual(arriva, ricevuta);
        }

        // ---------------------------------------------------------------- anteprima

        [Test]
        public void Anteprima_DelParco_QuandoEQuantoConIlMeritoStimato()
        {
            var par = new ParametriSimulazione { SettimaneParco = 5, AmbienteParco = 30, AmbienteParcoVicino = 7, CostoParcoPagato = 0 };
            int viste = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                int settimana = -1;
                // Dopo ogni scatto, prima del turno (che fa subito i parchi possibili).
                ConCronaca(seme, rivale, par, settimane: 20, dopo: (p, _) =>
                {
                    if (p.SettimanaInCorso == settimana || p.EventoInAttesa != null || p.Esito != EsitoPartita.InCorso) return;
                    settimana = p.SettimanaInCorso;
                    foreach (Isolato b in p.Quartiere.Isolati)
                    {
                        var azione = new Azione(Tu, TipoAzione.ParcoAPagamento, b.Id);
                        if (p.PuoFare(azione) != MotivoRifiuto.Nessuno) continue;
                        viste++;
                        Anteprima a = p.Anteprima(azione);
                        string testo = Frasi.TotaleAnteprima(a, azione, p);
                        StringAssert.Contains("Niente cambia subito. Tra 5 settimane: ambiente +30 qui, +7 negli isolati confinanti.", testo);
                        StringAssert.Contains($"oggi {Frasi.ConSegno(Math.Round(b.Merito.Value))}, con il parco pronto circa {Frasi.ConSegno(Math.Round(p.MeritoStimatoConIlParco(b.Id).Value))} (stima, a parità del resto)", testo);
                        Assert.AreEqual(testo, DescriviBersaglio.Di(p, null, b.Id, null, TipoAzione.ParcoAPagamento).Effetto, "il riquadro sulla mappa");
                        List<int> nonTuoi = p.Quartiere.Isolati.Where(v => Rete.Confinanti(b.Id, v.Id) && v.TenutoDa != Tu).Select(v => v.Id).ToList();
                        if (nonTuoi.Count > 0) StringAssert.Contains("la voce del parco potrà arrivare", testo);
                        else StringAssert.Contains("non avrebbe dove arrivare", testo);
                    }
                });
            }

            Assert.That(viste, Is.GreaterThan(0));
        }

        // ---------------------------------------------------------------- perche' e' cambiata

        [Test]
        public void PercheECambiata_LaVoceDiceDaQualeParco()
        {
            int righe = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                (Giocata g, _) = ConCronaca(seme, rivale, settimane: 40);
                Partita p = g.P;
                foreach (Abitante a in p.Quartiere.Abitanti)
                    foreach (PercheECambiata.Riga r in PercheECambiata.Calcola(p, a.Id).Where(r => r.Causa == Causa.VoceDelParco))
                    {
                        righe++;
                        VoceArrivata v = p.VociDelParco.Single(x => x.Settimana == r.Alla && x.Isolato == a.Isolato && x.Chi == r.Fazione);
                        Assert.AreEqual(v.Parco, r.Parco);
                        StringAssert.EndsWith($"· il parco dell'isolato {v.Parco}, qui vicino", PercheECambiata.Testo(r, p.Rivale));
                    }
            }

            Assert.That(righe, Is.GreaterThan(0), "la voce, piccola ogni settimana, si legge sommata");
        }

        [Test]
        public void Guida_IParchiEQualitaEMerito_ConINumeriDeiParametri()
        {
            var par = new ParametriSimulazione { SettimaneParco = 4, SeguaciParcoVicini = 5, CostoParcoPagato = 70, MeritoPerVoceDelParco = 0.04 };
            Frasi.VoceGuida vicini = Frasi.Guida(TipoAzione.ParcoConIVicini, par);
            StringAssert.Contains("almeno 5 persone", vicini.Fa);
            StringAssert.Contains("Tra 4 settimane", vicini.Fa);
            StringAssert.Contains("merito diviso 25", vicini.Fa);
            StringAssert.Contains("Accanto a un isolato che vuoi prendere", vicini.Conviene);
            StringAssert.Contains("70 crediti", Frasi.Guida(TipoAzione.ParcoAPagamento, par).Fa);
            Assert.That(Frasi.GuidaBasi(par).Any(r => r.StartsWith("Merito di chi tiene l'isolato")), Is.True);
            Assert.That(ElencoAzioni.DellaBarra(Prova.SenzaFermento(par)), Is.EqualTo(ElencoAzioni.Tutte.Concat(ElencoAzioni.Parchi)));
            Assert.That(ElencoAzioni.DellaBarra(Prova.SenzaFermento(Prova.RegoleDiPrima())), Is.EqualTo(ElencoAzioni.Tutte));
            // Fermento 1: lavoro, affari e prestito si aggiungono con la loro regola.
            Assert.That(ElencoAzioni.DellaBarra(new ParametriSimulazione()), Is.EqualTo(ElencoAzioni.Tutte.Concat(ElencoAzioni.Parchi)
                .Concat(ElencoAzioni.Lavoro).Concat(ElencoAzioni.AffariSuIsolato).Concat(ElencoAzioni.Prestiti).Concat(ElencoAzioni.Lavori)
                .Append(TipoAzione.CorrompereLaPolizia).Append(TipoAzione.Sabotare).Append(TipoAzione.Ascoltare)));
            Assert.That(Frasi.GuidaBasi(Prova.RegoleDiPrima()).Any(r => r.Contains("Merito")), Is.False);
        }

        // ---------------------------------------------------------------- il parco sulla mappa

        [Test]
        public void ParcoSullaMappa_NelTerzoInFondoASinistra_NonCopreLePersone()
        {
            foreach (ParcoSullaMappa.Pezzo[] forme in new[] { ParcoSullaMappa.Pronto, ParcoSullaMappa.Cantiere })
                foreach (ParcoSullaMappa.Pezzo pezzo in forme)
                {
                    string chi = $"{pezzo.Forma} in ({pezzo.X}, {pezzo.Z})";
                    Assert.That(pezzo.Sinistra, Is.GreaterThanOrEqualTo(-PostiPersone.LatoLotto / 2f), chi);
                    Assert.That(pezzo.Destra, Is.LessThanOrEqualTo(0f), chi + ": la meta' di destra resta vuota");
                    Assert.That(pezzo.Dietro, Is.LessThanOrEqualTo(PostiPersone.LatoLotto / 2f), chi);
                    Assert.That(pezzo.Davanti, Is.GreaterThanOrEqualTo(PostiPersone.LatoLotto / 2f - PostiPersone.LatoLotto / 3f), chi + ": nel terzo in fondo");
                    // Visto dal fondo, la cima non arriva alla linea dal fondo delle persone verso la telecamera.
                    Assert.That(pezzo.Davanti - ParcoSullaMappa.FondoPersone, Is.GreaterThanOrEqualTo(pezzo.Cima * ParcoSullaMappa.PerAltezza), chi);
                    Assert.That(pezzo.Cima, Is.LessThan(0.5f), chi + ": piu' basso di una persona");
                }
        }

        [Test]
        public void ParcoSullaMappa_NienteAzzurroNeArancio()
        {
            foreach (ParcoSullaMappa.Forma forma in Enum.GetValues(typeof(ParcoSullaMappa.Forma)))
            {
                (double tinta, double saturazione, double luce) = Hsv(ParcoSullaMappa.Colore(forma));
                bool azzurro = tinta >= 185 && tinta <= 255 && saturazione > 0.2;
                bool arancio = tinta >= 12 && tinta <= 45 && saturazione > 0.45 && luce > 0.6;
                Assert.That(azzurro || arancio, Is.False, $"{forma}: tinta {tinta:0}, saturazione {saturazione:0.00}, luce {luce:0.00}");
            }

            foreach (int colore in VistaQualita.Gradini)
            {
                (double tinta, _, _) = Hsv(colore);
                Assert.That(tinta, Is.InRange(55.0, 80.0), "verde oliva");
            }
        }

        private static (double Tinta, double Saturazione, double Luce) Hsv(int rgb)
        {
            double r = ((rgb >> 16) & 0xFF) / 255.0, g = ((rgb >> 8) & 0xFF) / 255.0, b = (rgb & 0xFF) / 255.0;
            double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
            double h = d == 0 ? 0 : max == r ? 60 * (((g - b) / d) % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
            return (h < 0 ? h + 360 : h, max == 0 ? 0 : d / max, max);
        }

        [Test]
        public void VistaQualita_CinqueGradiniDalChiaroAlloScuro()
        {
            Assert.AreEqual(5, VistaQualita.Gradini.Length);
            Assert.AreEqual(0, VistaQualita.Gradino(0));
            Assert.AreEqual(0, VistaQualita.Gradino(19.4));
            Assert.AreEqual(1, VistaQualita.Gradino(19.6));
            Assert.AreEqual(2, VistaQualita.Gradino(50));
            Assert.AreEqual(4, VistaQualita.Gradino(100));
            Assert.AreEqual("0–19", VistaQualita.Etichetta(0));
            Assert.AreEqual("80–100", VistaQualita.Etichetta(4));
            double Luce(int c) => 0.2126 * ((c >> 16) & 0xFF) + 0.7152 * ((c >> 8) & 0xFF) + 0.0722 * (c & 0xFF);
            for (int i = 1; i < VistaQualita.Gradini.Length; i++)
                Assert.That(Luce(VistaQualita.Gradini[i]), Is.LessThan(Luce(VistaQualita.Gradini[i - 1])));
        }

        [Test]
        public void DopoLoScatto_VociParchiFinitiEFumetti()
        {
            int voci = 0, finiti = 0;
            foreach ((int seme, TipoRivale rivale) in Partite())
            {
                int settimana = -1;
                ConCronaca(seme, rivale, dopo: (p, c) =>
                {
                    if (p.SettimanaInCorso == settimana) return;
                    settimana = p.SettimanaInCorso;
                    List<VoceArrivata> scatto = ParcoSullaMappa.VociDelloScatto(p);
                    voci += scatto.Count;
                    Assert.That(scatto.Select(v => (v.Isolato, v.Chi)).Distinct().Count(), Is.EqualTo(scatto.Count), "una per isolato e fazione");
                    foreach (VoceArrivata v in scatto)
                        Assert.That(p.Quartiere.Isolati[v.Parco].Parco(p.SettimanaInCorso), Is.EqualTo(StatoParco.Pronto));

                    foreach (int parco in ParcoSullaMappa.ParchiAppenaFiniti(p))
                    {
                        finiti++;
                        Assert.That(c.Fatti.Any(f => f.Genere == GenereFatto.ParcoFinito && f.Isolato == parco), Is.True);
                        List<Reazione> fumetti = ParcoSullaMappa.FumettiDelParco(p, parco);
                        Assert.AreEqual(2, fumetti.Count);
                        Assert.AreEqual(parco, p.Quartiere.Abitanti[fumetti[0].Id].Isolato);
                        Assert.That(Rete.Confinanti(parco, p.Quartiere.Abitanti[fumetti[1].Id].Isolato), Is.True);
                        Assert.That(Frasi.FumettoParcoDentro, Has.Member(fumetti[0].Frase));
                        Assert.That(Frasi.FumettoParcoAccanto, Has.Member(fumetti[1].Frase));
                    }

                    foreach (Isolato b in p.Quartiere.Isolati.Where(b => b.Parco(p.SettimanaInCorso) == StatoParco.Cantiere))
                        StringAssert.EndsWith(b.ParcoProntoDa - p.SettimanaInCorso == 1 ? "1 settimana" : "settimane", ParcoSullaMappa.Cartellino(p, b.Id));
                });
            }

            Assert.That(voci, Is.GreaterThan(0));
            Assert.That(finiti, Is.GreaterThan(0));
        }
    }
}
