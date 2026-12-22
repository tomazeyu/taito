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
    public sealed class Interfaccia : MonoBehaviour
    {
        private Avvio _avvio;
        private Selezione _selezione;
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

            VisualElement strato = radice.Q("numeri");
            _numeri = new Label[Rete.NumeroIsolati];
            for (int id = 0; id < _numeri.Length; id++)
            {
                _numeri[id] = Testo(id.ToString(), "numero-isolato");
                _numeri[id].pickingMode = PickingMode.Ignore;
                strato.Add(_numeri[id]);
            }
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
                if (inMenu) _menu.Apri();
                _versione = -1;
            }

            if (_avvio.Fase == FaseGioco.Menu || _avvio.Partita == null) return;

            _barra.Aggiorna();
            MettiNumeri();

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

        /// <summary>Il numero di ogni isolato sopra il suo blocco (in 5b si sposta sulla strada).</summary>
        private void MettiNumeri()
        {
            if (_camera == null) _camera = Camera.main;
            IPanel pannello = _documento.rootVisualElement.panel;
            if (_camera == null || pannello == null) return;

            for (int id = 0; id < _numeri.Length; id++)
            {
                Vector3 mondo = Mappa.CentroIsolato(id) + Vector3.up * Mappa.AltezzaBlocco;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, mondo, _camera);
                _numeri[id].style.left = punto.x - 15f;
                _numeri[id].style.top = punto.y - 12f;
            }
        }
    }
}
