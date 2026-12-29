using System;
using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Taito.Gioco
{
    /// <summary>
    /// Che cosa ha scelto il giocatore sulla mappa (un abitante o un isolato) e l'azione che ha in mano (T19).
    /// Senza azione in mano: clic sinistro per scegliere, Esc o un clic nel vuoto per togliere.
    /// Con un'azione in mano: il clic agisce sul bersaglio e non cambia la selezione; Esc, lo stesso tasto
    /// o un clic destro senza trascinare la posano. I clic sull'interfaccia non arrivano alla mappa.
    /// Targhe (T20): una persona sotto il mouse ha la precedenza; poi la targa vale come il suo isolato.
    /// Esc chiude prima la guida, poi posa l'azione, poi toglie la selezione; F1 apre e chiude la guida.
    /// Ogni azione passa da <see cref="Avvio.Esegui"/>, cosi' finisce nel registro.
    /// T66 «Prima chi, poi che cosa»: anche un gruppo di persone. Senza azione in mano il clic vale al rilascio: tenendo
    /// premuto e trascinando oltre <see cref="PixelLazo"/> si disegna un lazo, e al rilascio si scelgono le persone dentro.
    /// Maiusc: il clic aggiunge o toglie una persona, il lazo aggiunge, il clic su una targa (o su un isolato) aggiunge le sue
    /// persone. Con qualcuno scelto il tasto di un'azione da' l'ordine (lo decide l'interfaccia, <see cref="TastoConScelta"/>);
    /// Ctrl+1...5 richiama un gruppo ricordato.
    /// </summary>
    [RequireComponent(typeof(Avvio), typeof(Mappa))]
    public sealed class Selezione : MonoBehaviour
    {
        /// <summary>Un clic destro che si sposta meno di cosi' (pixel) non e' un trascinamento: posa l'azione.</summary>
        public const float PixelClicDestro = 6f;

        /// <summary>T66: il sinistro senza azione in mano che si sposta almeno di cosi' (pixel) comincia un lazo; meno, e' un clic.</summary>
        public const float PixelLazo = 6f;

        /// <summary>T66: un punto nuovo del lazo ogni tanti pixel.</summary>
        private const float PassoLazo = 3f;

        /// <summary>I tasti delle 13 azioni, nell'ordine di <see cref="ElencoAzioni.Tutte"/>: Z..N per A1-A6, R..P per B1-B7.</summary>
        public static readonly Key[] Tasti =
        {
            Key.Z, Key.X, Key.C, Key.V, Key.B, Key.N,
            Key.R, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P
        };

        public static readonly string[] NomiTasti = { "Z", "X", "C", "V", "B", "N", "R", "T", "Y", "U", "I", "O", "P" };

        private Avvio _avvio;
        private Mappa _mappa;
        private UIDocument _documento;
        private Camera _camera;
        private Vector2? _destroPremuto;
        private int _versionePartita = -1, _versioneMano = -1;
        private int? _sottoDisegnato;
        private bool _disegnati;
        private List<int> _bersagli = new List<int>();

        // T66: chi e' scelto (C# puro, Scelta), il lazo.
        private readonly Scelta _scelta = new Scelta();
        private int _versioneScelta;
        private readonly List<Vector2> _lazo = new List<Vector2>();
        private readonly List<int> _dentroIlLazo = new List<int>();
        private Vector2? _sinistroPremuto;
        private int? _premutoAbitante, _premutoIsolato, _premutoLotto;

        /// <summary>Una persona sola scelta (anche il gruppo che si e' ridotto a una).</summary>
        public int? Abitante => _scelta.Persona;

        public int? Isolato => _scelta.Isolato;

        /// <summary>T66: le persone scelte, nell'ordine in cui sono state scelte (vuoto se e' scelto un isolato o niente).</summary>
        public IReadOnlyList<int> Scelti => _scelta.Persone;

        /// <summary>T66: piu' di una persona scelta.</summary>
        public bool ConGruppo => _scelta.ConGruppo;

        /// <summary>T66: come e' stato scelto il gruppo (per il registro).</summary>
        public ComeScelto Come => _scelta.Come;

        /// <summary>T66: il gruppo richiamato tra i ricordati (l'interfaccia segna chi ormai ti segue).</summary>
        public bool Richiamato => _scelta.Richiamato;

        /// <summary>T66: aperta la scheda di una persona dal gruppo, il gruppo a cui tornare (vuoto se no).</summary>
        public IReadOnlyList<int> GruppoDiPrima => _scelta.GruppoDiPrima;

        /// <summary>T66: il lazo che si sta disegnando, in coordinate dello schermo (origine in basso); vuoto se non c'e'.</summary>
        public IReadOnlyList<Vector2> Lazo => _lazo;

        /// <summary>T66: chi c'e' dentro il lazo adesso.</summary>
        public IReadOnlyList<int> DentroIlLazo => _dentroIlLazo;

        /// <summary>T66: il tasto di un'azione con qualcuno scelto (e niente in mano): tipo e nome del tasto.</summary>
        public event Action<TipoAzione, string> TastoConScelta;

        /// <summary>Cresce a ogni cambio di selezione.</summary>
        public int Versione { get; private set; }

        /// <summary>L'azione in mano.</summary>
        public AzioneInMano Mano { get; } = new AzioneInMano();

        /// <summary>Lo stato dell'azione in mano, ricalcolato quando cambia la partita o la mano.</summary>
        public StatoMano StatoMano { get; private set; }

        /// <summary>In attesa: che cosa manca (tempo, crediti o uomini liberi).</summary>
        public MotivoRifiuto MotivoAttesa { get; private set; }

        /// <summary>Che cosa c'e' sotto il mouse sulla mappa (null sopra l'interfaccia o nel vuoto).</summary>
        public int? SottoAbitante { get; private set; }

        public int? SottoIsolato { get; private set; }

        /// <summary>Il mouse, in coordinate dello schermo (origine in basso).</summary>
        public Vector2 PuntoMouse { get; private set; }

        /// <summary>Parte 4: il lotto sotto il mouse (con <see cref="SottoIsolato"/>), se c'e'.</summary>
        public int? SottoLotto { get; private set; }

        /// <summary>Parte 4: clic su un lotto senza azione in mano: isolato e lotto.</summary>
        public event Action<int, int> LottoCliccato;

        /// <summary>Parte 4: Esc chiude prima questo (il menu del lotto), se risponde vero.</summary>
        public Func<bool> EscPrima { get; set; }

        /// <summary>L'isolato della targa sotto un punto del pannello, se c'e' (le targhe non prendono i clic da sole).</summary>
        public Func<Vector2, int?> TargaSotto { get; set; }

        /// <summary>La guida del giocatore: aperta, ferma i tasti delle azioni; Esc la chiude per prima.</summary>
        public GuidaGiocatore Guida { get; set; }

        /// <summary>Un clic non valido con l'azione in mano: l'interfaccia mostra il motivo sopra il bersaglio.</summary>
        public event Action<ClicMano> Rifiutato;

        /// <summary>T59: il primo clic su una Difesa respinta: l'isolato e la frase (serve un secondo clic).</summary>
        public event Action<int, string> DaConfermare;

        /// <summary>Fermento 2f: scelta la prima persona di Far incontrare.</summary>
        public event Action<int> PrimaPersonaScelta;

        private void Awake()
        {
            _avvio = GetComponent<Avvio>();
            _mappa = GetComponent<Mappa>();
            _documento = GetComponent<UIDocument>();
        }

        public void SelezionaAbitante(int id) => Dopo(() => _scelta.SoloPersona(id));

        public void SelezionaIsolato(int id) => Dopo(() => _scelta.SoloIsolato(id));

        public void Togli() => Dopo(_scelta.Niente);

        /// <summary>T66: sceglie queste persone (una sola: la sua scheda; nessuna: toglie la scelta).</summary>
        public void SelezionaGruppo(IEnumerable<int> ids, ComeScelto come, bool richiamato = false) =>
            Dopo(() => _scelta.Gruppo(ids, come, richiamato));

        /// <summary>T66 (Maiusc): aggiunge le persone a quelle scelte.</summary>
        public void AggiungiPersone(IEnumerable<int> ids, ComeScelto come) => Dopo(() => _scelta.Aggiungi(ids, come));

        /// <summary>T66 (Maiusc + clic): aggiunge o toglie una persona.</summary>
        public void AggiungiOTogli(int id) => Dopo(() => _scelta.AggiungiOTogli(id));

        /// <summary>T66: dal pannello del gruppo, la scheda di una persona, con il modo di tornare al gruppo.</summary>
        public void ApriDalGruppo(int id) => Dopo(() => _scelta.ApriDalGruppo(id));

        public void TornaAlGruppo() => Dopo(_scelta.TornaAlGruppo);

        /// <summary>Dopo un cambio della scelta: la versione e la mappa.</summary>
        private void Dopo(Action cambia)
        {
            cambia();
            if (_scelta.Versione == _versioneScelta) return;
            _versioneScelta = _scelta.Versione;
            Versione++;
            _mappa.Seleziona(Abitante, Isolato);
            _mappa.SelezionaGruppo(_scelta.Persone);
        }

        /// <summary>
        /// Pulsante della barra o tasto: le azioni senza bersaglio si fanno subito, le altre si prendono in mano
        /// (lo stesso tipo la posa).
        /// </summary>
        public void Usa(TipoAzione tipo)
        {
            Partita p = _avvio.Partita;
            if (p == null || _avvio.Fase != FaseGioco.InPartita) return;

            if (ElencoAzioni.SenzaBersaglioDa(tipo))
            {
                var azione = new Azione(IdFazione.Giocatore, tipo);
                if (p.PuoFare(azione) == MotivoRifiuto.Nessuno) _avvio.Esegui(azione);
                return;
            }

            Mano.Prendi(p, tipo);
        }

        /// <summary>Fermento 2f: Far incontrare dalla scheda della persona: resta da scegliere la seconda.</summary>
        public void IniziaIncontro(int prima)
        {
            Partita p = _avvio.Partita;
            if (p == null || _avvio.Fase != FaseGioco.InPartita) return;
            if (!Mano.PrendiConPrima(p, prima)) return;
            SelezionaAbitante(prima);
            PrimaPersonaScelta?.Invoke(prima);
        }

        private void Update()
        {
            if (_avvio.Fase == FaseGioco.Menu)
            {
                if (Scelti.Count > 0 || Isolato.HasValue) Togli();
                _sinistroPremuto = null;
                FineLazo();
                Mano.Posa();
                AggiornaLaMano();
                return;
            }

            Partita p = _avvio.Partita;
            if (_avvio.Fase != FaseGioco.InPartita) Mano.Posa();

            Keyboard tastiera = Keyboard.current;
            if (tastiera != null)
            {
                bool guidaAperta = Guida != null && Guida.Aperta;
                if (tastiera.escapeKey.wasPressedThisFrame)
                {
                    if (EscPrima?.Invoke() == true) { }
                    else if (guidaAperta) Guida.Chiudi();
                    else if (Mano.Prima.HasValue) Mano.TogliPrima();
                    else if (Mano.Tipo.HasValue) Mano.Posa();
                    else if (_lazo.Count > 0)
                    {
                        _sinistroPremuto = null;
                        FineLazo();
                    }
                    else Togli();
                }

                if (tastiera.f1Key.wasPressedThisFrame && _avvio.Fase == FaseGioco.InPartita) Guida?.ApriOChiudi();

                bool ctrl = tastiera.ctrlKey.isPressed;
                if (_avvio.Fase == FaseGioco.InPartita && !guidaAperta && !ctrl)
                    for (int i = 0; i < Tasti.Length; i++)
                        if (tastiera[Tasti[i]].wasPressedThisFrame)
                            Tasto(ElencoAzioni.Tutte[i], NomiTasti[i]);

                // T66: Ctrl+1...5 richiama un gruppo ricordato.
                if (_avvio.Fase == FaseGioco.InPartita && !guidaAperta && ctrl)
                {
                    Key[] cifre = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
                    Key[] tastierino = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };
                    for (int i = 0; i < cifre.Length; i++)
                        if (tastiera[cifre[i]].wasPressedThisFrame || tastiera[tastierino[i]].wasPressedThisFrame)
                            Richiama(i);
                }
            }

            UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null)
            {
                AggiornaLaMano();
                return;
            }

            PuntoMouse = mouse.position.ReadValue();
            bool sopraLInterfaccia = SopraLInterfaccia(PuntoMouse);
            Guarda(sopraLInterfaccia);

            // Clic destro senza trascinare: posa l'azione. Il trascinamento resta alla telecamera.
            if (mouse.rightButton.wasPressedThisFrame) _destroPremuto = sopraLInterfaccia ? null : PuntoMouse;
            if (mouse.rightButton.wasReleasedThisFrame)
            {
                if (_destroPremuto.HasValue && Vector2.Distance(_destroPremuto.Value, PuntoMouse) < PixelClicDestro)
                {
                    if (_avvio.Fase == FaseGioco.InPartita) _avvio.Clic.SullaMappa(); // T66
                    Mano.Posa();
                }
                _destroPremuto = null;
            }

            if (mouse.leftButton.wasPressedThisFrame && !sopraLInterfaccia)
            {
                if (_avvio.Fase == FaseGioco.InPartita) _avvio.Clic.SullaMappa(); // T66
                if (Mano.Tipo.HasValue && _avvio.Fase == FaseGioco.InPartita) ClicConLaMano(p);
                else
                {
                    // T66: il clic vale al rilascio, perche' trascinando si disegna il lazo.
                    _sinistroPremuto = PuntoMouse;
                    _premutoAbitante = SottoAbitante;
                    _premutoIsolato = SottoIsolato;
                    _premutoLotto = SottoLotto;
                    FineLazo();
                }
            }

            if (_sinistroPremuto.HasValue) Trascina(mouse, p);
            AggiornaLaMano();
        }

        /// <summary>T66: il sinistro tenuto premuto senza azione in mano: lazo o, al rilascio, clic.</summary>
        private void Trascina(UnityEngine.InputSystem.Mouse mouse, Partita p)
        {
            Vector2 inizio = _sinistroPremuto.Value;
            if (mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)
            {
                if (_lazo.Count == 0 && _avvio.Fase == FaseGioco.InPartita && Vector2.Distance(inizio, PuntoMouse) >= PixelLazo)
                    _lazo.Add(inizio);
                if (_lazo.Count > 0 && Vector2.Distance(_lazo[_lazo.Count - 1], PuntoMouse) >= PassoLazo)
                {
                    _lazo.Add(PuntoMouse);
                    CalcolaDentro();
                }

                return;
            }

            Keyboard tastiera = Keyboard.current;
            bool maiusc = tastiera != null && tastiera.shiftKey.isPressed;
            _sinistroPremuto = null;
            if (_lazo.Count > 0)
            {
                if (_lazo.Count > 2) CalcolaDentro();
                var dentro = new List<int>(_dentroIlLazo);
                FineLazo();
                if (maiusc) AggiungiPersone(dentro, ComeScelto.Lazo);
                else SelezionaGruppo(dentro, ComeScelto.Lazo);
                return;
            }

            ClicAlRilascio(p, maiusc);
        }

        /// <summary>T66: il clic sinistro senza azione in mano, su quello che c'era sotto quando e' stato premuto.</summary>
        private void ClicAlRilascio(Partita p, bool maiusc)
        {
            bool inPartita = _avvio.Fase == FaseGioco.InPartita;
            if (maiusc && inPartita && p != null)
            {
                if (_premutoAbitante.HasValue) AggiungiOTogli(_premutoAbitante.Value);
                else if (_premutoIsolato.HasValue && !_premutoLotto.HasValue)
                    AggiungiPersone(PersoneDellIsolato(p, _premutoIsolato.Value), ComeScelto.Isolato);
                if (_premutoAbitante.HasValue || (_premutoIsolato.HasValue && !_premutoLotto.HasValue)) return;
            }

            if (_premutoAbitante.HasValue) SelezionaAbitante(_premutoAbitante.Value);
            else if (_premutoIsolato.HasValue && _premutoLotto.HasValue && inPartita)
            {
                SelezionaIsolato(_premutoIsolato.Value);
                LottoCliccato?.Invoke(_premutoIsolato.Value, _premutoLotto.Value);
            }
            else if (_premutoIsolato.HasValue) SelezionaIsolato(_premutoIsolato.Value);
            else Togli();
        }

        public static List<int> PersoneDellIsolato(Partita p, int isolato)
        {
            var ids = new List<int>();
            foreach (Abitante a in p.Quartiere.Isolati[isolato].Abitanti) ids.Add(a.Id);
            return ids;
        }

        private void FineLazo()
        {
            _lazo.Clear();
            _dentroIlLazo.Clear();
        }

        /// <summary>T66: chi ha i piedi dentro il contorno del lazo, sullo schermo.</summary>
        private void CalcolaDentro()
        {
            _dentroIlLazo.Clear();
            if (_camera == null) _camera = Camera.main;
            if (_camera == null || _lazo.Count < 3) return;
            var contorno = new List<(float, float)>(_lazo.Count);
            foreach (Vector2 v in _lazo) contorno.Add((v.x, v.y));
            foreach (int id in _mappa.IdPersone)
            {
                Vector3 punto = _camera.WorldToScreenPoint(_mappa.PiediDellaPedina(id));
                if (punto.z <= 0f) continue;
                if (Scelta.Dentro(contorno, punto.x, punto.y)) _dentroIlLazo.Add(id);
            }

            _dentroIlLazo.Sort();
        }

        /// <summary>
        /// T66: il tasto di un'azione. Con un'azione in mano, con niente scelto e per le azioni senza bersaglio, come prima
        /// (la prende in mano o la fa subito); con qualcuno scelto, decide l'interfaccia.
        /// </summary>
        private void Tasto(TipoAzione tipo, string nome)
        {
            bool scelta = Scelti.Count > 0 || Isolato.HasValue;
            if (Mano.Tipo.HasValue || !scelta || ElencoAzioni.SenzaBersaglioDa(tipo) || TastoConScelta == null)
            {
                Usa(tipo);
                return;
            }

            TastoConScelta.Invoke(tipo, nome);
        }

        /// <summary>T66: Ctrl+1...5: il gruppo ricordato.</summary>
        public void Richiama(int indice)
        {
            GruppiRicordati gruppi = _avvio.Gruppi;
            if (gruppi == null || indice < 0 || indice >= gruppi.Quanti) return;
            SelezionaGruppo(gruppi.Tutti[indice], ComeScelto.Ricordato, true);
        }

        /// <summary>Il bersaglio sotto il mouse: si agisce (sempre tramite Avvio.Esegui) o si dice perche' no.</summary>
        private void ClicConLaMano(Partita p)
        {
            if (!SottoAbitante.HasValue && !SottoIsolato.HasValue) return;
            ClicMano clic = Mano.Clic(p, SottoAbitante, SottoAbitante.HasValue ? null : SottoIsolato, Time.unscaledTimeAsDouble);
            if (clic == null || clic.Ignorato) return;
            if (clic.PrimaScelta)
            {
                SelezionaAbitante(clic.Id);
                PrimaPersonaScelta?.Invoke(clic.Id);
                return;
            }

            if (clic.Azione != null)
            {
                if (_avvio.DaConfermare(clic.Azione) is string avviso) // T59: Difesa respinta, serve un secondo clic
                {
                    DaConfermare?.Invoke(clic.Id, avviso);
                    return;
                }

                EsitoAzione esito = _avvio.Esegui(clic.Azione);
                if (!esito.Fatta) Rifiutato?.Invoke(clic with { Azione = null, Motivo = esito.Motivo });
                return;
            }

            Rifiutato?.Invoke(clic);
        }

        /// <summary>Che cosa c'e' sotto il mouse.</summary>
        private void Guarda(bool sopraLInterfaccia)
        {
            SottoAbitante = null;
            SottoIsolato = null;
            SottoLotto = null;
            if (sopraLInterfaccia) return;

            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;

            Ray raggio = _camera.ScreenPointToRay(PuntoMouse);
            bool eAbitante = false;
            int id = -1;
            bool colpito = Physics.Raycast(raggio, out RaycastHit colpo, 500f) && _mappa.Trova(colpo.collider, out eAbitante, out id);
            if (colpito && eAbitante)
            {
                SottoAbitante = id;
                return;
            }

            IPanel pannello = _documento != null ? _documento.rootVisualElement?.panel : null;
            int? targa = pannello == null ? null : TargaSotto?.Invoke(RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(PuntoMouse.x, Screen.height - PuntoMouse.y)));
            if (targa.HasValue) SottoIsolato = targa;
            else if (colpito)
            {
                SottoIsolato = id;
                if (_mappa.TrovaLotto(colpo.collider, out _, out int lotto)) SottoLotto = lotto;
            }
        }

        /// <summary>
        /// Quando cambia la partita o la mano: la mano si posa da sola se serve (evento, fine, niente bersagli),
        /// poi stato e bersagli. Bordi gialli sui bersagli validi solo quando l'azione e' attiva.
        /// </summary>
        private void AggiornaLaMano()
        {
            Partita p = _avvio.Partita;
            bool cambiata = _avvio.Versione != _versionePartita || Mano.Versione != _versioneMano;
            if (cambiata)
            {
                if (p != null && _avvio.Fase == FaseGioco.InPartita) Mano.Controlla(p);
                MotivoRifiuto motivo = MotivoRifiuto.Nessuno;
                StatoMano = p == null ? StatoMano.Vuota : Mano.Stato(p, out motivo, _bersagli);
                MotivoAttesa = motivo;
                _versionePartita = _avvio.Versione;
                _versioneMano = Mano.Versione;
            }

            if (StatoMano != StatoMano.Attiva)
            {
                if (_disegnati) _mappa.MostraBersagli(null, null, null);
                _disegnati = false;
                return;
            }

            TipoAzione tipo = Mano.Tipo.Value;
            bool suIsolato = ElencoAzioni.SuIsolatoDa(tipo);
            int? sotto = suIsolato
                ? SottoIsolato ?? (SottoAbitante.HasValue ? p.Quartiere.Abitanti[SottoAbitante.Value].Isolato : (int?)null)
                : SottoAbitante;
            if (sotto.HasValue && !_bersagli.Contains(sotto.Value)) sotto = null;
            if (!cambiata && _disegnati && sotto == _sottoDisegnato) return;

            _sottoDisegnato = sotto;
            _disegnati = true;
            if (suIsolato) _mappa.MostraBersagli(null, _bersagli, sotto);
            else _mappa.MostraBersagli(_bersagli, null, sotto);
        }

        /// <summary>Vero se sotto il puntatore c'e' un elemento dell'interfaccia che riceve i clic.</summary>
        private bool SopraLInterfaccia(Vector2 schermo)
        {
            IPanel pannello = _documento != null ? _documento.rootVisualElement?.panel : null;
            if (pannello == null) return false;

            Vector2 punto = RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(schermo.x, Screen.height - schermo.y));
            VisualElement sotto = pannello.Pick(punto);
            return sotto != null && sotto != pannello.visualTree;
        }
    }
}
