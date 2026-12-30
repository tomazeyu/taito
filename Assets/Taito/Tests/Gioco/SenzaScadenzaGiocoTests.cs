using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Taito.Simulazione;

namespace Taito.Gioco.Tests
{
    /// <summary>T71, il quartiere senza scadenza nel gioco: che cosa si legge, i conti, gli avvisi, i grafici, salvare e riprendere.</summary>
    public sealed class SenzaScadenzaGiocoTests
    {
        private const IdFazione Tu = IdFazione.Giocatore, Lui = IdFazione.Rivale;

        private static Partita Nuova(int durata = ImpostazioniPartita.SenzaFine, TipoRivale rivale = TipoRivale.BandaDelMercato) =>
            new Partita(new ImpostazioniPartita(3, rivale, durata), new ParametriSimulazione());

        /// <summary>Qui i valori "internal" della simulazione non si vedono: per una situazione precisa si passa di qua.</summary>
        private static void Metti(object o, string proprieta, object valore) =>
            o.GetType().GetProperty(proprieta, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(o, valore);

        private static Partita Con(int miei, int suoi, int durata = ImpostazioniPartita.SenzaFine)
        {
            Partita p = Nuova(durata);
            foreach (Isolato b in p.Quartiere.Isolati) Metti(b, "TenutoDa", b.Id < miei ? Tu : b.Id >= 9 - suoi ? Lui : (IdFazione?)null);
            return p;
        }

        [Test]
        public void Menu_LaSceltaInPiu_ConLaSuaRegola_E52RestaQuellaDiPrima()
        {
            var par = new ParametriSimulazione();
            Assert.That(ImpostazioniPartita.SenzaFine, Is.EqualTo(0));
            Assert.That(Frasi.VoceDurata(0), Is.EqualTo("Senza scadenza"));
            Assert.That(Frasi.VoceDurata(52), Is.EqualTo("52"));
            Assert.That(Frasi.RegolaDurata(0, par), Does.Contain("tutti e 9").And.Contain("4 settimane di fila"));
            Assert.That(Frasi.RegolaDurata(52, par), Does.Contain("5 isolati").And.Contain("alla settimana 52"));
        }

        [Test]
        public void InAlto_EAllaFine_LaSettimanaSenzaIlTotale()
        {
            Partita p = Nuova();
            Metti(p, "Settimana", 34);
            Assert.That(Frasi.SettimanaInAlto(p), Is.EqualTo(p.SettimanaInCorso.ToString()));
            Assert.That(Frasi.SettimanaFinale(p), Is.EqualTo($"Settimana {p.SettimanaInCorso}"));
            Partita con = Nuova(52);
            Assert.That(Frasi.SettimanaInAlto(con), Is.EqualTo($"{con.SettimanaInCorso} / 52"));
        }

        [Test]
        public void Pannello_ObiettivoETraguardi()
        {
            Partita p = Con(4, 2);
            Assert.That(Frasi.ObiettivoDelQuartiere(p), Does.Contain("tutti e 9"));
            Assert.That(Frasi.RigaTraguardo(p), Does.StartWith("Traguardo a 3 isolati: +60 crediti"));
            Assert.That(Frasi.ObiettivoDelQuartiere(Nuova(52)), Is.EqualTo("Obiettivo: 5 isolati su 9 per 4 settimane di fila."));
            Assert.That(Frasi.RigaTraguardo(Nuova(52)), Is.Empty);
            Partita finale = Con(7, 0);
            Metti(finale.Fazione(Lui), "InScena", false);
            Assert.That(Frasi.RigaTraguardo(finale), Does.Contain("si uniscono a te"));
        }

        [Test]
        public void Conto_ConNove_ConSetteControNessuno_NonConCinque()
        {
            Assert.That(ContoDellaVittoria.Di(Con(5, 3)), Is.Null);
            Assert.That(ContoDellaVittoria.Di(Con(5, 3, 52)), Is.Not.Null, "con una durata bastano 5");
            Conto tuo = ContoDellaVittoria.Di(Con(9, 0));
            Assert.That(tuo.Fazione, Is.EqualTo(Tu));
            Assert.That(tuo.Riga, Is.EqualTo("Tienili tutti fino ad allora."));

            Partita dominio = Con(0, 7);
            Assert.That(ContoDellaVittoria.Di(dominio), Is.Null, "il conto parte allo scatto");
            Metti(dominio, "SettimaneRivaleDomina", 3);
            Conto suo = ContoDellaVittoria.Di(dominio);
            Assert.That((suo.Fazione, suo.DiFila, suo.Servono, suo.Mancano), Is.EqualTo((Lui, 3, 8, 5)));
            Assert.That(suo.Titolo, Does.Contain("tu nessuno"));
        }

        [Test]
        public void Avvisi_ARivaleQuasiPadrone_ARiorganizzazione_ERivaleAlleStrette()
        {
            List<Avviso> Di(Partita p) => new Avvisi().Calcola(p, null);
            Assert.That(Di(Con(3, 4)).Any(a => a.Tipo == TipoAvviso.RivaleAUnIsolato), Is.False);
            Assert.That(Di(Con(3, 4, 52)).Any(a => a.Tipo == TipoAvviso.RivaleAUnIsolato), Is.True);
            Assert.That(Di(Con(1, 8)).Any(a => a.Tipo == TipoAvviso.RivaleAUnIsolato), Is.True);
            Assert.That(Di(Con(0, 6)).Any(a => a.Tipo == TipoAvviso.RivaleAUnIsolato), Is.True);

            Partita vicina = Con(4, 2);
            Metti(vicina, "Settimana", 11);
            if (vicina.SettimanaInCorso < 12) Metti(vicina, "Settimana", 12);
            Assert.That(vicina.RiorganizzazioneVicina, Is.True, $"settimana {vicina.SettimanaInCorso}, crediti {vicina.CreditiDellaRiorganizzazione}");
            Avviso avviso = Di(vicina).Single(a => a.Tipo == TipoAvviso.RivaleSiRiorganizza);
            Assert.That(avviso.Testo, Does.Contain("+30 crediti").And.Contain("settimana prossima"));
            Assert.That(avviso.Isolato, Is.GreaterThanOrEqualTo(0), "il clic porta sulla mappa, non al bilancio");

            Partita strette = Con(6, 1);
            Metti(strette, "SettimaneRivaleAlleStrette", 2);
            Assert.That(Di(strette).Count == Avvisi.Massimo || Di(strette).Any(a => a.Tipo == TipoAvviso.RivaleStaPerLasciare), Is.True, "c'e', o ha lasciato il posto a 5 piu' urgenti");
            Assert.That(Frasi.RigaRivaleAlleStrette(strette), Does.Contain("ha solo 1 isolato").And.Contain("tra 2 settimane"));
        }

        [Test]
        public void Cronaca_EOgniCausa_HannoLaLoroFrase()
        {
            Partita p = Nuova();
            Type tipo = typeof(FattoSituazione);
            foreach (TipoFattoSituazione t in new[] { TipoFattoSituazione.Traguardo, TipoFattoSituazione.RivaleLasciaIlQuartiere, TipoFattoSituazione.IsolatoSiUnisce, TipoFattoSituazione.RivaleSiRiorganizza })
                foreach (int quanti in new[] { 3, 5, 7 })
                {
                    // Il costruttore del fatto: si riempie cio' che serve, il resto resta com'e'.
                    var f = (FattoSituazione)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(tipo);
                    foreach ((string nome, object valore) in new (string, object)[] { ("Tipo", t), ("Quanti", quanti), ("Isolato", 4) })
                        tipo.GetField($"<{nome}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(f, valore);
                    Assert.That(Frasi.FattoSituazione(f, p, null), Is.Not.Empty, $"{t} {quanti}");
                }

            Assert.That(Frasi.Causa(Causa.SiUnisce), Is.Not.EqualTo(Frasi.Causa(Causa.Traguardo)));
        }

        [Test]
        public void Finale_IlQuartiereETuo()
        {
            Partita p = Con(9, 0);
            Metti(p, "Esito", EsitoPartita.QuartiereConquistato);
            Assert.That(Frasi.Vinta(p.Esito), Is.True);
            Assert.That(Frasi.Esito(p), Does.StartWith("Tutti e nove gli isolati"));
            Assert.That(Frasi.ComeEFinita(p), Is.EqualTo("Hai tenuto tutti e 9 gli isolati per 4 settimane di fila."));
            Assert.That(StoriaDellaPartita.Vincitore(p), Is.EqualTo(Tu));
            Partita persa = Con(0, 7);
            Metti(persa, "Esito", EsitoPartita.BattutoDalRivale);
            Assert.That(Frasi.ComeEFinita(persa), Does.Contain("almeno 7 isolati per 8 settimane"));
        }

        /// <summary>Nessuna frase della guida, dei rifiuti o degli obiettivi parla ancora di cinque isolati, meta' partita o ultime settimane.</summary>
        [Test]
        public void Guida_ObiettiviERifiuti_NonParlanoDellaDurata()
        {
            Partita p = Nuova();
            var frasi = new List<string>(Frasi.GuidaBasi(p.Parametri, true));
            for (int modo = 0; modo < 3; modo++) frasi.AddRange(Frasi.GuidaModo(modo, p).SelectMany(x => x.Righe));
            for (int pagina = 0; pagina < 3; pagina++) frasi.AddRange(Frasi.PagineDelRivale(pagina, p).SelectMany(x => x.Righe));
            foreach (TipoAzione t in Enum.GetValues(typeof(TipoAzione))) frasi.Add(Frasi.Effetto(t, p));
            foreach (MotivoRifiuto m in Enum.GetValues(typeof(MotivoRifiuto)))
                if (m != MotivoRifiuto.FinePartitaVicina) // senza scadenza non esce mai
                {
                    frasi.Add(Frasi.RifiutoAzione(TipoAzione.Trattare, m, p));
                    frasi.Add(Frasi.MotivoBreve(TipoAzione.Trattare, m, p));
                }

            foreach (IdObiettivo id in Enum.GetValues(typeof(IdObiettivo)))
            {
                Obiettivo o = Frasi.Obiettivo(id, p);
                frasi.Add($"{o.Testo} {o.Perche} {o.Dove}");
            }

            frasi.Add(Frasi.TemperamentoIgnoto(p));
            foreach (TipoPrestito t in Enum.GetValues(typeof(TipoPrestito))) frasi.Add(Frasi.EffettoPrestito(t, p));
            foreach (string f in frasi)
                foreach (string vietata in new[] { "metà partita", "metà della partita", "ultime 3 sett", "ultime 8 sett", "nelle ultime tre", "alla fine con almeno", "5 isolati per", "metà strada" })
                    Assert.That(f ?? "", Does.Not.Contain(vietata));
            Assert.That(frasi, Has.Some.StartsWith("Senza scadenza: vinci con tutti e 9"));
            Assert.That(frasi, Has.Some.Contains("poi ogni 40"));

            // Con una durata la guida e' quella di prima.
            Assert.That(Frasi.GuidaBasi(p.Parametri), Has.Some.StartsWith("Vinci con 5 isolati per 4 settimane di fila, oppure alla fine"));
        }

        [Test]
        public void Obiettivi_IDueInPiu_SoloSenzaScadenza()
        {
            foreach (int durata in new[] { 0, 52 })
            {
                var o = new ObiettiviGuidati();
                Partita p = Nuova(durata);
                o.Aggiorna(p, new ContestoObiettivi());
                var visti = new List<IdObiettivo>();
                while (o.Attuale != null)
                {
                    visti.Add(o.Attuale.Id);
                    o.Salta();
                    o.Aggiorna(p, new ContestoObiettivi());
                }

                Assert.That(visti.Contains(IdObiettivo.TuttoIlQuartiere), Is.EqualTo(durata == 0));
                Assert.That(visti.Contains(IdObiettivo.SetteIsolati), Is.EqualTo(durata == 0));
            }
        }

        // ------------------------------------------------------------------ una partita lunga: grafici, salvare, riprendere

        private static (Partita P, List<string> Salvate, List<string> Registro, StoriaDellaPartita Storia) Lunga(int seme, int settimane)
        {
            var testo = new StringWriter { NewLine = "\n" };
            var diario = new StringWriter { NewLine = "\n" };
            var p = new Partita(new ImpostazioniPartita(seme, TipoRivale.AttivistaRivale, ImpostazioniPartita.SenzaFine));
            Salvataggio s = Salvataggio.Su(testo, p, false, "test");
            var storia = new StoriaDellaPartita();
            storia.Osserva(p);
            int ultima = -1;
            while (p.Esito == EsitoPartita.InCorso && p.SettimanaInCorso < settimane)
            {
                if (p.EventoInAttesa is Evento e)
                {
                    SceltaEvento scelta = e.Scelte[e.Scelte.Count - 1];
                    s.Scelta(scelta, p.Scegli(scelta).Fatta);
                }
                else if (p.SettimanaInCorso != ultima)
                {
                    ultima = p.SettimanaInCorso;
                    foreach (Abitante a in p.Quartiere.Abitanti.Where(a => !p.PosizioneDi(a).Segue(Tu)).OrderByDescending(a => a.Sostegno(Tu)).ThenBy(a => a.Id).Take(12).ToList())
                    {
                        var azione = Azione.Parlare(Tu, a.Id);
                        s.Azione(azione, p.Esegui(azione).Fatta);
                    }
                }
                else
                {
                    p.AvanzaScatto();
                    s.Scatto();
                }

                storia.Osserva(p);
            }

            return (p, testo.ToString().Split('\n').Where(r => r.Length > 0).ToList(), null, storia);
        }

        private static string Stato(Partita p) =>
            RegistroPartita.Stato(p) + $"|{p.SettimanaInCorso}|{p.Esito}|{p.Azioni.Count}|" + string.Join(",", p.Fazioni.Select(f => $"{f.Tempo},{f.Denaro},{f.Sospetto}"))
            + string.Join(",", p.Quartiere.Abitanti.Select(a => $"{a.Sostegno(Tu):F9},{a.Sostegno(Lui):F9}"));

        [Test]
        public void Riaprire_UnaPartitaDi150Settimane_InMenoDi3Secondi_StessaPartita()
        {
            (Partita p, List<string> righe, _, StoriaDellaPartita storia) = Enumerable.Range(1, 30).Select(seme => Lunga(seme, 150)).First(x => x.P.SettimanaInCorso >= 150);
            Assert.That(righe[0], Does.Contain("\"durata\":0"));
            Partita ripresa = null;
            var orologio = Stopwatch.StartNew();
            SalvataggioLetto letto = Salvataggio.Leggi(righe);
            Assert.That(letto.Errore, Is.Null);
            ripresa = Salvataggio.Crea(letto);
            foreach (Mossa m in letto.Mosse) Assert.That(Salvataggio.Rigioca(ripresa, m, out _), Is.True, m.ToString());
            orologio.Stop();
            TestContext.Out.WriteLine($"150 settimane, {letto.Mosse.Count} mosse: {orologio.ElapsedMilliseconds} ms");
            Assert.That(ripresa.Impostazioni.SenzaScadenza, Is.True);
            Assert.That(Stato(ripresa), Is.EqualTo(Stato(p)));
            Assert.That(orologio.Elapsed.TotalSeconds, Is.LessThan(3));

            // Sul grafico pochi segni: i voti (26, 66, 106, 146) e i traguardi, non le decine di eventi.
            Assert.That(storia.Segni.Count(x => x.Nome == Frasi.TitoloElezioniSulGrafico), Is.EqualTo(4));
            Assert.That(storia.Segni.Count, Is.LessThan(10));
        }

        [Test]
        public void Registro_UnaPartitaSenzaScadenza_SiRigiocaUguale()
        {
            var scrittore = new StringWriter { NewLine = "\n" };
            RegistroTests.Giocata g = new RegistroTests.Giocata(new ImpostazioniPartita(6, TipoRivale.BandaDelMercato, ImpostazioniPartita.SenzaFine),
                new RegistroPartita(scrittore), new ParametriSimulazione()).Gioca(RegistroTests.Attivista, RegistroTests.Prima, 60);
            List<string> righe = scrittore.ToString().Split('\n').Where(r => r.Length > 0).ToList();
            Partita rigiocata = RigiocaPartita.Da(righe).Partita;
            Assert.That(rigiocata.Impostazioni.SenzaScadenza, Is.True);
            Assert.That(Stato(rigiocata), Is.EqualTo(Stato(g.P)));
        }
    }
}