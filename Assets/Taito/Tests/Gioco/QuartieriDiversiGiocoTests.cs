using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Quartieri diversi (T60), nel gioco. Parte 0: i ritocchi dalle ultime due partite.</summary>
    public sealed class QuartieriDiversiGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        // ------------------------------------------------------------------ 0: "1 uomo nuovo nel 5"

        [Test]
        public void MossaBreve_UominiNuovi_NonDiconoDalMenoUno()
        {
            var nuovo = new MosseVisibili.Mossa(8, TipoAzione.Presidiare, 5, 1, Azione.NonAssegnati, null);
            Assert.That(Frasi.MossaBreve(nuovo), Is.EqualTo("8 · 1 uomo nuovo nel 5"));
            var spostati = new MosseVisibili.Mossa(8, TipoAzione.Presidiare, 5, 2, 4, null);
            Assert.That(Frasi.MossaBreve(spostati), Is.EqualTo("8 · 2 uomini dal 4 al 5"));
        }

        // ------------------------------------------------------------------ 0: l'avviso a 4 isolati

        [Test]
        public void AvvisoAQuattroIsolati_AlPiuDue_PoiOUnAltro()
        {
            Assert.That(Frasi.DoveDaNominare(new[] { 2, 6 }, false), Is.EqualTo("il 2 o il 6"));
            Assert.That(Frasi.DoveDaNominare(new[] { 2, 6 }, true), Is.EqualTo("il 2, il 6 o un altro"));
            Assert.That(Frasi.DoveDaNominare(new[] { 3 }, true), Is.EqualTo("il 3 o un altro"));

            var p = new Partita(new ImpostazioniPartita(5, TipoRivale.BandaDelMercato));
            var tutti = new List<int> { 1, 2, 3, 4 };
            (List<int> nominati, bool altri) = DoveSiDecide.PerLAvviso(p, tutti);
            Assert.That(nominati.Count, Is.LessThanOrEqualTo(DoveSiDecide.IsolatiNellAvviso));
            Assert.That(altri, Is.True);
            foreach (int b in tutti.Where(b => p.Quartiere.Isolati[b].Uomini(Lui) > 0).Take(2))
                Assert.That(nominati, Has.Member(b), "prima dove ha uomini");
        }

        // ------------------------------------------------------------------ 0: la denuncia da quando serviva

        [Test]
        public void Denuncia_DaQuandoServiva_ConIlSospetto()
        {
            var m = new MossaPotuta(TipoAzione.Denunciare, 19, 1, null, 45);
            Assert.That(Frasi.RigaMossaDaRicordare(m, TipoRivale.BandaDelMercato, false),
                Is.EqualTo("Potevi denunciare la banda dalla settimana 19, quando il suo sospetto era 45 e una denuncia bastava a farla nascondere: l'hai fatto una volta sola."));
            Assert.That(Frasi.RigaMossaDaRicordare(m with { Volte = 3 }, TipoRivale.AttivistaRivale, true),
                Is.EqualTo("Hai denunciato l'attivista rivale 3 volte dalla settimana 19, quando una denuncia bastava a farlo arrestare."));
        }

        [Test]
        public void Denuncia_Soglia_NascondersiPerLaBanda_ArrestoPerGliAltri()
        {
            var banda = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato));
            var imprenditore = new Partita(new ImpostazioniPartita(3, TipoRivale.Imprenditore));
            Assert.That(StoriaDellaPartita.SogliaDenunciaUtile(banda), Is.EqualTo(banda.Parametri.SogliaNascondersi));
            Assert.That(StoriaDellaPartita.SogliaDenunciaUtile(imprenditore), Is.EqualTo(imprenditore.Parametri.SospettoArresto));
            Assert.That(StoriaDellaPartita.DenunciaServe(banda), Is.False, "a inizio partita il sospetto e' 0");
            // Il setter e' interno al nucleo: in Unity questi test non lo vedono.
            typeof(Fazione).GetProperty(nameof(Fazione.Sospetto))
                .SetValue(banda.Fazione(Lui), banda.Parametri.SogliaNascondersi - banda.SospettoDaUnaDenuncia(Lui));
            Assert.That(StoriaDellaPartita.DenunciaServe(banda), Is.True);
        }

        // ------------------------------------------------------------------ 0: mosse inutili contro questo rivale

        [Test]
        public void ControLImprenditore_DifesaEPolizia_NonServono_DifesaChiedeIlSecondoClic()
        {
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.Imprenditore));
            Assert.That(Frasi.NonServeControIlRivale(p, TipoAzione.OrganizzareLaDifesa), Is.EqualTo("Contro l'imprenditore non serve: non ha uomini né fa paura. Alza solo la coesione (+5)"));
            Assert.That(Frasi.NonServeControIlRivale(p, TipoAzione.PostoDiPolizia), Is.Not.Null);
            Assert.That(Frasi.NonServeControIlRivale(p, TipoAzione.Parlare), Is.Null);

            Abitante seguace = p.Quartiere.Abitanti.First(a => p.EMilitante(a, Tu) || p.PosizioneDi(a).Segue(Tu));
            var difesa = Azione.OrganizzareLaDifesa(Tu, seguace.Isolato);
            if (p.PuoFare(difesa) != MotivoRifiuto.Nessuno) Assert.Ignore("niente Difesa possibile in questo seme");
            var conferma = new ConfermaDifesa();
            Assert.That(conferma.Controlla(p, difesa), Does.StartWith("Contro l'imprenditore non serve: non ha uomini né fa paura.").And.Contain("Clicca di nuovo"));
            Assert.That(conferma.Controlla(p, difesa), Is.Null, "il secondo clic la fa");

            var banda = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato));
            Assert.That(Frasi.NonServeControIlRivale(banda, TipoAzione.OrganizzareLaDifesa), Is.Null, "la banda ha uomini");
        }

        // ------------------------------------------------------------------ 0: la Tratta

        [Test]
        public void Tratta_ConPrevisioneZero_ChiedeIlSecondoClic()
        {
            for (int seme = 1; seme <= 20; seme++)
            {
                var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.BandaDelMercato));
                for (int s = 0; s < 25 && p.Esito == EsitoPartita.InCorso; s++)
                {
                    while (p.EventoInAttesa is Evento e) p.Scegli(e.Scelte[e.Scelte.Count - 1]);
                    foreach (TipoProposta tipo in new[] { TipoProposta.Tregua, TipoProposta.Scambio, TipoProposta.Lasciare })
                    foreach (int crediti in new[] { 0, -50, -100, -200 })
                    foreach (int mio in Enumerable.Range(-1, 10))
                    foreach (int suo in Enumerable.Range(-1, 10))
                    {
                        Azione a = Azione.Tratta(Tu, tipo, tipo == TipoProposta.Lasciare ? 0 : crediti, mio, suo);
                        if (p.PuoFare(a) != MotivoRifiuto.Nessuno || p.Prevedi(a).Probabilita > 0) continue;
                        var conferma = new ConfermaTratta();
                        Assert.That(conferma.Controlla(p, a), Does.StartWith("Rifiuterà di sicuro"));
                        Assert.That(conferma.InAttesa, Is.True);
                        Assert.That(conferma.Controlla(p, a), Is.Null, "il secondo clic la propone");
                        return;
                    }

                    p.AvanzaScatto();
                }
            }

            Assert.Inconclusive("nessuna proposta con previsione 0 nei semi provati");
        }

        [Test]
        public void TreguaDelRivale_Chiedere50_SenzaInformatore_NonSaiSeLiHa()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale));
            Assert.That(p.HaUnInformatore, Is.False);
            Assert.That(Frasi.SeHaICrediti(p), Is.EqualTo("Non sai se li ha."));
        }

        // ------------------------------------------------------------------ 0: il registro dei clic

        [Test]
        public void Clic_SiChiudeFattoConLAzioneGiusta_NonFattoAlloScatto()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato));
            var clic = new ClicNeiPannelli();
            Assert.That(clic.Nuovo(new ClicPannello(ClicNeiPannelli.CosaPossoFare, "Ascolta", TipoAzione.Ascoltare, null, p.SettimanaInCorso)), Is.Null);
            Assert.That(clic.DopoLAzione(p, new Azione(Tu, TipoAzione.Parlare, 0)), Is.Null, "un'altra azione non lo chiude");
            Assert.That(clic.DopoLAzione(p, new Azione(Tu, TipoAzione.Ascoltare, 3))?.Riga, Is.EqualTo("Ascolta"));
            Assert.That(clic.InAttesa, Is.Null);

            clic.Nuovo(new ClicPannello(ClicNeiPannelli.DaGuardare, "Isolato 4", null, 4, p.SettimanaInCorso));
            int qualcuno4 = p.Quartiere.Isolati[4].Abitanti[0].Id;
            Assert.That(clic.DopoLAzione(p, new Azione(Tu, TipoAzione.Parlare, p.Quartiere.Isolati[3].Abitanti[0].Id)), Is.Null);
            Assert.That(clic.DopoLAzione(p, new Azione(Tu, TipoAzione.Parlare, qualcuno4)), Is.Not.Null, "un'azione nell'isolato dell'avviso");

            clic.Nuovo(new ClicPannello(ClicNeiPannelli.DaGuardare, "x", null, 2, p.SettimanaInCorso));
            Assert.That(clic.Scatto()?.Riga, Is.EqualTo("x"));
            Assert.That(clic.Scatto(), Is.Null);
        }

        // ------------------------------------------------------------------ 0: la variante tolta

        [Test]
        public void VarianteTolta_IFileCheLaAvevanoSpentaSiRigiocano()
        {
            var par = new ParametriSimulazione();
            var file = (Dictionary<string, object>)Json.Leggi(RegistroPartita.ParametriJson(par).ToString());
            file["AssembleeControLaPaura"] = false;
            file["PauraToltaDallAssemblea"] = 10.0;
            (Dictionary<string, object> codice, Dictionary<string, object> letto) = ParametriDelFile.DaConfrontare(par, file);
            Assert.That(Json.Uguali(codice, letto), Is.True);
            file["AssembleeControLaPaura"] = true;
            (codice, letto) = ParametriDelFile.DaConfrontare(par, file);
            Assert.That(Json.Uguali(codice, letto), Is.False, "accesa: le regole erano diverse");
        }

        [Test]
        public void T61_UnFileDiPrima_SiRigiocaSenzaAffidare()
        {
            var par = new ParametriSimulazione();
            var file = (Dictionary<string, object>)Json.Leggi(RegistroPartita.ParametriJson(par).ToString());
            foreach (string nome in ParametriDelFile.NuoviInerti.Keys) file.Remove(nome);
            ParametriSimulazione letti = ParametriDelFile.Per(file);
            Assert.That(letti.Affidare, Is.False);
            Assert.That(letti.ParlareRipetuto, Is.False);
            (Dictionary<string, object> codice, Dictionary<string, object> confronto) = ParametriDelFile.DaConfrontare(letti, file);
            Assert.That(Json.Uguali(codice, confronto), Is.True);
        }

        [Test]
        public void T61_FrasiDellIncarico()
        {
            Partita p = new Partita(new ImpostazioniPartita(3, TipoRivale.AttivistaRivale, 52), new ParametriSimulazione());
            var nomi = Enumerable.Range(0, p.Quartiere.Abitanti.Count).Select(i => $"N{i}").ToList();
            var f = new FattoIncarico(4, TipoFattoIncarico.HaParlato, IdFazione.Giocatore, 7, 4, new List<int> { 1, 2, 3 }, 15);
            Assert.That(Frasi.FattoIncarico(p, f, nomi), Is.EqualTo("N7 ha parlato con 3 vicini nell'isolato 4: +15"));
            Assert.That(Frasi.NomeAzione(TipoAzione.Affidare), Is.EqualTo("Affidare un isolato"));
            Assert.That(Frasi.RifiutoAzione(TipoAzione.Affidare, MotivoRifiuto.IsolatoLontano, p), Does.Contain("confinante"));
            Assert.That(Frasi.Guida(TipoAzione.Affidare, p.Parametri).Fa, Does.Contain($"{p.Parametri.CostoIncarico}"));
        }

        // ------------------------------------------------------------------ T62: i quartieri

        [Test]
        public void T62_IlQuartiereSiSalvaESiRilegge_SenzaCampoEMisto()
        {
            var testo = new System.IO.StringWriter { NewLine = "\n" };
            var p = new Partita(new ImpostazioniPartita(5, TipoRivale.AttivistaRivale, 52, 10, TipoQuartiere.Povero));
            Salvataggio s = Salvataggio.Su(testo, p, true, "test");
            var azione = Azione.Parlare(Tu, p.Quartiere.Isolati[0].Abitanti[3].Id);
            s.Azione(azione, p.Esegui(azione).Fatta);
            List<string> righe = testo.ToString().Split('\n').Where(r => r.Length > 0).ToList();
            SalvataggioLetto letto = Salvataggio.Leggi(righe);
            Assert.IsNull(letto.Errore, letto.Errore);
            Assert.That(letto.Impostazioni.Quartiere, Is.EqualTo(TipoQuartiere.Povero));
            Partita ripresa = Salvataggio.Crea(letto);
            Assert.That(ripresa.TipoDiQuartiere, Is.EqualTo(TipoQuartiere.Povero));
            Assert.That(ripresa.Quartiere.Isolati.Select(b => b.Ricchezza), Is.EqualTo(p.Quartiere.Isolati.Select(b => b.Ricchezza)));

            var senza = new Dictionary<string, object>();
            Assert.That(Salvataggio.QuartiereDelFile(senza), Is.EqualTo(TipoQuartiere.Misto));
            senza["quartiere"] = "InCrisi";
            Assert.That(Salvataggio.QuartiereDelFile(senza), Is.EqualTo(TipoQuartiere.InCrisi));
        }

        [Test]
        public void T62_IlRegistroScriveIlQuartiere_ESiRigioca()
        {
            var scrittore = new System.IO.StringWriter { NewLine = "\n" };
            var registro = new RegistroPartita(scrittore);
            var p = new Partita(new ImpostazioniPartita(9, TipoRivale.BandaDelMercato, 52, 10, TipoQuartiere.ACaso));
            registro.Inizio(p, Nomi.Assegna(9, p.Quartiere.Abitanti.Count), "test", new System.DateTime(2026, 12, 29), 0, 1);
            string inizio = scrittore.ToString().Split('\n')[0];
            StringAssert.Contains("\"quartiere\":\"ACaso\"", inizio);
            StringAssert.Contains($"\"quartiereInCampo\":\"{p.TipoDiQuartiere}\"", inizio);
            Partita rigiocata = RigiocaPartita.Da(scrittore.ToString().Split('\n').Where(r => r.Length > 0)).Partita;
            Assert.That(rigiocata.TipoDiQuartiere, Is.EqualTo(p.TipoDiQuartiere));
        }

        // ------------------------------------------------------------------ T64: situazioni nuove

        private static void ApriEvento(Partita p, TipoEvento tipo) =>
            typeof(Partita).GetMethod("ApriEvento", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(p, new object[] { tipo });

        private static void Campo(Partita p, string nome, object valore) =>
            typeof(Partita).GetField(nome, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(p, valore);

        [Test]
        public void T64_OgniSituazioneNuova_HaTitoloTestoScelteEEffetti()
        {
            var visti = new HashSet<TipoEvento>();
            foreach ((TipoQuartiere q, TipoPartenza s) in new[]
                     {
                         (TipoQuartiere.Povero, TipoPartenza.DallaStrada), (TipoQuartiere.Benestante, TipoPartenza.Negoziante),
                         (TipoQuartiere.MoltoUnito, TipoPartenza.Attivista), (TipoQuartiere.Diviso, TipoPartenza.Attivista),
                         (TipoQuartiere.InCrisi, TipoPartenza.Attivista)
                     })
                for (TipoEvento tipo = TipoEvento.Sfratto; tipo <= TipoEvento.Fornitore; tipo++)
                {
                    var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato, 52, 10, q, s));
                    try { ApriEvento(p, tipo); }
                    catch (System.Reflection.TargetInvocationException) { continue; } // non possibile in questa partita
                    Evento e = p.EventoInAttesa;
                    IReadOnlyList<string> nomi = Nomi.Assegna(3, p.Quartiere.Abitanti.Count);
                    visti.Add(tipo);
                    Assert.That(Frasi.TitoloEvento(tipo), Does.Not.Contain(tipo.ToString()));
                    Assert.That(Frasi.DescrizioneEvento(e, p, nomi), Is.Not.Empty, tipo.ToString());
                    Assert.That(Frasi.DescrizioneEvento(e, p, nomi), Does.Not.Contain("{"));
                    foreach (VoceScelta v in ElencoAzioni.Scelte(p))
                    {
                        Assert.That(Frasi.Scelta(v.Scelta), Does.Not.Match("[a-z][A-Z]"), v.Scelta.ToString());
                        Assert.That(Frasi.EffettoSceltaSituazione(e, v.Scelta, p, nomi), Is.Not.Empty, v.Scelta.ToString());
                        if (!v.Possibile) Assert.That(Frasi.RifiutoSceltaSituazione(v, p), Is.Not.Empty, v.Scelta.ToString());
                    }

                    SceltaEvento scelta = e.Scelte[0];
                    Assert.That(p.Scegli(scelta).Fatta, Is.True);
                    FattoSituazione riga = p.FattiSituazioni.Last(f => f.Tipo == TipoFattoSituazione.SceltaFatta);
                    Assert.That(Frasi.FattoSituazione(riga, p, nomi), Does.Contain(Frasi.Scelta(scelta)));
                }

            Assert.That(visti, Has.Count.EqualTo(8));
        }

        [Test]
        public void T64_AvvisoDelPoliziotto_EBilancioDelFornitore()
        {
            var p = new Partita(new ImpostazioniPartita(5, TipoRivale.BandaDelMercato, 52, 10, TipoQuartiere.Misto, TipoPartenza.Negoziante));
            Assert.That(new Avvisi().Calcola(p, null).Any(a => a.Tipo == TipoAvviso.PoliziottoDaDenunciare), Is.False);

            ApriEvento(p, TipoEvento.Fornitore);
            Assert.That(p.Scegli(SceltaEvento.ComprareACredito).Fatta, Is.True);
            List<string> righe = Frasi.AvvisiDelFornitore(p);
            Assert.That(righe, Has.Count.EqualTo(1));
            StringAssert.Contains($"settimana {p.SettimanaInCorso + p.Parametri.SettimaneDebitoFornitore}", righe[0]);

            // Senza posto di polizia niente avviso, anche con il poliziotto da denunciare.
            Campo(p, "_corrottoDa", (IdFazione?)Lui);
            Campo(p, "_corrottoFinoA", 99);
            Campo(p, "_poliziottoDaDenunciare", true);
            Assert.That(new Avvisi().Calcola(p, null).Any(a => a.Tipo == TipoAvviso.PoliziottoDaDenunciare), Is.False);
            StringAssert.Contains("denunciarlo", Frasi.AvvisoPoliziotto(p));
            Assert.That(Frasi.NomeAzione(TipoAzione.DenunciareIlPoliziotto), Is.EqualTo("Denunciare il poliziotto"));
            Assert.That(ElencoAzioni.SuIsolatoDa(TipoAzione.DenunciareIlPoliziotto), Is.True);
        }

        // ------------------------------------------------------------------ T63: chi sei

        [Test]
        public void T63_SalvataggioConQuartiereEPartenzaDiversi_SiRiprendeUguale()
        {
            foreach ((TipoQuartiere q, TipoPartenza s) in new[] { (TipoQuartiere.InCrisi, TipoPartenza.Negoziante), (TipoQuartiere.Diviso, TipoPartenza.DallaStrada), (TipoQuartiere.ACaso, TipoPartenza.ACaso) })
            {
                var testo = new System.IO.StringWriter { NewLine = "\n" };
                var p = new Partita(new ImpostazioniPartita(21, TipoRivale.BandaDelMercato, 52, 10, q, s));
                Salvataggio salva = Salvataggio.Su(testo, p, true, "test");
                for (int settimana = 0; settimana < 3; settimana++)
                {
                    foreach (Abitante a in p.Quartiere.Isolati[0].Abitanti.Take(3))
                    {
                        var azione = Azione.Parlare(Tu, a.Id);
                        salva.Azione(azione, p.Esegui(azione).Fatta);
                    }

                    while (p.EventoInAttesa is Evento e) salva.Scelta(e.Scelte[0], p.Scegli(e.Scelte[0]).Fatta);
                    p.AvanzaScatto();
                    salva.Scatto();
                }

                SalvataggioLetto letto = Salvataggio.Leggi(testo.ToString().Split('\n').Where(r => r.Length > 0).ToList());
                Assert.IsNull(letto.Errore, letto.Errore);
                Assert.That((letto.Impostazioni.Quartiere, letto.Impostazioni.Partenza), Is.EqualTo((q, s)));
                Partita ripresa = Salvataggio.Crea(letto);
                foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(ripresa, m, out _), Is.True, m.ToString());
                Assert.That((ripresa.TipoDiQuartiere, ripresa.TipoDiPartenza), Is.EqualTo((p.TipoDiQuartiere, p.TipoDiPartenza)));
                Assert.That(RegistroPartita.Stato(ripresa).ToString(), Is.EqualTo(RegistroPartita.Stato(p).ToString()), $"{q} {s}");
                Assert.That(ripresa.Fazione(Tu).Denaro, Is.EqualTo(p.Fazione(Tu).Denaro));
            }

            var senza = new Dictionary<string, object>();
            Assert.That(Salvataggio.PartenzaDelFile(senza), Is.EqualTo(TipoPartenza.Attivista));
        }

        [Test]
        public void T63_RegistroFrasiEObiettivi()
        {
            var scrittore = new System.IO.StringWriter { NewLine = "\n" };
            var p = new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale, 52, 10, TipoQuartiere.Povero, TipoPartenza.Negoziante));
            new RegistroPartita(scrittore).Inizio(p, Nomi.Assegna(4, p.Quartiere.Abitanti.Count), "test", new System.DateTime(2026, 12, 29), 0, 1);
            StringAssert.Contains("\"partenza\":\"Negoziante\"", scrittore.ToString());
            StringAssert.Contains("\"partenzaInCampo\":\"Negoziante\"", scrittore.ToString());
            Assert.That(RigiocaPartita.Da(scrittore.ToString().Split('\n').Where(r => r.Length > 0)).Partita.TipoDiPartenza, Is.EqualTo(TipoPartenza.Negoziante));

            Assert.That(Frasi.ChiEri(p), Is.EqualTo("Eri un negoziante, in un quartiere povero."));
            StringAssert.StartsWith("Sei un negoziante. 1 seguace, 110 crediti", Frasi.RigaPartenza(p));
            StringAssert.Contains("prudenza almeno 60", Frasi.RegolaPartenza(TipoPartenza.DallaStrada, p.Parametri));
            Assert.That(Frasi.GuidaBasi(p.Parametri), Has.Some.StartsWith("Dalla strada:"));

            var obiettivi = new ObiettiviGuidati();
            var contesto = new ContestoObiettivi();
            obiettivi.Aggiorna(p, contesto);
            Assert.That(obiettivi.Attuale.Testo, Is.EqualTo("Guarda il bilancio della tua bancarella."));
            contesto.BilancioAperto = true;
            obiettivi.Aggiorna(p, contesto);
            Assert.That(obiettivi.Attuale.Id, Is.EqualTo(IdObiettivo.Parlare));

            var strada = new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale, 52, 10, TipoQuartiere.Misto, TipoPartenza.DallaStrada));
            var suoi = new ObiettiviGuidati();
            suoi.Aggiorna(strada, new ContestoObiettivi());
            Assert.That(suoi.Attuale.Testo, Is.EqualTo("Metti un uomo a presidio nell'isolato 0."));
            Assert.That(strada.Esegui(Azione.Presidiare(Tu, Azione.NonAssegnati, 0, 1)).Fatta);
            suoi.Aggiorna(strada, new ContestoObiettivi());
            Assert.That(suoi.Attuale.Id, Is.EqualTo(IdObiettivo.Parlare));

            var attivista = new ObiettiviGuidati();
            attivista.Aggiorna(new Partita(new ImpostazioniPartita(4, TipoRivale.AttivistaRivale)), new ContestoObiettivi());
            Assert.That(attivista.Attuale.Id, Is.EqualTo(IdObiettivo.Parlare));
        }

        [Test]
        public void T62_AspettoConLeSoglieDelQuartiere()
        {
            Assert.That(AspettoIsolato.Di(50, true, TipoQuartiere.Misto), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(50, true, TipoQuartiere.Povero), Is.EqualTo(StatoAspetto.Trascurato));
            Assert.That(AspettoIsolato.Di(50, true, TipoQuartiere.InCrisi), Is.EqualTo(StatoAspetto.Trascurato));
            Assert.That(AspettoIsolato.Di(60, true, TipoQuartiere.Benestante), Is.EqualTo(StatoAspetto.Curato));
            Assert.That(AspettoIsolato.Di(60, true, TipoQuartiere.Misto), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(60, true, TipoQuartiere.MoltoUnito), Is.EqualTo(StatoAspetto.Normale));
            Assert.That(AspettoIsolato.Di(30, false, TipoQuartiere.Povero), Is.EqualTo(StatoAspetto.Normale));
        }

        [Test]
        public void T62_FrasiDeiQuartieri()
        {
            var par = new ParametriSimulazione();
            StringAssert.Contains("10–45", Frasi.RegolaQuartiere(TipoQuartiere.Povero, par));
            StringAssert.Contains("1/4 in più", Frasi.RegolaQuartiere(TipoQuartiere.Povero, par));
            StringAssert.Contains("35 crediti", Frasi.RegolaQuartiere(TipoQuartiere.Benestante, par));
            StringAssert.Contains("50%", Frasi.RegolaQuartiere(TipoQuartiere.Diviso, par));
            StringAssert.Contains("3–5", Frasi.RegolaQuartiere(TipoQuartiere.InCrisi, par));
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52, 10, TipoQuartiere.MoltoUnito));
            StringAssert.StartsWith("Quartiere molto unito. Coesione 40–70.", Frasi.RigaQuartiere(p));
            Assert.That(Frasi.GuidaQuartieri(par), Has.Count.EqualTo(7));
            Assert.That(Frasi.GuidaBasi(par), Has.Some.StartsWith("In crisi:"));
        }

        // ------------------------------------------------------------------ T69: Parlare ripetuto e i crediti chiesti

        private static double SostegnoDiTutti(Partita p) => p.Quartiere.Abitanti.Sum(a => a.Sostegno(Tu));

        [Test]
        public void ParlareRipetuto_Anteprima_DaSolaEInGruppo_ComeLEffetto_ConLaRiga()
        {
            var par = new ParametriSimulazione { ParlareRipetuto = true, QuotaParlareRipetuto = 0.5, IncertiPossibili = false };
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato), par);
            Isolato casa = p.Quartiere.Isolati[p.Fazione(Tu).IsolatoDiPartenza];
            List<int> persone = casa.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Tu)).Take(8).Select(a => a.Id).ToList();
            Assert.That(persone.Count, Is.EqualTo(8));
            foreach (int id in persone.Take(5)) Assert.That(p.Esegui(Azione.Parlare(Tu, id)).Fatta, Is.True);
            p.AvanzaScatto();
            while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[p.EventoInAttesa.Scelte.Count - 1]);

            // Da sola: la riga, e l'anteprima come l'effetto.
            int una = persone[0];
            Assert.That(Frasi.ParlareDaPoco(p, new[] { una }), Does.StartWith("Le hai parlato da poco: rende la metà."));
            Assert.That(Frasi.ParlareDaPoco(p, new[] { persone[7] }), Is.Null);
            double attesa = p.Anteprima(Azione.Parlare(Tu, una)).Variazioni.Where(v => v.Fazione == Tu && v.Grandezza == Grandezza.Sostegno).Sum(v => v.Quantita);
            double prima = SostegnoDiTutti(p);
            p.Esegui(Azione.Parlare(Tu, una));
            Assert.That(SostegnoDiTutti(p) - prima, Is.EqualTo(attesa).Within(1e-6));

            // In gruppo: 4 su 7 sentite da poco; il totale e' quello che succede.
            List<int> gruppo = persone.Skip(1).ToList();
            Gruppo.Calcolo calcolo = Gruppo.Calcola(p, gruppo, TipoAzione.Parlare);
            Gruppo.Conto conto = Gruppo.Conta(p, calcolo, gruppo.Count, gruppo.Count);
            Assert.That(conto.Destinatari, Is.EquivalentTo(gruppo));
            Assert.That(Frasi.ParlareDaPoco(p, conto.Destinatari), Does.StartWith("4 su 7 sentite da poco: con loro rende la metà."));
            Assert.That(conto.Circa, Is.False);
            double totale = conto.Somme[(Grandezza.Sostegno, Tu)];
            prima = SostegnoDiTutti(p);
            Gruppo.Ordina(p, TipoAzione.Parlare, conto.Destinatari, p.Esegui);
            Assert.That(SostegnoDiTutti(p) - prima, Is.EqualTo(totale).Within(1e-6));
        }

        [Test]
        public void ParlareRipetuto_Spento_NessunaRiga_EGliAltriTesti()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato), new ParametriSimulazione { ParlareRipetuto = false });
            int id = p.Quartiere.Isolati[p.Fazione(Tu).IsolatoDiPartenza].Abitanti[0].Id;
            p.Esegui(Azione.Parlare(Tu, id));
            p.AvanzaScatto();
            Assert.That(Frasi.ParlareDaPoco(p, new[] { id }), Is.Null);
            Assert.That(Frasi.QuotaRipetuta(0.5), Is.EqualTo("la metà"));
            Assert.That(Frasi.QuotaRipetuta(0.75), Is.EqualTo("tre quarti"));
            Assert.That(Frasi.QuotaRipetuta(0.6), Is.EqualTo("il 60%"));
            Assert.That(Frasi.GuidaAffidare(new ParametriSimulazione { ParlareRipetuto = false }), Has.Count.EqualTo(1));
            Assert.That(Frasi.GuidaAffidare(new ParametriSimulazione { ParlareRipetuto = true, QuotaParlareRipetuto = 0.5 })[1],
                Does.StartWith("Parlare con chi hai già sentito nelle ultime 2 settimane rende la metà"));
        }

        [Test]
        public void CreditiCheNonHa_IMotivi()
        {
            var p = new Partita(new ImpostazioniPartita(3, TipoRivale.BandaDelMercato));
            var voce = new VoceScelta(SceltaEvento.ChiedereCinquanta, false, 0, 0, MotivoRifiuto.NonHaICrediti);
            Assert.That(Frasi.RifiutoSceltaSituazione(voce, p), Is.EqualTo("Non ha 50 crediti."));
            Assert.That(Frasi.RifiutoAzione(TipoAzione.Trattare, MotivoRifiuto.NonHaICrediti, p), Is.EqualTo("Non ha i crediti che chiedi."));
        }
    }
}
