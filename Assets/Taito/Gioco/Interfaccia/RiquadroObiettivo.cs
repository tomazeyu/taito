using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6a: il riquadro piccolo dell'obiettivo guidato, in basso a sinistra sulla mappa: che cosa fare, perche'
    /// serve, dove cliccare, e il pulsante della barra indicato. "Salta" passa al prossimo; "Basta obiettivi" li spegne
    /// (lo ricorda il menu, dove si riaccendono). Non ferma il gioco.
    /// </summary>
    public sealed class RiquadroObiettivo
    {
        private readonly VisualElement _riquadro;
        private readonly Label _conto, _testo, _perche, _dove;
        private Partita _partita;
        private ObiettiviGuidati _obiettivi;
        private int _versione = -1;
        private string _firma;

        public ContestoObiettivi Contesto { get; private set; } = new ContestoObiettivi();

        /// <summary>Il pulsante della barra da indicare, o null.</summary>
        public TipoAzione? Indica => Visibile ? _obiettivi?.Attuale?.Indica : null;

        public bool Visibile => _riquadro.resolvedStyle.display != DisplayStyle.None;

        public RiquadroObiettivo(VisualElement centro)
        {
            _riquadro = Blocco("obiettivo-guidato");
            VisualElement testa = Blocco("riga", "riga-centrata");
            testa.Add(Testo(Frasi.TitoloObiettivo, "obiettivo-guidato-titolo"));
            _conto = Testo("", "piccolo", "attenuato");
            testa.Add(_conto);
            _riquadro.Add(testa);
            _testo = Testo("", "obiettivo-guidato-testo");
            _perche = Testo("", "obiettivo-guidato-riga");
            _dove = Testo("", "obiettivo-guidato-riga", "obiettivo-guidato-dove");
            _riquadro.Add(_testo);
            _riquadro.Add(_perche);
            _riquadro.Add(_dove);
            VisualElement piede = Blocco("riga");
            piede.Add(Pulsante(Frasi.SaltaObiettivo, Salta, "velocita"));
            piede.Add(Pulsante(Frasi.SpegniObiettivi, Spegni, "velocita"));
            _riquadro.Add(piede);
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
        }
    }
}
