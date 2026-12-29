using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Taito.Gioco;
using Taito.Simulazione;

using static Taito.Gioco.Tests.Prova;

namespace Taito.Gioco.Tests
{
    /// <summary>Il registro delle partite (T18): legge soltanto, si rigioca, resiste agli errori di scrittura.</summary>
    public sealed class RegistroTests
    {
        private string _cartella;

        [SetUp]
        public void Prepara()
        {
            // Mai in Partite/: una cartella temporanea per ogni test.
            _cartella = Path.Combine(Path.GetTempPath(), "TaitoRegistroTests_" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Pulisci()
        {
            if (Directory.Exists(_cartella)) Directory.Delete(_cartella, true);
        }

        // ---------------------------------------------------------------- argomento -partite (T24)

        [Test]
        public void ArgomentoPartite_Presente_DaLaCartella()
        {
            string cartella = Path.Combine(Path.GetTempPath(), "TaitoPartite");
            Assert.AreEqual(Path.GetFullPath(cartella),
                ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite", cartella }));
            Assert.AreEqual(Path.GetFullPath(cartella),
                ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-PARTITE", cartella, "-altro" }), "maiuscole");
        }

        [Test]
        public void ArgomentoPartite_Assente_PercorsoDiSempre()
        {
            Assert.IsNull(ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe" }));
            Assert.IsNull(ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite" }), "senza valore");
            Assert.IsNull(ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite", "-screen-width" }), "seguito da un altro argomento");
            Assert.IsNull(ArgomentiDiAvvio.CartellaPartite(null));
        }

        [Test]
        public void RegistroAllInizio_AccesoConPartiteONelloSviluppo()
        {
            string cartella = Path.Combine(Path.GetTempPath(), "TaitoPartite");
            Assert.IsTrue(ArgomentiDiAvvio.RegistroAccesoAllInizio(false, new[] { "Taito.exe", "-partite", cartella }), "build normale da Gioca.bat");
            Assert.IsFalse(ArgomentiDiAvvio.RegistroAccesoAllInizio(false, new[] { "Taito.exe" }), "build normale senza argomento");
            Assert.IsFalse(ArgomentiDiAvvio.RegistroAccesoAllInizio(false, new[] { "Taito.exe", "-partite" }), "argomento senza cartella");
            Assert.IsTrue(ArgomentiDiAvvio.RegistroAccesoAllInizio(true, new[] { "Taito.exe" }), "Editor o build di sviluppo");
        }

        [Test]
        public void ArgomentoPartite_PercorsoConSpazi_ERelativo()
        {
            string conSpazi = Path.Combine(Path.GetTempPath(), "Cartella con spazi", "Le mie partite");
            Assert.AreEqual(Path.GetFullPath(conSpazi),
                ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite", conSpazi }));
            Assert.AreEqual(Path.GetFullPath(conSpazi),
                ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite", "\"" + conSpazi + "\"" }), "virgolette rimaste");

            // Come la passa Gioca.bat: dalla cartella della build, su di uno.
            string base_ = Path.Combine(Path.GetTempPath(), "Progetto con spazi", "Builds");
            string attesa = Path.Combine(Path.GetTempPath(), "Progetto con spazi", "Partite");
            Assert.AreEqual(Path.GetFullPath(attesa),
                ArgomentiDiAvvio.CartellaPartite(new[] { "Taito.exe", "-partite", base_ + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar + "Partite" }));
        }

        // ---------------------------------------------------------------- partite di prova

        /// <summary>Come finisce una partita: che cosa l'ha chiusa.</summary>
        internal enum ChiusaDa { Nessuno, Azione, Scelta, Scatto }

        internal static readonly DateTime Data = new DateTime(2026, 12, 25, 15, 30, 12);

        /// <summary>Fa quello che fa Avvio: ogni mossa passa dalla partita e poi, se c'e', dal registro.</summary>
        /// <summary>I parametri del gioco, con le regole del Quartiere vivo accese: gli stessi che usa il rigioco.</summary>
        internal static ParametriSimulazione DelGioco => new ParametriSimulazione();

        internal sealed class Giocata
        {
            private double _t;

            /// <param name="parametri">Se mancano: le regole di prima, per esteso (i test di prima restano uguali). I test del
            /// registro passano i parametri del gioco, gli stessi del rigioco.</param>
            public Giocata(ImpostazioniPartita impostazioni, RegistroPartita registro, ParametriSimulazione parametri = null)
            {
                P = new Partita(impostazioni, parametri ?? RegoleDiPrima());
                R = registro;
                R?.Inizio(P, Nomi.Assegna(impostazioni.Seme, P.Quartiere.Abitanti.Count), "test", Data, 0, 1);
            }

            public Partita P { get; }
            public RegistroPartita R { get; }
            public ChiusaDa FinitaCon { get; private set; }
            public int Scelte { get; private set; }

            /// <summary>Dopo ogni azione, scelta e scatto (per chi osserva la partita, come la cronaca).</summary>
            public Action<Partita> DopoOgniPasso { get; set; }

            public void Esegui(Azione azione)
            {
                if (P.Esito != EsitoPartita.InCorso) return;
                var prima = new Risorse(P);
                EsitoAzione esito = P.Esegui(azione);
                _t += 0.5;
                R?.Azione(P, azione, esito, prima, _t, 1);
                Segna(ChiusaDa.Azione);
            }

            public void Scegli(SceltaEvento scelta)
            {
                var prima = new Risorse(P);
                Evento evento = P.EventoInAttesa;
                EsitoAzione esito = P.Scegli(scelta);
                Scelte++;
                _t += 2;
                R?.Scelta(P, evento, scelta, esito, prima, _t, 1);
                Segna(ChiusaDa.Scelta);
            }

            public void Scatto()
            {
                P.AvanzaScatto();
                _t += Orologio.SecondiPerScatto;
                R?.Scatto(P, _t, 1);
                Segna(ChiusaDa.Scatto);
            }

            /// <summary>Uscita dal gioco: OnApplicationQuit e poi OnDestroy, tutti e due.</summary>
            public void Esci()
            {
                R?.Chiudi(P, _t, 1);
                R?.Chiudi(P, _t, 1);
                R?.Dispose();
                R?.Dispose();
            }

            private void Segna(ChiusaDa da)
            {
                DopoOgniPasso?.Invoke(P);
                if (P.Esito != EsitoPartita.InCorso && FinitaCon == ChiusaDa.Nessuno) FinitaCon = da;
            }

            /// <summary>Un turno per settimana; gli eventi si scelgono quando si aprono.</summary>
            public Giocata Gioca(Action<Giocata> turno, Func<Evento, SceltaEvento> scelta, int finoAllaSettimana = int.MaxValue)
            {
                int ultima = -1;
                while (P.Esito == EsitoPartita.InCorso && P.SettimanaInCorso <= finoAllaSettimana)
                {
                    if (P.EventoInAttesa != null) Scegli(scelta(P.EventoInAttesa));
                    else if (P.SettimanaInCorso != ultima)
                    {
                        ultima = P.SettimanaInCorso;
                        turno(this);
                    }
                    else Scatto();
                }

                return this;
            }
        }

        internal static SceltaEvento Prima(Evento e) => e.Scelte[0];

        internal static SceltaEvento Ultima(Evento e) => e.Scelte[e.Scelte.Count - 1];

        private static void Fai(Giocata g, VoceAzione voce)
        {
            if (voce.Possibile) g.Esegui(voce.Azione);
        }

        /// <summary>Un'azione rifiutata ogni settimana: anche i rifiuti finiscono nel registro e non cambiano nulla.</summary>
        private static void UnRifiuto(Giocata g)
        {
            VoceAzione rifiutata = ElencoAzioni.PerAbitante(g.P, 0).FirstOrDefault(v => !v.Possibile);
            if (rifiutata != null) g.Esegui(rifiutata.Azione);
        }

        /// <summary>Militanti, un'assemblea, poi parlare a chi non ti segue.</summary>
        internal static void Attivista(Giocata g)
        {
            Partita p = g.P;
            UnRifiuto(g);
            foreach (Abitante a in p.Quartiere.Abitanti)
                Fai(g, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Azione.Tipo == TipoAzione.ChiedereAUnMilitante));
            foreach (Isolato i in p.Quartiere.Isolati)
            {
                VoceAzione assemblea = ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Azione.Tipo == TipoAzione.Assemblea);
                if (!assemblea.Possibile) continue;
                Fai(g, assemblea);
                break;
            }

            foreach (Abitante a in p.Quartiere.Abitanti)
                if (!p.PosizioneDi(a).Segue(IdFazione.Giocatore))
                    Fai(g, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Azione.Tipo == TipoAzione.Parlare));
        }

        /// <summary>Recluta, presidia, chiede il pizzo, intimidisce; senza comprare il silenzio finisce arrestata.</summary>
        internal static void Banda(Giocata g, bool silenzio)
        {
            Partita p = g.P;
            Fazione io = p.Fazione(IdFazione.Giocatore);
            UnRifiuto(g);
            if (silenzio && io.Sospetto >= 60) Fai(g, ElencoAzioni.Libere(p).First(v => v.Azione.Tipo == TipoAzione.ComprareIlSilenzio));
            VoceAzione recluta = ElencoAzioni.Libere(p).First(v => v.Azione.Tipo == TipoAzione.Reclutare);
            if (p.UominiTotali(IdFazione.Giocatore) < 6 && io.Denaro >= recluta.Denaro + 20) Fai(g, recluta);
            int verso = p.Quartiere.Isolati.Where(i => i.TenutoDa != IdFazione.Giocatore).Select(i => i.Id).DefaultIfEmpty(-1).First();
            if (io.UominiNonAssegnati > 0 && verso >= 0) Fai(g, ElencoAzioni.Porta(p, Azione.NonAssegnati, verso, io.UominiNonAssegnati));
            foreach (Isolato i in p.Quartiere.Isolati)
                Fai(g, ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Azione.Tipo == TipoAzione.ChiedereIlPizzo));
            foreach (Abitante a in p.Quartiere.Abitanti)
                if (!p.PosizioneDi(a).StaCon(IdFazione.Giocatore))
                    Fai(g, ElencoAzioni.PerAbitante(p, a.Id).First(v => v.Azione.Tipo == TipoAzione.Intimidire));
        }

        private Giocata GiocaSuFile(int seme, TipoRivale rivale, int durata, Action<Giocata> turno, Func<Evento, SceltaEvento> scelta,
            int finoAllaSettimana = int.MaxValue, ParametriSimulazione parametri = null)
        {
            RegistroPartita registro = RegistroPartita.Apri(_cartella, Data, seme, m => Assert.Fail(m));
            Assert.That(registro, Is.Not.Null);
            return new Giocata(new ImpostazioniPartita(seme, rivale, durata), registro, parametri ?? DelGioco).Gioca(turno, scelta, finoAllaSettimana);
        }

        private static List<Dictionary<string, object>> Righe(string percorso)
        {
            using var file = new FileStream(percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var lettore = new StreamReader(file);
            var righe = new List<Dictionary<string, object>>();
            string riga;
            while ((riga = lettore.ReadLine()) != null) righe.Add((Dictionary<string, object>)Json.Leggi(riga));
            return righe;
        }

        private static List<Dictionary<string, object>> Righe(StringWriter scrittore) =>
            scrittore.ToString().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => (Dictionary<string, object>)Json.Leggi(r)).ToList();

        /// <summary>
        /// Lo stato fino all'ultima persona: la "situazione" del file conta solo isolati, uomini, seguaci e piegati,
        /// e una piccola differenza puo' riassorbirsi. Il test confronta anche questo.
        /// </summary>
        private static string StatoCompleto(Partita p)
        {
            var sb = new System.Text.StringBuilder(RegistroPartita.Stato(p).ToString());
            foreach (Abitante a in p.Quartiere.Abitanti)
                for (int f = 0; f < 2; f++)
                    foreach (Grandezza g in new[] { Grandezza.Sostegno, Grandezza.Paura, Grandezza.Rancore })
                        sb.Append(' ').Append(a.Valore(g, (IdFazione)f).ToString("R", CultureInfo.InvariantCulture));
            sb.Append(" azioni ").Append(p.Azioni.Count).Append(" voci ").Append(p.Voci.Count);
            return sb.ToString();
        }

        private static void ComeLOriginale(RigiocaPartita rigioco, Giocata g, string perche = null)
        {
            Assert.That(rigioco.StessaSituazione, Is.True, perche);
            Assert.That(StatoCompleto(rigioco.Partita), Is.EqualTo(StatoCompleto(g.P)), perche);
        }

        private static string Tipo(Dictionary<string, object> riga) => (string)riga["tipo"];

        private static bool Situazione(Dictionary<string, object> riga, string momento) =>
            Tipo(riga) == "situazione" && (string)riga["momento"] == momento;

        // ---------------------------------------------------------------- acceso e spento

        [TestCase(3, TipoRivale.ACaso)]
        [TestCase(8, TipoRivale.BandaDelMercato)]
        public void AccesoESpento_StessaPartita(int seme, TipoRivale rivale)
        {
            var impostazioni = new ImpostazioniPartita(seme, rivale, 26);
            using var scrittore = new StringWriter();
            Giocata con = new Giocata(impostazioni, new RegistroPartita(scrittore), DelGioco).Gioca(Attivista, Prima);
            Giocata senza = new Giocata(impostazioni, null, DelGioco).Gioca(Attivista, Prima);

            Assert.That(scrittore.ToString().Length, Is.GreaterThan(0));
            Assert.That(RegistroPartita.Stato(con.P).ToString(), Is.EqualTo(RegistroPartita.Stato(senza.P).ToString()));
            Assert.That(con.P.Azioni.Count, Is.EqualTo(senza.P.Azioni.Count));
            Assert.That(con.P.Esito, Is.EqualTo(senza.P.Esito));
        }

        // ---------------------------------------------------------------- rigioco

        [Test]
        public void Rigioco_RivaleACaso_StessoRivaleEStessaSituazione()
        {
            // I semi danno la banda, l'attivista rivale e (rivale vivo 5) l'imprenditore.
            var rivali = new HashSet<TipoRivale>();
            foreach (int seme in new[] { 1, 2, 3, 4, 5 })
            {
                Giocata g = GiocaSuFile(seme, TipoRivale.ACaso, 26, Attivista, Prima);
                g.Esci();
                RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
                Assert.That(rigioco.Partita.Rivale, Is.EqualTo(g.P.Rivale), $"seme {seme}");
                ComeLOriginale(rigioco, g, $"seme {seme}");
                Assert.That(rigioco.UltimoMomento, Is.EqualTo(RegistroPartita.MomentoFine));
                rivali.Add(g.P.Rivale);
            }

            Assert.That(rivali, Has.Count.EqualTo(3), "I semi devono coprire tutti e tre i rivali.");
        }

        [Test]
        public void Rigioco_PartitaFinitaPerUnAzione()
        {
            Giocata g = GiocaSuFile(SemeFinePerAzione, TipoRivale.AttivistaRivale, 26, x => Banda(x, false), Prima);
            Assert.That(g.FinitaCon, Is.EqualTo(ChiusaDa.Azione), "il seme deve dare una partita chiusa da un'azione");
            g.Esci();

            RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
            ComeLOriginale(rigioco, g);
            Assert.That(rigioco.Partita.Esito, Is.EqualTo(g.P.Esito));
            List<Dictionary<string, object>> righe = Righe(g.R.Percorso);
            Assert.That(Tipo(righe[righe.Count - 1]), Is.EqualTo("fine"));
            Assert.That(Situazione(righe[righe.Count - 2], RegistroPartita.MomentoFine), Is.True);
        }

        [Test]
        public void Rigioco_PartitaFinitaPerUnaScelta()
        {
            Giocata g = GiocaSuFile(SemeFinePerScelta, TipoRivale.AttivistaRivale, 26, x => Banda(x, false), Prima);
            Assert.That(g.FinitaCon, Is.EqualTo(ChiusaDa.Scelta), "il seme deve dare una partita chiusa da una scelta");
            g.Esci();

            RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
            ComeLOriginale(rigioco, g);
            Assert.That(rigioco.Partita.Esito, Is.EqualTo(g.P.Esito));
            Assert.That(rigioco.UltimoMomento, Is.EqualTo(RegistroPartita.MomentoFine));
        }

        /// <summary>Trovati giocando (vedi i due test sopra, che controllano che la partita finisca proprio cosi').</summary>
        internal const int SemeFinePerAzione = 4, SemeFinePerScelta = 1;

        // ---------------------------------------------------------------- Quartiere vivo (T35): le regole del gioco

        /// <summary>Un parco con i vicini o a pagamento dove si puo', poi come <see cref="Attivista"/>.</summary>
        internal static void AttivistaConParchi(Giocata g)
        {
            Partita p = g.P;
            foreach (TipoAzione tipo in ElencoAzioni.Parchi)
                foreach (Isolato i in p.Quartiere.Isolati)
                {
                    VoceAzione parco = ElencoAzioni.PerIsolato(p, i.Id).First(v => v.Azione.Tipo == tipo);
                    if (!parco.Possibile) continue;
                    Fai(g, parco);
                    break;
                }

            Attivista(g);
        }

        private static IEnumerable<Dictionary<string, object>> Oggetti(object lista) => ((List<object>)lista).Cast<Dictionary<string, object>>();

        [TestCase(TipoRivale.BandaDelMercato)]
        [TestCase(TipoRivale.AttivistaRivale)]
        public void RegoleDelGioco_PartiteIntere_ConParchi_SiScrivonoSiRileggonoESiRigiocano(TipoRivale rivale)
        {
            int parchi = 0, voci = 0;
            foreach (int seme in new[] { 1, 2, 3 })
            {
                Giocata g = GiocaSuFile(seme, rivale, 52, AttivistaConParchi, Prima);
                g.Esci();
                Assert.That(g.P.Esito, Is.Not.EqualTo(EsitoPartita.InCorso), $"seme {seme}: partita intera");
                Assert.That(g.P.Parametri.VoceDelParco && g.P.Parametri.ParcoDelRivale, Is.True, "le regole del gioco");

                List<Dictionary<string, object>> righe = Righe(g.R.Percorso);
                foreach (Dictionary<string, object> riga in righe.Where(r => Tipo(r) == "situazione"))
                    foreach (Dictionary<string, object> isolato in Oggetti(((Dictionary<string, object>)riga["stato"])["isolati"]))
                    {
                        foreach (string campo in new[] { "ambiente", "ricchezza", "salute", "qualita", "merito", "parco" })
                            Assert.That(isolato.ContainsKey(campo), Is.True, campo);
                        if (isolato["parco"] is Dictionary<string, object> parco)
                        {
                            parchi++;
                            Assert.That((string)parco["stato"], Is.EqualTo("cantiere").Or.EqualTo("pronto"));
                            Assert.That(parco.ContainsKey("prontoDa") && parco.ContainsKey("di"), Is.True);
                        }
                    }

                double nelFile = 0;
                foreach (Dictionary<string, object> riga in righe.Where(r => Tipo(r) == "scatto"))
                    foreach (Dictionary<string, object> voce in Oggetti(riga["voceDelParco"]))
                    {
                        voci++;
                        nelFile += Convert.ToDouble(voce["sostegno"], CultureInfo.InvariantCulture);
                    }

                Assert.That(nelFile, Is.EqualTo(g.P.VociDelParco.Sum(v => v.SostegnoArrivato)).Within(0.01 * (g.P.VociDelParco.Count + 1)),
                    "il sostegno arrivato davvero, sommato per isolato e fazione");

                RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
                ComeLOriginale(rigioco, g, $"seme {seme}");
            }

            Assert.That(parchi, Is.GreaterThan(0), "nelle partite ci sono parchi");
            Assert.That(voci, Is.GreaterThan(0), "e la voce arriva da qualche parte");
        }

        /// <summary>
        /// Parte 4: come un giocatore che usa il menu dei lotti e la scheda. Promette alle richieste, costruisce quello che
        /// chiedono nel primo lotto libero (o una scuola), alza la quota dove il sostegno e' alto e la toglie dove e' basso.
        /// </summary>
        internal static void AttivistaCostruttore(Giocata g)
        {
            Partita p = g.P;
            Richiesta r = p.RichiestaAperta(IdFazione.Giocatore);
            if (r != null) Fai(g, ElencoAzioni.Voce(p, Azione.Prometti(IdFazione.Giocatore, r.Isolato)));
            foreach (Isolato i in p.Quartiere.Isolati.Where(i => i.TenutoDa == IdFazione.Giocatore))
            {
                // Quello che chiedono (la clinica nel lotto dell'ambulatorio), se no una scuola con i vicini.
                bool chiedonoQui = r != null && r.Isolato == i.Id && r.Voce != VoceRichiesta.QuotaPiuBassa;
                int lotto = chiedonoQui && r.Voce == VoceRichiesta.Clinica
                    ? i.Edificio(TipoEdificio.Ambulatorio)?.Lotto ?? -1
                    : p.PrimoLottoLibero(i);
                if (lotto >= 0)
                {
                    VoceLotto voce = MenuDelLotto.Di(p, i.Id, lotto).Tutte.FirstOrDefault(v => v.Voce.Possibile
                        && (chiedonoQui ? v.Voce.Tipo.ToString().Contains(r.Voce.ToString()) : v.Voce.Tipo == TipoAzione.ScuolaConIVicini));
                    if (voce != null) Fai(g, voce.Voce);
                }

                double sostegno = i.Abitanti.Average(a => a.Valore(Grandezza.Sostegno, IdFazione.Giocatore));
                Quota quota = sostegno > 70 ? Quota.Alta : sostegno < 40 ? Quota.Nessuna : Quota.Normale;
                if (quota != i.QuotaScelta) Fai(g, ElencoAzioni.Voce(p, Azione.CambiaQuota(IdFazione.Giocatore, i.Id, quota)));
            }

            Attivista(g);
        }

        [TestCase(TipoRivale.BandaDelMercato)]
        [TestCase(TipoRivale.AttivistaRivale)]
        public void RegoleDelGioco_PartiteIntere_ConEdificiQuotaERichieste_SiRigiocano(TipoRivale rivale)
        {
            int edifici = 0, promesse = 0, quote = 0;
            foreach (int seme in new[] { 1, 2, 3 })
            {
                Giocata g = GiocaSuFile(seme, rivale, 52, AttivistaCostruttore, Prima);
                g.Esci();
                Assert.That(g.P.Esito, Is.Not.EqualTo(EsitoPartita.InCorso), $"seme {seme}: partita intera");
                edifici += g.P.Quartiere.Isolati.Sum(i => i.Edifici.Count(e => e.Di == IdFazione.Giocatore));
                promesse += g.P.Azioni.Count(a => a.Azione.Tipo == TipoAzione.Promettere && a.Motivo == MotivoRifiuto.Nessuno);
                quote += g.P.Azioni.Count(a => a.Azione.Tipo == TipoAzione.CambiareQuota && a.Motivo == MotivoRifiuto.Nessuno);

                List<Dictionary<string, object>> righe = Righe(g.R.Percorso);
                foreach (Dictionary<string, object> riga in righe.Where(r => Tipo(r) == "situazione"))
                    foreach (Dictionary<string, object> isolato in Oggetti(((Dictionary<string, object>)riga["stato"])["isolati"]))
                        foreach (string campo in new[] { "lottoParco", "quota", "quotaScelta", "edifici" })
                            Assert.That(isolato.ContainsKey(campo), Is.True, campo);

                RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
                ComeLOriginale(rigioco, g, $"seme {seme}");
            }

            Assert.That(edifici, Is.GreaterThan(0), "si costruisce");
            Assert.That(quote, Is.GreaterThan(0), "si cambia la quota");
            TestContext.WriteLine($"edifici {edifici}, promesse {promesse}, cambi di quota {quote}");
        }

        [Test]
        public void FileDiPrima_SiLeggeMaNonSiRigioca()
        {
            Giocata g = GiocaSuFile(2, TipoRivale.BandaDelMercato, 26, Attivista, Prima, 6);
            g.Esci();

            // Come un file scritto prima del Quartiere vivo: senza le regole nuove nei parametri e senza i campi nuovi.
            string[] nuove = { "QualitaEMerito", "PizzoImpoverisce", "ParcoPossibile", "ParcoDelRivale", "VoceDelParco" };
            var vecchie = new List<string>();
            foreach (string riga in File.ReadAllLines(g.R.Percorso))
            {
                string vecchia = riga;
                foreach (string nome in nuove) vecchia = vecchia.Replace($"\"{nome}\":\"True\",", "");
                vecchia = System.Text.RegularExpressions.Regex.Replace(vecchia, @",""ambiente"":[^,]*,""ricchezza"":[^,]*,""salute"":[^,]*,""qualita"":[^,]*,""merito"":[^,]*,""parco"":(null|\{[^}]*\})", "");
                vecchia = System.Text.RegularExpressions.Regex.Replace(vecchia, @",""voceDelParco"":\[[^\]]*\]", "");
                vecchie.Add(vecchia);
            }

            Assert.That(vecchie.Any(r => r.Contains("qualita") || r.Contains("voceDelParco") || r.Contains("\"VoceDelParco\"")), Is.False, "il file di prova e' come uno di prima");
            foreach (string riga in vecchie) Assert.DoesNotThrow(() => Json.Leggi(riga), "si legge ancora");

            var errore = Assert.Throws<InvalidDataException>(() => RigiocaPartita.Da(vecchie));
            StringAssert.Contains("regole diverse", errore.Message);
            StringAssert.Contains("VoceDelParco", errore.Message);
        }

        // ---------------------------------------------------------------- righe

        [Test]
        public void OgniRiga_JsonValido_AncheConLaVirgolaDecimale()
        {
            CultureInfo prima = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("it-IT");
                Assert.That(12.5.ToString(), Is.EqualTo("12,5"), "la lingua del test deve usare la virgola");

                using var scrittore = new StringWriter();
                Giocata g = new Giocata(new ImpostazioniPartita(6, TipoRivale.ACaso, 26), new RegistroPartita(scrittore), DelGioco)
                    .Gioca(Attivista, Prima);
                g.Esci();

                string[] righe = scrittore.ToString().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string riga in righe)
                {
                    Assert.DoesNotThrow(() => Json.Leggi(riga), riga);
#if !UNITY_5_3_OR_NEWER
                    // Fuori da Unity, anche con il lettore di .NET.
                    Assert.DoesNotThrow(() => System.Text.Json.JsonDocument.Parse(riga).Dispose(), riga);
#endif
                }

                Assert.That(righe.Any(r => r.Contains("\"sospetto\":") && System.Text.RegularExpressions.Regex.IsMatch(r, "\\d\\.\\d")),
                    "serve almeno un numero con decimali per provare il punto");
            }
            finally
            {
                CultureInfo.CurrentCulture = prima;
            }
        }

