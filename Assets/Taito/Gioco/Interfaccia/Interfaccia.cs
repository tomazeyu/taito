using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// L'interfaccia in UI Toolkit (passo 5a): menu, barra in alto, pannelli a sinistra, scheda a destra,
    /// evento e fine partita. Legge lo stato e chiede azioni e scelte solo tramite Avvio (PuoFare, Esegui, Scegli).
    /// Si ridisegna quando cambia lo stato o la selezione; la barra si aggiorna a ogni fotogramma.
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
        private BarraInAlto _barra;
        private PannelloQuartiere _quartiere;
        private PannelloRivale _rivale;
        private AzioniSenzaBersaglio _libere;
        private readonly SchedaIsolato _schedaIsolato = new SchedaIsolato();
        private Menu _menu;
        private Label[] _numeri;

        private int _versione = -1, _versioneSelezione = -1;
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
            VisualElement sinistra = radice.Q("sinistra");

            _barra = new BarraInAlto(radice.Q("barra"), _avvio);
            _quartiere = new PannelloQuartiere(sinistra);
            _rivale = new PannelloRivale(sinistra);
            _libere = new AzioniSenzaBersaglio(sinistra);
            PannelloQuartiere.Legenda(sinistra);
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
                }

                _versione = -1;
            }

            if (_avvio.Fase == FaseGioco.Menu || _avvio.Partita == null) return;

            _barra.Aggiorna();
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
            _libere.Ridisegna(p, Fai);
            Scheda(p);
            FinestraEvento.Ridisegna(_evento, _avvio, _avvio.NomiAbitanti);
            _mappa.Evidenzia(_avvio.Orologio.Motivo == MotivoPausa.Evento ? p.EventoInAttesa?.Isolati : null);
            FineDellaPartita.Ridisegna(_fine, _avvio);
        }

        private void Scheda(Partita p)
        {
            if (_selezione.Abitante.HasValue)
            {
                SchedaAbitante.Ridisegna(_destra, p, _selezione.Abitante.Value, _avvio.NomiAbitanti, Fai);
            }
            else if (_selezione.Isolato.HasValue)
            {
                _schedaIsolato.Ridisegna(_destra, p, _selezione.Isolato.Value, Fai, RidisegnaOra);
            }
            else
            {
                _destra.Clear();
                _destra.Add(Testo("Che cosa puoi fare", "titolo"));
                _destra.Add(Testo(Frasi.Istruzioni, "piccolo"));
            }
        }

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
