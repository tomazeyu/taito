using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>Fermento, parte 6: obiettivi guidati, avvisi, grafici, salvataggio e ripresa, suoni, guida.</summary>
    public sealed class FermentoParte6GiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        // ------------------------------------------------------------------ una partita giocata e salvata

        /// <summary>
        /// Gioca con il salvataggio acceso: ogni settimana parla con chi puo' (anche qualche rifiuto), sceglie la prima voce
        /// degli eventi, poi lo scatto. Si ferma quando <paramref name="ferma"/> dice di si' (prima di una mossa) o a fine partita.
        /// </summary>
        private static (Partita P, List<string> Righe) GiocaESalva(int seme, TipoRivale rivale, Func<Partita, bool> ferma)
        {
            var testo = new StringWriter { NewLine = "\n" };
            var p = new Partita(new ImpostazioniPartita(seme, rivale, 52)) { IncertiNascosti = true };
            Salvataggio s = Salvataggio.Su(testo, p, true, "test");
            int ultima = -1, giro = 0;
            while (p.Esito == EsitoPartita.InCorso && !ferma(p))
            {
                if (p.EventoInAttesa is Evento e)
                {
                    SceltaEvento scelta = e.Scelte[giro++ % e.Scelte.Count];
                    s.Scelta(scelta, p.Scegli(scelta).Fatta);
                }
                else if (p.SettimanaInCorso != ultima)
                {
                    ultima = p.SettimanaInCorso;
                    foreach (Abitante a in p.Quartiere.Abitanti.Where(a => a.Id % 7 == p.SettimanaInCorso % 7).Take(12))
                    {
                        if (ferma(p) || p.EventoInAttesa != null || p.Esito != EsitoPartita.InCorso) break;
                        var azione = Azione.Parlare(Tu, a.Id);
                        s.Azione(azione, p.Esegui(azione).Fatta);
                    }
                }
                else
                {
                    p.AvanzaScatto();
                    s.Scatto();
                }
            }

            return (p, testo.ToString().Split('\n').Where(r => r.Length > 0).ToList());
        }

        private static Partita Riprendi(List<string> righe)
        {
            SalvataggioLetto letto = Salvataggio.Leggi(righe);
            Assert.IsNull(letto.Errore, letto.Errore);
            Partita p = Salvataggio.Crea(letto);
            Assert.IsNotNull(p, letto.Errore);
            foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(p, m, out _), Is.True, m.ToString());
            return p;
        }

        private static string Stato(Partita p) =>
            RegistroPartita.Stato(p) + $"|{p.SettimanaInCorso}|{p.Esito}|{p.EventoInAttesa?.Tipo}|{p.Azioni.Count}|"
            + string.Join(",", p.Fazioni.Select(f => $"{f.Tempo},{f.Denaro},{f.Sospetto}"))
            + string.Join(",", p.Quartiere.Abitanti.Select(a => $"{a.Sostegno(Tu):F9},{a.Paura(IdFazione.Rivale):F9}"));

        [Test]
        public void Ripresa_AMetaSettimanaEConUnEventoAperto_StessaPartita()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                // A meta' settimana: dopo qualche azione della settimana 9.
                int azioni = 0;
                (Partita giocata, List<string> righe) = GiocaESalva(3, rivale, p => p.SettimanaInCorso == 9 && ++azioni > 4);
                Assert.AreEqual(9, giocata.SettimanaInCorso);
                Assert.AreEqual(Stato(giocata), Stato(Riprendi(righe)), $"{rivale}: a meta' settimana");

                // Con un evento aperto, dopo la settimana 10.
                (giocata, righe) = GiocaESalva(5, rivale, p => p.SettimanaInCorso > 10 && p.EventoInAttesa != null);
                Assert.IsNotNull(giocata.EventoInAttesa, $"{rivale}: serve un evento aperto");
                Partita ripresa = Riprendi(righe);
                Assert.AreEqual(Stato(giocata), Stato(ripresa), $"{rivale}: con l'evento aperto");
                Assert.AreEqual(giocata.EventoInAttesa.Tipo, ripresa.EventoInAttesa.Tipo);

                // E dopo la ripresa si gioca uguale: la stessa scelta da' la stessa partita.
                SceltaEvento scelta = giocata.EventoInAttesa.Scelte[0];
                giocata.Scegli(scelta);
                ripresa.Scegli(scelta);
                giocata.AvanzaScatto();
                ripresa.AvanzaScatto();
                Assert.AreEqual(Stato(giocata), Stato(ripresa), $"{rivale}: dopo la ripresa");
            }
        }

        [Test]
        public void Ripresa_AllaSettimana52_InMenoDi2Secondi()
        {
            // Il primo seme da 7 in su con una partita lunga (rivale vivo: chi vince e quando dipende dal suo piano).
            (Partita giocata, List<string> righe) = (null, null);
            for (int seme = 7; seme < 20 && (giocata == null || giocata.SettimanaInCorso < 40); seme++)
                (giocata, righe) = GiocaESalva(seme, TipoRivale.AttivistaRivale, p => p.SettimanaInCorso == 52);
            Assert.That(giocata.SettimanaInCorso, Is.GreaterThanOrEqualTo(40), "una partita lunga");
            var orologio = Stopwatch.StartNew();
            Partita ripresa = Riprendi(righe);
            // Con gli osservatori del gioco, come fa Avvio: cronaca, storia, crediti.
            var cronaca = new Cronaca();
            var storia = new StoriaDellaPartita();
            var p = Salvataggio.Crea(Salvataggio.Leggi(righe));
            cronaca.Osserva(p);
            storia.Osserva(p);
            var crediti = new MovimentiDeiCrediti(p);
            foreach (Mossa m in Salvataggio.Leggi(righe).Mosse)
            {
                Salvataggio.Rigioca(p, m, out EsitoAzione esito);
                cronaca.Osserva(p);
                storia.Osserva(p);
                if (m.Tipo == TipoMossa.Scatto) crediti.DopoLoScatto(p);
                else if (m.Tipo == TipoMossa.Azione) storia.Azione(p, m.Azione, esito);
            }

            orologio.Stop();
            TestContext.Progress.WriteLine($"Ripresa alla settimana {ripresa.SettimanaInCorso}: {orologio.ElapsedMilliseconds} ms (due rigiochi)");
            Assert.That(orologio.Elapsed.TotalSeconds, Is.LessThan(2.0));
            Assert.AreEqual(Stato(giocata), Stato(p));
            Assert.That(storia.Misure.Count, Is.EqualTo(storia.Settimane.Count), "una misura per settimana chiusa");
        }

        [Test]
        public void Salvataggio_DiUnAltraVersione_MessaggioENienteErrori()
        {
            (_, List<string> righe) = GiocaESalva(2, TipoRivale.BandaDelMercato, p => p.SettimanaInCorso == 4);

            // T69: numeri diversi (un'altra build) si riaprono con i loro valori.
            var altri = new List<string>(righe);
            altri[0] = altri[0].Replace("\"CostoUomo\":30", "\"CostoUomo\":31");
            Assert.AreNotEqual(righe[0], altri[0], "il campo c'e'");
            Assert.IsNull(Salvataggio.Leggi(altri).Errore);
            Assert.AreEqual(31, Salvataggio.Crea(Salvataggio.Leggi(altri)).Parametri.CostoUomo);

            // Un parametro del codice che il file non ha e che conta: un'altra versione del gioco.
            var senza = new List<string>(righe);
            senza[0] = System.Text.RegularExpressions.Regex.Replace(senza[0], "\"CreditiContributo\":[0-9.]+,?", "");
            Assert.AreNotEqual(righe[0], senza[0], "il campo c'e'");
            Assert.That(Salvataggio.Leggi(senza).Errore, Does.Contain("altra versione"));

            // Formato diverso, file a meta', righe senza senso: un messaggio, mai un'eccezione.
            Assert.That(Salvataggio.Leggi(new[] { righe[0].Replace("\"formato\":1", "\"formato\":9") }).Errore, Does.Contain("altra versione"));
            Assert.That(Salvataggio.Leggi(new[] { "{\"tipo\":\"azione\"}" }).Errore, Is.Not.Null);
            Assert.That(Salvataggio.Leggi(new string[0]).Errore, Is.Not.Null);
            Assert.That(Salvataggio.Leggi(new[] { righe[0], "{\"tipo\":\"azione\",\"chi\":\"Nessuno\"}" }).Errore, Does.Contain("altra versione"));

            // L'ultima riga scritta a meta' (il gioco chiuso mentre scriveva) si ignora.
            var troncato = new List<string>(righe) { "{\"tipo\":\"azi" };
            Assert.IsNull(Salvataggio.Leggi(troncato).Errore);
            Assert.AreEqual(Salvataggio.Leggi(righe).Mosse.Count, Salvataggio.Leggi(troncato).Mosse.Count);

            // Un'azione che nel file era rifiutata e che il codice di adesso fa: la ripresa si ferma.
            SalvataggioLetto letto = Salvataggio.Leggi(righe);
            Partita p = Salvataggio.Crea(letto);
            Mossa falsa = new Mossa(TipoMossa.Azione, Azione.Reclutare(Tu), Fatta: false);
            Assert.That(Salvataggio.Rigioca(p, falsa, out _), Is.False);

            // Il file vero: scritto, letto, e "fine" lo toglie dal menu.
            string cartella = Path.Combine(Path.GetTempPath(), "taito_salvataggio_" + Guid.NewGuid().ToString("N"));
            try
            {
                var partita = new Partita(new ImpostazioniPartita(4, TipoRivale.BandaDelMercato, 26));
                using (Salvataggio s = Salvataggio.Nuovo(cartella, partita, false, "test"))
                {
                    s.Scatto();
                    partita.AvanzaScatto();
                }

                SalvataggioLetto dalFile = Salvataggio.Leggi(Path.Combine(cartella, Salvataggio.NomeFile));
                Assert.IsNull(dalFile.Errore);
                Assert.AreEqual(2, dalFile.Settimana);
                Assert.That(Frasi.VoceRiprendi(dalFile), Does.Contain("settimana 2"));
                using (Salvataggio s = Salvataggio.Nuovo(cartella, partita, false, "test")) s.Fine();
                Assert.That(Salvataggio.Leggi(Path.Combine(cartella, Salvataggio.NomeFile)).Finita, Is.True);
                Assert.AreEqual(Frasi.SalvataggioAssente, Salvataggio.Leggi(Path.Combine(cartella, "manca.jsonl")).Errore);
            }
            finally
            {
                if (Directory.Exists(cartella)) Directory.Delete(cartella, true);
            }
        }

        [Test]
        public void Salvataggio_CartellaDaRigaDiComando_SoloSeData()
        {
            Assert.IsNull(ArgomentiDiAvvio.CartellaSalvataggio(new[] { "Taito.exe" }));
            Assert.IsNull(ArgomentiDiAvvio.CartellaSalvataggio(new[] { "Taito.exe", "-salvataggio" }));
            Assert.IsNull(ArgomentiDiAvvio.CartellaSalvataggio(new[] { "Taito.exe", "-salvataggio", "-partite" }));
            Assert.AreEqual(Path.GetFullPath("prova"), ArgomentiDiAvvio.CartellaSalvataggio(new[] { "Taito.exe", "-salvataggio", "prova" }));
            Assert.IsNull(ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-salvataggio", "prova" }), "le due cartelle restano separate");
        }

        // ------------------------------------------------------------------ obiettivi

        [Test]
        public void Obiettivi_UnoAllaVolta_SiAdattanoESiSaltano()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            var o = new ObiettiviGuidati();
            var contesto = new ContestoObiettivi();
            o.Aggiorna(p, contesto);
            Assert.AreEqual(IdObiettivo.Parlare, o.Attuale.Id);
            Assert.AreEqual(TipoAzione.Parlare, o.Attuale.Indica);
            Assert.That(o.Proposti, Is.InRange(8, 11), "circa 10");
            foreach (IdObiettivo id in ObiettiviGuidati.Ordine)
            {
                Obiettivo testo = Frasi.Obiettivo(id, p);
                Assert.That(testo.Testo, Is.Not.Empty, id.ToString());
                Assert.That(testo.Perche, Is.Not.Empty, id.ToString());
                Assert.That(testo.Dove, Is.Not.Empty, id.ToString());
            }

            // Chi non usa gli uomini: l'assemblea, non il presidio.
            var tipi = new List<IdObiettivo>();
            for (int i = 0; i < 12 && o.Attuale != null; i++)
            {
                tipi.Add(o.Attuale.Id);
                o.Salta();
                o.Aggiorna(p, contesto);
            }

            Assert.That(tipi, Has.Member(IdObiettivo.Assemblea));
            Assert.That(tipi, Has.No.Member(IdObiettivo.Presidiare));
            Assert.That(tipi, Has.No.Member(IdObiettivo.Assumere), "assumere solo con un'attivita'");
            Assert.IsNull(o.Attuale, "tutti saltati");

            // Chi usa gli uomini: il presidio, non l'assemblea. Raggiunto resta raggiunto.
            var banda = new Partita(new ImpostazioniPartita(1, TipoRivale.AttivistaRivale, 52));
            Assert.That(banda.Esegui(Azione.Reclutare(Tu)).Fatta, Is.True);
            var ob = new ObiettiviGuidati();
            var c2 = new ContestoObiettivi();
            ob.Aggiorna(banda, c2);
            for (int i = 0; i < 3; i++)
            {
                int bersaglio = banda.Quartiere.Abitanti.First(a => banda.PuoFare(Azione.Parlare(Tu, a.Id)) == MotivoRifiuto.Nessuno).Id;
                Assert.That(banda.Esegui(Azione.Parlare(Tu, bersaglio)).Fatta, Is.True);
            }

            ob.Aggiorna(banda, c2);
            Assert.That(ob.Raggiunti, Has.Member(IdObiettivo.Parlare));
            Assert.AreEqual(IdObiettivo.VistaInfluenze, ob.Attuale.Id);
            c2.VisteUsate.Add(Vista.Influenze);
            ob.Aggiorna(banda, c2);
            Assert.AreEqual(IdObiettivo.Presidiare, ob.Attuale.Id, "a chi usa gli uomini non chiedono assemblee");
        }

        // ------------------------------------------------------------------ avvisi

        [Test]
        public void Avvisi_PostoVuoto_Cliccabile_SiChiude_AlMassimo5()
        {
            var p = new Partita(new ImpostazioniPartita(2, TipoRivale.AttivistaRivale, 52));
            var avvisi = new Avvisi();
            // T59: all'inizio solo gli avvisi su dove si decide la partita (qui: l'attivista rivale ha meta' del suo isolato).
            Assert.That(avvisi.Calcola(p, p.PrevisioneCrediti(Tu)).Where(a => a.Tipo > TipoAvviso.UominiSenzaDiTe), Is.Empty, "all'inizio niente");

            int isolato = p.Quartiere.Isolati.First(b => p.PuoFare(Azione.ApriBancarella(Tu, b.Id)) == MotivoRifiuto.Nessuno).Id;
            Assert.That(p.Esegui(Azione.ApriBancarella(Tu, isolato)).Fatta, Is.True);
            for (int i = 0; i < 4 && !p.TutteLeAttivita().Any(a => a.Di == Tu && a.Pronta(p.SettimanaInCorso)); i++)
            {
                while (p.EventoInAttesa != null) p.Scegli(p.EventoInAttesa.Scelte[0]);
                p.AvanzaScatto();
            }

            List<Avviso> elenco = avvisi.Calcola(p, p.PrevisioneCrediti(Tu));
            Avviso posto = elenco.FirstOrDefault(a => a.Tipo == TipoAvviso.PostoVuoto);
            Assert.IsNotNull(posto, "la bancarella ha un posto libero");
            Assert.AreEqual(isolato, posto.Isolato, "il clic porta sul posto");
            Assert.That(posto.Testo, Does.Contain($"Isolato {isolato}"));
            Assert.That(elenco.Count, Is.LessThanOrEqualTo(Avvisi.Massimo));
            Assert.That(elenco.Select(a => a.Tipo), Is.Ordered, "i piu' urgenti prima");

            avvisi.Chiudi(posto);
            Assert.That(avvisi.Calcola(p, p.PrevisioneCrediti(Tu)).Any(a => a.Chiave == posto.Chiave), Is.False, "chiuso resta chiuso");
        }

        [Test]
        public void Avvisi_InPartite_MaiPiuDi5_ETestiSenzaNomiDelCodice()
        {
            foreach (TipoRivale rivale in new[] { TipoRivale.BandaDelMercato, TipoRivale.AttivistaRivale })
            {
                var avvisi = new Avvisi();
                var tipi = new HashSet<TipoAvviso>();
                GiocaESalva(9, rivale, p =>
                {
                    foreach (Avviso a in avvisi.Calcola(p, p.PrevisioneCrediti(Tu)))
                    {
                        tipi.Add(a.Tipo);
                        Assert.That(a.Testo, Does.Not.Match("[a-z][A-Z]"), a.Testo);
                    }

                    Assert.That(avvisi.Calcola(p, p.PrevisioneCrediti(Tu)).Count, Is.LessThanOrEqualTo(Avvisi.Massimo));
                    return false;
                });
                TestContext.Progress.WriteLine($"{rivale}: {string.Join(", ", tipi)}");
            }
        }

        // ------------------------------------------------------------------ grafici e storia

        [Test]
        public void Storia_MisureSegniEMomentiConLaCausa()
        {
            var storia = new StoriaDellaPartita();
            GiocaESalva(5, TipoRivale.BandaDelMercato, p =>
            {
                storia.Osserva(p);
                return false;
            });

            Assert.That(storia.Misure.Count, Is.GreaterThan(10));
            Assert.AreEqual(storia.Settimane.Count, storia.Misure.Count);
            Assert.That(storia.Misure.Select(m => m.Settimana), Is.Ordered);
            foreach (MisureDellaSettimana m in storia.Misure)
            {
                Assert.That(m.Sostegno[0], Is.InRange(0, 100));
                Assert.That(m.ConLui[0] + m.ConLui[1], Is.LessThanOrEqualTo(200));
            }

            Assert.That(storia.Segni, Is.Not.Empty, "almeno un evento in una partita intera");
            Assert.That(storia.Segni.Select(s => Frasi.Segno(1, s)), Has.All.Contains("settimana"));
            Assert.That(storia.Passaggi.Any(m => m.Perche.HasValue), Is.True, "i passaggi di mano hanno una causa");
            PassaggioDiMano conCausa = storia.Passaggi.First(m => m.Perche.HasValue);
            Assert.That(Frasi.Momento(conCausa, TipoRivale.BandaDelMercato, 4), Does.Contain("Soprattutto"));
        }

        // ------------------------------------------------------------------ suoni

        [Test]
        public void Suoni_GeneratiDalCodice_BreviMorbidiENelLimite()
        {
            var fonte = new SintesiSuoni();
            foreach (Suono suono in (Suono[])Enum.GetValues(typeof(Suono)))
            {
                float[] c = fonte.Campioni(suono);
                Assert.That(c.Length, Is.InRange(fonte.Frequenza / 20, fonte.Frequenza), $"{suono}: breve");
                Assert.That(c.All(v => !float.IsNaN(v) && v >= -1f && v <= 1f), Is.True, suono.ToString());
                Assert.That(c.Max(Math.Abs), Is.GreaterThan(0.05f), $"{suono}: si sente");
                Assert.That(Math.Abs(c[0]) + Math.Abs(c[c.Length - 1]), Is.LessThan(0.02f), $"{suono}: comincia e finisce piano");
            }

            float[] musica = fonte.Musica();
            Assert.AreEqual(16 * fonte.Frequenza, musica.Length, "16 secondi che si ripetono");
            Assert.That(musica.Max(Math.Abs), Is.InRange(0.02f, 0.3f), "leggera");
            Assert.That(Math.Abs(musica[0]) + Math.Abs(musica[musica.Length - 1]), Is.LessThan(0.01f), "il giro non schiocca");
            CollectionAssert.AreEqual(musica, new SintesiSuoni().Musica(), "sempre uguale");
        }

        [Test]
        public void Udito_IsolatiEventiAvvisiCrediti()
        {
            var udito = new UditoDellaPartita();
            var suoni = new List<Suono>();
            GiocaESalva(5, TipoRivale.BandaDelMercato, p =>
            {
                suoni.AddRange(udito.Osserva(p, 0));
                return false;
            });

            Assert.That(suoni, Has.Member(Suono.IsolatoPreso));
            Assert.That(suoni, Has.Member(Suono.Evento));
            Assert.That(suoni, Has.Member(Suono.Crediti));
            Assert.That(udito.Osserva(new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52)), 3), Is.Empty,
                "una partita nuova non suona niente");
        }

        // ------------------------------------------------------------------ guida

        [Test]
        public void Guida_UnaPaginaPerOgniModoDiGiocare()
        {
            var p = new Partita(new ImpostazioniPartita(1, TipoRivale.BandaDelMercato, 52));
            Assert.AreEqual(10, Frasi.SchedeGuida.Length); // rivale vivo 7: piu' le tre pagine del rivale
            for (int modo = 0; modo < 3; modo++)
            {
                List<(string Titolo, string[] Righe)> pagina = Frasi.GuidaModo(modo, p);
                Assert.That(pagina.Count, Is.GreaterThanOrEqualTo(3), Frasi.SchedeGuida[4 + modo]);
                Assert.That(pagina.SelectMany(s => s.Righe).All(r => r.Length > 20), Is.True);
            }

            Assert.That(string.Join(" ", Frasi.GuidaModo(1, p).SelectMany(s => s.Righe)), Does.Contain(p.Parametri.UominiPerIsolato.ToString()));
            Assert.That(string.Join(" ", Frasi.GuidaModo(2, p).SelectMany(s => s.Righe)), Does.Contain(p.Parametri.PostiSupermercato.ToString()));
            Assert.That(Frasi.GuidaBasi(p.Parametri), Has.Some.Contains("Riprendi"));
        }
    }
}
