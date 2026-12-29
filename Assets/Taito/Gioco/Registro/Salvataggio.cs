using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Taito.Simulazione;

namespace Taito.Gioco
{
    public enum TipoMossa
    {
        Azione,
        Scelta,
        Scatto
    }

    /// <summary>Una mossa salvata: un'azione del giocatore, una scelta per un evento o uno scatto, e se era riuscita.</summary>
    public sealed record Mossa(TipoMossa Tipo, Azione Azione = null, SceltaEvento Scelta = default, bool Fatta = true);

    /// <summary>Un salvataggio letto: le impostazioni, le mosse e se la partita era finita. <see cref="Errore"/> se non si legge.</summary>
    public sealed class SalvataggioLetto
    {
        public string Errore { get; internal set; }
        public ImpostazioniPartita Impostazioni { get; internal set; }
        public bool IncertiNascosti { get; internal set; }
        public string App { get; internal set; }
        public string Rivale { get; internal set; }

        /// <summary>T60: i Parametri con cui riprendere (le regole nuove che il file non ha, spente).</summary>
        public ParametriSimulazione Parametri { get; internal set; }
        public bool Finita { get; internal set; }
        public List<Mossa> Mosse { get; } = new List<Mossa>();

        /// <summary>T66: i gruppi ricordati, come li dice l'ultima riga "gruppi" (vuota nei salvataggi di prima).</summary>
        public List<IReadOnlyList<int>> Gruppi { get; } = new List<IReadOnlyList<int>>();

        /// <summary>La settimana a cui si riprende (le settimane chiuse piu' una).</summary>
        public int Settimana => 1 + Mosse.FindAll(m => m.Tipo == TipoMossa.Scatto).Count;
    }

    /// <summary>
    /// Fermento 6d: il salvataggio automatico. Un file suo (non in <c>Partite/</c>, indipendente dal registro acceso o
    /// spento): le impostazioni e i Parametri, poi una riga per ogni azione, scelta e scatto, scritta subito. Riprendere
    /// rigioca le mosse sullo stesso seme: la simulazione e' deterministica, quindi si arriva alla stessa partita, anche a
    /// meta' settimana e con un evento aperto.
    /// PROVVISORIO (workaround): rigiocare le mosse vale solo a parita' di regole e di codice; se cambiano, il salvataggio
    /// non si riprende (un messaggio, niente errori). La soluzione definitiva e' scrivere lo stato della partita.
    /// </summary>
    public sealed class Salvataggio : IDisposable
    {
        public const int Formato = 1;
        public const string NomeFile = "partita.jsonl";

        private TextWriter _scrittore;

        private Salvataggio(TextWriter scrittore, string percorso)
        {
            _scrittore = scrittore;
            Percorso = percorso;
        }

        public string Percorso { get; }

        /// <summary>False dopo un errore di scrittura: il gioco continua senza salvare.</summary>
        public bool Attivo => _scrittore != null;

