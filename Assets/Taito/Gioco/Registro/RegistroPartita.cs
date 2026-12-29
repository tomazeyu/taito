using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Il registro di una partita su file (T18): una riga JSON per fatto, nell'ordine in cui succede.
    /// Legge soltanto: con registro acceso o spento la partita e' identica. Formato in docs/REGISTRO_PARTITE.md.
    /// Se la scrittura fallisce avvisa una volta e si spegne; il gioco continua.
    /// </summary>
    public sealed class RegistroPartita : IDisposable
    {
        public const int Formato = 1;
        public const string Estensione = ".jsonl";

        /// <summary>Il campo "momento" delle righe "situazione".</summary>
        public const string MomentoInizio = "inizio", MomentoScatto = "scatto", MomentoScelta = "scelta", MomentoFine = "fine";

        private static readonly PropertyInfo[] ProprietaParametri = typeof(ParametriSimulazione)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .OrderBy(p => p.MetadataToken)
            .ToArray();

        private TextWriter _scrittore;
        private readonly Action<string> _avviso;
        private int _azioniLette, _vociLette, _pianiLetti, _trattativeLette, _fattiLetti;
        private Evento _ultimoEvento;

        public RegistroPartita(TextWriter scrittore, Action<string> avviso = null, string percorso = null)
        {
            _scrittore = scrittore ?? throw new ArgumentNullException(nameof(scrittore));
            _avviso = avviso;
            Percorso = percorso;
        }

        /// <summary>Il file, se il registro scrive su un file.</summary>
        public string Percorso { get; }

        /// <summary>False dopo un errore di scrittura: per questa partita non scrive piu'.</summary>
        public bool Attivo => _scrittore != null;

        /// <summary>"fine" o "interrotta" e' gia' scritta: non si scrive altro.</summary>
        public bool Chiuso { get; private set; }

        /// <summary>Nome del file senza estensione: data, ora e seme.</summary>
        public static string NomeFile(DateTime data, int seme) => $"{data:yyyy-MM-dd_HH-mm-ss}_seme{seme}";

        /// <summary>
        /// Crea la cartella se serve e un file nuovo: se il nome c'e' gia' aggiunge _2, _3, ... e non sovrascrive mai.
        /// Se non si puo' scrivere: un avviso e null.
        /// </summary>
        public static RegistroPartita Apri(string cartella, DateTime data, int seme, Action<string> avviso)
        {
            try
            {
                Directory.CreateDirectory(cartella);
                string nome = NomeFile(data, seme);
                for (int n = 1; n < 1000; n++)
                {
                    string percorso = Path.Combine(cartella, (n == 1 ? nome : $"{nome}_{n}") + Estensione);
                    FileStream file;
                    try
                    {
                        file = new FileStream(percorso, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    }
                    catch (IOException) when (File.Exists(percorso))
                    {
                        continue;
                    }

                    var scrittore = new StreamWriter(file, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                    return new RegistroPartita(scrittore, avviso, percorso);
                }

                throw new IOException($"Troppi file con il nome {nome}.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                avviso?.Invoke($"Registro della partita spento: non posso scrivere in {cartella} ({e.Message}).");
                return null;
            }
        }

        public void Dispose()
        {
            TextWriter scrittore = _scrittore;
            _scrittore = null;
            try
            {
                scrittore?.Dispose();
            }
            catch (IOException)
            {
                // Chiudere un file che non si puo' piu' scrivere non deve fermare il gioco.
            }
        }

        // ---------------------------------------------------------------- momenti della partita

        public void Inizio(Partita p, IReadOnlyList<string> nomi, string versioneApp, DateTime data, double t, int vel)
        {
            if (!Attivo || Chiuso) return;

            var abitanti = new ListaJson();
            foreach (Abitante a in p.Quartiere.Abitanti)
                abitanti.Aggiungi(new OggettoJson()
                    .Campo("id", a.Id)
                    .Campo("nome", nomi != null && a.Id < nomi.Count ? nomi[a.Id] : null)
                    .Campo("isolato", a.Isolato));

            Scrivi(Riga("inizio", p, t, vel)
                .Campo("formato", Formato)
                .Campo("data", data.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
                .Campo("app", versioneApp)
                .Campo("seme", p.Impostazioni.Seme)
                .Campo("rivaleScelto", p.Impostazioni.Rivale.ToString())
                .Campo("rivale", p.Rivale.ToString())
                .Campo("durata", p.Impostazioni.Durata)
                .Campo("tempoRivale", p.Impostazioni.TempoRivale)
                .Campo("quartiere", p.Impostazioni.Quartiere.ToString()) // T62: lo scelto (anche ACaso)
                .Campo("quartiereInCampo", p.TipoDiQuartiere.ToString())
                .Campo("partenza", p.Impostazioni.Partenza.ToString()) // T63: la scelta (anche ACaso)
                .Campo("partenzaInCampo", p.TipoDiPartenza.ToString())
                .Campo("temperamento", p.TemperamentoRivale.ToString()) // rivale vivo 1b
                .Campo("parametri", ParametriJson(p.Parametri))
                .Campo("abitanti", abitanti));
            Situazione(p, MomentoInizio, t, vel);
            Novita(p, t, vel);
        }

        /// <summary>Tutti i valori dei Parametri, in ordine di dichiarazione: uno nuovo entra nel file da solo.</summary>
        public static OggettoJson ParametriJson(ParametriSimulazione parametri)
        {
            var json = new OggettoJson();
            foreach (PropertyInfo proprieta in ProprietaParametri)
            {
                object valore = proprieta.GetValue(parametri);
                if (valore is int i) json.Campo(proprieta.Name, i);
                else if (valore is double d) json.Campo(proprieta.Name, d);
                else json.Campo(proprieta.Name, valore?.ToString());
            }

            return json;
        }

        /// <summary>Un'azione del giocatore, fatta o rifiutata: che cosa prometteva e che cosa e' successo.</summary>
        public void Azione(Partita p, Azione azione, EsitoAzione esito, Risorse prima, double t, int vel)
        {
            if (!Attivo || Chiuso) return;
            OggettoJson riga = Riga("azione", p, t, vel)
                .Campo("azione", DellAzione(azione))
                .Campo("motivo", esito.Motivo.ToString())
                .Campo("prima", DelleRisorse(prima))
                .Campo("dopo", DelleRisorse(new Risorse(p)))
                .Campo("effetto", Frasi.Effetto(azione.Tipo, p.Parametri))
                .Campo("rischio", Frasi.Rischio(azione.Tipo, p.Parametri, p.Rivale));
            Scrivi(DellEsito(riga, esito));
            Novita(p, t, vel);
            SeFinita(p, t, vel);
        }

        /// <summary>Dopo uno scatto: le azioni e le voci nuove del rivale, l'evento che si apre, la situazione.</summary>
        public void Scatto(Partita p, double t, int vel)
        {
            if (!Attivo || Chiuso) return;
            Scrivi(Riga("scatto", p, t, vel).Campo("voceDelParco", VoceDelloScatto(p)));
            Novita(p, t, vel);
            Situazione(p, MomentoScatto, t, vel);
            SeFinita(p, t, vel);
        }

        /// <summary>La scelta per un evento. Dopo la scelta il rivale puo' agire: si scrive anche quello.</summary>
        public void Scelta(Partita p, Evento evento, SceltaEvento scelta, EsitoAzione esito, Risorse prima, double t, int vel)
        {
            if (!Attivo || Chiuso) return;
            OggettoJson riga = Riga("scelta", p, t, vel)
                .Campo("evento", evento?.Tipo.ToString())
                .Campo("scelta", scelta.ToString())
                .Campo("motivo", esito.Motivo.ToString())
                .Campo("prima", DelleRisorse(prima))
                .Campo("dopo", DelleRisorse(new Risorse(p)))
                .Campo("effetto", Frasi.EffettoScelta(scelta, p.Parametri))
                .Campo("rischio", Frasi.RischioScelta(scelta, p.Parametri, p.Rivale));
            Scrivi(DellEsito(riga, esito));
            Novita(p, t, vel);
            Situazione(p, MomentoScelta, t, vel);
            SeFinita(p, t, vel);
        }

        /// <summary>T60: un clic su una riga di «Da guardare» o di «Che cosa posso fare». Il replay non lo legge.</summary>
        public void Clic(Partita p, ClicPannello c, double t, int vel)
        {
            if (!Attivo || Chiuso || c == null) return;
            Scrivi(Riga("clic", p, t, vel)
                .Campo("pannello", c.Pannello)
                .Campo("riga", c.Riga)
                .Campo("azione", c.Tipo?.ToString())
                .Campo("isolato", c.Isolato));
        }

        /// <summary>T60: se dopo quel clic l'azione e' stata fatta (stessa settimana, prima del clic dopo o dello scatto).</summary>
        public void EsitoClic(Partita p, ClicPannello c, bool fatta, double t, int vel)
        {
            if (!Attivo || Chiuso || c == null) return;
            Scrivi(Riga("esitoClic", p, t, vel)
                .Campo("pannello", c.Pannello)
                .Campo("riga", c.Riga)
                .Campo("settimanaClic", c.Settimana)
                .Campo("fatta", fatta));
        }

        /// <summary>
        /// T66: un ordine a un gruppo, dopo le righe "azione" delle sue persone: come e' stato scelto il gruppo (lazo,
        /// isolato, ricordato, uno per uno, misto), l'azione, a quante persone e quante fatte. Il replay non lo legge.
        /// </summary>
        public void Ordine(Partita p, ComeScelto come, TipoAzione tipo, int persone, int fatte, double t, int vel)
        {
            if (!Attivo || Chiuso) return;
            Scrivi(Riga("ordine", p, t, vel)
                .Campo("come", NomeCome(come))
                .Campo("azione", tipo.ToString())
                .Campo("persone", persone)
                .Campo("fatte", fatte));
        }

        public static string NomeCome(ComeScelto come)
        {
            switch (come)
            {
                case ComeScelto.Lazo: return "lazo";
                case ComeScelto.Isolato: return "isolato";
                case ComeScelto.Ricordato: return "ricordato";
                case ComeScelto.UnoPerUno: return "unoPerUno";
                default: return "misto";
            }
        }

        /// <summary>
        /// T66: i clic veri della settimana appena chiusa (prima della riga "scatto", e alla chiusura per l'ultima): sulla
        /// mappa, sull'interfaccia e i tasti. Il replay non lo legge.
        /// </summary>
        public void ClicDellaSettimana(Partita p, ClicDellaSettimana c, double t, int vel)
        {
            if (!Attivo || Chiuso || c == null) return;
            Scrivi(Riga("clicSettimana", p, t, vel)
                .Campo("mappa", c.Mappa)
                .Campo("interfaccia", c.Interfaccia)
                .Campo("tasti", c.Tasti));
        }

        /// <summary>
        /// Fermento 6d: la partita e' stata ripresa da un salvataggio. Le righe prima di questa sono le mosse rigiocate
        /// (tutte con t = 0); da qui in poi si gioca di nuovo. Il file si rigioca come sempre.
        /// </summary>
        public void Ripresa(Partita p, int mosse, double t, int vel)
        {
            if (!Attivo || Chiuso) return;
            Scrivi(Riga("ripresa", p, t, vel).Campo("mosse", mosse));
        }

        /// <summary>
        /// Chiude il registro: la situazione vera e poi "fine" (partita finita) o "interrotta".
        /// Una volta sola, anche se lo chiedono sia l'uscita dal gioco sia la distruzione dell'oggetto.
        /// </summary>
        public void Chiudi(Partita p, double t, int vel)
        {
            if (!Attivo || Chiuso || p == null) return;
            Novita(p, t, vel);
            Situazione(p, MomentoFine, t, vel);
            bool finita = p.Esito != EsitoPartita.InCorso;
            Scrivi(Riga(finita ? "fine" : "interrotta", p, t, vel)
                .Campo("esito", p.Esito.ToString())
                .Campo("isolati", new OggettoJson()
                    .Campo(IdFazione.Giocatore.ToString(), p.IsolatiTenuti(IdFazione.Giocatore))
                    .Campo(IdFazione.Rivale.ToString(), p.IsolatiTenuti(IdFazione.Rivale)))
                .Campo("durataReale", t));
            Chiuso = true;
        }

        private void SeFinita(Partita p, double t, int vel)
        {
            if (p.Esito != EsitoPartita.InCorso) Chiudi(p, t, vel);
        }

        // ---------------------------------------------------------------- pezzi delle righe

        private static OggettoJson Riga(string tipo, Partita p, double t, int vel) => new OggettoJson()
            .Campo("tipo", tipo)
            .Campo("t", Math.Round(t, 2))
            .Campo("vel", vel)
            .Campo("sett", p.SettimanaInCorso);

        /// <summary>
        /// Le azioni nuove del rivale (da Partita.Azioni) e le voci nuove, poi l'evento appena aperto.
        /// Si ricorda fin dove ha letto: niente doppioni.
        /// </summary>
        private void Novita(Partita p, double t, int vel)
        {
            for (; _azioniLette < p.Azioni.Count; _azioniLette++)
            {
                AzioneFatta fatta = p.Azioni[_azioniLette];
                if (fatta.Azione.Chi != IdFazione.Rivale) continue;
                OggettoJson riga = Riga("rivale", p, t, vel)
                    .Campo("settimanaAzione", fatta.Settimana)
                    .Campo("azione", DellAzione(fatta.Azione))
                    .Campo("motivo", fatta.Motivo.ToString());
                if (fatta.Difesa != null) riga.Campo("difesa", DellaDifesa(fatta.Difesa)); // T32
                if (fatta.Perche.HasValue) riga.Campo("perche", fatta.Perche.Value.ToString()); // rivale vivo 7
                Scrivi(riga);
            }

            // Rivale vivo 7: proposte e risposte (le tue e le sue), con la probabilita' che aveva di passare.
            for (; _trattativeLette < p.Trattative.Count; _trattativeLette++)
            {
                Trattativa tr = p.Trattative[_trattativeLette];
                Scrivi(Riga("trattativa", p, t, vel)
                    .Campo("settimanaProposta", tr.Settimana)
                    .Campo("chi", tr.Chi.ToString())
                    .Campo("proposta", tr.Tipo.ToString())
                    .Campo("isolato", tr.Isolato)
                    .Campo("suo", tr.Suo)
                    .Campo("crediti", tr.Crediti)
                    .Campo("accettata", tr.Accettata)
                    .Campo("probabilita", Math.Round(tr.Probabilita, 3)));
            }

            // Rivale vivo 7: i fatti (informatori scoperti o finiti, tregue firmate, rotte e finite, scambi, bancarotta, opere).
            for (; _fattiLetti < p.FattiSituazioni.Count; _fattiLetti++)
            {
                FattoSituazione f = p.FattiSituazioni[_fattiLetti];
                Scrivi(Riga("fatto", p, t, vel)
                    .Campo("settimanaFatto", f.Settimana)
                    .Campo("fatto", f.Tipo.ToString())
                    .Campo("fazione", f.Fazione.ToString())
                    .Campo("isolato", f.Isolato)
                    .Campo("abitante", f.Abitante)
                    .Campo("quanti", f.Quanti));
            }

            for (; _vociLette < p.Voci.Count; _vociLette++)
            {
                Voce voce = p.Voci[_vociLette];
                Scrivi(Riga("voce", p, t, vel)
                    .Campo("fazione", voce.Fazione.ToString())
                    .Campo("isolato", voce.Isolato)
                    .Campo("settimanaVoce", voce.Settimana)
                    .Campo("dallaSettimana", voce.DallaSettimana)
                    .Campo("altro", voce.Altro) // rivale vivo 1d: "isolato" e' quello vero
                    .Campo("doppia", voce.Doppia));
            }

            // Rivale vivo 1a: ogni piano nuovo del rivale, con il perche' del cambio.
            for (; _pianiLetti < p.Piani.Count; _pianiLetti++)
            {
                PianoRivale piano = p.Piani[_pianiLetti];
                Scrivi(Riga("piano", p, t, vel)
                    .Campo("piano", piano.Tipo.ToString())
                    .Campo("isolato", piano.Isolato)
                    .Campo("settimanaPiano", piano.Settimana)
                    .Campo("dallaSettimana", piano.DallaSettimana)
                    .Campo("perche", piano.Perche.ToString())
                    .Campo("mancano", piano.Mancano)
                    .Campo("punteggio", Math.Round(piano.Punteggio, 3)));
            }

            Evento evento = p.EventoInAttesa;
            if (evento == null || ReferenceEquals(evento, _ultimoEvento)) return;
            _ultimoEvento = evento;
            var isolati = new ListaJson();
            foreach (int i in evento.Isolati) isolati.Aggiungi(i);
            var scelte = new ListaJson();
            foreach (SceltaEvento s in evento.Scelte) scelte.Aggiungi(s.ToString());
            Scrivi(Riga("evento", p, t, vel)
                .Campo("evento", evento.Tipo.ToString())
                .Campo("settimanaEvento", evento.Settimana)
                .Campo("abitante", evento.Abitante)
                .Campo("isolati", isolati)
                .Campo("scelte", scelte));
        }

        private void Situazione(Partita p, string momento, double t, int vel) =>
            Scrivi(Riga("situazione", p, t, vel).Campo("momento", momento).Campo("stato", Stato(p)));

        /// <summary>
        /// Lo stato confrontato dal rigioco: per fazione e per isolato. Dopo uno scatto senza evento in attesa
        /// il rivale ha gia' agito.
        /// </summary>
        public static OggettoJson Stato(Partita p)
        {
            var fazioni = new ListaJson();
            foreach (Fazione f in p.Fazioni)
                fazioni.Aggiungi(new OggettoJson()
                    .Campo("id", f.Id.ToString())
                    .Campo("isolati", p.IsolatiTenuti(f.Id))
                    .Campo("uomini", p.UominiTotali(f.Id))
                    .Campo("liberi", f.UominiNonAssegnati)
                    .Campo("denaro", f.Denaro)
                    .Campo("sospetto", f.Sospetto)
                    .Campo("tempo", f.Tempo)
                    .Campo("vantaggio", f.SettimaneInVantaggio)
                    .Campo("inScena", f.InScena)
                    .Campo("arresti", f.Arresti));

            var isolati = new ListaJson();
            foreach (Isolato isolato in p.Quartiere.Isolati)
            {
                var seguaci = new int[2];
                var piegati = new int[2];
                foreach (Abitante a in isolato.Abitanti)
                {
                    Posizione pos = p.PosizioneDi(a);
                    for (int f = 0; f < 2; f++)
                    {
                        if (pos.Segue((IdFazione)f)) seguaci[f]++;
                        if (pos.SiPiega((IdFazione)f)) piegati[f]++;
                    }
                }

                isolati.Aggiungi(new OggettoJson()
                    .Campo("id", isolato.Id)
                    .Campo("tenutoDa", isolato.TenutoDa?.ToString())
                    .Campo("uomini", Coppia(isolato.Uomini(IdFazione.Giocatore), isolato.Uomini(IdFazione.Rivale)))
                    .Campo("seguaci", Coppia(seguaci[0], seguaci[1]))
                    .Campo("piegati", Coppia(piegati[0], piegati[1]))
                    .Campo("pizzo", isolato.PizzoAttivo)
                    .Campo("ambiente", Math.Round(isolato.Ambiente, 3))
                    .Campo("ricchezza", Math.Round(isolato.Ricchezza, 3))
                    .Campo("salute", Math.Round(isolato.Salute, 3))
                    .Campo("qualita", Math.Round(isolato.Qualita, 3))
                    .Grezzo("merito", isolato.Merito.HasValue ? Json.Numero(Math.Round(isolato.Merito.Value, 3)) : "null")
                    .Campo("parco", DelParco(isolato, p.SettimanaInCorso))
                    .Campo("lottoParco", isolato.LottoParco)
                    .Campo("quota", isolato.Quota.ToString())
                    .Campo("quotaScelta", isolato.QuotaScelta.ToString())
                    .Campo("quotaAltaBloccataFino", isolato.QuotaAltaBloccataFinoA)
                    .Campo("edifici", DegliEdifici(isolato, p.SettimanaInCorso)));
            }

            var richieste = new ListaJson();
            foreach (Richiesta r in p.Richieste)
                if (r.Esito == EsitoRichiesta.InAttesa)
                    richieste.Aggiungi(new OggettoJson()
                        .Campo("di", r.Fazione.ToString())
                        .Campo("isolato", r.Isolato)
                        .Campo("voce", r.Voce.ToString())
                        .Campo("scadenza", r.Scadenza)
                        .Campo("promessa", r.Promessa));

            return new OggettoJson()
                .Campo("settimana", p.Settimana)
                .Campo("esito", p.Esito.ToString())
                .Campo("fazioni", fazioni)
                .Campo("isolati", isolati)
                .Campo("richieste", richieste);
        }

        /// <summary>Parte 4: gli edifici dell'isolato: tipo, lotto, cantiere/aperto/chiuso, chi l'ha costruito.</summary>
        private static ListaJson DegliEdifici(Isolato isolato, int settimana)
        {
            var lista = new ListaJson();
            foreach (Edificio e in isolato.Edifici)
                lista.Aggiungi(new OggettoJson()
                    .Campo("tipo", e.Tipo(settimana).ToString())
                    .Campo("lotto", e.Lotto)
                    .Campo("stato", !e.Pronto(settimana) ? "cantiere" : e.Aperto(settimana) ? "aperto" : "chiuso")
                    .Campo("prontoDa", e.ProntoDa)
                    .Campo("di", e.Di.ToString()));
            return lista;
        }

        /// <summary>T35: il parco dell'isolato (null se non c'e'): "cantiere" o "pronto", da quale settimana, chi l'ha fatto.</summary>
        private static OggettoJson DelParco(Isolato isolato, int settimana)
        {
            StatoParco stato = isolato.Parco(settimana);
            if (stato == StatoParco.Nessuno) return null;
            return new OggettoJson()
                .Campo("stato", stato == StatoParco.Pronto ? "pronto" : "cantiere")
                .Campo("prontoDa", isolato.ParcoProntoDa)
                .Campo("di", isolato.ParcoDi?.ToString());
        }

        /// <summary>
        /// T35: il sostegno arrivato davvero dalla voce del parco nello scatto appena fatto, sommato per isolato e fazione
        /// (con il parco da cui arriva). Lista vuota se non e' arrivato niente.
        /// </summary>
        private static ListaJson VoceDelloScatto(Partita p)
        {
            var lista = new ListaJson();
            foreach (VoceArrivata v in p.VociDelParco)
                if (v.Settimana == p.Settimana)
                    lista.Aggiungi(new OggettoJson()
                        .Campo("isolato", v.Isolato)
                        .Campo("fazione", v.Chi.ToString())
                        .Campo("parco", v.Parco)
                        .Campo("sostegno", Math.Round(v.SostegnoArrivato, 3)));
            return lista;
        }

        private static ListaJson Coppia(int giocatore, int rivale) => new ListaJson().Aggiungi(giocatore).Aggiungi(rivale);

        private static OggettoJson DellAzione(Azione a) => new OggettoJson()
            .Campo("chi", a.Chi.ToString())
            .Campo("tipo", a.Tipo.ToString())
            .Campo("bersaglio", a.Bersaglio)
            .Campo("da", a.Da)
            .Campo("quanti", a.Quanti);

        private static OggettoJson DelleRisorse(Risorse r) => new OggettoJson()
            .Campo("tempo", r.Tempo)
            .Campo("denaro", r.Denaro)
            .Campo("uomini", r.Uomini)
            .Campo("liberi", r.Liberi)
            .Campo("sospetto", r.Sospetto);

        private static OggettoJson DellEsito(OggettoJson riga, EsitoAzione esito)
        {
            var variazioni = new ListaJson();
            foreach (Variazione v in esito.Variazioni)
                variazioni.Aggiungi(new OggettoJson()
                    .Campo("ab", v.IdAbitante)
                    .Campo("faz", v.Fazione.ToString())
                    .Campo("gr", v.Grandezza.ToString())
                    .Campo("causa", v.Causa.ToString())
                    .Campo("q", v.Quantita)
                    .Campo("orig", v.IdOrigine));

            var coinvolti = new ListaJson();
            foreach (int id in esito.Coinvolti) coinvolti.Aggiungi(id);

            EsitoScontro s = esito.Scontro;
            return riga
                .Campo("variazioni", variazioni)
                .Campo("coinvolti", coinvolti)
                .Campo("scontro", s == null ? null : new OggettoJson()
                    .Campo("isolato", s.Isolato)
                    .Campo("vincitore", s.Vincitore.ToString())
                    .Campo("perdente", s.Perdente.ToString())
                    .Campo("uominiVincitore", s.UominiVincitore)
                    .Campo("uominiPerdente", s.UominiPerdente))
                .Campo("scoperta", esito.Scoperta)
                .Campo("difesa", esito.Difesa == null ? null : DellaDifesa(esito.Difesa));
        }

        /// <summary>T32: com'e' andata una Difesa. I file scritti prima non hanno questo campo e si leggono lo stesso.</summary>
        private static OggettoJson DellaDifesa(EsitoDifesa d) => new OggettoJson()
            .Campo("isolato", d.Isolato)
            .Campo("respinta", d.Respinta)
            .Campo("uominiDelRivale", d.UominiDelRivale)
            .Campo("militanti", d.Militanti)
            .Campo("difesoFinoA", d.DifesoFinoA);

        private void Scrivi(OggettoJson riga)
        {
            if (_scrittore == null) return;
            try
            {
                _scrittore.WriteLine(riga.ToString());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ObjectDisposedException)
            {
                Dispose();
                _avviso?.Invoke($"Registro della partita spento: scrittura non riuscita{(Percorso != null ? $" in {Percorso}" : "")} ({e.Message}).");
            }
        }
    }
}
