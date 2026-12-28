using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Passo "Un rivale vivo" nel gioco (docs/PASSO_RIVALE_VIVO.md).</summary>
    public sealed class RivaleVivoGiocoTests
    {
        // ------------------------------------------------------------------ parte 0: gli angoli in basso

        private readonly struct Scatola
        {
            public Scatola(float x, float basso, float larga, float alta)
            {
                X = x;
                Basso = basso;
                Larga = larga;
                Alta = alta;
            }

            public float X { get; }
            public float Basso { get; }
            public float Larga { get; }
            public float Alta { get; }

            public bool Copre(Scatola o) =>
                X < o.X + o.Larga && o.X < X + Larga && Basso < o.Basso + o.Alta && o.Basso < Basso + Alta;
        }

        /// <summary>Le zone della mappa (tra le colonne, sopra la barra) alle tre risoluzioni, in punti del pannello.</summary>
        private static readonly (string Nome, float Larga, float Alta)[] Zone =
        {
            ("1280x720", 790f, 560f), ("1600x900", 985f, 690f), ("1920x1080", 1300f, 870f),
        };

        [Test]
        public void Legenda_NellAngoloCheLObiettivoLasciaLibero()
        {
            Assert.That(AngoliInBasso.Legenda(true, false).ADestra, Is.True);
            Assert.That(AngoliInBasso.Legenda(true, true).ADestra, Is.False);
            Assert.That(AngoliInBasso.Legenda(false, false).ADestra, Is.False, "senza obiettivo, a sinistra come prima");
        }

        [Test]
        public void TreRiquadri_NessunoCopreGliAltri_AlleTreRisoluzioni()
        {
            const float scarto = 18f, m = AngoliInBasso.Margine;
            foreach ((string nome, float zonaLarga, float zonaAlta) in Zone)
            foreach (bool obiettivoADestra in new[] { false, true })
            foreach (float altoObiettivo in new[] { 40f, 150f })
            foreach (float altaLegenda in new[] { 120f, 260f })
            foreach (float altoRiquadro in new[] { 80f, 200f })
            foreach ((float mx, float my) in new[] { (30f, 30f), (zonaLarga - 30f, 30f), (zonaLarga / 2f, zonaAlta / 2f), (30f, 220f) })
            {
                const float largoObiettivo = 340f, largaLegenda = 300f, largoRiquadro = 320f;
                var obiettivo = new Scatola(obiettivoADestra ? zonaLarga - m - largoObiettivo : m, m, largoObiettivo, altoObiettivo);
                AngoliInBasso.Posto l = AngoliInBasso.Legenda(true, obiettivoADestra);
                var legenda = new Scatola(l.ADestra ? zonaLarga - m - largaLegenda : m, l.Basso, largaLegenda, altaLegenda);
                float sinistra = obiettivoADestra ? m + altaLegenda : m + altoObiettivo;
                float destra = obiettivoADestra ? m + altoObiettivo : m + altaLegenda;
                AngoliInBasso.Posto r = AngoliInBasso.Riquadro(largoRiquadro, altoRiquadro, zonaLarga, zonaAlta, mx, my, sinistra, destra, scarto);
                var riquadro = new Scatola(r.ADestra ? zonaLarga - m - largoRiquadro : m, r.Basso, largoRiquadro, altoRiquadro);
                string caso = $"{nome}, obiettivo {(obiettivoADestra ? "a destra" : "a sinistra")} alto {altoObiettivo}, legenda {altaLegenda}, riquadro {altoRiquadro}, mouse {mx},{my}";
                Assert.That(obiettivo.Copre(legenda), Is.False, caso);
                Assert.That(riquadro.Copre(obiettivo), Is.False, caso);
                Assert.That(riquadro.Copre(legenda), Is.False, caso);
                Assert.That(riquadro.Basso + riquadro.Alta, Is.LessThanOrEqualTo(zonaAlta), caso);
            }
        }

        [Test]
        public void Riquadro_SottoIlMouse_CambiaLato()
        {
            AngoliInBasso.Posto r = AngoliInBasso.Riquadro(300f, 100f, 900f, 600f, 40f, 40f, 0f, 0f, 18f);
            Assert.That(r.ADestra, Is.True);
            Assert.That(r.Basso, Is.EqualTo(AngoliInBasso.Margine));
            r = AngoliInBasso.Riquadro(300f, 100f, 900f, 600f, 450f, 300f, 162f, 0f, 18f);
            Assert.That(r.ADestra, Is.False, "a sinistra, sopra l'obiettivo");
            Assert.That(r.Basso, Is.EqualTo(162f + AngoliInBasso.Spazio));
        }

        // ------------------------------------------------------------------ parte 1: voci doppie e temperamento

        [Test]
        public void Voce_DueIsolati_InOrdineDiId_SenzaDireQualeEVero()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                string vera5 = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4, 7, true), rivale);
                string vera7 = Frasi.Voce(new Voce(IdFazione.Rivale, 7, 3, 4, 5, true), rivale);
                Assert.That(vera5, Is.EqualTo(vera7), "la frase non cambia con quello vero");
                Assert.That(vera5, Does.Contain("isolato 5 o ").And.Contain("isolato 7").And.Contain("non si sa quale"));
            }
        }

        [Test]
        public void Voce_UnIsolatoSolo_SicuraODiPrima()
        {
            string sicura = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4, null, true), TipoRivale.BandaDelMercato);
            string diPrima = Frasi.Voce(new Voce(IdFazione.Rivale, 5, 3, 4), TipoRivale.BandaDelMercato);
            Assert.That(sicura, Does.Contain("isolato 5").And.Contain("sicuro"));
            Assert.That(diPrima, Is.EqualTo("Al mercato si dice che la banda punti all'isolato 5."));
        }

        [Test]
        public void IsolatiPuntati_TuttiEDueTratteggiati_NellaPartita()
        {
            bool due = false;
            for (int seme = 1; seme <= 6 && !due; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato));
                for (int s = 0; s < 20 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]);
                    IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(p);
                    Voce ultima = p.Voci.LastOrDefault();
                    if (puntati.Count == 2)
                    {
                        due = true;
                        Assert.That(puntati, Is.Ordered);
                        Assert.That(puntati, Is.EquivalentTo(new[] { ultima.Isolato, ultima.Altro.Value }));
                    }

                    p.AvanzaScatto();
                }
            }

            Assert.That(due, Is.True, "serve una voce con due isolati");
        }

        [Test]
        public void Temperamento_UnaFrasePerOgnuno_NienteConNessuno()
        {
            foreach (Temperamento t in new[] { Temperamento.Prudente, Temperamento.Impulsivo, Temperamento.Calcolatore })
                Assert.That(Frasi.Temperamento(t), Does.StartWith("Temperamento: " + t.ToString().ToLowerInvariant()));
            Assert.That(Frasi.Temperamento(Temperamento.Nessuno), Is.Null);
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            Assert.That(Frasi.TemperamentoIgnoto(p), Does.Contain("settimana 27"));
        }

        [Test]
        public void Guida_RigheDelRivaleVivo_SoloConLeRegoleAccese()
        {
            var accese = new ParametriSimulazione();
            Assert.That(Frasi.GuidaRivaleVivo(accese).Count, Is.EqualTo(4));
            Assert.That(Frasi.GuidaBasi(accese), Is.SupersetOf(Frasi.GuidaRivaleVivo(accese)));
            var spente = new ParametriSimulazione { PianoDelRivale = false, VociDoppie = false, Temperamento = false, RivaleUsaICrediti = false };
            Assert.That(Frasi.GuidaRivaleVivo(spente), Is.Empty);
        }

        // ------------------------------------------------------------------ parte 2: mosse nuove

        private const IdFazione Tu = IdFazione.Giocatore;

        [Test]
        public void Barra_SabotareInFondoAgliUomini_RinforziNo_SoloConLaRegola()
        {
            var par = new ParametriSimulazione();
            Assert.That(ElencoAzioni.DelGruppo(par, ElencoAzioni.GruppoBarra.Uomini).Last().Tipo, Is.EqualTo(TipoAzione.Sabotare));
            Assert.That(ElencoAzioni.PostiDellaBarra(par).Any(x => x.Tipo == TipoAzione.Rinforzi), Is.False, "i rinforzi stanno accanto a «Congeda»");
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.Sabotare), Is.True);
            var senza = new ParametriSimulazione { Sabotare = false };
            Assert.That(ElencoAzioni.PostiDellaBarra(senza).Any(x => x.Tipo == TipoAzione.Sabotare), Is.False);
            Assert.That(ElencoAzioni.Accesa(senza, TipoAzione.Riparare), Is.True, "riparare resta per l'incendio");
        }

        [Test]
        public void Frasi_SabotareERinforzi_ConINumeriDeiParametri()
        {
            var par = new ParametriSimulazione
            {
                UominiSabotare = 3, SospettoSabotare = 12, SospettoSabotareConPolizia = 24, PauraSabotare = 4, SettimaneTraSabotaggi = 5,
                CostoRinforzi = 70, UominiRinforzi = 2, SettimaneRinforzi = 3, SospettoRinforzi = 9, SettimaneTraRinforzi = 7
            };
            string sabotare = Frasi.Effetto(TipoAzione.Sabotare, par) + " " + Frasi.Rischio(TipoAzione.Sabotare, par, TipoRivale.BandaDelMercato);
            foreach (string atteso in new[] { "3 uomini", "+12", "+24", "+4", "5 settimane", "difesa" })
                StringAssert.Contains(atteso, sabotare);
            string rinforzi = Frasi.Effetto(TipoAzione.Rinforzi, par) + " " + Frasi.Rischio(TipoAzione.Rinforzi, par, TipoRivale.BandaDelMercato);
            foreach (string atteso in new[] { "2 uomini", "3 settimane", "+9", "7 settimane" })
                StringAssert.Contains(atteso, rinforzi);
            Assert.That(Frasi.GuidaMosseNuove(par).Any(r => r.Contains("70 crediti")), Is.True);
            Assert.That(Frasi.Guida(TipoAzione.Sabotare, par).Conviene, Is.Not.Empty);
        }

        [Test]
        public void Rinforzi_IlSuggerimento_PrimaIlPerche_PoiCostoESaldo()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            StringAssert.Contains("mai avuto uomini", Frasi.Rinforzi(p));
            Assert.That(p.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            string testo = Frasi.Rinforzi(p);
            MotivoRifiuto motivo = p.PuoFare(Azione.Rinforzi(Tu));
            if (motivo == MotivoRifiuto.Nessuno)
            {
                StringAssert.Contains("80 crediti", testo);
                StringAssert.Contains("Il saldo passa da", testo);
            }
            else StringAssert.Contains(Frasi.RifiutoAzione(TipoAzione.Rinforzi, motivo, p), testo);
        }

        [Test]
        public void Rifiuti_DelleMosseNuove_DiconoPercheEQuando()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            StringAssert.Contains("2 uomini", Frasi.RifiutoAzione(TipoAzione.Sabotare, MotivoRifiuto.UominiInsufficienti, p));
            StringAssert.Contains("dalla settimana", Frasi.RifiutoAzione(TipoAzione.Sabotare, MotivoRifiuto.TroppoPresto, p));
            StringAssert.Contains("dalla settimana", Frasi.RifiutoAzione(TipoAzione.Rinforzi, MotivoRifiuto.TroppoPresto, p));
            StringAssert.Contains("60", Frasi.RifiutoAzione(TipoAzione.Assumere, MotivoRifiuto.FedeleAlPadrone, p));
            Assert.That(Frasi.MotivoBreve(TipoAzione.Assumere, MotivoRifiuto.FedeleAlPadrone, p), Is.EqualTo("fedele al padrone"));
            Assert.That(Frasi.MotivoBreve(TipoAzione.Sabotare, MotivoRifiuto.NienteDaSabotare, p), Is.EqualTo("niente da sabotare"));
            StringAssert.Contains("20 crediti", Frasi.Effetto(TipoAzione.Assumere, p.Parametri));
            StringAssert.DoesNotContain("rivale nello stesso isolato",
                Frasi.Effetto(TipoAzione.Assumere, new ParametriSimulazione { StrappareDipendenti = false }));
        }

        [Test]
        public void Cronaca_IlRivaleSabotaEChiamaRinforzi()
        {
            StringAssert.Contains("ha sabotato nell'isolato 4", Frasi.AzioneDelRivale(TipoAzione.Sabotare, 1, 4, TipoRivale.BandaDelMercato));
            StringAssert.Contains("rinforzi", Frasi.AzioneDelRivale(TipoAzione.Rinforzi, 1, null, TipoRivale.BandaDelMercato));
        }

        [Test]
        public void MenuDelLotto_LAttivitaDelRivale_HaSabotare_ColPerche()
        {
            int viste = 0;
            for (int seme = 1; seme <= 12 && viste == 0; seme++)
                foreach (bool regola in new[] { true, false })
                {
                    var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione { Sabotare = regola });
                    for (int s = 0; s < 16 && p.Esito == EsitoPartita.InCorso; s++)
                    {
                        Attivita sua = p.TutteLeAttivita().FirstOrDefault(a => a.Di == IdFazione.Rivale && a.Pronta(p.SettimanaInCorso));
                        if (sua != null)
                        {
                            List<VoceLotto> voci = MenuDelLotto.Di(p, sua.Isolato, MenuDelLotto.LottoDellAttivita(sua.Id)).Voci
                                .Where(v => v.Voce.Tipo == TipoAzione.Sabotare).ToList();
                            if (!regola)
                            {
                                Assert.That(voci, Is.Empty, $"seme {seme}: senza la regola niente Sabotare");
                                break;
                            }

                            VoceLotto v = voci.Single();
                            Assert.That(v.Voce.Azione.Da, Is.EqualTo(sua.Id));
                            Assert.That(v.Voce.Motivo, Is.EqualTo(p.PuoFare(v.Voce.Azione)));
                            StringAssert.Contains("finché non viene riparato", v.Effetto);
                            Assert.That(v.Conferma, Is.True);
                            viste++;
                            break;
                        }

                        p.AvanzaScatto();
                        while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                    }
                }

            Assert.That(viste, Is.GreaterThan(0), "in qualche partita la banda apre un'attivita'");
        }

        [Test]
        public void Guida_RigheDelleMosseNuove_SoloConLeRegoleAccese()
        {
            var accese = new ParametriSimulazione();
            Assert.That(Frasi.GuidaMosseNuove(accese).Count, Is.EqualTo(4));
            Assert.That(Frasi.GuidaBasi(accese), Is.SupersetOf(Frasi.GuidaMosseNuove(accese)));
            var spente = new ParametriSimulazione { Sabotare = false, Rinforzi = false, StrappareDipendenti = false, SindacatoPerTutti = false };
            Assert.That(Frasi.GuidaMosseNuove(spente), Is.Empty);
        }

        // ------------------------------------------------------------------ parte 3: Ascoltare

        /// <summary>
        /// Senza informatore il "?" sta su tutti e due gli isolati della voce, e non c'e' freccia; con un informatore il "?"
        /// sparisce, la freccia va sull'isolato del piano e il pannello dice il piano esatto e i crediti.
        /// </summary>
        [Test]
        public void Informatore_IlDubbioSuTuttiEDue_PoiLaFrecciaSulVero()
        {
            bool visto = false;
            for (int seme = 1; seme <= 30 && !visto; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato));
                for (int s = 0; s < 30 && p.Esito == EsitoPartita.InCorso && !visto; s++)
                {
                    while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]);
                    IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(p);
                    List<int> chi = ElencoAzioni.Bersagli(p, TipoAzione.Ascoltare);
                    if (puntati.Count == 2 && !p.HaUnInformatore && chi.Count > 0 && p.PianoDelRivale != null)
                    {
                        visto = true;
                        Assert.That(Targhe.InDubbio(p, puntati[0]) && Targhe.InDubbio(p, puntati[1]), Is.True, "il ? su tutti e due");
                        Assert.That(Targhe.Di(p, puntati[0], 0).Dubbio, Is.True);
                        Assert.That(Targhe.IsolatoVero(p), Is.Null, "senza informatore niente freccia");
                        Assert.That(Frasi.InformatoreDice(p), Is.Null);

                        Assert.That(p.Esegui(new Azione(IdFazione.Giocatore, TipoAzione.Ascoltare, chi[0])).Fatta, Is.True);
                        Assert.That(Targhe.InDubbio(p, puntati[0]) || Targhe.InDubbio(p, puntati[1]), Is.False);
                        Assert.That(Targhe.IsolatoVero(p), Is.EqualTo(p.PianoDelRivale.Isolato));
                        List<string> dice = Frasi.InformatoreDice(p);
                        StringAssert.Contains($"l'isolato {p.PianoDelRivale.Isolato}", dice[0]);
                        Assert.That(dice.Any(r => r.Contains("Crediti del rivale")), Is.True);
                        StringAssert.Contains("È il tuo informatore", Frasi.InformatoreQui(p, p.Quartiere.Abitanti[chi[0]]));
                    }

                    p.AvanzaScatto();
                }
            }

            Assert.That(visto, Is.True, "serve una voce doppia con qualcuno da ascoltare");
        }

        [Test]
        public void Informatore_UnIsolatoSolo_NienteDubbio()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato));
            for (int s = 0; s < 40 && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]);
                IReadOnlyList<int> puntati = Targhe.IsolatiPuntati(p);
                if (puntati.Count == 1) Assert.That(Targhe.InDubbio(p, puntati[0]), Is.False, "un isolato solo e' sicuro");
                p.AvanzaScatto();
            }
        }

        [Test]
        public void Ascoltare_Frasi_ConINumeriDeiParametri_EIRifiuti()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            Assert.That(Frasi.NomeAzione(TipoAzione.Ascoltare), Is.EqualTo("Ascoltare"));
            StringAssert.Contains("4 settimane", Frasi.Effetto(TipoAzione.Ascoltare, p.Parametri));
            string rischio = Frasi.Rischio(TipoAzione.Ascoltare, p.Parametri, p.Rivale);
            StringAssert.Contains("15%", rischio);
            StringAssert.Contains("10%", rischio);
            StringAssert.Contains("20%", rischio);
            StringAssert.Contains("-8", rischio);
            foreach (MotivoRifiuto m in new[]
                     {
                         MotivoRifiuto.GiaInformatore, MotivoRifiuto.InformatoreBruciato, MotivoRifiuto.NeTiSegueNeLavora,
                         MotivoRifiuto.LontanoDalRivale, MotivoRifiuto.TroppiInformatori
                     })
            {
                Assert.That(Frasi.RifiutoAzione(TipoAzione.Ascoltare, m, p), Is.Not.Null.And.Not.Empty, m.ToString());
                Assert.That(Frasi.MotivoBreve(TipoAzione.Ascoltare, m, p), Is.Not.Null.And.Not.Empty, m.ToString());
            }

            Assert.That(Frasi.GuidaAscoltare(p.Parametri).Any(r => r.Contains("Il rivale non ti spia")), Is.True);
            Assert.That(Frasi.GuidaBasi(p.Parametri), Is.SupersetOf(Frasi.GuidaAscoltare(p.Parametri)));
            Assert.That(Frasi.GuidaAscoltare(new ParametriSimulazione { Ascoltare = false }), Is.Empty);
        }

        // ------------------------------------------------------------------ parte 4: Tratta

        /// <summary>
        /// In partite vere: la previsione si legge (accettera' / incerto con la percentuale / rifiutera'), al massimo due
        /// ragioni, il temperamento nominato solo se lo conosci; mai il numero dell'isolato del piano quando la voce ne
        /// nomina due (correzione 1). La tregua proposta dal rivale si accetta, e il pannello la dice con le settimane.
        /// </summary>
        [Test]
        public void Tratta_PrevisioneLeggibile_TreguaDelRivale_NelPannello()
        {
            string[] temperamenti = { "prudente", "impulsivo", "calcolatore" };
            bool proposta = false, prevista = false;
            for (int k = 0; k < 40 && !proposta; k++)
            {
                // Il copione del costruttore va avanti di isolati: e' allora che il rivale propone la tregua.
                int seme = 1 + k / 2;
                TipoRivale rivale = k % 2 == 0 ? TipoRivale.BandaDelMercato : TipoRivale.AttivistaRivale;
                var g = new RegistroTests.Giocata(new ImpostazioniPartita(seme, rivale, 52), null, new ParametriSimulazione());
                Partita p = g.P;
                string[] nomi = Nomi.Assegna(seme, p.Quartiere.Abitanti.Count);
                int ultima = -1;
                while (p.Esito == EsitoPartita.InCorso && !proposta)
                {
                    if (p.EventoInAttesa is Evento e)
                    {
                        if (e.Tipo == TipoEvento.TreguaDalRivale)
                        {
                            proposta = true;
                            Assert.That(Frasi.TitoloEvento(e.Tipo), Is.EqualTo("Il rivale propone una tregua"));
                            StringAssert.Contains("da solo", Frasi.DescrizioneEvento(e, p, nomi)); // correzione 4: che cosa continua, o che non continua niente
                            Assert.That(p.Scegli(SceltaEvento.AccettareLaTregua).Fatta, Is.True);
                            StringAssert.StartsWith("Tregua fino alla settimana", Frasi.TreguaInCorso(p));
                        }
                        else g.Scegli(e.Scelte[e.Scelte.Count - 1]);
                        continue;
                    }

                    if (p.SettimanaInCorso == ultima)
                    {
                        g.Scatto();
                        continue;
                    }

                    ultima = p.SettimanaInCorso;
                    foreach (TipoProposta t in new[] { TipoProposta.Tregua, TipoProposta.Scambio, TipoProposta.Lasciare })
                        for (int i = 0; i < p.Quartiere.Isolati.Count; i++)
                        {
                            Azione a = Azione.Tratta(IdFazione.Giocatore, t, 0, i, i);
                            MotivoRifiuto m = p.PuoFare(a);
                            if (m != MotivoRifiuto.Nessuno && m != MotivoRifiuto.TempoInsufficiente) continue;
                            prevista = true;
                            string testo = Frasi.Previsione(p.Prevedi(a), p, t);
                            Assert.That(testo, Does.StartWith("Accetterà").Or.StartWith("Incerto: accetta con probabilità").Or.StartWith("Rifiuterà"));
                            Assert.That(testo.Split(';').Length, Is.LessThanOrEqualTo(2), "due ragioni al massimo");
                            if (!p.TemperamentoNoto && !p.HaUnInformatore)
                                foreach (string nome in temperamenti) Assert.That(testo, Does.Not.Contain("è " + nome));
                            Assert.That(testo, Does.Not.Match("isolato [0-9]"), "la previsione non dice quale isolato vuole");
                        }

                    RegistroTests.AttivistaCostruttore(g);
                }
            }

            Assert.That(proposta, Is.True, "il rivale propone una tregua a chi va avanti");
            
            Assert.That(prevista, Is.True);
        }

        // ------------------------------------------------------------------ parte 5: l'imprenditore

        /// <summary>
        /// Una partita contro l'imprenditore: nomi, voci, cronaca, fatti, rischi e conti della paura parlano di lui, mai
        /// dell'attivista rivale ne' della banda; L'offerta ha titolo, descrizione ed effetti.
        /// </summary>
        [Test]
        public void Imprenditore_ITestiParlanoDiLui()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.Imprenditore, 52));
            string[] nomi = Nomi.Assegna(4, p.Quartiere.Abitanti.Count);
            var testi = new List<string>
            {
                Frasi.NomeRivale(p.Rivale), Frasi.IlRivale(p.Rivale), Frasi.AllRivale(p.Rivale), Frasi.SostegnoAlRivale(p.Rivale),
                Frasi.PauraDelRivale(p.Rivale), Frasi.RivaleArrestato(p.Rivale), Frasi.TitoloLegendaPaura(p.Rivale),
                Frasi.ForzaDellImprenditore(p)
            };
            bool offerta = false;
            for (int s = 0; s < 52 && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa is Evento e)
                {
                    testi.Add(Frasi.TitoloEvento(e.Tipo));
                    testi.Add(Frasi.DescrizioneEvento(e, p, nomi));
                    if (e.Tipo == TipoEvento.Offerta)
                    {
                        offerta = true;
                        foreach (SceltaEvento c in e.Scelte) testi.Add(Frasi.EffettoSceltaSituazione(e, c, p, nomi));
                    }

                    p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                }

                foreach (Isolato i in p.Quartiere.Isolati)
                    if (Frasi.ContoDellaPaura(p, i.Id) is string conto) testi.Add(conto);
                p.AvanzaScatto();
            }

            foreach (Voce v in p.Voci) testi.Add(Frasi.Voce(v, p.Rivale));
            foreach (FattoSituazione f in p.FattiSituazioni) testi.Add(Frasi.FattoSituazione(f, p, nomi) ?? "");
            var rischi = new List<string>();
            foreach (TipoAzione t in System.Enum.GetValues(typeof(TipoAzione)))
            {
                if (p.Azioni.Any(a => a.Fatta && a.Azione.Chi == IdFazione.Rivale && a.Azione.Tipo == t))
                    testi.Add(Frasi.AzioneDelRivale(t, 2, 3, p.Rivale)); // la cronaca delle sue mosse
                rischi.Add(Frasi.Rischio(t, p.Parametri, p.Rivale)); // le regole sulla banda restano scritte: valgono per ogni rivale
            }

            foreach (string r in rischi) Assert.That(r, Does.Not.Contain("attivista rivale").IgnoreCase, r);

            Assert.That(offerta, Is.True, "in un anno l'imprenditore fa almeno un'offerta");
            foreach (string t in testi)
            {
                Assert.That(t, Does.Not.Contain("attivista rivale").IgnoreCase, t);
                Assert.That(t, Does.Not.Contain("la banda").IgnoreCase.And.Not.Contain("della banda").IgnoreCase, t);
            }

            StringAssert.Contains("imprenditore", Frasi.Voce(p.Voci.Last(), p.Rivale));
            StringAssert.Contains("non fa paura", Frasi.ContoDellaPaura(p, 8));
            Assert.That(Frasi.GuidaBasi(p.Parametri), Is.SupersetOf(Frasi.GuidaImprenditore(p.Parametri)));
            Assert.That(Frasi.GuidaImprenditore(new ParametriSimulazione { RivaleImprenditore = false }), Is.Empty);
        }

        // ------------------------------------------------------------------ parte 6: l'opera del quartiere

        [Test]
        public void Opera_SullaMappa_IlSegnoPiuAlto_ENonCopreLePersone()
        {
            var opere = new[] { TipoEdificio.Piazza, TipoEdificio.Poliambulatorio, TipoEdificio.MercatoCoperto };
            foreach (TipoEdificio tipo in opere)
            {
                foreach (EdificiSullaMappa.Stato stato in System.Enum.GetValues(typeof(EdificiSullaMappa.Stato)))
                    foreach (EdificiSullaMappa.Pezzo pezzo in EdificiSullaMappa.Di(tipo, stato))
                    {
                        string chi = $"{tipo} {stato} in ({pezzo.X}, {pezzo.Z})";
                        Assert.That(pezzo.Sinistra, Is.GreaterThanOrEqualTo(-0.9f), chi);
                        Assert.That(pezzo.Destra, Is.LessThanOrEqualTo(0.9f), chi);
                        Assert.That(pezzo.Dietro, Is.LessThanOrEqualTo(ParcoSullaMappa.Dietro), chi);
                        Assert.That(pezzo.Davanti - ParcoSullaMappa.FondoPersone, Is.GreaterThanOrEqualTo(pezzo.Cima * ParcoSullaMappa.PerAltezza),
                            chi + ": non copre le persone");
                    }

                foreach (TipoEdificio altro in System.Enum.GetValues(typeof(TipoEdificio)))
                    if (!Partita.EOpera(altro) && altro != TipoEdificio.Parco)
                        Assert.That(EdificiSullaMappa.Altezza(tipo), Is.GreaterThan(EdificiSullaMappa.Altezza(altro)), $"{tipo} sopra {altro}");
            }
        }

        [Test]
        public void Opera_NelMenuDellaCasella_ConIlPercheNo_ELaRigaDelleSpese()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale, 52));
            int casa = p.Fazione(IdFazione.Giocatore).IsolatoDiPartenza;
            GruppoLotto opera = MenuDelLotto.Di(p, casa, 0).Gruppi.Single(g => g.Nome == Frasi.NomeDellOpera);
            Assert.That(opera.Versioni.Select(v => v.Voce.Tipo), Is.EqualTo(MenuDelLotto.Opere));
            Assert.That(opera.Motivo, Is.Not.Null.And.Not.Empty, "prima della meta' e' spenta, con il perche'");
            foreach (VoceLotto v in opera.Versioni)
            {
                Assert.That(v.Settimane, Is.EqualTo(p.Parametri.SettimaneOpera));
                Assert.That(v.Mantenimento, Is.EqualTo(p.Parametri.MantenimentoOpera));
                Assert.That(v.Voce.Denaro, Is.EqualTo(p.Parametri.CostoOpera));
                StringAssert.Contains($"+{Frasi.Numero(p.Parametri.EffettoOpera)}", v.Effetto);
                Assert.That(Frasi.RifiutoAzione(v.Voce.Tipo, v.Voce.Motivo, p), Is.Not.Empty);
                StringAssert.Contains("metà", Frasi.RifiutoAzione(v.Voce.Tipo, MotivoRifiuto.OperaTroppoPresto, p));
                StringAssert.Contains("3 isolati", Frasi.RifiutoAzione(v.Voce.Tipo, MotivoRifiuto.IsolatiPerLOpera, p));
                StringAssert.Contains("una per partita", Frasi.RifiutoAzione(v.Voce.Tipo, MotivoRifiuto.OperaGiaFatta, p));
            }

            StringAssert.StartsWith("Tu: ", Frasi.RigaDelleSpese(p, IdFazione.Giocatore));
            StringAssert.Contains("gli restano", Frasi.RigaDelleSpese(p, IdFazione.Rivale));
            Assert.That(Frasi.GuidaBasi(p.Parametri), Is.SupersetOf(Frasi.GuidaOpera(p.Parametri)));
            Assert.That(MenuDelLotto.Di(new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale, 52),
                    new ParametriSimulazione { OperaDelQuartiere = false }), casa, 0).Gruppi.Any(g => g.Nome == Frasi.NomeDellOpera),
                Is.False);
        }

        [Test]
        public void Tratta_Frasi_ConINumeriDeiParametri_EIRifiuti()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52), new ParametriSimulazione());
            Assert.That(Frasi.NomeAzione(TipoAzione.Trattare), Is.EqualTo("Trattare"));
            StringAssert.Contains("6 settimane", Frasi.EffettoProposta(TipoProposta.Tregua, p));
            StringAssert.Contains("80 crediti", Frasi.EffettoProposta(TipoProposta.Lasciare, p));
            StringAssert.Contains("12 settimane", Frasi.Rischio(TipoAzione.RompereLaTregua, p.Parametri, p.Rivale));
            StringAssert.StartsWith("Siete in tregua", Frasi.RifiutoAzione(TipoAzione.Intimidire, MotivoRifiuto.InTregua, p));
            StringAssert.StartsWith("Siete in tregua", Frasi.Rifiuto(MotivoRifiuto.InTregua, p));
            Assert.That(Frasi.TreguaInCorso(p), Is.Null);
            Assert.That(Frasi.EffettiCheContinuano(p), Is.Empty, "a inizio partita niente covi ne' attivita' tra isolati diversi");
            Assert.That(Frasi.GuidaBasi(p.Parametri), Is.SupersetOf(Frasi.GuidaTratta(p.Parametri)));
            Assert.That(Frasi.GuidaTratta(new ParametriSimulazione { Trattare = false }), Is.Empty);
        }

        // ------------------------------------------------------------------ parte 7: capire

        private static Partita Giocata(TipoRivale rivale, int settimane)
        {
            var p = new Partita(new ImpostazioniPartita(3, rivale, 52));
            for (int s = 0; s < settimane && p.Esito == EsitoPartita.InCorso; s++)
            {
                while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                p.AvanzaScatto();
            }

            return p;
        }

        /// <summary>Le mosse del rivale dicono perche', e gli uomini spostati da dove vengono; il pannello ne mostra 4.</summary>
        [TestCase(TipoRivale.BandaDelMercato)]
        [TestCase(TipoRivale.AttivistaRivale)]
        [TestCase(TipoRivale.Imprenditore)]
        public void MosseDelRivale_ConIlMotivo_EDaDoveVengono(TipoRivale rivale)
        {
            Partita p = Giocata(rivale, 30);
            List<AzioneFatta> sue = p.Azioni.Where(a => a.Fatta && a.Azione.Chi == IdFazione.Rivale).ToList();
            Assert.That(sue, Is.Not.Empty);
            Assert.That(sue.Count(a => a.Perche.HasValue), Is.GreaterThan(sue.Count / 2), "quasi tutte le sue mosse hanno un motivo");
            Assert.That(p.Azioni.Where(a => a.Azione.Chi == IdFazione.Giocatore).All(a => a.Perche == null), Is.True);

            List<MossaVisibile> visibili = MosseVisibili.Dalla(p, 0);
            Assert.That(visibili, Is.Not.Empty, "qualcosa si vede sulla mappa");
            Assert.That(visibili.All(m => m.Isolato >= 0 && m.Isolato < p.Quartiere.Isolati.Count), Is.True);

            List<MosseVisibili.Mossa> ultime = MosseVisibili.Ultime(p, 4);
            Assert.That(ultime.Count, Is.InRange(1, 4));
            for (int i = 1; i < ultime.Count; i++) Assert.That(ultime[i].Settimana, Is.LessThanOrEqualTo(ultime[i - 1].Settimana));
            foreach (MosseVisibili.Mossa m in MosseVisibili.Ultime(Giocata(rivale, 52), 1000)) // ogni mossa di una partita intera
            {
                string frase = MosseVisibili.Frase(p, m);
                Assert.That(frase, Does.EndWith("."));
                Assert.That(frase, Does.Not.Contain("{"));
                Assert.That(frase, Does.Not.Contain(": " + Frasi.NomeAzione(m.Tipo)), "niente frase di ripiego: " + frase);
            }

            if (rivale == TipoRivale.BandaDelMercato)
            {
                MossaVisibile spostati = visibili.FirstOrDefault(m => m.Tipo == TipoAzione.Presidiare && m.Da.HasValue);
                Assert.That(spostati.Da.HasValue, Is.True, "la banda sposta uomini da un isolato a un altro");
            }
        }

        [Test]
        public void MosseDelRivale_LaFraseDiceDaDoveEPerche()
        {
            Assert.AreEqual("La banda ha spostato 2 uomini dall'isolato 4 all'isolato 5 (segue il suo piano).",
                Frasi.AzioneDelRivale(TipoAzione.Presidiare, 2, 5, TipoRivale.BandaDelMercato, 4, PercheMossa.Piano));
            Assert.AreEqual("La banda ha mandato un uomo nuovo nell'isolato 5 (si difende).",
                Frasi.AzioneDelRivale(TipoAzione.Presidiare, 1, 5, TipoRivale.BandaDelMercato, Azione.NonAssegnati, PercheMossa.Difesa));
            Assert.AreEqual(Frasi.AzioneDelRivale(TipoAzione.Sabotare, 1, 2, TipoRivale.BandaDelMercato),
                Frasi.AzioneDelRivale(TipoAzione.Sabotare, 1, 2, TipoRivale.BandaDelMercato, null, null), "senza motivo, la frase di prima");
            foreach (PercheMossa perche in System.Enum.GetValues(typeof(PercheMossa)))
                Assert.That(Frasi.PercheDellaMossa(perche), Is.Not.Empty);
        }

        [Test]
        public void Guida_LeTrePagineDelRivale_ConINumeriDeiParametri()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.Imprenditore, 52));
            Assert.AreEqual("Il rivale", Frasi.SchedeGuida[Frasi.PrimaPaginaRivale]);
            Assert.AreEqual("Contro l'imprenditore", Frasi.SchedeGuida[Frasi.PrimaPaginaRivale + 2]);
            for (int pagina = 0; pagina < 3; pagina++)
            {
                List<(string Titolo, string[] Righe)> sezioni = Frasi.PagineDelRivale(pagina, p);
                Assert.That(sezioni.Count, Is.GreaterThanOrEqualTo(2), Frasi.SchedeGuida[Frasi.PrimaPaginaRivale + pagina]);
                foreach (string riga in sezioni.SelectMany(x => x.Righe))
                {
                    Assert.That(riga, Does.EndWith(".").Or.EndWith(")."), riga);
                    Assert.That(riga, Does.Not.Contain("{"), riga);
                }
            }

            string spiare = string.Join(" ", Frasi.PagineDelRivale(1, p).SelectMany(x => x.Righe));
            Assert.That(spiare, Does.Contain($"{p.Parametri.CostoAscoltare} crediti"));
            Assert.That(spiare, Does.Contain($"Tregua di {p.Parametri.SettimaneTregua} settimane"));
            Assert.That(spiare, Does.Contain("15%"));
            Assert.That(string.Join(" ", Frasi.PagineDelRivale(0, p).SelectMany(x => x.Righe)), Does.Contain("non spia"));
        }

        [Test]
        public void Obiettivi_InformatoreETregua_SoloConLeRegoleAccese()
        {
            foreach (IdObiettivo id in new[] { IdObiettivo.Informatore, IdObiettivo.Tregua })
            {
                var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
                Obiettivo o = Frasi.Obiettivo(id, p);
                Assert.That(o.Testo, Does.EndWith("."));
                Assert.That(o.Dove, Is.Not.Empty);
            }

            Assert.That(System.Array.IndexOf(ObiettiviGuidati.Ordine, IdObiettivo.Tregua),
                Is.LessThan(System.Array.IndexOf(ObiettiviGuidati.Ordine, IdObiettivo.TreIsolati)), "prima di tenerne 3: dopo non si puo' piu'");

            var spenti = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52),
                new ParametriSimulazione { Ascoltare = false, Trattare = false });
            var accesi = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            var con = new ObiettiviGuidati();
            var senza = new ObiettiviGuidati();
            con.Aggiorna(accesi, new ContestoObiettivi());
            senza.Aggiorna(spenti, new ContestoObiettivi());
            Assert.AreEqual(senza.Proposti + 2, con.Proposti);
        }

        /// <summary>Salva a meta' tregua, riprendi dal file: stessa tregua, stesse settimane che restano, stesse azioni spente.</summary>
        [Test]
        public void Salvataggio_AMetaTregua_LaRipresaEUguale()
        {
            for (int seme = 1; seme <= 40; seme++)
            {
                var testo = new StringWriter { NewLine = "\n" };
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato, 52));
                Salvataggio s = Salvataggio.Su(testo, p, false, "test");
                int firmata = -1;
                while (p.Esito == EsitoPartita.InCorso && p.SettimanaInCorso < 30)
                {
                    if (p.EventoInAttesa is Evento e)
                    {
                        s.Scelta(e.Scelte[0], p.Scegli(e.Scelte[0]).Fatta);
                        continue;
                    }

                    if (firmata < 0)
                    {
                        var tregua = Azione.Tratta(IdFazione.Giocatore, TipoProposta.Tregua, 100);
                        if (p.PuoFare(tregua) == MotivoRifiuto.Nessuno) s.Azione(tregua, p.Esegui(tregua).Fatta);
                        if (p.InTregua) firmata = p.SettimanaInCorso;
                    }

                    if (firmata >= 0 && p.SettimanaInCorso >= firmata + 3) break;
                    foreach (Abitante a in p.Quartiere.Abitanti.Where(a => !p.PosizioneDi(a).Segue(IdFazione.Giocatore)).Take(6))
                        if (p.EventoInAttesa == null) s.Azione(Azione.Parlare(IdFazione.Giocatore, a.Id), p.Esegui(Azione.Parlare(IdFazione.Giocatore, a.Id)).Fatta);
                    if (p.EventoInAttesa != null) continue;
                    p.AvanzaScatto();
                    s.Scatto();
                }

                if (!p.InTregua) continue;
                int fino = p.TreguaFinoA;
                SalvataggioLetto letto = Salvataggio.Leggi(testo.ToString().Split('\n').Where(r => r.Length > 0).ToList());
                Assert.IsNull(letto.Errore, letto.Errore);
                Partita ripresa = Salvataggio.Crea(letto);
                foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(ripresa, m, out _), Is.True, m.ToString());

                Assert.That(ripresa.InTregua, Is.True);
                Assert.That(ripresa.TreguaFinoA, Is.EqualTo(p.TreguaFinoA));
                Assert.That(ripresa.SettimanaInCorso, Is.EqualTo(p.SettimanaInCorso));
                Assert.That(Frasi.TreguaInCorso(ripresa), Is.EqualTo(Frasi.TreguaInCorso(p)));
                foreach (Isolato i in p.Quartiere.Isolati)
                    Assert.That(ripresa.PuoFare(Azione.Assemblea(IdFazione.Giocatore, i.Id)), Is.EqualTo(p.PuoFare(Azione.Assemblea(IdFazione.Giocatore, i.Id))));
                for (int k = 0; k < 4; k++)
                {
                    p.AvanzaScatto();
                    ripresa.AvanzaScatto();
                    while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[0]);
                    while (ripresa.EventoInAttesa is Evento e) ripresa.Scegli(e.Scelte[0]);
                }

                Assert.That(ripresa.InTregua, Is.EqualTo(p.InTregua), "dopo la tregua le due partite vanno avanti uguali");
                Assert.That(ripresa.Fazione(IdFazione.Rivale).Denaro, Is.EqualTo(p.Fazione(IdFazione.Rivale).Denaro));
                TestContext.WriteLine($"seme {seme}: salvata alla settimana {p.SettimanaInCorso - 4}, tregua fino alla {fino}");
                return;
            }

            Assert.Fail("in 40 partite nessuna tregua firmata");
        }
    }
}
