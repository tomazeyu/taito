using System;
using System.IO;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Taito.Gioco
{
    public enum FaseGioco
    {
        Menu,
        InPartita,
        Fine
    }

    /// <summary>
    /// Il filo del gioco: menu di partenza, partita, fine e di nuovo menu.
    /// Chiede scatti e scelte al nucleo; non cambia le regole.
    /// </summary>
    [RequireComponent(typeof(Mappa))]
    public sealed class Avvio : MonoBehaviour
    {
        public static readonly int[] Durate = { 26, 39, 52, 78, ImpostazioniPartita.SenzaFine }; // T71: 0, senza scadenza

        /// <summary>Difficolta': mezze giornate del rivale a settimana (Facile, Normale, Difficile).</summary>
        public static readonly int[] TempiDelRivale = { 8, 10, 12 };

        [SerializeField] private Material _bloccoMateriale;
        [SerializeField] private Material _pedinaMateriale;
        [SerializeField] private Material _piattoMateriale;
        [SerializeField] private Material _fantasmaMateriale; // fermento 0.2: l'edificio in trasparenza
        [SerializeField] private Material _legnoMateriale; // paese di legno
        [SerializeField] private Material _sfocaturaMateriale; // paese di legno: la sfocatura ai bordi
        private SfocaturaBordi _sfocatura;

        private Mappa _mappa;
        private Telecamera _telecamera;

        /// <summary>Il registro della partita in corso (T18); null se spento: nessun lavoro in piu'.</summary>
        private RegistroPartita _registro;
        private double _inizioReale;

        /// <summary>Fermento 6d: il salvataggio automatico della partita in corso; null se non si puo' scrivere.</summary>
        private Salvataggio _salvataggio;

        /// <summary>Fermento 6d: dove sta il salvataggio, nei dati dell'utente, separato da Partite/ (anche nell'Editor).</summary>
        public static string CartellaSalvataggio =>
            ArgomentiDiAvvio.CartellaSalvataggio(Environment.GetCommandLineArgs()) ?? Path.Combine(Application.persistentDataPath, "Salvataggio");

        public static string PercorsoSalvataggio => Path.Combine(CartellaSalvataggio, Salvataggio.NomeFile);

        public const string ChiaveRegistro = "Taito.RegistraPartita";

        /// <summary>
        /// "Registra la partita": all'inizio acceso nell'Editor, nelle build di sviluppo e con <c>-partite</c> (T30);
        /// la scelta fatta nel menu e' ricordata tra le sessioni e vale da li' in poi, anche se resta spento.
        /// </summary>
        public static bool RegistroAcceso
        {
            get => PlayerPrefs.GetInt(ChiaveRegistro,
                ArgomentiDiAvvio.RegistroAccesoAllInizio(Debug.isDebugBuild, Environment.GetCommandLineArgs()) ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ChiaveRegistro, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public const string ChiavePausaSettimanale = "Taito.PausaOgniSettimana";

        /// <summary>"Pausa ogni settimana" (T19): spenta all'inizio, ricordata tra le sessioni; vale subito anche in partita.</summary>
        public bool PausaOgniSettimana
        {
            get => PlayerPrefs.GetInt(ChiavePausaSettimanale, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ChiavePausaSettimanale, value ? 1 : 0);
                PlayerPrefs.Save();
                if (Orologio != null) Orologio.PausaOgniSettimana = value;
                Versione++;
            }
        }

        public const string ChiaveIncerti = "Taito.IncertiNascosti";

        /// <summary>
        /// Fermento 3c: "Chi ha paura non dice che cosa pensa", acceso all'inizio e ricordato tra le sessioni. Vale dalla
        /// partita che comincia; cambia solo quello che vedi, non le regole.
        /// </summary>
        public static bool IncertiNascosti
        {
            get => PlayerPrefs.GetInt(ChiaveIncerti, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(ChiaveIncerti, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public const string ChiaveObiettivi = "Taito.ObiettiviGuidati";

        /// <summary>Fermento 6a: gli obiettivi guidati, accesi all'inizio e ricordati tra le sessioni ("Basta obiettivi" o il menu).</summary>
        public static bool ObiettiviAccesi
        {
            get => PlayerPrefs.GetInt(ChiaveObiettivi, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(ChiaveObiettivi, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public const string ChiaveAnimazioni = "Taito.Animazioni";
        private bool? _animazioni;

        /// <summary>
        /// "Animazioni" (T23): acceso all'inizio, ricordato tra le sessioni. Spento, archi e fumetti compaiono interi e
        /// fermi, poi svaniscono, e le persone non passeggiano. La partita non cambia.
        /// </summary>
        public bool Animazioni
        {
            get => _animazioni ??= PlayerPrefs.GetInt(ChiaveAnimazioni, 1) == 1;
            set
            {
                _animazioni = value;
                PlayerPrefs.SetInt(ChiaveAnimazioni, value ? 1 : 0);
                PlayerPrefs.Save();
                Versione++;
            }
        }

        /// <summary>Gli archi nuovi dopo ogni azione, scelta o scatto (T23); true se vengono da uno scatto.</summary>
        public event Action<System.Collections.Generic.List<Arco>, bool> NuoviArchi;

        /// <summary>Chi legge le variazioni nuove della partita in corso per farne archi.</summary>
        public ArchiDaCause Archi { get; private set; }

        private void LeggiArchi(bool dopoLoScatto)
        {
            if (Archi == null) return;
            var archi = Archi.Leggi(Partita);
            NuoviArchi?.Invoke(archi, dopoLoScatto);
        }

        private static string _cartellaPartite;

        /// <summary>
        /// Dove il registro scrive: la cartella data con l'argomento di avvio <c>-partite</c> (T24), se c'e';
        /// altrimenti nell'Editor Partite/ nella radice del progetto (fuori da Assets), nel gioco compilato nei dati dell'utente.
        /// </summary>
        public static string CartellaPartite =>
            _cartellaPartite ??= ArgomentiDiAvvio.CartellaPartite(Environment.GetCommandLineArgs()) ?? CartellaPredefinita;

        private static string CartellaPredefinita =>
#if UNITY_EDITOR
            Path.Combine(Path.GetDirectoryName(Application.dataPath), "Partite");
#else
            Path.Combine(Application.persistentDataPath, "Partite");
#endif

        /// <summary>Secondi reali dall'inizio della partita, per il registro.</summary>
        private double Adesso => Time.realtimeSinceStartupAsDouble - _inizioReale;

        public FaseGioco Fase { get; private set; } = FaseGioco.Menu;

        public Partita Partita { get; private set; }

        /// <summary>T33: finestra o tutto schermo (menu, pulsante nella barra, F11, Alt+Invio).</summary>
        public Schermo Schermo { get; } = new Schermo();

        /// <summary>Dopo ogni azione o scelta fatta: le risorse di prima e che cosa mostrare sulla mappa.</summary>
        public event Action<Risorse, System.Collections.Generic.List<Reazione>> DopoUnaMossa;

        public Orologio Orologio { get; private set; }

        /// <summary>"Che cosa e' successo" e la differenza delle targhe (T20): osserva dopo ogni mossa e ogni scatto.</summary>
        public Cronaca Cronaca { get; private set; }

        /// <summary>La storia per la fine partita (T27): isolati settimana per settimana, momenti decisivi, resa delle azioni.</summary>
        public StoriaDellaPartita Storia { get; private set; }

        /// <summary>I crediti del giocatore (T28): previsione della settimana e ultimi movimenti.</summary>
        public MovimentiDeiCrediti Crediti { get; private set; }

        /// <summary>I nomi degli abitanti di questa partita, per id (solo estetica: <see cref="Nomi"/>).</summary>
        public string[] NomiAbitanti { get; private set; }

        /// <summary>Cresce a ogni cambiamento dello stato (scatto, azione, scelta, nuova partita): l'interfaccia si ridisegna solo allora.</summary>
        public int Versione { get; private set; }

        // Scelte del menu: restano per la partita dopo, cosi' lo stesso seme si rigioca subito.
        public TipoRivale Rivale { get; set; } = TipoRivale.ACaso;
        public int Durata { get; set; } = 52;
        public int TempoRivale { get; set; } = 10;
        public TipoQuartiere Quartiere { get; set; } = TipoQuartiere.Misto; // T62
        public TipoPartenza Partenza { get; set; } = TipoPartenza.Attivista; // T63
        public int Seme { get; set; }

        /// <summary>Fermento 6e: effetti e sottofondo, generati dal codice.</summary>
        public Suoni Suoni { get; private set; }

        private void Awake()
        {
            Suoni = new Suoni(gameObject, new SintesiSuoni());
            _mappa = GetComponent<Mappa>();
            _telecamera = FindFirstObjectByType<Telecamera>();
            Seme = (int)(DateTime.Now.Ticks % 1000000);
            Schermo.AllAvvio(Environment.GetCommandLineArgs());
        }

        public void Inizia()
        {
            // "A caso" lo risolve il nucleo con il seme: lo stesso seme da' sempre lo stesso rivale.
            Partita p = new Partita(new ImpostazioniPartita(Seme, Rivale, Durata, TempoRivale, Quartiere, Partenza)) { IncertiNascosti = IncertiNascosti };
            Osserva(p);
            _salvataggio = Salvataggio.Nuovo(CartellaSalvataggio, p, p.IncertiNascosti, Application.version, Debug.LogWarning);
            Mostra();
        }

        /// <summary>
        /// Fermento 6d: riprende la partita salvata rigiocandone le mosse (con cronaca, storia, crediti e registro come
        /// se si fossero giocate adesso). Restituisce il messaggio per il menu se non si puo', e allora non cambia niente.
        /// </summary>
        public string Riprendi()
        {
            SalvataggioLetto letto = Salvataggio.Leggi(PercorsoSalvataggio);
            if (letto.Errore != null) return letto.Errore;
            if (letto.Finita) return Frasi.SalvataggioFinito;
            Partita p = Salvataggio.Crea(letto);
            if (p == null) return letto.Errore;

            Seme = letto.Impostazioni.Seme;
            Rivale = letto.Impostazioni.Rivale;
            Durata = letto.Impostazioni.Durata;
            TempoRivale = letto.Impostazioni.TempoRivale;
            Quartiere = letto.Impostazioni.Quartiere; // T62
            Partenza = letto.Impostazioni.Partenza; // T63
            Osserva(p);
            foreach (Mossa m in letto.Mosse)
            {
                var prima = new Risorse(p);
                Evento evento = p.EventoInAttesa;
                if (!Salvataggio.Rigioca(p, m, out EsitoAzione esito))
                {
                    ChiudiRegistro();
                    Svuota();
                    return Frasi.SalvataggioAltraVersione(letto.App);
                }

                Registra(m, evento, esito, prima, 0);
            }

            // Gli archi e le reazioni partono da qui: la storia rigiocata non si anima di nuovo.
            Archi = new ArchiDaCause(p);
            _registro?.Ripresa(p, letto.Mosse.Count, Adesso, Orologio.Velocita);
            _salvataggio = Salvataggio.Nuovo(CartellaSalvataggio, p, p.IncertiNascosti, Application.version, Debug.LogWarning);
            foreach (Mossa m in letto.Mosse) _salvataggio?.Mossa(m);
            Gruppi.Carica(letto.Gruppi, p.Quartiere.Abitanti.Count); // T66
            if (Gruppi.Quanti > 0) _salvataggio?.Gruppi(Gruppi.Tutti);
            Orologio.DopoLAzione(); // un evento aperto ferma l'orologio come prima
            Mostra();
            return null;
        }

        /// <summary>Fermento 6d: il menu propone "Riprendi" se c'e' una partita salvata e non finita; il testo del pulsante.</summary>
        public static string VoceRiprendi()
        {
            SalvataggioLetto letto = Salvataggio.Leggi(PercorsoSalvataggio);
            if (letto.Errore == Frasi.SalvataggioAssente || letto.Finita) return null;
            return letto.Errore != null ? Frasi.RiprendiNonSiPuo : Frasi.VoceRiprendi(letto);
        }

        /// <summary>Fermento 6d: la partita e' gia' salvata a ogni mossa; si chiude e si torna al menu.</summary>
        public void SalvaEdEsci()
        {
            _salvataggio?.Dispose();
            _salvataggio = null;
            NuovaPartita();
        }

        /// <summary>Le mosse rigiocate passano dagli stessi osservatori di una mossa giocata (non dalla mappa).</summary>
        private void Registra(Mossa m, Evento evento, EsitoAzione esito, Risorse prima, double t)
        {
            switch (m.Tipo)
            {
                case TipoMossa.Azione:
                    _registro?.Azione(Partita, m.Azione, esito, prima, t, Orologio.Velocita);
                    Cronaca.Osserva(Partita);
                    Storia.Azione(Partita, m.Azione, esito);
                    Storia.Osserva(Partita);
                    Crediti.Dopo(Partita, Frasi.NomeBreve(m.Azione.Tipo));
                    break;
                case TipoMossa.Scelta:
                    _registro?.Scelta(Partita, evento, m.Scelta, esito, prima, t, Orologio.Velocita);
                    Cronaca.Osserva(Partita);
                    Storia.Osserva(Partita);
                    Crediti.Dopo(Partita, Frasi.Scelta(m.Scelta));
                    break;
                default:
                    _registro?.Scatto(Partita, t, Orologio.Velocita);
                    Cronaca.Osserva(Partita);
                    Storia.Osserva(Partita);
                    Crediti.DopoLoScatto(Partita);
                    break;
            }
        }

        /// <summary>La partita nuova o ripresa: orologio, nomi, cronaca, storia, crediti, archi, registro (senza la mappa).</summary>
        private void Osserva(Partita p)
        {
            Partita = p;
            Orologio = new Orologio(new PartitaInCorso(Partita)) { PausaOgniSettimana = PausaOgniSettimana };
            NomiAbitanti = Nomi.Assegna(Seme, Partita.Quartiere.Abitanti.Count);
            Cronaca = new Cronaca { Nomi = NomiAbitanti };
            Cronaca.Osserva(Partita);
            Storia = new StoriaDellaPartita();
            Storia.Osserva(Partita);
            Crediti = new MovimentiDeiCrediti(Partita);
            Archi = new ArchiDaCause(Partita);
            Gruppi = new GruppiRicordati(); // T66
            Clic.Azzera();
            _inizioReale = Time.realtimeSinceStartupAsDouble;
            if (RegistroAcceso)
            {
                DateTime adesso = DateTime.Now;
                _registro = RegistroPartita.Apri(CartellaPartite, adesso, Seme, Debug.LogWarning);
                _registro?.Inizio(Partita, NomiAbitanti, Application.version, adesso, 0, Orologio.Velocita);
            }
        }

        /// <summary>La mappa e la telecamera, sulla partita com'e' adesso.</summary>
        private void Mostra()
        {
            _mappa.MaterialeLegno = _legnoMateriale; // paese di legno
            if (_sfocatura == null && _sfocaturaMateriale != null)
                _sfocatura = new SfocaturaBordi(_sfocaturaMateriale, () => MappaDiLegno.Accesa && MappaDiLegno.Sfocatura);
            _mappa.Costruisci(Partita, _bloccoMateriale, _pedinaMateriale, _piattoMateriale);
            _mappa.MaterialeFantasma = _fantasmaMateriale;
            if (_telecamera != null)
            {
                _telecamera.MezzaMappa = Mappa.MezzaMappa;
                _telecamera.VistaIniziale(true);
                _telecamera.Comandi = true;
            }

            Fase = FaseGioco.InPartita;
            Versione++;
        }

        /// <summary>T59: la conferma della Difesa respinta, una per partita in corso (vale per la mappa e per le schede).</summary>
        public ConfermaDifesa Conferma { get; } = new ConfermaDifesa();

        /// <summary>T59: la frase se l'azione va confermata con un secondo clic (Difesa respinta); null se si puo' fare subito.</summary>
        public string DaConfermare(Azione azione) => Fase == FaseGioco.InPartita ? Conferma.Controlla(Partita, azione) : null;

        /// <summary>T60: i clic su «Da guardare» e «Che cosa posso fare», per il registro.</summary>
        private readonly ClicNeiPannelli _clic = new ClicNeiPannelli();

        /// <summary>T60: un clic su una riga di un pannello; chiude come non fatto quello di prima rimasto aperto.</summary>
        public void ClicSuPannello(string pannello, string riga, TipoAzione? tipo, int? isolato)
        {
            if (Fase != FaseGioco.InPartita || Partita == null) return;
            var clic = new ClicPannello(pannello, riga, tipo, isolato, Partita.SettimanaInCorso);
            ClicPannello prima = _clic.Nuovo(clic);
            _registro?.EsitoClic(Partita, prima, false, Adesso, Orologio.Velocita);
            _registro?.Clic(Partita, clic, Adesso, Orologio.Velocita);
        }

        /// <summary>Un'azione del giocatore: il nucleo decide se si puo' fare.</summary>
        /// <param name="suona">T66: un ordine a un gruppo suona una volta sola, alla fine.</param>
        public EsitoAzione Esegui(Azione azione, bool suona = true)
        {
            var prima = new Risorse(Partita);
            EsitoAzione esito = Partita.Esegui(azione);
            _salvataggio?.Azione(azione, esito.Fatta);
            if (suona) Suoni?.Suona(esito.Fatta ? Suono.AzioneRiuscita : Suono.AzioneRifiutata);
            _registro?.Azione(Partita, azione, esito, prima, Adesso, Orologio.Velocita);
            if (esito.Fatta) _registro?.EsitoClic(Partita, _clic.DopoLAzione(Partita, azione), true, Adesso, Orologio.Velocita); // T60
            Cronaca.Osserva(Partita);
            Storia.Azione(Partita, azione, esito);
            Storia.Osserva(Partita);
            Crediti.Dopo(Partita, Frasi.NomeBreve(azione.Tipo));
            LeggiArchi(false);
            if (esito.Fatta) DopoUnaMossa?.Invoke(prima, ElencoReazioni.DopoLAzione(Partita, azione, esito));
            MostraDifesaRespinta(esito);
            Orologio.DopoLAzione();
            if (Orologio.Motivo == MotivoPausa.FinePartita) Finisci();
            _mappa.Aggiorna(DurataSfumatura());
            Versione++;
            return esito;
        }

        /// <summary>T66: in quanto tempo arrivano archi, fumetti e numeri di un ordine a un gruppo (con le animazioni accese).</summary>
        public const float SecondiScaglione = 1f;

        /// <summary>T66: vero mentre si esegue un ordine a un gruppo (l'interfaccia raccoglie le reazioni).</summary>
        public bool InGruppo { get; private set; }

        /// <summary>T66: dopo quanti secondi mostrare quello che e' appena successo (0 fuori da un gruppo).</summary>
        public float RitardoVisivo { get; private set; }

        /// <summary>T66 (ritocco del paese di legno): quante persone ha l'ordine in corso; oltre 3 solo i numeri, senza fumetti.</summary>
        public int PersoneNelGruppo { get; private set; }

        /// <summary>T66: finito un ordine a un gruppo: le risorse di prima del primo e com'e' andata.</summary>
        public event Action<Risorse, Gruppo.Esito> DopoUnGruppo;

        /// <summary>
        /// T66: un ordine a un gruppo. Ogni persona e' un'azione che passa da <see cref="Esegui"/>, una alla volta (registro e
        /// salvataggio come oggi); un suono solo; archi, fumetti e numeri scaglionati in <see cref="SecondiScaglione"/>.
        /// </summary>
        public Gruppo.Esito EseguiGruppo(TipoAzione tipo, System.Collections.Generic.IReadOnlyList<int> destinatari, ComeScelto come)
        {
            if (Partita == null || Fase != FaseGioco.InPartita || destinatari.Count == 0) return null;
            var prima = new Risorse(Partita);
            float passo = Animazioni && destinatari.Count > 1 ? SecondiScaglione / (destinatari.Count - 1) : 0f;
            int i = 0;
            InGruppo = true;
            PersoneNelGruppo = destinatari.Count;
            Gruppo.Esito esito;
            try
            {
                esito = Gruppo.Ordina(Partita, tipo, destinatari, a =>
                {
                    RitardoVisivo = passo * i++;
                    return Esegui(a, false);
                });
            }
            finally
            {
                InGruppo = false;
                RitardoVisivo = 0f;
            }

            Suoni?.Suona(esito.Fatte > 0 ? Suono.AzioneRiuscita : Suono.AzioneRifiutata);
            _registro?.Ordine(Partita, come, tipo, destinatari.Count, esito.Fatte, Adesso, Orologio?.Velocita ?? 1);
            DopoUnGruppo?.Invoke(prima, esito);
            Versione++;
            return esito;
        }

        /// <summary>T66: i gruppi ricordati della partita in corso (nel salvataggio).</summary>
        public GruppiRicordati Gruppi { get; private set; } = new GruppiRicordati();

        /// <summary>T66: ricorda il gruppo; falso se sono gia' 5 o se c'e' gia'.</summary>
        public bool RicordaGruppo(System.Collections.Generic.IEnumerable<int> ids)
        {
            if (!Gruppi.Ricorda(ids)) return false;
            _salvataggio?.Gruppi(Gruppi.Tutti);
            Versione++;
            return true;
        }

        public void TogliGruppo(int indice)
        {
            Gruppi.Togli(indice);
            _salvataggio?.Gruppi(Gruppi.Tutti);
            Versione++;
        }

        /// <summary>T66: i clic veri della settimana in corso, per il registro.</summary>
        public ClicDellaSettimana Clic { get; } = new ClicDellaSettimana();

        /// <summary>Fermento 6d: a fine partita il salvataggio lo dice, e il menu non propone piu' di riprenderla.</summary>
        private void Finisci()
        {
            Fase = FaseGioco.Fine;
            _salvataggio?.Fine();
            _salvataggio?.Dispose();
            _salvataggio = null;
        }

        /// <summary>La scelta per l'evento in attesa. Restituisce il rifiuto del nucleo, se c'e'.</summary>
        public EsitoAzione Scegli(SceltaEvento scelta)
        {
            var prima = new Risorse(Partita);
            Evento evento = Partita.EventoInAttesa;
            EsitoAzione esito = Partita.Scegli(scelta);
            _salvataggio?.Scelta(scelta, esito.Fatta);
            Suoni?.Suona(esito.Fatta ? Suono.AzioneRiuscita : Suono.AzioneRifiutata);
            _registro?.Scelta(Partita, evento, scelta, esito, prima, Adesso, Orologio.Velocita);
            Cronaca.Osserva(Partita);
            Storia.Osserva(Partita);
            Crediti.Dopo(Partita, Frasi.Scelta(scelta));
            LeggiArchi(false);
            if (esito.Fatta && evento != null)
                DopoUnaMossa?.Invoke(prima, ElencoReazioni.DopoLaScelta(Partita, evento, scelta, esito));
            MostraDifesaRespinta(esito);
            Orologio.DopoLaScelta();
            _mappa.Aggiorna(DurataSfumatura());
            Versione++;
            return esito;
        }

        /// <summary>
        /// T32: la staccionata tentata che non regge, solo con le animazioni accese e solo dove non c'era gia' la tua
        /// difesa (quella resta com'e'). La scritta sopra l'isolato c'e' sempre (ElencoReazioni).
        /// </summary>
        private void MostraDifesaRespinta(EsitoAzione esito)
        {
            EsitoDifesa d = esito.Fatta ? esito.Difesa : null;
            if (d == null || !d.Respinta || !Animazioni || d.DifesoFinoA >= Partita.SettimanaInCorso) return;
            _mappa.DifesaRespinta(d.Isolato, d.Fazione);
        }

        public void NuovaPartita()
        {
            ChiudiRegistro();
            _salvataggio?.Dispose();
            _salvataggio = null;
            Svuota();
        }

        private void Svuota()
        {
            _mappa.Svuota();
            Partita = null;
            Orologio = null;
            Cronaca = null;
            Storia = null;
            Crediti = null;
            Archi = null;
            NomiAbitanti = null;
            Versione++;
            if (_telecamera != null) _telecamera.Comandi = false;
            Fase = FaseGioco.Menu;
        }

        private void Update()
        {
            Schermo.OgniFotogramma(); // anche nel menu e a partita finita
            if (Fase != FaseGioco.InPartita) return;

            Keyboard tastiera = Keyboard.current;
            if (tastiera != null)
            {
                ContaITasti(tastiera); // T66
                bool ctrl = tastiera.ctrlKey.isPressed; // T66: Ctrl+1...5 richiama un gruppo ricordato
                if (tastiera.spaceKey.wasPressedThisFrame) Orologio.PausaORiprendi();
                if (!ctrl)
                {
                if (tastiera.digit1Key.wasPressedThisFrame || tastiera.numpad1Key.wasPressedThisFrame) Orologio.ImpostaVelocita(1);
                if (tastiera.digit2Key.wasPressedThisFrame || tastiera.numpad2Key.wasPressedThisFrame) Orologio.ImpostaVelocita(2);
                if (tastiera.digit3Key.wasPressedThisFrame || tastiera.numpad3Key.wasPressedThisFrame) Orologio.ImpostaVelocita(3);
                }
            }

            if (Orologio.Avanza(Time.deltaTime))
            {
                _salvataggio?.Scatto();
                _registro?.EsitoClic(Partita, _clic.Scatto(), false, Adesso, Orologio.Velocita); // T60: prima dello scatto
                _registro?.ClicDellaSettimana(Partita, Clic, Adesso, Orologio.Velocita); // T66
                Clic.Azzera();
                _registro?.Scatto(Partita, Adesso, Orologio.Velocita);
                Cronaca.Osserva(Partita);
                Storia.Osserva(Partita);
                Crediti.DopoLoScatto(Partita);
                LeggiArchi(true);
                _mappa.Aggiorna(DurataSfumatura());
                Versione++;
            }
            _mappa.Cammina = !Orologio.InPausa && Animazioni;
            _mappa.Animazioni = Animazioni;

            if (Orologio.Motivo == MotivoPausa.FinePartita) Finisci();
        }

        /// <summary>T66: ogni tasto premuto in partita, tranne Maiusc, Ctrl e Alt da soli.</summary>
        private void ContaITasti(Keyboard tastiera)
        {
            foreach (UnityEngine.InputSystem.Controls.KeyControl k in tastiera.allKeys)
            {
                if (k == null || !k.wasPressedThisFrame) continue;
                Key t = k.keyCode;
                if (t == Key.LeftShift || t == Key.RightShift || t == Key.LeftCtrl || t == Key.RightCtrl || t == Key.LeftAlt || t == Key.RightAlt)
                    continue;
                Clic.Tasto();
            }
        }

        // Uscita da Play o dal gioco: "interrotta" se la partita non era finita. Il registro scrive una volta sola.
        private void OnApplicationQuit()
        {
            ChiudiRegistro();
            _salvataggio?.Dispose();
        }

        private void OnDestroy()
        {
            ChiudiRegistro();
            _salvataggio?.Dispose();
            _sfocatura?.Dispose();
        }

        private void ChiudiRegistro()
        {
            if (_registro == null) return;
            if (Partita != null && !Clic.Vuoto) _registro.ClicDellaSettimana(Partita, Clic, Adesso, Orologio?.Velocita ?? 1); // T66
            Clic.Azzera();
            _registro.Chiudi(Partita, Adesso, Orologio?.Velocita ?? 1);
            _registro.Dispose();
            _registro = null;
        }

        private float DurataSfumatura() => Mappa.DurataTransizione / Orologio.Velocita;
    }
}
