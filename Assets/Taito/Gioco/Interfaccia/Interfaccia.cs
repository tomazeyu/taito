using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// L'interfaccia in UI Toolkit (passo 5a, T19): menu, barra in alto, evento e pannelli a sinistra, scheda a destra,
    /// barra delle azioni in basso, riga dell'azione in mano e riquadro sulla mappa, fine partita al centro.
    /// Legge lo stato e chiede azioni e scelte solo tramite Avvio (PuoFare, Esegui, Scegli).
    /// Si ridisegna quando cambia lo stato o la selezione; le barre si aggiornano a ogni fotogramma.
    /// </summary>
    [RequireComponent(typeof(Avvio), typeof(UIDocument), typeof(Selezione))]
    [RequireComponent(typeof(Mappa))]
    public sealed class Interfaccia : MonoBehaviour
    {
        private Avvio _avvio;
        private Selezione _selezione;
        private Mappa _mappa;
        private ReazioniVisibili _reazioni;
        private UIDocument _documento;
        private Camera _camera;

        private VisualElement _gioco, _destra, _evento, _fine;
        private Label _rigaMano;
        private BarraInAlto _barra;
        private BarraAzioni _azioni;
        private Suggerimento _suggerimento;
        private RiquadroMappa _riquadro;
        private PannelloQuartiere _quartiere;
        private PannelloRivale _rivale;
        private readonly SchedaIsolato _schedaIsolato = new SchedaIsolato();
        private Menu _menu;
        private Label[] _numeri;

        private int _versione = -1, _versioneSelezione = -1;
        private int _versioneRiquadro = -1, _versioneManoRiquadro = -1;
        private int? _sottoAbitante, _sottoIsolato;
        private MotivoPausa _motivo;
        private FaseGioco? _fase;

        private void Awake()
        {
            _avvio = GetComponent<Avvio>();
            _selezione = GetComponent<Selezione>();
            _mappa = GetComponent<Mappa>();
            _documento = GetComponent<UIDocument>();
        }

        private void Start()
        {
            VisualElement radice = _documento.rootVisualElement;
            radice.pickingMode = PickingMode.Ignore;

            _gioco = radice.Q("gioco");
            _destra = radice.Q("destra");
            _evento = radice.Q("evento");
            _fine = radice.Q("fine");
            _rigaMano = radice.Q<Label>("riga-mano");
            VisualElement sinistra = radice.Q("sinistra-contenuto");
            VisualElement sopra = radice.Q("sopra");

            _suggerimento = new Suggerimento(sopra);
            _riquadro = new RiquadroMappa(sopra);
            _barra = new BarraInAlto(radice.Q("barra"), _avvio);
            _azioni = new BarraAzioni(radice.Q("azioni"), _avvio, _selezione, _suggerimento);
            _quartiere = new PannelloQuartiere(sinistra);
            _rivale = new PannelloRivale(sinistra);
            _selezione.Rifiutato += Rifiuto;
            _menu = new Menu(radice.Q("menu"), _avvio);
            _reazioni = new ReazioniVisibili(radice.Q("reazioni"), _mappa);
            _avvio.DopoUnaMossa += Reagisci;

            VisualElement strato = radice.Q("numeri");
            _numeri = new Label[Rete.NumeroIsolati];
            for (int id = 0; id < _numeri.Length; id++)
            {
                _numeri[id] = Testo(id.ToString(), "numero-isolato");
                _numeri[id].style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
                _numeri[id].pickingMode = PickingMode.Ignore;
                strato.Add(_numeri[id]);
            }
        }

        private void OnDestroy()
        {
            if (_avvio != null) _avvio.DopoUnaMossa -= Reagisci;
            if (_selezione != null) _selezione.Rifiutato -= Rifiuto;
        }

        /// <summary>Un clic non valido con l'azione in mano: il motivo sopra il bersaglio, come le reazioni.</summary>
        private void Rifiuto(ClicMano clic)
        {
            Partita p = _avvio.Partita;
            if (p == null || !_selezione.Mano.Tipo.HasValue) return;
            _reazioni.Mostra(new Reazione(clic.SuAbitante, clic.Id, Frasi.RifiutoAzione(_selezione.Mano.Tipo.Value, clic.Motivo, p)));
        }

        private void Reagisci(Risorse prima, System.Collections.Generic.List<Reazione> reazioni)
        {
            foreach (Reazione reazione in reazioni) _reazioni.Mostra(reazione);
            _barra.Differenze(prima, _avvio.Partita, _reazioni);
        }

        private void Update()
        {
            if (_menu == null) return;

            if (_fase != _avvio.Fase)
            {
                _fase = _avvio.Fase;
                bool inMenu = _fase == FaseGioco.Menu;
                _menu.Mostra(inMenu);
                Mostra(_gioco, !inMenu);
                foreach (Label numero in _numeri) Mostra(numero, !inMenu);
                if (inMenu)
                {
                    _menu.Apri();
                    _reazioni.Svuota();
                    _riquadro.Nascondi();
                    _suggerimento.Chiudi();
                }

                _versione = -1;
            }

            if (_avvio.Fase == FaseGioco.Menu || _avvio.Partita == null) return;

            _barra.TempoPrevisto = _selezione.StatoMano == StatoMano.Attiva ? _avvio.Partita.CostoDi(_selezione.Mano.Tipo.Value).Tempo : 0;
            _barra.Aggiorna();
            _azioni.Aggiorna();
            _suggerimento.Aggiorna();
            RigaMano();
            Riquadro();
            MettiNumeri();
            if (_camera != null) _reazioni.Aggiorna(Time.unscaledDeltaTime, _camera, _documento.rootVisualElement.panel);

            MotivoPausa motivo = _avvio.Orologio.Motivo;
            if (_versione == _avvio.Versione && _versioneSelezione == _selezione.Versione && _motivo == motivo) return;
            _versione = _avvio.Versione;
            _versioneSelezione = _selezione.Versione;
            _motivo = motivo;
            Ridisegna();
        }

        /// <summary>Per gli strumenti: ridisegna subito, senza aspettare il fotogramma dopo.</summary>
        public void RidisegnaOra() => _versione = -1;

        private void Ridisegna()
        {
            Partita p = _avvio.Partita;
            _quartiere.Ridisegna(p);
            _rivale.Ridisegna(p);
            Scheda(p);
            FinestraEvento.Ridisegna(_evento, _avvio, _avvio.NomiAbitanti);
            _mappa.Evidenzia(_avvio.Orologio.Motivo == MotivoPausa.Evento ? p.EventoInAttesa?.Isolati : null);
            FineDellaPartita.Ridisegna(_fine, _avvio);
        }

        private void Scheda(Partita p)
        {
            if (_selezione.Abitante.HasValue)
            {
                SchedaAbitante.Ridisegna(_destra, p, _selezione.Abitante.Value, _avvio.NomiAbitanti, Fai, _suggerimento);
            }
            else if (_selezione.Isolato.HasValue)
            {
                _schedaIsolato.Ridisegna(_destra, p, _selezione.Isolato.Value, Fai, RidisegnaOra, _suggerimento);
            }
            else
            {
                // Senza selezione: come si gioca e i colori delle pedine.
                _destra.Clear();
                _destra.Add(Testo(Frasi.ComeSiGioca, "titolo"));
                _destra.Add(Testo(Frasi.Istruzioni, "piccolo"));
                PannelloQuartiere.Legenda(_destra);
            }
        }

        /// <summary>La riga in alto sulla mappa: come si usa l'azione in mano, o perche' e' in attesa.</summary>
        private void RigaMano()
        {
            TipoAzione? tipo = _selezione.Mano.Tipo;
            Mostra(_rigaMano, tipo.HasValue);
            if (!tipo.HasValue) return;
            bool attesa = _selezione.StatoMano == StatoMano.InAttesa;
            _rigaMano.text = attesa ? Frasi.InAttesa(tipo.Value, _selezione.MotivoAttesa) : Frasi.ComeUsare(tipo.Value);
            _rigaMano.EnableInClassList("attesa", attesa);
        }

        /// <summary>Il riquadro vicino al mouse: chi c'e' sotto e, con un'azione in mano, che cosa farebbe.</summary>
        private void Riquadro()
        {
            IPanel pannello = _documento.rootVisualElement.panel;
            int? abitante = _selezione.SottoAbitante, isolato = _selezione.SottoIsolato;
            if (pannello == null || (!abitante.HasValue && !isolato.HasValue))
            {
                _riquadro.Nascondi();
                _sottoAbitante = _sottoIsolato = null;
                return;
            }

            Vector2 schermo = _selezione.PuntoMouse;
            Vector2 punto = RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(schermo.x, Screen.height - schermo.y));
            bool uguale = abitante == _sottoAbitante && isolato == _sottoIsolato && _versioneRiquadro == _avvio.Versione
                          && _versioneManoRiquadro == _selezione.Mano.Versione;
            if (!uguale)
            {
                _sottoAbitante = abitante;
                _sottoIsolato = isolato;
                _versioneRiquadro = _avvio.Versione;
                _versioneManoRiquadro = _selezione.Mano.Versione;
                _ultimaDescrizione = DescriviBersaglio.Di(_avvio.Partita, abitante, isolato, _avvio.NomiAbitanti, _selezione.Mano.Tipo);
            }

            _riquadro.Mostra(_ultimaDescrizione, punto);
        }

        private Descrizione _ultimaDescrizione;

        private void Fai(Azione azione) => _avvio.Esegui(azione);

        /// <summary>Quanto il numero sta fuori dallo spigolo del blocco, sulla strada.</summary>
        public const float NumeroFuoriDalBlocco = 0.35f;

        /// <summary>
        /// Il numero di ogni isolato sulla strada, davanti allo spigolo piu' vicino alla telecamera:
        /// segue la rotazione e non copre le pedine.
        /// </summary>
        private void MettiNumeri()
        {
            if (_camera == null) _camera = Camera.main;
            IPanel pannello = _documento.rootVisualElement.panel;
            if (_camera == null || pannello == null) return;

            Vector3 verso = -_camera.transform.forward;
            float sx = verso.x >= 0 ? 1f : -1f, sz = verso.z >= 0 ? 1f : -1f;
            float fuori = Mappa.LatoBlocco / 2f + NumeroFuoriDalBlocco;
            var spigolo = new Vector3(sx * fuori, 0.02f, sz * fuori);

            for (int id = 0; id < _numeri.Length; id++)
            {
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, Mappa.CentroIsolato(id) + spigolo, _camera);
                _numeri[id].style.left = punto.x;
                _numeri[id].style.top = punto.y;
            }
        }
    }
}
