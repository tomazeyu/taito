using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// L'interfaccia in UI Toolkit (passo 5a, T19): menu, barra in alto, evento e pannelli a sinistra, scheda a destra,
    /// barra delle azioni in basso, riga dell'azione in mano e riquadro sulla mappa, fine partita al centro.
    /// Passo B (T20): targhe degli isolati al posto dei numeri, cronaca nella colonna sinistra, guida del giocatore.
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
        private IconeMosseDelRivale _iconeMosse; // T58
        private SegniSullaMappa _segni; // T59: freccia dell'informatore e rombi che si spiegano
        private LineeDelleTarghe _lineeTarghe; // T59: ogni targa legata al suo isolato
        private ArchiEFumetti _archi;
        private Partita _partitaArchi;
        private UIDocument _documento;
        private Camera _camera;

        private VisualElement _gioco, _destra, _evento, _fine;
        private Label _rigaMano;
        private AvvisoDelConto _conto;
        private AvvisoElezioni _elezioni;
        private AnteprimaSullaMappa _anteprima;
        private Label _stipendi;
        private BarraInAlto _barra;
        private BarraAzioni _azioni;
        private Suggerimento _suggerimento;
        private RiquadroMappa _riquadro;
        private PannelloQuartiere _quartiere;
        private PannelloRivale _rivale;
        private PannelloCronaca _cronaca;
        private GuidaGiocatore _guida;
        private VisualElement _centro;
        private readonly SchedaIsolato _schedaIsolato = new SchedaIsolato();
        private Menu _menu;
        private Targa[] _targhe;

        /// <summary>T48: la colonna di destra che si apre e si chiude.</summary>
        private PannelloDestro _pannello;
        private VisualElement _sinistra;
        private string _schedaDisegnata;

        /// <summary>T35: i cartellini dei cantieri. Parte 1: la striscia delle viste e quello che disegnano sulla mappa.</summary>
        private Label[] _cartellini;
        private StrisciaViste _viste;
        private StratoViste _strato;
        private Vista _vistaTarghe;
        private PrimaVoce _primaVoce;

        /// <summary>Parte 4: il menu dei lotti e il pannello Bilancio.</summary>
        private SchedaLotto _menuLotto;

        /// <summary>Fermento 6a-6c: obiettivo guidato, avvisi, grafici.</summary>
        private RiquadroObiettivo _obiettivo;
        private PannelloAvvisi _avvisi;
        private PannelloGrafici _grafici;
        private readonly UditoDellaPartita _udito = new UditoDellaPartita();
        private PannelloBilancio _bilancio;
        private int? _isolatoMenu;

        /// <summary>T66 «Prima chi, poi che cosa»: il gruppo, la colonna senza scelta, il lazo, i segni e i numeri del gruppo.</summary>
        private PannelloGruppo _pannelloGruppo;
        private ColonnaSenzaScelta _colonna;
        private LazoSullaMappa _lazo;
        private SegniDelGruppo _segniGruppo;
        private NumeriDelGruppo _numeriGruppo;
        private NumeriDellOrdine _numeriOrdine; // ritocco: dopo un ordine a piu' di 3 persone solo i numeri
        private Label _esitoOrdine;
        private float _esitoFinoA;
        private Gruppo.Conto _contoPuntato;
        private VisualElement _barraAzioni;
        private TipoAzione? _indicataDisegnata;

        /// <summary>T66: il tasto premuto una volta con un isolato scelto: si aspetta il secondo.</summary>
        private sealed class Armato
        {
            public TipoAzione Tipo;
            public string Tasto;
            public int Isolato;
            public int VersionePartita, VersioneSelezione;
            public string Testo;
            public Gruppo.Conto Conto;
        }

        private Armato _armato;

        /// <summary>T66: archi e reazioni di un ordine a un gruppo, scaglionati: quando e che cosa.</summary>
        private readonly List<(float Quando, System.Action Fai)> _coda = new List<(float, System.Action)>();

        /// <summary>Dove stanno le targhe in questo fotogramma: i fumetti cercano di non coprirle (T25).</summary>
        private readonly List<Rect> _riquadriTarghe = new List<Rect>();
        private int _versioneTarghe = -1;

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
            // T33: una copia del pannello, perche' l'adattamento cambia con la forma della finestra e l'asset non va toccato.
            _documento.panelSettings = Instantiate(_documento.panelSettings);
        }

        /// <summary>T33: sotto il 16:9 il pannello segue la larghezza, cosi' l'interfaccia ci sta sempre tutta.</summary>
        private void Adatta()
        {
            float adattamento = ModoSchermo.Adattamento(Screen.width, Screen.height);
            PanelSettings pannello = _documento.panelSettings;
            if (pannello != null && !Mathf.Approximately(pannello.match, adattamento)) pannello.match = adattamento;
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
            _pannello = new PannelloDestro(_destra, radice.Q("corpo"), _suggerimento) { Cambiato = RidisegnaOra };
            _sinistra = radice.Q("sinistra");
            _riquadro = new RiquadroMappa(sopra);
            _barra = new BarraInAlto(radice.Q("barra"), _avvio, _suggerimento);
            _barraAzioni = radice.Q("azioni");
            _azioni = new BarraAzioni(_barraAzioni, _avvio, _selezione, _suggerimento);
            _quartiere = new PannelloQuartiere(sinistra);
            _rivale = new PannelloRivale(sinistra, SelezionaIsolato, Fai, _suggerimento, PrendiMossa, () => _avvio.NomiAbitanti, // rivale vivo 4; T59
                m => _avvio.ClicSuPannello(ClicNeiPannelli.CosaPossoFare, m.Riga, m.Tipo, m.Isolato)); // T60
            _cronaca = new PannelloCronaca(sinistra, SelezionaIsolato);
            _conto = new AvvisoDelConto(radice.Q("riga-mano-contenitore"), SelezionaIsolato);
            _elezioni = new AvvisoElezioni(radice.Q("riga-mano-contenitore"));
            _stipendi = Testo("", "avviso-stipendi");
            radice.Q("riga-mano-contenitore").Add(_stipendi);
            Mostra(_stipendi, false);
            _centro = radice.Q("centro");
            _guida = new GuidaGiocatore(sopra, _avvio);
            _selezione.Guida = _guida;
            _azioni.ApriGuida = tipo => _guida.Apri(tipo);
            _azioni.Fai = Fai;
            // Parte 1: la striscia delle viste sopra la mappa (al posto del pulsante Qualita'), domanda e legenda.
            _viste = new StrisciaViste(radice.Q("riga-mano-contenitore"), _rigaMano, radice.Q("centro"), _suggerimento,
                () => _avvio.Partita, ScegliVista);
            _strato = new StratoViste(_suggerimento);
            VisualElement numeri = radice.Q("numeri");
            numeri.parent.Insert(numeri.parent.IndexOf(numeri), _strato); // sotto le targhe
            _primaVoce = new PrimaVoce(radice.Q("centro"));
            // Parte 4: bilancio in cima alla colonna di sinistra, menu dei lotti sopra la mappa.
            _bilancio = new PannelloBilancio(sinistra, SelezionaIsolato);
            _barra.ApriBilancio = ApriBilancio;
            // Fermento 6: avvisi sopra il bilancio, obiettivo sulla mappa, grafici sopra tutto.
            _avvisi = new PannelloAvvisi(sinistra, SelezionaIsolato, () => { if (!_bilancio.Aperto) ApriBilancio(); },
                a =>
                {
                    _avvio.ClicSuPannello(ClicNeiPannelli.DaGuardare, a.Testo, null, a.Isolato >= 0 ? a.Isolato : (int?)null); // T60
                    // T64: il poliziotto da denunciare mette in mano l'azione, sul posto di polizia.
                    if (a.Tipo == TipoAvviso.PoliziottoDaDenunciare && _selezione.Mano.Tipo != TipoAzione.DenunciareIlPoliziotto)
                        _selezione.Usa(TipoAzione.DenunciareIlPoliziotto);
                }, Fai, _suggerimento);
            _obiettivo = new RiquadroObiettivo(radice.Q("centro"));
            _grafici = new PannelloGrafici(sopra, _avvio);
            // Fermento 0.2: il menu del lotto nella colonna di destra, al posto della scheda.
            _menuLotto = new SchedaLotto(Fai, RidisegnaOra, _suggerimento, () => _avvio.NomiAbitanti);
            _selezione.LottoCliccato += ApriMenuLotto;
            _schedaIsolato.ApriLotto = ApriMenuLottoSullaMappa;
            _selezione.EscPrima = () =>
            {
                if (_grafici.Chiudi()) return true;
                if (_armato != null) // T66
                {
                    _armato = null;
                    return true;
                }

                if (_colonna != null && _colonna.TutteAperte)
                {
                    _colonna.ChiudiTutte();
                    return true;
                }

                if (!_menuLotto.Aperta) return false;
                _menuLotto.Chiudi();
                RidisegnaOra();
                return true;
            };
            // T33: tutto schermo o finestra, accanto alla guida.
            Button schermo = Pulsante("", () => _avvio.Schermo.Cambia(), "velocita", "pulsante-schermo", "pulsante-icona");
            schermo.Add(new IconaSchermo(() => _avvio.Schermo.TuttoSchermo));
            _suggerimento.Collega(schermo, () => Frasi.PulsanteSchermo(_avvio.Schermo.TuttoSchermo, Schermo.Attivo));
            radice.Q("barra").Add(schermo);
            // T48: grafici e salva ed esci con l'icona, come tutto schermo: le parole coprivano Notorieta' e Sospetto.
            Button grafici = Pulsante("", _grafici.ApriOChiudi, "velocita", "pulsante-grafici", "pulsante-icona");
            grafici.Add(new IconaBarra(IconaBarra.Disegno.Grafici));
            _suggerimento.Collega(grafici, () => $"{Frasi.PulsanteGrafici} (F10)\n{Frasi.SpiegaGrafici}");
            radice.Q("barra").Add(grafici);
            Button esci = Pulsante("", () => _avvio.SalvaEdEsci(), "velocita", "pulsante-esci", "pulsante-icona"); // fermento 6d
            esci.Add(new IconaBarra(IconaBarra.Disegno.SalvaEdEsci));
            _suggerimento.Collega(esci, () => $"{Frasi.PulsanteSalvaEdEsci}\n{Frasi.SpiegaSalvaEdEsci}");
            radice.Q("barra").Add(esci);
            Button guida = Pulsante("?", _guida.ApriOChiudi, "velocita", "pulsante-guida");
            _suggerimento.Collega(guida, () => Frasi.TitoloGuida + " (F1)");
            radice.Q("barra").Add(guida);
            // T66: gruppo, colonna senza scelta, «Tutte le azioni», lazo, segni e numeri del gruppo, esito dell'ordine.
            _pannelloGruppo = new PannelloGruppo(_avvio, _selezione, _suggerimento, Fai)
            {
                Ordina = (tipo, chi) => DaiOrdine(tipo, chi, _selezione.ConGruppo ? _selezione.Come : ComeScelto.Isolato),
                Punta = conto => _contoPuntato = conto,
                Ridisegna = RidisegnaOra
            };
            _colonna = new ColonnaSenzaScelta(_avvio, _selezione, _suggerimento, Fai, _pannelloGruppo)
            {
                Ridisegna = RidisegnaOra,
                ApriGuida = tipo => _guida.Apri(tipo)
            };
            _schedaIsolato.PersoneDellIsolato = (dove, p, id) =>
                _pannelloGruppo.Disegna(dove, p, Selezione.PersoneDellIsolato(p, id), _avvio.NomiAbitanti, true);
            _selezione.TastoConScelta += TastoConScelta;
            _avvio.DopoUnGruppo += DopoUnGruppo;
            _lazo = new LazoSullaMappa();
            radice.Q("reazioni").Add(_lazo);
            _segniGruppo = new SegniDelGruppo(radice.Q("numeri"), _mappa);
            _numeriGruppo = new NumeriDelGruppo(radice.Q("reazioni"), _mappa);
            _numeriOrdine = new NumeriDellOrdine(radice.Q("reazioni"), _mappa);
            _esitoOrdine = Testo("", "esito-ordine");
            _esitoOrdine.pickingMode = PickingMode.Ignore;
            radice.Q("riga-mano-contenitore").Add(_esitoOrdine);
            Mostra(_esitoOrdine, false);
            // T66: i clic sull'interfaccia, per il registro (quelli sulla mappa li conta la selezione).
            radice.RegisterCallback<PointerDownEvent>(_ =>
            {
                if (_avvio.Fase == FaseGioco.InPartita) _avvio.Clic.SullInterfaccia();
            }, TrickleDown.TrickleDown);
            // L'azione indicata dall'obiettivo pulsa anche nella colonna (come nella barra).
            _destra.schedule.Execute(() =>
            {
                _pannello.Contenuto.ToggleInClassList("pulsa");
            }).Every(450);

            _selezione.Rifiutato += Rifiuto;
            _selezione.DaConfermare += DaConfermare;
            _selezione.PrimaPersonaScelta += PrimaPersona;
            _menu = new Menu(radice.Q("menu"), _avvio);
            _reazioni = new ReazioniVisibili(radice.Q("reazioni"), _mappa);
            _iconeMosse = new IconeMosseDelRivale(radice.Q("reazioni"), _mappa, _suggerimento, () => _avvio.Partita);
            _segni = new SegniSullaMappa(radice.Q("reazioni"), _mappa, _suggerimento, SelezionaIsolato, _selezione.SelezionaAbitante);
            _anteprima = new AnteprimaSullaMappa(radice.Q("reazioni"), _mappa);
            _avvio.DopoUnaMossa += Reagisci;
            _archi = new ArchiEFumetti(radice.Q("archi"), radice.Q("fumetti"), _mappa);
            _avvio.NuoviArchi += NuoviArchi;

            VisualElement strato = radice.Q("numeri");
            _lineeTarghe = new LineeDelleTarghe();
            strato.Add(_lineeTarghe);
            _targhe = new Targa[Rete.NumeroIsolati];
            for (int id = 0; id < _targhe.Length; id++)
            {
                _targhe[id] = new Targa(id);
                _targhe[id].pickingMode = PickingMode.Ignore;
                strato.Add(_targhe[id]);
                int isolato = id;
                _suggerimento.Collega(_targhe[id].Richiesta, () => RichiestaDi(isolato) is Richiesta r ? Frasi.SpiegaRichiesta(_avvio.Partita, r) : null);
                _targhe[id].Richiesta.RegisterCallback<ClickEvent>(_ => SelezionaIsolato(isolato));
            }

            _selezione.TargaSotto = TargaSotto;
            // T48: la rotella sopra un pannello lo fa scorrere e non fa zoom sulla mappa.
            Telecamera telecamera = Camera.main != null ? Camera.main.GetComponent<Telecamera>() : null;
            if (telecamera != null) telecamera.SopraInterfaccia = SopraInterfaccia;

            _cartellini = new Label[Rete.NumeroIsolati * 2]; // parte 4: uno per lotto
            for (int id = 0; id < _cartellini.Length; id++)
            {
                _cartellini[id] = Testo("", "cartellino-cantiere");
                _cartellini[id].pickingMode = PickingMode.Ignore;
                Mostra(_cartellini[id], false);
                strato.Add(_cartellini[id]);
            }
        }

        /// <summary>Parte 1: una linguetta o un tasto F2-F8; la vista scelta di nuovo resta (non si torna indietro).</summary>
        private void ScegliVista(Vista vista)
        {
            if (_avvio.Partita == null) return;
            if (vista == Vista.Qualita && !_avvio.Partita.Parametri.QualitaEMerito) return;
            _obiettivo.Contesto.VisteUsate.Add(vista);
            _mappa.MostraVista(vista);
            RidisegnaOra();
        }

        /// <summary>Clic su una riga della cronaca, sulla voce del rivale: seleziona l'isolato.</summary>
        private void SelezionaIsolato(int isolato)
        {
            if (_avvio.Partita == null || _avvio.Fase == FaseGioco.Menu) return;
            _selezione.SelezionaIsolato(isolato);
        }

        /// <summary>La targa sotto un punto del pannello (per la selezione: le targhe non prendono i clic da sole).</summary>
        private int? TargaSotto(Vector2 punto)
        {
            if (_targhe == null || _avvio.Fase == FaseGioco.Menu) return null;
            for (int id = 0; id < _targhe.Length; id++)
                if (_targhe[id].resolvedStyle.display != DisplayStyle.None && _targhe[id].worldBound.Contains(punto))
                    return id;
            return null;
        }

        /// <summary>T48: vero se sotto il punto dello schermo c'e' un elemento dell'interfaccia che riceve il mouse.</summary>
        private bool SopraInterfaccia(Vector2 schermo)
        {
            IPanel pannello = _documento != null ? _documento.rootVisualElement?.panel : null;
            if (pannello == null) return false;
            Vector2 punto = RuntimePanelUtils.ScreenToPanel(pannello, new Vector2(schermo.x, Screen.height - schermo.y));
            VisualElement sotto = pannello.Pick(punto);
            return sotto != null && sotto != pannello.visualTree;
        }

        /// <summary>
        /// T48: la telecamera disegna solo tra le colonne, cosi' il centro della mappa e' il centro dello spazio libero:
        /// chiudendo o aprendo la colonna di destra l'isolato al centro resta al centro. Nel menu tutto lo schermo.
        /// </summary>
        private void SpazioDellaMappa()
        {
            if (_camera == null) return;
            var spazio = new Rect(0f, 0f, 1f, 1f);
            VisualElement radice = _documento.rootVisualElement;
            float largo = radice.layout.width;
            if (_avvio.Fase != FaseGioco.Menu && largo > 0f && !float.IsNaN(largo))
            {
                float da = _sinistra.worldBound.xMax / largo, a = _pannello.Colonna.worldBound.xMin / largo;
                if (!float.IsNaN(da) && !float.IsNaN(a) && a > da + 0.2f) spazio = new Rect(da, 0f, a - da, 1f);
            }

            if (_camera.rect != spazio) _camera.rect = spazio;
        }

        private void OnDestroy()
        {
            if (_avvio != null) _avvio.DopoUnaMossa -= Reagisci;
            if (_avvio != null) _avvio.NuoviArchi -= NuoviArchi;
            if (_selezione != null) _selezione.Rifiutato -= Rifiuto;
            if (_selezione != null) _selezione.PrimaPersonaScelta -= PrimaPersona;
            if (_selezione != null) _selezione.LottoCliccato -= ApriMenuLotto;
            if (_selezione != null) _selezione.TastoConScelta -= TastoConScelta; // T66
            if (_avvio != null) _avvio.DopoUnGruppo -= DopoUnGruppo;
        }

        /// <summary>Parte 4: dalla scheda o dal riquadro della richiesta. Fermento 0.2: il menu nella colonna di destra.</summary>
        private void ApriMenuLottoSullaMappa(int isolato, int lotto) => ApriMenuLotto(isolato, lotto);

        /// <summary>Clic su un lotto: il menu nella colonna di destra, che lascia libera la mappa.</summary>
        private void ApriMenuLotto(int isolato, int lotto)
        {
            if (_avvio.Partita == null) return;
            _menuLotto.Apri(isolato, lotto);
            _isolatoMenu = isolato;
            RidisegnaOra();
        }

        /// <summary>Un clic non valido con l'azione in mano: il motivo sopra il bersaglio, come le reazioni.</summary>
        /// <summary>Fermento 2f: scelta la prima persona, si apre la vista Legami e si dice che cosa fare.</summary>
        private void PrimaPersona(int id)
        {
            if (_avvio.Partita == null) return;
            ScegliVista(Vista.Legami);
            MostraReazione(new Reazione(true, id, Frasi.SceglieLaSeconda));
        }

        private void Rifiuto(ClicMano clic)
        {
            Partita p = _avvio.Partita;
            if (p == null || !_selezione.Mano.Tipo.HasValue) return;
            MostraReazione(new Reazione(clic.SuAbitante, clic.Id, Frasi.RifiutoAzione(_selezione.Mano.Tipo.Value, clic.Motivo, p)));
            _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
        }

        /// <summary>
        /// T59: una riga di "Che cosa posso fare": l'azione in mano (per il posto di polizia, che si costruisce da una casella,
        /// si seleziona l'isolato). Se e' su un isolato, lo si seleziona anche, perche' si veda dove.
        /// </summary>
        private void PrendiMossa(MossaPossibile m)
        {
            Partita p = _avvio.Partita;
            if (p == null || _avvio.Fase != FaseGioco.InPartita) return;
            if (m.Tipo != TipoAzione.PostoDiPolizia && _selezione.Mano.Tipo != m.Tipo) _selezione.Usa(m.Tipo);
            if (m.Isolato is int isolato) _selezione.SelezionaIsolato(isolato);
            RidisegnaOra();
        }

        /// <summary>T59: la richiesta aperta nell'isolato, se c'e'.</summary>
        private Richiesta RichiestaDi(int isolato)
        {
            Richiesta r = _avvio.Partita?.RichiestaAperta(IdFazione.Giocatore);
            return r != null && r.Isolato == isolato ? r : null;
        }

        /// <summary>T59: la Difesa respinta al primo clic: la frase sopra l'isolato, come un rifiuto.</summary>
        private void DaConfermare(int isolato, string avviso)
        {
            MostraReazione(new Reazione(false, isolato, avviso));
            _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
        }

        private void Reagisci(Risorse prima, System.Collections.Generic.List<Reazione> reazioni)
        {
            if (_avvio.Fase != FaseGioco.InPartita) return; // T48: niente sopra la finestra di fine partita
            if (_avvio.InGruppo) // T66: scaglionate in circa un secondo; la differenza delle risorse una volta, alla fine
            {
                float quando = Time.unscaledTime + _avvio.RitardoVisivo;
                bool soloNumeri = _avvio.PersoneNelGruppo > NumeriDellOrdine.PersoneConIFumetti; // ritocco: niente fumetti
                foreach (Reazione reazione in reazioni)
                {
                    Reazione r = reazione;
                    System.Action mostra = soloNumeri && r.SuAbitante ? () => _numeriOrdine.Mostra(r) : () => MostraReazione(r);
                    if (_avvio.RitardoVisivo <= 0f) mostra();
                    else _coda.Add((quando, mostra));
                }

                return;
            }

            foreach (Reazione reazione in reazioni) MostraReazione(reazione);
            _barra.Differenze(prima, _avvio.Partita, _reazioni);
        }

        /// <summary>Quella di una persona diventa il suo fumetto (T23), sopra la testa; quella di un isolato resta un riquadro.</summary>
        private void MostraReazione(Reazione reazione)
        {
            if (reazione.SuAbitante) _archi.Reazione(reazione);
            else _reazioni.Mostra(reazione);
        }

        private void NuoviArchi(System.Collections.Generic.List<Arco> archi, bool dopoLoScatto)
        {
            if (_avvio.Fase != FaseGioco.InPartita) return; // T48
            if (_avvio.InGruppo && _avvio.RitardoVisivo > 0f) // T66
            {
                int velocita = _avvio.Orologio?.Velocita ?? 1;
                _coda.Add((Time.unscaledTime + _avvio.RitardoVisivo, () => _archi.Aggiungi(archi, false, velocita)));
                return;
            }

            _archi.Aggiungi(archi, dopoLoScatto, _avvio.Orologio?.Velocita ?? 1);
            Partita p = _avvio.Partita;
            if (!dopoLoScatto || p == null) return;

            // T35: il segno della voce e, per i parchi appena finiti, due fumetti (uno dentro, uno accanto).
            _archi.Voci(ParcoSullaMappa.VociDelloScatto(p), p.Settimana);
            foreach (int parco in ParcoSullaMappa.ParchiAppenaFiniti(p))
                foreach (Reazione fumetto in ParcoSullaMappa.FumettiDelParco(p, parco))
                    _archi.Reazione(fumetto);
        }

        private void Update()
        {
            Adatta();
            if (_menu == null) return;
            _menu.AggiornaSchermo();

            if (_fase != _avvio.Fase)
            {
                _fase = _avvio.Fase;
                bool inMenu = _fase == FaseGioco.Menu;
                _menu.Mostra(inMenu);
                Mostra(_gioco, !inMenu);
                foreach (Targa targa in _targhe) Mostra(targa, !inMenu);
                foreach (Label cartellino in _cartellini) Mostra(cartellino, false);
                _menuLotto.Chiudi();
                if (_fase == FaseGioco.Fine)
                {
                    // T48: a partita finita fumetti, archi e scritte spariscono prima che si apra la finestra.
                    _reazioni.Svuota();
                    _archi.Svuota();
                    _riquadro.Nascondi();
                    _anteprima.Mostra(null, null);
                    _suggerimento.Chiudi();
                }

                _coda.Clear(); // T66
                _numeriOrdine.Svuota();
                _armato = null;
                _contoPuntato = null;
                _colonna.ChiudiTutte();
                AggiornaIlGruppo();
                if (inMenu) _mappa.MostraVista(Vista.Potere);
                if (inMenu) _primaVoce.Dimentica();
                if (inMenu)
                {
                    _guida.Chiudi();
                    _grafici.Chiudi();
                    _menu.Apri();
                    _reazioni.Svuota();
                    _archi.Svuota();
                    _riquadro.Nascondi();
                    _anteprima.Mostra(null, null);
                    _suggerimento.Chiudi();
                }

                _versione = -1;
            }

            _obiettivo.Aggiorna(_avvio.Partita, _avvio.Versione, _avvio.Fase == FaseGioco.InPartita);
            if (_camera == null) _camera = Camera.main;
            SpazioDellaMappa();
            if (_avvio.Fase == FaseGioco.Menu || _avvio.Partita == null) return;
            _obiettivo.Contesto.GraficiAperti = _grafici.MaiAperto;
            _azioni.Indicata = _obiettivo.Indica;

            _barra.TempoPrevisto = _selezione.StatoMano == StatoMano.Attiva && _selezione.Mano.Tipo.HasValue ? _avvio.Partita.CostoDi(_selezione.Mano.Tipo.Value).Tempo : 0;
            _barra.Aggiorna();
            if (BarraAzioni.Accesa) _azioni.Aggiorna();
            AggiornaIlGruppo(); // T66
            _suggerimento.Aggiorna();
            TastiDelleViste();
            RigaMano();
            Riquadro();
            MettiTarghe();
            _obiettivo.EvitaTarghe(_riquadriTarghe);
            Qualita();
            _viste.Aggiorna(_avvio.Partita, _mappa.Vista, _selezione.Mano.Tipo.HasValue);
            _strato.Aggiorna(_avvio.Partita, _avvio.Versione, _mappa.Vista, _selezione.Abitante, _selezione.Isolato, _mappa, _camera,
                _documento.rootVisualElement.panel);
            _primaVoce.Aggiorna(_avvio.Partita);
            // Parte 4: il menu del lotto si chiude se si seleziona altro o durante un evento.
            if (_menuLotto.Aperta && (_selezione.Isolato != _isolatoMenu || _selezione.Abitante.HasValue
                                      || _avvio.Orologio.Motivo == MotivoPausa.Evento))
            {
                _menuLotto.Chiudi();
                RidisegnaOra();
            }

            VoceLotto puntata = _menuLotto.Aperta ? _menuLotto.Puntata : null;
            bool costruisce = puntata != null && (System.Array.IndexOf(MenuDelLotto.DaCostruire, puntata.Voce.Tipo) >= 0
                                                  || puntata.Voce.Tipo == TipoAzione.ClinicaConIVicini
                                                  || puntata.Voce.Tipo == TipoAzione.ClinicaAPagamento);
            _mappa.Fantasma(_menuLotto.Isolato, _menuLotto.Lotto, costruisce ? Partita.EdificioDi(puntata.Voce.Tipo) : null,
                costruisce && puntata.Voce.Azione.EPiccolo);
            if (_bilancio.DaRifare) _bilancio.Ridisegna(_avvio.Partita, _avvio.Crediti);
            if (_partitaArchi != _avvio.Partita)
            {
                _partitaArchi = _avvio.Partita;
                _archi.Svuota();
            }

            _reazioni.Animazioni = _avvio.Animazioni;
            if (_camera != null) _reazioni.Aggiorna(Time.unscaledDeltaTime, _camera, _documento.rootVisualElement.panel);
            _iconeMosse.Aggiorna(_fase == FaseGioco.Fine ? null : _camera, _documento.rootVisualElement.panel);
            _segni.Aggiorna(_avvio.Partita, _fase == FaseGioco.Fine ? null : _camera, _documento.rootVisualElement.panel);
            if (_camera != null)
                _archi.Aggiorna(Time.unscaledDeltaTime, _guida.Aperta, _avvio.Animazioni, _avvio.Partita, _camera,
                    _documento.rootVisualElement.panel, _selezione.SottoAbitante ?? _selezione.Abitante, _reazioni.Riquadri,
                    _riquadriTarghe);

            MotivoPausa motivo = _avvio.Orologio.Motivo;
            // T66: scegliendo qualcosa sulla mappa, «Tutte le azioni» si chiude.
            if (_versioneSelezione != _selezione.Versione && _colonna.TutteAperte && (_selezione.Scelti.Count > 0 || _selezione.Isolato.HasValue))
                _colonna.ChiudiTutte();
            if (_versione == _avvio.Versione && _versioneSelezione == _selezione.Versione && _motivo == motivo) return;
            _versione = _avvio.Versione;
            _versioneSelezione = _selezione.Versione;
            _motivo = motivo;
            Ridisegna();
        }

        /// <summary>Parte 1: F2-F8 scelgono la vista, in partita e con la guida chiusa. Parte 4: F9 apre o chiude il bilancio.</summary>
        private void TastiDelleViste()
        {
            var tastiera = UnityEngine.InputSystem.Keyboard.current;
            if (tastiera == null || _avvio.Fase != FaseGioco.InPartita || _guida.Aperta) return;
            UnityEngine.InputSystem.Key[] tasti =
            {
                UnityEngine.InputSystem.Key.F2, UnityEngine.InputSystem.Key.F3, UnityEngine.InputSystem.Key.F4,
                UnityEngine.InputSystem.Key.F5, UnityEngine.InputSystem.Key.F6, UnityEngine.InputSystem.Key.F7,
                UnityEngine.InputSystem.Key.F8
            };
            Vista? vista = StrisciaViste.DaiTasti(i => tastiera[tasti[i]].wasPressedThisFrame);
            if (vista.HasValue) ScegliVista(vista.Value);
            if (tastiera.f9Key.wasPressedThisFrame) ApriBilancio();
            if (tastiera.f10Key.wasPressedThisFrame) _grafici.ApriOChiudi(); // fermento 6c
            if (tastiera.lKey.wasPressedThisFrame) _pannello.ApriOChiudi(); // T48
        }

        private void ApriBilancio()
        {
            _bilancio.ApriOChiudi();
            if (_bilancio.Aperto) _obiettivo.Contesto.BilancioAperto = true;
            _versione = -1;
        }

        /// <summary>Per gli strumenti: ridisegna subito, senza aspettare il fotogramma dopo.</summary>
        public void RidisegnaOra()
        {
            _versione = -1;
            _versioneTarghe = -1;
        }

        private void Ridisegna()
        {
            Partita p = _avvio.Partita;
            _bilancio.Ridisegna(p, _avvio.Crediti);
            _quartiere.Ridisegna(p);
            _rivale.Ridisegna(p);
            Scheda(p);
            FinestraEvento.Ridisegna(_evento, _avvio, _avvio.NomiAbitanti);
            _cronaca.Ridisegna(_avvio.Cronaca, _evento.style.display.value == DisplayStyle.None ? null : _evento);
            _mappa.Evidenzia(_avvio.Orologio.Motivo == MotivoPausa.Evento ? p.EventoInAttesa?.Isolati : null);
            FineDellaPartita.Ridisegna(_fine, _avvio, _grafici.Apri);
            _avvisi.Ridisegna(p, _avvio.Crediti?.Previsione, _avvio.Fase == FaseGioco.InPartita);
            // Fermento 6e: i suoni di quello che e' cambiato (isolati, cantieri, eventi, avvisi, crediti).
            foreach (Suono suono in _udito.Osserva(p, _avvisi.Ultimi.Count)) _avvio.Suoni?.Suona(suono);
            _conto.Ridisegna(_avvio.Fase == FaseGioco.InPartita ? p : null);
            _elezioni.Ridisegna(_avvio.Fase == FaseGioco.InPartita ? p : null);
            // T28: prima dello scatto, se gli stipendi non bastano.
            string stipendi = _avvio.Fase == FaseGioco.InPartita && _avvio.Crediti != null
                ? Frasi.StipendiNonPagabili(_avvio.Crediti.Previsione, _avvio.Partita.Fazione(IdFazione.Giocatore).UominiNonAssegnati) : null;
            Mostra(_stipendi, stipendi != null);
            _stipendi.text = stipendi ?? "";
        }

        private void Scheda(Partita p)
        {
            // T48: chiusa la colonna, la scheda di una selezione sta sopra la mappa; si ricorda dove si era scorsi.
            bool gruppo = _selezione.ConGruppo; // T66
            bool tutte = _colonna.TutteAperte && !_menuLotto.Aperta;
            bool selezione = _menuLotto.Aperta || _selezione.Abitante.HasValue || _selezione.Isolato.HasValue || gruppo || tutte;
            _pannello.ConSelezione(selezione);
            VisualElement destra = _pannello.Contenuto;
            string chi = _menuLotto.Aperta ? $"lotto{_menuLotto.Isolato}.{_menuLotto.Lotto}"
                : tutte ? "tutte"
                : gruppo ? "gruppo" + string.Join(",", _selezione.Scelti)
                : _selezione.Abitante.HasValue ? $"persona{_selezione.Abitante}"
                : _selezione.Isolato.HasValue ? $"isolato{_selezione.Isolato}" : "quartiere";
            _contoPuntato = null; // i pulsanti si rifanno: il mouse non e' piu' su quello di prima
            _indicataDisegnata = _obiettivo.Indica;
            _pannelloGruppo.Indicata = _obiettivo.Indica;
            _colonna.Indicata = _obiettivo.Indica;
            ScrollView prima = destra.Q<ScrollView>(className: "scheda-scorre");
            Vector2 scorso = prima != null && chi == _schedaDisegnata ? prima.scrollOffset : Vector2.zero;
            _schedaDisegnata = chi;

            if (_menuLotto.Aperta)
            {
                _menuLotto.Ridisegna(destra, p);
            }
            else if (tutte)
            {
                _colonna.Tutte(destra, p);
            }
            else if (gruppo)
            {
                destra.Clear();
                var scorre = new ScrollView(ScrollViewMode.Vertical);
                scorre.AddToClassList("scheda-scorre");
                destra.Add(scorre);
                _pannelloGruppo.Disegna(scorre, p, _selezione.Scelti, _avvio.NomiAbitanti, false);
            }
            else if (_selezione.Abitante.HasValue)
            {
                SchedaAbitante.Ridisegna(destra, p, _selezione.Abitante.Value, _avvio.NomiAbitanti, Fai, _suggerimento, _mappa.Vista);
                if (_selezione.GruppoDiPrima.Count > 0)
                    destra.Insert(0, Pulsante($"{Frasi.TornaAlGruppo} ({_selezione.GruppoDiPrima.Count})", _selezione.TornaAlGruppo,
                        "velocita", "pulsante-indietro"));
            }
            else if (_selezione.Isolato.HasValue)
            {
                _schedaIsolato.Vista = _mappa.Vista;
                _schedaIsolato.Nomi = _avvio.NomiAbitanti;
                _schedaIsolato.Storia = _avvio.Storia;
                _schedaIsolato.Ridisegna(destra, p, _selezione.Isolato.Value, Fai, RidisegnaOra, _suggerimento);
            }
            else
            {
                _colonna.NienteScelto(destra, p, _mappa.Vista, () => _guida.Apri(), RidisegnaOra);
            }

            ScrollView dopo = destra.Q<ScrollView>(className: "scheda-scorre");
            if (dopo != null && scorso != Vector2.zero) RipristinaScorrimento(dopo, scorso);
        }

        /// <summary>Appena la scheda nuova ha la sua misura, torna dove si era scorsi.</summary>
        private static void RipristinaScorrimento(ScrollView scorre, Vector2 scorso)
        {
            EventCallback<GeometryChangedEvent> una = null;
            una = _ =>
            {
                scorre.contentContainer.UnregisterCallback(una);
                scorre.scrollOffset = scorso;
            };
            scorre.contentContainer.RegisterCallback(una);
        }

        /// <summary>La riga in alto sulla mappa: come si usa l'azione in mano, o perche' e' in attesa.</summary>
        private void RigaMano()
        {
            TipoAzione? tipo = _selezione.Mano.Tipo;
            if (_armato != null && !tipo.HasValue) // T66: il tasto da premere di nuovo
            {
                Mostra(_rigaMano, true);
                _rigaMano.text = _armato.Testo;
                _rigaMano.EnableInClassList("attesa", false);
                return;
            }

            Mostra(_rigaMano, tipo.HasValue);
            if (!tipo.HasValue) return;
            bool attesa = _selezione.StatoMano == StatoMano.InAttesa;
            _rigaMano.text = attesa ? Frasi.InAttesa(tipo.Value, _selezione.MotivoAttesa, _avvio.Partita) : Frasi.ComeUsare(tipo.Value, _selezione.Mano.Prima.HasValue);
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
                _anteprima.Mostra(null, null);
                if (_sottoAbitante.HasValue || _sottoIsolato.HasValue) _mappa.MostraDoveArrivaLaVoce(null);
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
                // T29: l'anteprima si calcola qui, solo quando cambiano bersaglio, mano o partita.
                _ultimaDescrizione = DescriviBersaglio.Di(_avvio.Partita, abitante, isolato, _avvio.NomiAbitanti, _selezione.Mano.Tipo,
                    _selezione.Mano.Prima);
                _anteprima.Mostra(_ultimaDescrizione?.Anteprima, _avvio.Partita);
                _mappa.MostraDoveArrivaLaVoce(DoveArrivaLaVoce(_avvio.Partita, isolato, _selezione.Mano.Tipo));
            }

            if (_camera != null) _anteprima.Aggiorna(_camera, pannello);

            (float sinistra, float destra) = DisponiAngoli();
            _riquadro.Mostra(_ultimaDescrizione, punto, _centro.worldBound, sinistra, destra);
        }

        /// <summary>
        /// Rivale vivo, parte 0: la legenda della vista nell'angolo che l'obiettivo lascia libero; restituisce quanto e'
        /// occupato in fondo a ogni angolo, per il riquadro al passaggio.
        /// </summary>
        private (float Sinistra, float Destra) DisponiAngoli()
        {
            bool obiettivo = _obiettivo.Visibile, obiettivoADestra = _obiettivo.ADestra;
            VisualElement legenda = _viste.ElementoLegenda;
            AngoliInBasso.Posto posto = AngoliInBasso.Legenda(obiettivo, obiettivoADestra);
            legenda.style.left = posto.ADestra ? new StyleLength(StyleKeyword.Auto) : new StyleLength(AngoliInBasso.Margine);
            legenda.style.right = posto.ADestra ? new StyleLength(AngoliInBasso.Margine) : new StyleLength(StyleKeyword.Auto);
            float pilaObiettivo = AngoliInBasso.Pila(obiettivo, Altezza(_obiettivo.Elemento));
            float pilaLegenda = AngoliInBasso.Pila(legenda.resolvedStyle.display != DisplayStyle.None, Altezza(legenda));
            float sinistra = 0f, destra = 0f;
            if (obiettivo && obiettivoADestra) destra = pilaObiettivo;
            else sinistra = pilaObiettivo;
            if (posto.ADestra) destra = Mathf.Max(destra, pilaLegenda);
            else sinistra = Mathf.Max(sinistra, pilaLegenda);
            return (sinistra, destra);
        }

        private static float Altezza(VisualElement e)
        {
            float alta = e.worldBound.height;
            return float.IsNaN(alta) ? 0f : alta;
        }

        private Descrizione _ultimaDescrizione;

        /// <summary>
        /// Parte 1: con un parco in mano sopra un isolato dove si puo' fare, i confinanti non tuoi: li' potra' arrivare la
        /// voce (la stessa regola dell'anteprima del parco). Altrimenti null.
        /// </summary>
        private static List<int> DoveArrivaLaVoce(Partita p, int? isolato, TipoAzione? tipo)
        {
            if (p == null || !isolato.HasValue || !tipo.HasValue || System.Array.IndexOf(ElencoAzioni.Parchi, tipo.Value) < 0) return null;
            if (!p.Parametri.VoceDelParco || !p.Parametri.QualitaEMerito) return null;
            if (p.PuoFare(ElencoAzioni.AzioneSu(tipo.Value, isolato.Value)) != MotivoRifiuto.Nessuno) return null;
            var vicini = new List<int>();
            foreach (Isolato v in p.Quartiere.Isolati)
                if (Rete.Confinanti(isolato.Value, v.Id) && v.TenutoDa != IdFazione.Giocatore) vicini.Add(v.Id);
            return vicini;
        }

        /// <summary>
        /// T35: il pulsante Qualita' (solo con la regola accesa), la sua legenda e il cartellino di ogni cantiere,
        /// sopra il centro del parco, con le settimane che mancano.
        /// </summary>
        private void Qualita()
        {
            Partita p = _avvio.Partita;
            bool regola = p.Parametri.QualitaEMerito;
            if (!regola && _mappa.InVistaQualita) _mappa.MostraVista(Vista.Potere);

            IPanel pannello = _documento.rootVisualElement.panel;
            if (_camera == null || pannello == null) return;
            float scala = ScalaTarga(_camera.orthographicSize);
            for (int k = 0; k < _cartellini.Length; k++)
            {
                int id = k / 2, lotto = k % 2;
                string testo = CartellinoDelLotto(p, id, lotto);
                bool cantiere = testo != null;
                Mostra(_cartellini[k], cantiere);
                if (!cantiere) continue;
                Label cartellino = _cartellini[k];
                if (cartellino.text != testo) cartellino.text = testo;
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, Mappa.PostoCartellino(id, lotto), _camera);
                Rect misura = cartellino.layout;
                float larga = float.IsNaN(misura.width) ? 0f : misura.width, alta = float.IsNaN(misura.height) ? 0f : misura.height;
                bool dalDavanti = _camera.transform.forward.z > 0f;
                cartellino.style.left = punto.x - larga / 2f;
                cartellino.style.top = dalDavanti ? punto.y - alta - 2f : punto.y + 2f;
                cartellino.style.transformOrigin = new TransformOrigin(Length.Percent(50), dalDavanti ? Length.Percent(100) : Length.Percent(0));
                cartellino.style.scale = new Scale(new Vector3(scala, scala, 1f));
            }
        }

        /// <summary>Parte 4: il cartellino di un cantiere nel lotto (parco, edificio o clinica), o null.</summary>
        private static string CartellinoDelLotto(Partita p, int id, int lotto)
        {
            Isolato isolato = p.Quartiere.Isolati[id];
            if (MenuDelLotto.ParcoNelLotto(isolato, lotto) && isolato.Parco(p.SettimanaInCorso) == StatoParco.Cantiere)
                return ParcoSullaMappa.Cartellino(p, id);
            Edificio e = MenuDelLotto.EdificioNelLotto(isolato, lotto);
            if (e == null) return null;
            int settimana = p.SettimanaInCorso;
            if (!e.Pronto(settimana)) return Frasi.CartellinoEdificio(e.Base, e.ProntoDa - settimana);
            return e.ClinicaInCantiere(settimana) ? Frasi.CartellinoEdificio(TipoEdificio.Clinica, e.ClinicaProntaDa - settimana) : null;
        }

        private void Fai(Azione azione)
        {
            // Fermento 2f: dalla scheda si sceglie solo la prima persona; la seconda sulla mappa.
            if (azione.Tipo == TipoAzione.FarIncontrare && azione.Da < 0) _selezione.IniziaIncontro(azione.Bersaglio);
            else if (_avvio.DaConfermare(azione) is string avviso) DaConfermare(azione.Bersaglio, avviso); // T59
            else _avvio.Esegui(azione);
        }

        /// <summary>T66: l'ordine a un gruppo; il gruppo resta scelto; l'esito sopra la mappa.</summary>
        private void DaiOrdine(TipoAzione tipo, IReadOnlyList<int> destinatari, ComeScelto come)
        {
            if (_avvio.Partita == null || destinatari == null || destinatari.Count == 0) return;
            _contoPuntato = null;
            _armato = null;
            Gruppo.Esito esito = _avvio.EseguiGruppo(tipo, new List<int>(destinatari), come);
            if (esito != null) MostraEsito(Frasi.EsitoDelGruppo(esito, _avvio.NomiAbitanti));
        }

        private void DopoUnGruppo(Risorse prima, Gruppo.Esito esito)
        {
            if (_avvio.Fase == FaseGioco.InPartita) _barra.Differenze(prima, _avvio.Partita, _reazioni);
        }

        /// <summary>T66: una riga sopra la mappa per qualche secondo (esito dell'ordine, o perche' il tasto non fa niente).</summary>
        private void MostraEsito(string testo)
        {
            _esitoOrdine.text = testo;
            _esitoFinoA = Time.unscaledTime + 4.5f;
            Mostra(_esitoOrdine, true);
        }

        /// <summary>
        /// T66: il tasto di un'azione con qualcuno scelto. Con una persona o un gruppo l'ordine parte subito (gruppo e totale
        /// si vedono nel pannello). Con un isolato scelto il primo tasto mostra i numeri e «Premi di nuovo», il secondo da'
        /// l'ordine: non c'e' «Annulla».
        /// </summary>
        private void TastoConScelta(TipoAzione tipo, string tasto)
        {
            Partita p = _avvio.Partita;
            if (p == null || _avvio.Fase != FaseGioco.InPartita) return;
            bool suIsolato = ElencoAzioni.SuIsolatoDa(tipo);
            bool perIlGruppo = System.Array.IndexOf(Gruppo.PerIlGruppo, tipo) >= 0;

            if (_selezione.Scelti.Count > 0)
            {
                IReadOnlyList<int> ids = _selezione.Scelti;
                if (suIsolato)
                {
                    List<int> isolati = Gruppo.Isolati(p, ids);
                    if (isolati.Count == 1) FaiOSpiega(ElencoAzioni.AzioneSu(p, tipo, isolati[0]), false, isolati[0]);
                    else MostraEsito(Frasi.TastoNonPerIlGruppo(tipo));
                    return;
                }

                if (!perIlGruppo)
                {
                    _selezione.Usa(tipo);
                    return;
                }

                if (ids.Count == 1)
                {
                    FaiOSpiega(ElencoAzioni.AzioneSu(p, tipo, ids[0]), true, ids[0]);
                    return;
                }

                _pannelloGruppo.Calcola(p, ids);
                Gruppo.Conto conto = _pannelloGruppo.ContoDi(tipo);
                if (conto == null || !conto.Possibile)
                {
                    Gruppo.Calcolo calcolo = _pannelloGruppo.CalcoloDi(tipo);
                    MostraEsito(calcolo == null ? Frasi.TastoNonPerIlGruppo(tipo) : $"{Frasi.NomeAzione(tipo)}: {Frasi.NonOraDelGruppo(calcolo, p)}");
                    _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                    return;
                }

                DaiOrdine(tipo, conto.Destinatari, _selezione.Come);
                return;
            }

            if (!(_selezione.Isolato is int isolato)) return;
            if (_armato != null && _armato.Tipo == tipo && _armato.Isolato == isolato)
            {
                Armato a = _armato;
                _armato = null;
                if (suIsolato) FaiOSpiega(ElencoAzioni.AzioneSu(p, tipo, isolato), false, isolato);
                else if (a.Conto != null && a.Conto.Possibile) DaiOrdine(tipo, a.Conto.Destinatari, ComeScelto.Isolato);
                return;
            }

            // Il primo tasto: i numeri sulla mappa e che cosa succede con il secondo.
            _armato = null;
            if (suIsolato)
            {
                Azione azione = ElencoAzioni.AzioneSu(p, tipo, isolato);
                Anteprima anteprima = p.Anteprima(azione);
                if (!anteprima.Possibile)
                {
                    MostraReazione(new Reazione(false, isolato, Frasi.RifiutoAzione(tipo, anteprima.Motivo, p)));
                    _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                    return;
                }

                Arma(tipo, tasto, isolato, Gruppo.ContoDiUnaAnteprima(p, tipo, anteprima),
                    Frasi.PremiDiNuovo(tasto, tipo, 0, anteprima.Tempo, anteprima.Denaro));
                return;
            }

            if (!perIlGruppo)
            {
                _selezione.Usa(tipo);
                return;
            }

            List<int> persone = Selezione.PersoneDellIsolato(p, isolato);
            _pannelloGruppo.Calcola(p, persone);
            Gruppo.Conto c = _pannelloGruppo.ContoDi(tipo);
            if (c == null || !c.Possibile)
            {
                Gruppo.Calcolo calcolo = _pannelloGruppo.CalcoloDi(tipo);
                MostraEsito(calcolo == null ? Frasi.TastoNonPerIlGruppo(tipo) : $"{Frasi.NomeAzione(tipo)}: {Frasi.NonOraDelGruppo(calcolo, p)}");
                _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                return;
            }

            Arma(tipo, tasto, isolato, c, Frasi.PremiDiNuovo(tasto, tipo, c.Destinatari.Count, c.Tempo, c.Denaro));
        }

        private void Arma(TipoAzione tipo, string tasto, int isolato, Gruppo.Conto conto, string testo)
        {
            _armato = new Armato
            {
                Tipo = tipo, Tasto = tasto, Isolato = isolato, Conto = conto, Testo = testo,
                VersionePartita = _avvio.Versione, VersioneSelezione = _selezione.Versione
            };
        }

        /// <summary>T66: un'azione su una persona o un isolato dal tasto: si fa, o si dice perche' no (sopra il bersaglio).</summary>
        private void FaiOSpiega(Azione azione, bool suAbitante, int id)
        {
            Partita p = _avvio.Partita;
            MotivoRifiuto motivo = p.PuoFare(azione);
            if (motivo != MotivoRifiuto.Nessuno)
            {
                MostraReazione(new Reazione(suAbitante, id, Frasi.RifiutoAzione(azione.Tipo, motivo, p)));
                _avvio.Suoni?.Suona(Suono.AzioneRifiutata);
                return;
            }

            Fai(azione);
        }

        /// <summary>T66: ogni fotogramma: lazo, segni sopra chi e' scelto, numeri del gruppo, coda delle reazioni, esito.</summary>
        private void AggiornaIlGruppo()
        {
            IPanel pannello = _documento.rootVisualElement.panel;
            bool inPartita = _avvio.Fase == FaseGioco.InPartita;
            _lazo.Aggiorna(inPartita ? _selezione.Lazo : System.Array.Empty<Vector2>(), _selezione.DentroIlLazo.Count, pannello);
            _segniGruppo.Aggiorna(inPartita ? _selezione.Scelti : System.Array.Empty<int>(),
                inPartita ? _selezione.DentroIlLazo : System.Array.Empty<int>(), _camera, pannello);
            if (_armato != null && (_armato.VersionePartita != _avvio.Versione || _armato.VersioneSelezione != _selezione.Versione || !inPartita))
                _armato = null;
            _numeriGruppo.Mostra(inPartita ? _contoPuntato ?? _armato?.Conto : null);
            _numeriGruppo.Aggiorna(_camera, pannello);
            _numeriOrdine.Aggiorna(Time.unscaledDeltaTime, _camera, pannello);
            for (int i = _coda.Count - 1; i >= 0; i--)
            {
                if (_coda[i].Quando > Time.unscaledTime) continue;
                System.Action fai = _coda[i].Fai;
                _coda.RemoveAt(i);
                if (inPartita) fai();
            }

            if (_esitoOrdine.resolvedStyle.display != DisplayStyle.None && (Time.unscaledTime > _esitoFinoA || !inPartita)) Mostra(_esitoOrdine, false);
            Mostra(_barraAzioni, BarraAzioni.Accesa); // T66: la barra torna solo se riaccesa dal menu
            if (_obiettivo.Indica != _indicataDisegnata) RidisegnaOra();
        }

        /// <summary>
        /// Di quanto la targa scende verso il davanti dell'isolato (-z) dallo spigolo del blocco verso la telecamera (T22).
        /// Con la strada da 1 la targa sull'incrocio copriva le persone (fino a 10 in una vista): cosi' cade tra due file
        /// di persone sullo schermo, in tutte e 4 le viste, con 10-14 persone per isolato e la targa piu' larga.
        /// </summary>
        public const float ScartoTarga = 0.5f;

        /// <summary>
        /// Lo zoom con cui e' stato misurato il posto delle targhe (T22): allontanandosi oltre, la targa si rimpicciolisce
        /// con la mappa e ne copre lo stesso pezzo, cosi' resta tra le persone (vista iniziale 11,5: targa all'87%).
        /// Non scende sotto <see cref="ScalaMinimaTarga"/>, perche' il testo resti leggibile.
        /// </summary>
        public const float ZoomDelleTarghe = 10f;
        public const float ScalaMinimaTarga = 0.8f;

        public static float ScalaTarga(float zoom) => Mathf.Clamp(ZoomDelleTarghe / zoom, ScalaMinimaTarga, 1f);

        /// <summary>Dove sta la targa rispetto al centro del suo isolato: allo spigolo verso chi guarda, poi verso il davanti.</summary>
        public static Vector3 SpigoloTarga(Vector3 versoLaTelecamera)
        {
            float sx = versoLaTelecamera.x >= 0 ? 1f : -1f, sz = versoLaTelecamera.z >= 0 ? 1f : -1f;
            float mezzo = Mappa.LatoBlocco / 2f;
            return new Vector3(sx * mezzo, 0.02f, sz * mezzo - ScartoTarga);
        }

        /// <summary>
        /// La targa di ogni isolato (T20) sulla strada, davanti allo spigolo piu' vicino alla telecamera (come il numero
        /// di T17): segue la rotazione e non copre le pedine. Il contenuto si rifa' quando cambia la partita;
        /// la targa dell'isolato sotto il mouse diventa semitrasparente.
        /// </summary>
        private void MettiTarghe()
        {
            Partita p = _avvio.Partita;
            if (_versioneTarghe != _avvio.Versione || _vistaTarghe != _mappa.Vista)
            {
                _versioneTarghe = _avvio.Versione;
                _vistaTarghe = _mappa.Vista;
                bool qualita = _vistaTarghe == Vista.Potere || _vistaTarghe == Vista.Qualita;
                Richiesta richiesta = p.RichiestaAperta(IdFazione.Giocatore);
                for (int id = 0; id < _targhe.Length; id++)
                {
                    _targhe[id].Mostra(Targhe.Di(p, id, _avvio.Cronaca?.Differenza(id) ?? 0, _avvio.Cronaca?.CambioQualita(id) ?? 0));
                    _targhe[id].MostraVista(DatiViste.SullaTarga(p, id, _vistaTarghe, _avvio.Crediti?.Previsione), qualita);
                    bool chiesta = richiesta != null && richiesta.Isolato == id;
                    _targhe[id].MostraRichiesta(chiesta ? Frasi.AzioneDellaRichiesta(richiesta.Voce) : (TipoAzione?)null,
                        chiesta ? Frasi.SegnoRichiesta(p, richiesta) : null);
                }
            }

            int? sotto = _selezione.SottoIsolato
                         ?? (_selezione.SottoAbitante.HasValue ? p.Quartiere.Abitanti[_selezione.SottoAbitante.Value].Isolato : (int?)null);
            for (int id = 0; id < _targhe.Length; id++) _targhe[id].Attenua(sotto == id);
            // T59: passando sulla targa (o sull'isolato) si illumina l'isolato; con un'azione in mano c'e' gia' la cornice spessa.
            _mappa.AlPassaggio(_selezione.Mano.Tipo.HasValue || _selezione.SottoIsolato == _selezione.Isolato ? null : _selezione.SottoIsolato);

            if (_camera == null) _camera = Camera.main;
            IPanel pannello = _documento.rootVisualElement.panel;
            if (_camera == null || pannello == null) return;

            var spigolo = SpigoloTarga(-_camera.transform.forward);
            float scala = ScalaTarga(_camera.orthographicSize);

            // Centrata sullo spigolo con la sua misura vera: lo spostamento del -50% non seguiva la targa quando
            // cresceva con i simboli, e la targa si allargava solo verso destra, sopra l'isolato accanto.
            _riquadriTarghe.Clear();
            _lineeTarghe.Svuota();
            float mezzo = Mappa.LatoBlocco / 2f;
            var angolo = new Vector3(Mathf.Sign(spigolo.x) * mezzo, Mappa.AltezzaBlocco, (spigolo.z + ScartoTarga) >= 0 ? mezzo : -mezzo);
            for (int id = 0; id < _targhe.Length; id++)
            {
                Vector2 punto = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, Mappa.CentroIsolato(id) + spigolo, _camera);
                Rect misura = _targhe[id].layout;
                float larga = float.IsNaN(misura.width) ? 0f : misura.width, alta = float.IsNaN(misura.height) ? 0f : misura.height;
                _targhe[id].style.left = punto.x - larga / 2f;
                _targhe[id].style.top = punto.y - alta / 2f;
                _targhe[id].style.scale = new Scale(new Vector3(scala, scala, 1f));
                if (larga > 0f && _targhe[id].resolvedStyle.display != DisplayStyle.None)
                {
                    var riquadro = new Rect(punto.x - larga * scala / 2f, punto.y - alta * scala / 2f, larga * scala, alta * scala);
                    _riquadriTarghe.Add(riquadro);
                    Vector2 suo = RuntimePanelUtils.CameraTransformWorldToPanel(pannello, Mappa.CentroIsolato(id) + angolo, _camera);
                    _lineeTarghe.Aggiungi(riquadro, suo, sotto == id, _targhe[id].resolvedStyle.borderTopColor);
                }
            }

            _lineeTarghe.Ridisegna();
        }
    }
}
