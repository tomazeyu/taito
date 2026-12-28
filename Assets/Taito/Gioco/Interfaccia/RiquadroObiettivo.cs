using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6a: il riquadro piccolo dell'obiettivo guidato, in basso a sinistra sulla mappa: che cosa fare, perche'
    /// serve, dove cliccare, e il pulsante della barra indicato. "Salta" passa al prossimo; "Basta obiettivi" li spegne
    /// (lo ricorda il menu, dove si riaccendono). Non ferma il gioco.
    /// T48: l'icona dell'azione accanto al testo; un clic sul titolo lo chiude a una riga (e lo riapre); non copre le targhe:
    /// se ne copre una passa nell'angolo in basso a destra, e se le copre in tutti e due si chiude da solo a una riga.
    /// </summary>
    public sealed class RiquadroObiettivo
    {
        private readonly VisualElement _riquadro, _piede, _rigaTesto;
        private readonly Label _conto, _testo, _perche, _dove, _freccia;
        private Icona _icona;
        private TipoAzione? _iconaDi;
        private bool _aDestra, _ridottoDaSolo;

        /// <summary>Chiuso a una riga dal giocatore (resta cosi' finche' il gioco e' aperto).</summary>
        public static bool Ridotto { get; set; }
        private Partita _partita;
        private ObiettiviGuidati _obiettivi;
        private int _versione = -1;
        private string _firma;

        public ContestoObiettivi Contesto { get; private set; } = new ContestoObiettivi();

        /// <summary>Il pulsante della barra da indicare, o null.</summary>
        public TipoAzione? Indica => Visibile ? _obiettivi?.Attuale?.Indica : null;

        public bool Visibile => _riquadro.resolvedStyle.display != DisplayStyle.None;

        /// <summary>Rivale vivo, parte 0: il riquadro e il suo angolo, per non coprire legenda e riquadro al passaggio.</summary>
        public VisualElement Elemento => _riquadro;

        public bool ADestra => _aDestra;

        public RiquadroObiettivo(VisualElement centro)
        {
            _riquadro = Blocco("obiettivo-guidato");
            VisualElement testa = Blocco("riga", "riga-centrata", "obiettivo-guidato-testa");
            _freccia = Testo("▾", "obiettivo-guidato-freccia");
            testa.Add(_freccia);
            testa.Add(Testo(Frasi.TitoloObiettivo, "obiettivo-guidato-titolo"));
            _conto = Testo("", "piccolo", "attenuato");
            testa.Add(_conto);
            testa.RegisterCallback<ClickEvent>(_ =>
            {
                Ridotto = !Ridotto;
                _ridottoDaSolo = false;
                Disponi();
            });
            _riquadro.Add(testa);
            _rigaTesto = Blocco("riga", "riga-centrata");
            _testo = Testo("", "obiettivo-guidato-testo");
            _rigaTesto.Add(_testo);
            _perche = Testo("", "obiettivo-guidato-riga");
            _dove = Testo("", "obiettivo-guidato-riga", "obiettivo-guidato-dove");
            _riquadro.Add(_rigaTesto);
            _riquadro.Add(_perche);
            _riquadro.Add(_dove);
            _piede = Blocco("riga");
            _piede.Add(Pulsante(Frasi.SaltaObiettivo, Salta, "velocita"));
            _piede.Add(Pulsante(Frasi.SpegniObiettivi, Spegni, "velocita"));
            _riquadro.Add(_piede);
            Mostra(_riquadro, false);
            centro.Add(_riquadro);
        }

        private void Salta()
        {
            _obiettivi?.Salta();
            _versione = -1;
        }

        private void Spegni()
        {
            Avvio.ObiettiviAccesi = false;
            Mostra(_riquadro, false);
        }

        /// <summary>Ogni fotogramma; ricalcola solo quando cambia la partita o il contesto.</summary>
        public void Aggiorna(Partita p, int versione, bool inPartita)
        {
            if (p != _partita)
            {
                _partita = p;
                _obiettivi = new ObiettiviGuidati();
                Contesto = new ContestoObiettivi();
                _versione = -1;
            }

            if (p == null || !inPartita || !Avvio.ObiettiviAccesi)
            {
                Mostra(_riquadro, false);
                return;
            }

            string firma = $"{Contesto.VisteUsate.Count}{Contesto.BilancioAperto}{Contesto.GraficiAperti}";
            if (versione == _versione && firma == _firma) return;
            _versione = versione;
            _firma = firma;
            _obiettivi.Aggiorna(p, Contesto);
            Obiettivo o = _obiettivi.Attuale;
            Mostra(_riquadro, o != null);
            if (o == null) return;
            _conto.text = Frasi.ContoObiettivi(_obiettivi.Raggiunti.Count, _obiettivi.Proposti);
            _testo.text = o.Testo;
            _perche.text = o.Perche;
            _dove.text = o.Dove;
            // T48: l'icona del pulsante indicato accanto al testo.
            if (_iconaDi != o.Indica)
            {
                _iconaDi = o.Indica;
                _icona?.RemoveFromHierarchy();
                _icona = null;
                if (o.Indica.HasValue)
                {
                    _icona = new Icona(o.Indica.Value);
                    _icona.AddToClassList("obiettivo-guidato-icona");
                    _rigaTesto.Insert(0, _icona);
                }
            }

            Disponi();
        }

        private void Disponi()
        {
            bool ridotto = Ridotto || _ridottoDaSolo;
            _riquadro.EnableInClassList("ridotto", ridotto);
            Mostra(_perche, !ridotto);
            Mostra(_dove, !ridotto);
            Mostra(_piede, !ridotto);
            _freccia.text = ridotto ? "▸" : "▾";
            _riquadro.EnableInClassList("a-destra", _aDestra);
        }

        /// <summary>
        /// T48: ogni fotogramma, con i riquadri delle targhe: se il riquadro ne copre una passa all'altro angolo in basso;
        /// se le copre in tutti e due, si chiude a una riga da solo (e si riapre quando non serve piu').
        /// </summary>
        public void EvitaTarghe(System.Collections.Generic.List<UnityEngine.Rect> targhe)
        {
            if (!Visibile || _riquadro.parent == null) return;
            UnityEngine.Rect qui = _riquadro.worldBound, zona = _riquadro.parent.worldBound;
            if (float.IsNaN(qui.width) || qui.width <= 0f) return;
            // Lo stesso riquadro, aperto, nei due angoli: la misura e' quella di adesso, da aperto o da chiuso.
            float alto = _ridottoDaSolo ? 150f : qui.height;
            UnityEngine.Rect sinistra = new UnityEngine.Rect(zona.xMin + 12f, zona.yMax - 12f - alto, qui.width, alto);
            UnityEngine.Rect destra = new UnityEngine.Rect(zona.xMax - 12f - qui.width, zona.yMax - 12f - alto, qui.width, alto);
            bool copreSinistra = Copre(sinistra, targhe), copreDestra = Copre(destra, targhe);
            bool aDestra = copreSinistra && !copreDestra || _aDestra && copreSinistra;
            bool daSolo = copreSinistra && copreDestra && !Ridotto;
            if (aDestra == _aDestra && daSolo == _ridottoDaSolo) return;
            _aDestra = aDestra;
            _ridottoDaSolo = daSolo;
            Disponi();
        }

        private static bool Copre(UnityEngine.Rect riquadro, System.Collections.Generic.List<UnityEngine.Rect> targhe)
        {
            foreach (UnityEngine.Rect t in targhe)
                if (riquadro.Overlaps(t)) return true;
            return false;
        }
    }
}
