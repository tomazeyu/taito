using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// La guida del giocatore (T20): quattro schede brevi (basi, azioni, come si combinano, colori e simboli).
    /// Si apre con "?" o F1, o con un clic destro su un'azione di «Tutte le azioni» o della barra delle azioni (sulla sua azione).
    /// Aperta ferma il tempo; chiusa (Esc o "?") riparte alla velocita' di prima, se non c'e' un'altra pausa.
    /// Testi in Frasi; numeri solo da Parametri.
    /// </summary>
    public sealed class GuidaGiocatore
    {
        private readonly Avvio _avvio;
        private readonly VisualElement _fondo, _corpo;
        private readonly ScrollView _scorre;
        private readonly Button[] _schede = new Button[Frasi.SchedeGuida.Length];
        private readonly Dictionary<TipoAzione, VisualElement> _voci = new Dictionary<TipoAzione, VisualElement>();
        private int _scheda;

        public bool Aperta { get; private set; }

        public GuidaGiocatore(VisualElement strato, Avvio avvio)
        {
            _avvio = avvio;
            _fondo = Blocco("guida-fondo");
            VisualElement finestra = Blocco("guida");
            _fondo.Add(finestra);

            VisualElement testa = Blocco("riga", "riga-centrata", "guida-testa");
            testa.Add(Testo(Frasi.TitoloGuida, "titolo", "guida-titolo"));
            for (int i = 0; i < _schede.Length; i++)
            {
                int scheda = i;
                _schede[i] = Pulsante(Frasi.SchedeGuida[i], () => Mostra(scheda), "velocita", "guida-scheda");
                testa.Add(_schede[i]);
            }

            testa.Add(Blocco("spazio"));
            testa.Add(Pulsante(Frasi.ChiudiGuida, () => Chiudi(), "velocita"));
            finestra.Add(testa);

            _scorre = new ScrollView(ScrollViewMode.Vertical);
            _scorre.AddToClassList("guida-scorre");
            _corpo = Blocco("guida-corpo");
            _scorre.Add(_corpo);
            finestra.Add(_scorre);

            Elementi.Mostra(_fondo, false);
            strato.Add(_fondo);
        }

        /// <summary>"?" o F1: apre o chiude.</summary>
        public void ApriOChiudi()
        {
            if (Aperta) Chiudi();
            else Apri();
        }

        /// <param name="azione">Apre la scheda delle azioni su questa azione.</param>
        public void Apri(TipoAzione? azione = null)
        {
            if (_avvio.Partita == null) return;
            if (!Aperta)
            {
                Aperta = true;
                _avvio.Orologio?.ApriGuida();
                Elementi.Mostra(_fondo, true);
            }

            Mostra(azione.HasValue ? 1 : _scheda);
            if (azione.HasValue && _voci.TryGetValue(azione.Value, out VisualElement voce))
                _scorre.schedule.Execute(() => _scorre.ScrollTo(voce)).StartingIn(30);
        }

        /// <returns>Vero se era aperta (Esc la chiude prima di tutto il resto).</returns>
        public bool Chiudi()
        {
            if (!Aperta) return false;
            Aperta = false;
            _avvio.Orologio?.ChiudiGuida();
            Elementi.Mostra(_fondo, false);
            return true;
        }

        /// <summary>Mostra una delle quattro schede (0 le basi, 1 le azioni, 2 come si combinano, 3 colori e simboli).</summary>
        public void Mostra(int scheda)
        {
            _scheda = scheda;
            for (int i = 0; i < _schede.Length; i++) _schede[i].EnableInClassList("scelto", i == scheda);
            _corpo.Clear();
            _voci.Clear();
            _scorre.scrollOffset = UnityEngine.Vector2.zero;
            Partita p = _avvio.Partita;
            if (p == null) return;
            ParametriSimulazione par = p.Parametri;

            switch (scheda)
            {
                case 0:
                    foreach (string riga in Frasi.GuidaBasi(par, p.Impostazioni.SenzaScadenza)) _corpo.Add(Testo("· " + riga, "guida-riga"));
                    break;
                case 1:
                    List<TipoAzione> tipi = ElencoAzioni.DellaBarra(par);
                    for (int i = 0; i < tipi.Count; i++) Azione(p, tipi[i], i < Selezione.NomiTasti.Length ? Selezione.NomiTasti[i] : null);
                    // Parte 4: le azioni del menu dei lotti e della scheda.
                    if (MenuDelLotto.ConLotti(par) || par.QuotaPossibile || par.RichiestePossibili)
                    {
                        _corpo.Add(Testo("DAL MENU DEI LOTTI E DALLA SCHEDA", "sezione"));
                        foreach (TipoAzione tipo in ElencoAzioni.Costruire)
                            if (AccesaNellaGuida(p, tipo)) Azione(p, tipo, null);
                        // Fermento 1: dal menu delle caselle e dalla scheda dell'attivita'.
                        foreach (TipoAzione tipo in ElencoAzioni.NelMenuDelleCaselle)
                            if (ElencoAzioni.Accesa(par, tipo)) Azione(p, tipo, null);
                        // Fermento 2: gli edifici nuovi e gli ordini al collaboratore.
                        foreach (TipoAzione tipo in ElencoAzioni.EdificiNuovi.Concat(ElencoAzioni.DelCollaboratore))
                            if (ElencoAzioni.Accesa(par, tipo)) Azione(p, tipo, null);
                    }

                    // T61: dalla scheda di un tuo militante.
                    if (par.Affidare)
                    {
                        _corpo.Add(Testo("DALLA SCHEDA DI UN TUO MILITANTE", "sezione"));
                        Azione(p, TipoAzione.Affidare, null);
                    }

                    break;
                case 2:
                    int n = 1;
                    foreach (string riga in Frasi.GuidaCombinazioni(par)) _corpo.Add(Testo($"{n++}. {riga}", "guida-riga"));
                    break;
                case 4:
                case 5:
                case 6:
                    // Fermento 6: una pagina per ognuno dei tre modi di giocare.
                    foreach ((string titolo, string[] righe) in Frasi.GuidaModo(scheda - 4, p))
                    {
                        _corpo.Add(Testo(titolo.ToUpperInvariant(), "sezione"));
                        foreach (string riga in righe) _corpo.Add(Testo("· " + riga, "guida-riga"));
                    }

                    break;
                case Frasi.PrimaPaginaRivale:
                case Frasi.PrimaPaginaRivale + 1:
                case Frasi.PrimaPaginaRivale + 2:
                    // Rivale vivo 7: il rivale, spiare e trattare, contro l'imprenditore.
                    foreach ((string titolo, string[] righe) in Frasi.PagineDelRivale(scheda - Frasi.PrimaPaginaRivale, p))
                    {
                        _corpo.Add(Testo(titolo.ToUpperInvariant(), "sezione"));
                        foreach (string riga in righe) _corpo.Add(Testo("· " + riga, "guida-riga"));
                    }

                    break;
                default:
                    _corpo.Add(Testo(Frasi.ColoriDellePedine.ToUpperInvariant(), "sezione"));
                    PannelloQuartiere.RigheLegenda(_corpo, "guida-riga");

                    _corpo.Add(Testo("TARGHE, ANELLI E SEGNI", "sezione"));
                    foreach (string riga in Frasi.GuidaSimboli(par, MappaDiLegno.Accesa).Concat(Frasi.GuidaSimboliParco(par)).Concat(Frasi.GuidaSimboliCostruire(par)))
                        _corpo.Add(Testo("· " + riga, "guida-riga"));

                    // Fermento 3: caratteri, la scheda di chi non ti segue, gli incerti.
                    if (par.CaratteriPossibili || par.IncertiPossibili) _corpo.Add(Testo("LE PERSONE", "sezione"));
                    if (par.CaratteriPossibili)
                    {
                        _corpo.Add(Testo("· " + Frasi.GuidaCaratteri(par), "guida-riga"));
                        foreach (Carattere c in Frasi.Caratteri)
                        {
                            VisualElement riga = Blocco("riga", "riga-centrata");
                            var icona = new Icona(c);
                            icona.AddToClassList("icona-carattere");
                            riga.Add(icona);
                            riga.Add(Testo(Frasi.FraseCarattere(c, par), "guida-riga", "frase-carattere"));
                            _corpo.Add(riga);
                        }
                    }

                    _corpo.Add(Testo("· " + Frasi.GuidaPercheNonTiSegue, "guida-riga"));
                    if (par.IncertiPossibili && p.IncertiNascosti) _corpo.Add(Testo("· " + Frasi.GuidaIncerti, "guida-riga"));
                    break;
            }
        }

        /// <summary>Parte 4: le azioni del costruire si mostrano solo con la loro regola accesa.</summary>
        private static bool AccesaNellaGuida(Partita p, TipoAzione tipo)
        {
            switch (tipo)
            {
                case TipoAzione.CambiareQuota: return p.Parametri.QuotaPossibile;
                case TipoAzione.Promettere: return p.Parametri.RichiestePossibili;
                case TipoAzione.ChiudereEdificio:
                case TipoAzione.RiaprireEdificio:
                case TipoAzione.Demolire: return MenuDelLotto.ConLotti(p.Parametri);
                default: return p.Possibile(Partita.EdificioDi(tipo));
            }
        }

        /// <summary>Un'azione: nome, tasto e costo, poi una riga per "Fa", "Conviene", "Non fa" e il rischio.</summary>
        private void Azione(Partita p, TipoAzione tipo, string tasto)
        {
            VisualElement blocco = Blocco("guida-azione");
            VisualElement testa = Blocco("riga", "riga-centrata");
            // T48: ogni azione con la sua icona; il prestito con le due, banca e strozzino.
            if (tipo == TipoAzione.ChiedereUnPrestito)
            {
                testa.Add(new Icona(TipoPrestito.Banca));
                testa.Add(new Icona(TipoPrestito.Strozzino));
            }
            else testa.Add(new Icona(tipo));
            testa.Add(Testo(Frasi.NomeNellaGuida(tipo, tasto), "guida-azione-nome"));
            (int tempo, int denaro) = p.CostoDi(tipo);
            testa.Add(CostoBreve(tempo, denaro, tipo == TipoAzione.Presidiare ? 1 : 0));
            blocco.Add(testa);

            Frasi.VoceGuida voce = Frasi.Guida(tipo, p);
            blocco.Add(Riga("Fa", voce.Fa));
            blocco.Add(Riga("Conviene", voce.Conviene));
            blocco.Add(Riga("Non fa", voce.NonFa));
            string rischio = Frasi.Rischio(tipo, p.Parametri, p.Rivale);
            if (rischio.Length > 0) blocco.Add(Riga("Rischio", rischio, "azione-rischio"));
            _corpo.Add(blocco);
            _voci[tipo] = blocco;
        }

        private static VisualElement Riga(string voce, string testo, string classe = null)
        {
            VisualElement riga = Blocco("riga", "guida-voce");
            riga.Add(Testo(voce, "guida-voce-nome"));
            Label valore = Testo(testo, "guida-riga");
            if (classe != null) valore.AddToClassList(classe);
            riga.Add(valore);
            return riga;
        }
    }
}
