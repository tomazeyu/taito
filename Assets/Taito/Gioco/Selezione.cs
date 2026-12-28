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
    /// </summary>
    [RequireComponent(typeof(Avvio), typeof(Mappa))]
    public sealed class Selezione : MonoBehaviour
    {
        /// <summary>Un clic destro che si sposta meno di cosi' (pixel) non e' un trascinamento: posa l'azione.</summary>
        public const float PixelClicDestro = 6f;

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

        public int? Abitante { get; private set; }
        public int? Isolato { get; private set; }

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

        public void SelezionaAbitante(int id) => Cambia(id, null);

        public void SelezionaIsolato(int id) => Cambia(null, id);

        public void Togli() => Cambia(null, null);

        private void Cambia(int? abitante, int? isolato)
        {
            if (Abitante == abitante && Isolato == isolato) return;
            Abitante = abitante;
            Isolato = isolato;
            Versione++;
            _mappa.Seleziona(abitante, isolato);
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
                if (Abitante.HasValue || Isolato.HasValue) Togli();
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
                    else Togli();
                }

                if (tastiera.f1Key.wasPressedThisFrame && _avvio.Fase == FaseGioco.InPartita) Guida?.ApriOChiudi();

                if (_avvio.Fase == FaseGioco.InPartita && !guidaAperta)
                    for (int i = 0; i < Tasti.Length; i++)
                        if (tastiera[Tasti[i]].wasPressedThisFrame)
                            Usa(ElencoAzioni.Tutte[i]);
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
                if (_destroPremuto.HasValue && Vector2.Distance(_destroPremuto.Value, PuntoMouse) < PixelClicDestro) Mano.Posa();
                _destroPremuto = null;
            }

            if (mouse.leftButton.wasPressedThisFrame && !sopraLInterfaccia)
            {
                if (Mano.Tipo.HasValue && _avvio.Fase == FaseGioco.InPartita) ClicConLaMano(p);
                else if (SottoAbitante.HasValue) SelezionaAbitante(SottoAbitante.Value);
                else if (SottoIsolato.HasValue && SottoLotto.HasValue && _avvio.Fase == FaseGioco.InPartita)
                {
                    SelezionaIsolato(SottoIsolato.Value);
                    LottoCliccato?.Invoke(SottoIsolato.Value, SottoLotto.Value);
                }
                else if (SottoIsolato.HasValue) SelezionaIsolato(SottoIsolato.Value);
                else Togli();
            }

            AggiornaLaMano();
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