        /// <summary>Un salvataggio nuovo al posto del vecchio (uno solo: l'ultima partita). Null se non si puo' scrivere.</summary>
        public static Salvataggio Nuovo(string cartella, Partita p, bool incertiNascosti, string app, Action<string> avviso = null)
        {
            try
            {
                Directory.CreateDirectory(cartella);
                string percorso = Path.Combine(cartella, NomeFile);
                var file = new FileStream(percorso, FileMode.Create, FileAccess.Write, FileShare.Read);
                var s = new Salvataggio(new StreamWriter(file, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" }, percorso);
                s.Inizio(p, incertiNascosti, app);
                return s;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                avviso?.Invoke($"Salvataggio spento: non posso scrivere in {cartella} ({e.Message}).");
                return null;
            }
        }

        /// <summary>Per i test: un salvataggio che scrive dove si vuole.</summary>
        public static Salvataggio Su(TextWriter scrittore, Partita p, bool incertiNascosti, string app)
        {
            var s = new Salvataggio(scrittore, null);
            s.Inizio(p, incertiNascosti, app);
            return s;
        }

        private void Inizio(Partita p, bool incertiNascosti, string app) => Scrivi(new OggettoJson()
            .Campo("tipo", "salvataggio")
            .Campo("formato", Formato)
            .Campo("app", app)
            .Campo("seme", p.Impostazioni.Seme)
            .Campo("rivaleScelto", p.Impostazioni.Rivale.ToString())
            .Campo("rivale", p.Rivale.ToString())
            .Campo("durata", p.Impostazioni.Durata)
            .Campo("tempoRivale", p.Impostazioni.TempoRivale)
            .Campo("quartiere", p.Impostazioni.Quartiere.ToString()) // T62
            .Campo("partenza", p.Impostazioni.Partenza.ToString()) // T63
            .Campo("incertiNascosti", incertiNascosti)
            .Campo("parametri", RegistroPartita.ParametriJson(p.Parametri)));

        public void Azione(Azione a, bool fatta) => Scrivi(new OggettoJson()
            .Campo("tipo", "azione")
            .Campo("chi", a.Chi.ToString())
            .Campo("azione", a.Tipo.ToString())
            .Campo("bersaglio", a.Bersaglio)
            .Campo("da", a.Da)
            .Campo("quanti", a.Quanti)
            .Campo("fatta", fatta));

        public void Scelta(SceltaEvento scelta, bool fatta) =>
            Scrivi(new OggettoJson().Campo("tipo", "scelta").Campo("scelta", scelta.ToString()).Campo("fatta", fatta));

        public void Scatto() => Scrivi(new OggettoJson().Campo("tipo", "scatto"));

        /// <summary>
        /// T66: i gruppi ricordati, scritti a ogni cambio; vale l'ultima riga. Non e' una mossa: riprendere non la rigioca, e
        /// il codice di prima la salta (tipo sconosciuto).
        /// </summary>
        public void Gruppi(IEnumerable<IReadOnlyList<int>> gruppi)
        {
            var lista = new ListaJson();
            foreach (IReadOnlyList<int> g in gruppi)
            {
                var uno = new ListaJson();
                foreach (int id in g) uno.Aggiungi(id);
                lista.Aggiungi(uno);
            }

            Scrivi(new OggettoJson().Campo("tipo", "gruppi").Campo("gruppi", lista));
        }

        /// <summary>La partita e' finita: il menu non la propone piu'.</summary>
        public void Fine() => Scrivi(new OggettoJson().Campo("tipo", "fine"));

        public void Mossa(Mossa m)
        {
            switch (m.Tipo)
            {
                case TipoMossa.Azione: Azione(m.Azione, m.Fatta); break;
                case TipoMossa.Scelta: Scelta(m.Scelta, m.Fatta); break;
                default: Scatto(); break;
            }
        }

        private void Scrivi(OggettoJson riga)
        {
            if (_scrittore == null) return;
            try
            {
                _scrittore.WriteLine(riga.ToString());
            }
            catch (IOException)
            {
                Dispose();
            }
        }

        public void Dispose()
        {
            TextWriter s = _scrittore;
            _scrittore = null;
            try
            {
                s?.Dispose();
            }
            catch (IOException)
            {
            }
        }

        // ---------------------------------------------------------------- lettura e ripresa

        public static SalvataggioLetto Leggi(string percorso)
        {
            if (!File.Exists(percorso)) return new SalvataggioLetto { Errore = Frasi.SalvataggioAssente };
            try
            {
                using var file = new FileStream(percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var lettore = new StreamReader(file);
                var righe = new List<string>();
                string riga;
                while ((riga = lettore.ReadLine()) != null) righe.Add(riga);
                return Leggi(righe);
            }
            catch (IOException e)
            {
                return new SalvataggioLetto { Errore = Frasi.SalvataggioIlleggibile(e.Message) };
            }
        }

        /// <summary>
        /// Legge le righe; un'ultima riga a meta' (il gioco chiuso mentre scriveva) si ignora. Formato o Parametri
        /// diversi da questo codice: <see cref="SalvataggioLetto.Errore"/> con un messaggio chiaro.
        /// </summary>
        public static SalvataggioLetto Leggi(IReadOnlyList<string> righe)
        {
            var letto = new SalvataggioLetto();
            try
            {
                for (int i = 0; i < righe.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(righe[i])) continue;
                    Dictionary<string, object> r;
                    try
                    {
                        r = (Dictionary<string, object>)Json.Leggi(righe[i]);
                    }
                    catch (FormatException) when (i == righe.Count - 1 && letto.Impostazioni != null)
                    {
                        break;
                    }

                    string tipo = (string)r["tipo"];
                    if (letto.Impostazioni == null)
                    {
                        if (tipo != "salvataggio") return Errore(letto, Frasi.SalvataggioIlleggibile("non è un salvataggio"));
                        if (Intero(r["formato"]) != Formato) return Errore(letto, Frasi.SalvataggioAltraVersione((string)r["app"]));
                        letto.App = (string)r["app"];
                        letto.Rivale = (string)r["rivale"];
                        letto.IncertiNascosti = (bool)r["incertiNascosti"];
                        letto.Impostazioni = new ImpostazioniPartita(Intero(r["seme"]), Enum<TipoRivale>(r["rivaleScelto"]),
                            Intero(r["durata"]), Intero(r["tempoRivale"]), QuartiereDelFile(r), PartenzaDelFile(r));
                        letto.Parametri = ParametriDelFile.Per(r["parametri"] as Dictionary<string, object>); // T60
                        (Dictionary<string, object> codice, Dictionary<string, object> file) =
                            ParametriDelFile.DaConfrontare(letto.Parametri, r["parametri"] as Dictionary<string, object>);
                        if (!Json.Uguali(codice, file)) return Errore(letto, Frasi.SalvataggioAltraVersione(letto.App));
                        continue;
                    }

                    switch (tipo)
                    {
                        case "azione":
                            letto.Mosse.Add(new Mossa(TipoMossa.Azione, new Azione(Enum<IdFazione>(r["chi"]), Enum<TipoAzione>(r["azione"]),
                                Intero(r["bersaglio"]), Intero(r["da"]), Intero(r["quanti"])), Fatta: (bool)r["fatta"]));
                            break;
                        case "scelta":
                            letto.Mosse.Add(new Mossa(TipoMossa.Scelta, Scelta: Enum<SceltaEvento>(r["scelta"]), Fatta: (bool)r["fatta"]));
                            break;
                        case "scatto":
                            letto.Mosse.Add(new Mossa(TipoMossa.Scatto));
                            break;
                        case "fine":
                            letto.Finita = true;
                            break;
                        case "gruppi": // T66
                            letto.Gruppi.Clear();
                            foreach (object g in (List<object>)r["gruppi"])
                            {
                                var ids = new List<int>();
                                foreach (object id in (List<object>)g) ids.Add(Intero(id));
                                letto.Gruppi.Add(ids);
                            }

                            break;
                    }
                }
            }
            catch (Exception e) when (e is FormatException || e is InvalidCastException || e is KeyNotFoundException || e is ArgumentException
                                      || e is OverflowException || e is NullReferenceException)
            {
                return Errore(letto, Frasi.SalvataggioAltraVersione(letto.App));
            }

            if (letto.Impostazioni == null) return Errore(letto, Frasi.SalvataggioIlleggibile("il file è vuoto"));
            return letto;
        }

        private static SalvataggioLetto Errore(SalvataggioLetto letto, string errore)
        {
            letto.Errore = errore;
            return letto;
        }

        /// <summary>
        /// La partita di partenza del salvataggio: stesso seme, stesse impostazioni. Null (e l'errore nel letto) se il rivale
        /// non e' quello del file: le regole sono cambiate.
        /// </summary>
        public static Partita Crea(SalvataggioLetto letto)
        {
            var p = new Partita(letto.Impostazioni, letto.Parametri) { IncertiNascosti = letto.IncertiNascosti };
            if (p.Rivale.ToString() == letto.Rivale) return p;
            letto.Errore = Frasi.SalvataggioAltraVersione(letto.App);
            return null;
        }

        /// <summary>
        /// Rigioca una mossa. False se l'esito non e' quello salvato (un'azione riuscita che adesso e' rifiutata o il
        /// contrario): il codice e' cambiato e la partita non sarebbe la stessa.
        /// </summary>
        public static bool Rigioca(Partita p, Mossa m, out EsitoAzione esito)
        {
            esito = null;
            switch (m.Tipo)
            {
                case TipoMossa.Azione:
                    esito = p.Esegui(m.Azione);
                    return esito.Fatta == m.Fatta;
                case TipoMossa.Scelta:
                    if (p.EventoInAttesa == null) return false;
                    esito = p.Scegli(m.Scelta);
                    return esito.Fatta == m.Fatta;
                default:
                    if (p.EventoInAttesa != null || p.Esito != EsitoPartita.InCorso) return false;
                    p.AvanzaScatto();
                    return true;
            }
        }

        private static int Intero(object valore) => Convert.ToInt32((double)valore, CultureInfo.InvariantCulture);

        private static T Enum<T>(object valore) where T : struct => (T)System.Enum.Parse(typeof(T), (string)valore);

        /// <summary>T62: un file senza il campo vale "misto".</summary>
        public static TipoQuartiere QuartiereDelFile(Dictionary<string, object> r) =>
            r.TryGetValue("quartiere", out object q) && q is string s ? Enum<TipoQuartiere>(s) : TipoQuartiere.Misto;

        /// <summary>T63: un file senza il campo vale "attivista".</summary>
        public static TipoPartenza PartenzaDelFile(Dictionary<string, object> r) =>
            r.TryGetValue("partenza", out object q) && q is string s ? Enum<TipoPartenza>(s) : TipoPartenza.Attivista;
    }
}