        [Test]
        public void Rivale_SenzaDoppioni_AncheDopoUnaScelta_ESituazioneDopoOgniScelta()
        {
            using var scrittore = new StringWriter();
            Giocata g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), new RegistroPartita(scrittore), DelGioco)
                .Gioca(Attivista, Prima);
            g.Esci();
            List<Dictionary<string, object>> righe = Righe(scrittore);

            int delRivale = g.P.Azioni.Count(a => a.Azione.Chi == IdFazione.Rivale);
            Assert.That(righe.Count(r => Tipo(r) == "rivale"), Is.EqualTo(delRivale));
            Assert.That(righe.Count(r => Tipo(r) == "voce"), Is.EqualTo(g.P.Voci.Count));

            // Il rivale agisce anche dopo una scelta: quelle azioni stanno tra la scelta e lo scatto dopo.
            bool dopoUnaScelta = false;
            for (int i = 0; i < righe.Count; i++)
            {
                if (Tipo(righe[i]) != "scelta") continue;
                for (int j = i + 1; j < righe.Count && Tipo(righe[j]) != "scatto"; j++)
                    if (Tipo(righe[j]) == "rivale") dopoUnaScelta = true;
            }

            Assert.That(g.Scelte, Is.GreaterThan(0));
            Assert.That(dopoUnaScelta, Is.True, "la partita deve avere un'azione del rivale dopo una scelta");
            Assert.That(righe.Count(r => Situazione(r, RegistroPartita.MomentoScelta)), Is.EqualTo(righe.Count(r => Tipo(r) == "scelta")));
            Assert.That(righe.Count(r => Tipo(r) == "evento"), Is.EqualTo(g.Scelte));
        }

        /// <summary>Rivale vivo 7: proposte e risposte, fatti (informatori, tregue, tradimenti) e il perche' delle sue mosse.</summary>
        [Test]
        public void RivaleVivo_ProposteFattiEPerche_NelRegistro()
        {
            using var scrittore = new StringWriter();
            bool proposta = false;
            Giocata g = new Giocata(new ImpostazioniPartita(2, TipoRivale.BandaDelMercato, 52), new RegistroPartita(scrittore), DelGioco)
                .Gioca(x =>
                {
                    var tregua = Azione.Tratta(IdFazione.Giocatore, TipoProposta.Tregua);
                    if (!proposta && x.P.SettimanaInCorso >= 3 && x.P.PuoFare(tregua) == MotivoRifiuto.Nessuno)
                    {
                        x.Esegui(tregua); // prima delle altre mosse, finche' c'e' tempo
                        proposta = true;
                    }

                    Attivista(x);
                }, Prima);
            g.Esci();
            List<Dictionary<string, object>> righe = Righe(scrittore);

            Assert.That(proposta, Is.True);
            Assert.That(righe.Count(r => Tipo(r) == "trattativa"), Is.EqualTo(g.P.Trattative.Count));
            Assert.That(g.P.Trattative.Count, Is.GreaterThan(0));
            Assert.That(righe.Count(r => Tipo(r) == "fatto"), Is.EqualTo(g.P.FattiSituazioni.Count));
            Assert.That(righe.Where(r => Tipo(r) == "rivale").Count(r => r.ContainsKey("perche")),
                Is.EqualTo(g.P.Azioni.Count(a => a.Azione.Chi == IdFazione.Rivale && a.Perche.HasValue)));
            Assert.That(righe.Any(r => Tipo(r) == "rivale" && r.ContainsKey("perche")), Is.True);
            Assert.That(righe.First(r => Tipo(r) == "inizio").ContainsKey("temperamento"), Is.True);
        }

        // ---------------------------------------------------------------- interruzioni ed errori

        [Test]
        public void PartitaInterrotta_FileLeggibile_EInterrottaUnaVolta()
        {
            Giocata g = GiocaSuFile(5, TipoRivale.ACaso, 52, Attivista, Prima, finoAllaSettimana: 10);

            // Ancora aperto, come quando si esce da Play a meta': ogni riga e' gia' su disco.
            RigiocaPartita aMeta = RigiocaPartita.DaFile(g.R.Percorso);
            ComeLOriginale(aMeta, g);

            g.Esci();
            List<Dictionary<string, object>> righe = Righe(g.R.Percorso);
            Assert.That(righe.Count(r => Tipo(r) == "interrotta"), Is.EqualTo(1));
            Assert.That(righe.Count(r => Tipo(r) == "fine"), Is.EqualTo(0));
            Assert.That(righe.Count(r => Situazione(r, RegistroPartita.MomentoFine)), Is.EqualTo(1));
            Assert.That(Tipo(righe[righe.Count - 1]), Is.EqualTo("interrotta"));
            Assert.That(RigiocaPartita.DaFile(g.R.Percorso).StessaSituazione, Is.True);
        }

        [Test]
        public void PartitaFinita_FineUnaVolta_AncheConQuitEDestroy()
        {
            Giocata g = GiocaSuFile(SemeFinePerAzione, TipoRivale.AttivistaRivale, 26, x => Banda(x, false), Prima);
            Assert.That(g.P.Esito, Is.Not.EqualTo(EsitoPartita.InCorso));
            Assert.That(g.R.Chiuso, Is.True, "si chiude da solo quando la partita finisce");
            g.Esci();

            List<Dictionary<string, object>> righe = Righe(g.R.Percorso);
            Assert.That(righe.Count(r => Tipo(r) == "fine"), Is.EqualTo(1));
            Assert.That(righe.Count(r => Tipo(r) == "interrotta"), Is.EqualTo(0));
            Assert.That(righe.Count(r => Situazione(r, RegistroPartita.MomentoFine)), Is.EqualTo(1));
        }

        [Test]
        public void CartellaNonScrivibile_UnAvviso_IlGiocoContinua()
        {
            Directory.CreateDirectory(_cartella);
            string unFile = Path.Combine(_cartella, "non-una-cartella");
            File.WriteAllText(unFile, "x");

            var avvisi = new List<string>();
            RegistroPartita registro = RegistroPartita.Apri(unFile, Data, 1, avvisi.Add);
            Assert.That(registro, Is.Null);
            Assert.That(avvisi, Has.Count.EqualTo(1));

            Giocata g = new Giocata(new ImpostazioniPartita(1, TipoRivale.ACaso, 26), registro, DelGioco).Gioca(Attivista, Prima);
            Assert.That(g.P.Esito, Is.Not.EqualTo(EsitoPartita.InCorso));
        }

        [Test]
        public void ScritturaCheSiRompe_UnAvviso_RegistroSpento_PartitaIdentica()
        {
            var avvisi = new List<string>();
            var registro = new RegistroPartita(new ScrittoreCheSiRompe(5), avvisi.Add);
            var impostazioni = new ImpostazioniPartita(7, TipoRivale.ACaso, 26);
            Giocata con = new Giocata(impostazioni, registro, DelGioco).Gioca(Attivista, Prima);
            con.Esci();
            Giocata senza = new Giocata(impostazioni, null, DelGioco).Gioca(Attivista, Prima);

            Assert.That(registro.Attivo, Is.False);
            Assert.That(avvisi, Has.Count.EqualTo(1));
            Assert.That(RegistroPartita.Stato(con.P).ToString(), Is.EqualTo(RegistroPartita.Stato(senza.P).ToString()));
        }

        [Test]
        public void StessoNome_NonSovrascrive()
        {
            RegistroPartita primo = RegistroPartita.Apri(_cartella, Data, 9, m => Assert.Fail(m));
            primo.Dispose();
            string contenuto = File.ReadAllText(primo.Percorso);
            RegistroPartita secondo = RegistroPartita.Apri(_cartella, Data, 9, m => Assert.Fail(m));
            secondo.Dispose();

            Assert.That(Path.GetFileName(primo.Percorso), Is.EqualTo("2026-12-25_15-30-12_seme9.jsonl"));
            Assert.That(Path.GetFileName(secondo.Percorso), Is.EqualTo("2026-12-25_15-30-12_seme9_2.jsonl"));
            Assert.That(File.ReadAllText(primo.Percorso), Is.EqualTo(contenuto));
        }

        [Test]
        public void Rigioco_SenzaUnaRiga_NonEComeLOriginale()
        {
            Giocata g = GiocaSuFile(4, TipoRivale.BandaDelMercato, 26, Attivista, Prima);
            g.Esci();
            List<string> righe = File.ReadAllLines(g.R.Percorso).ToList();
            int azione = righe.FindIndex(r => r.Contains("\"tipo\":\"azione\"") && r.Contains("\"motivo\":\"Nessuno\""));
            righe.RemoveAt(azione);

            RigiocaPartita rigioco = RigiocaPartita.Da(righe);
            Assert.That(StatoCompleto(rigioco.Partita), Is.Not.EqualTo(StatoCompleto(g.P)), "il confronto deve accorgersi di un'azione mancante");
        }

        [Test]
        public void Rigioco_ConLeRegoleDeiCrediti_CongedoEContributi_Uguale()
        {
            // T31: una partita registrata con le regole nuove si rigioca esatta, anche con congedi e contributi.
            int congedi = 0, settimaneConContributi = 0;
            Giocata g = GiocaSuFile(4, TipoRivale.BandaDelMercato, 26, x =>
            {
                Banda(x, true);
                // Ogni 3 settimane ritira un uomo dall'isolato che ne ha di piu' e lo congeda.
                Isolato conUomini = x.P.Quartiere.Isolati.OrderByDescending(i => i.Uomini(IdFazione.Giocatore)).First();
                if (x.P.SettimanaInCorso % 3 == 0 && conUomini.Uomini(IdFazione.Giocatore) > 0)
                {
                    x.Esegui(Azione.Presidiare(IdFazione.Giocatore, conUomini.Id, Azione.NonAssegnati, 1));
                    int prima = x.P.UominiTotali(IdFazione.Giocatore);
                    x.Esegui(Azione.Congedare(IdFazione.Giocatore));
                    if (x.P.UominiTotali(IdFazione.Giocatore) == prima - 1) congedi++;
                }

                Attivista(x);

                if (x.P.PrevisioneCrediti(IdFazione.Giocatore).Contributi > 0) settimaneConContributi++;
            }, Prima);
            g.Esci();
            TestContext.Progress.WriteLine($"congedi {congedi}, settimane con contributi {settimaneConContributi}, esito {g.P.Esito}");
            Assert.That(congedi, Is.GreaterThan(0), "la partita deve avere almeno un congedo");
            Assert.That(settimaneConContributi, Is.GreaterThan(0), "la partita deve avere almeno una settimana con i contributi");

            RigiocaPartita rigioco = RigiocaPartita.DaFile(g.R.Percorso);
            ComeLOriginale(rigioco, g);
            Assert.That(rigioco.StessaSituazione, Is.True);
        }

        [Test]
        public void Rigioco_ConRegoleDiverse_SiFermaEDiceQualiParametri()
        {
            Giocata g = GiocaSuFile(4, TipoRivale.BandaDelMercato, 26, Attivista, Prima);
            g.Esci();
            List<string> righe = File.ReadAllLines(g.R.Percorso).ToList();
            // Come un file registrato prima delle regole dei crediti: senza CreditiContributo, con un altro stipendio.
            int i = righe.FindIndex(r => r.Contains("\"tipo\":\"inizio\""));
            righe[i] = System.Text.RegularExpressions.Regex.Replace(righe[i], "\"CreditiContributo\":[0-9.]+,?", "");
            righe[i] = righe[i].Replace("\"StipendioUomo\":5", "\"StipendioUomo\":6");

            var errore = Assert.Throws<InvalidDataException>(() => RigiocaPartita.Da(righe));
            StringAssert.Contains("regole diverse", errore.Message);
            StringAssert.Contains("Nuovi in questo codice: CreditiContributo", errore.Message);
            StringAssert.DoesNotContain("StipendioUomo", errore.Message, "T69: un numero diverso si rigioca con quello del file");
        }

        [Test]
        public void Rigioco_ConNumeriDiversi_UsaQuelliDelFile_EFiniscеUguale()
        {
            // T69: un file scritto con altri numeri (un'altra build) si rigioca con i suoi; qui lo si scrive con StipendioUomo 6.
            var par = new ParametriSimulazione { StipendioUomo = 6 };
            Assert.That(new ParametriSimulazione().StipendioUomo, Is.Not.EqualTo(6));
            Giocata g = GiocaSuFile(4, TipoRivale.BandaDelMercato, 26, Attivista, Prima, parametri: par);
            g.Esci();
            List<string> righe = File.ReadAllLines(g.R.Percorso).ToList();
            RigiocaPartita r = RigiocaPartita.Da(righe);
            Assert.That(r.Partita.Parametri.StipendioUomo, Is.EqualTo(6));
            Assert.That(r.StessaSituazione, Is.True);
            Assert.That(r.Partita.Esito, Is.EqualTo(g.P.Esito));
        }

        [Test]
        public void Json_Rigoroso()
        {
            Assert.That(Json.Uguali(Json.Leggi("{\"a\":[1,2.5,\"x\\\"y\",true,null]}"),
                Json.Leggi("{ \"a\" : [ 1.0 , 2.5 , \"x\\\"y\" , true , null ] }")), Is.True);
            Assert.Throws<FormatException>(() => Json.Leggi("{\"q\":11,25}"));
            Assert.Throws<FormatException>(() => Json.Leggi("{\"q\":1,}"));
            Assert.Throws<FormatException>(() => Json.Leggi("{\"q\":1} x"));
            Assert.That(Json.Numero(0.1 + 0.2), Does.Not.Contain(","));
        }

        /// <summary>Uno scrittore che dopo qualche riga fallisce, come un disco pieno.</summary>
        private sealed class ScrittoreCheSiRompe : StringWriter
        {
            private int _righe;

            public ScrittoreCheSiRompe(int righe) => _righe = righe;

            public override void WriteLine(string value)
            {
                if (_righe-- <= 0) throw new IOException("disco pieno");
                base.WriteLine(value);
            }
        }
    }
}
