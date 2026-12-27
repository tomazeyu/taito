using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 1: la prima volta che la voce di un tuo parco arriva in un isolato, un riquadro sulla mappa che non ferma il
    /// gioco e resta finche' lo chiudi. Una volta per partita. [inventata per il gioco]
    /// </summary>
    public sealed class PrimaVoce
    {
        private readonly VisualElement _riquadro;
        private readonly Label _testo;
        private Partita _partita;
        private bool _vista;

        public PrimaVoce(VisualElement centro)
        {
            _riquadro = Blocco("prima-voce");
            _riquadro.Add(Testo(Frasi.TitoloPrimaVoce, "prima-voce-titolo"));
            _testo = Testo("", "prima-voce-testo");
            _riquadro.Add(_testo);
            _riquadro.Add(Pulsante(Frasi.ChiudiPrimaVoce, () => Mostra(_riquadro, false), "velocita", "prima-voce-chiudi"));
            Mostra(_riquadro, false);
            centro.Add(_riquadro);
        }

        public void Chiudi() => Mostra(_riquadro, false);

        public bool Aperta => _riquadro.resolvedStyle.display != DisplayStyle.None;

        /// <summary>Nuova partita: si potra' mostrare di nuovo.</summary>
        public void Dimentica()
        {
            _partita = null;
            _vista = false;
            Mostra(_riquadro, false);
        }

        public void Aggiorna(Partita p)
        {
            if (p != _partita)
            {
                _partita = p;
                // Una partita gia' avviata con la voce arrivata (per esempio ripresa): niente riquadro.
                _vista = p != null && p.VociDelParco.Any(v => v.Chi == IdFazione.Giocatore);
                Mostra(_riquadro, false);
            }

            if (_vista || p == null) return;
            VoceArrivata prima = p.VociDelParco.FirstOrDefault(v => v.Chi == IdFazione.Giocatore);
            if (prima == null) return;
            _vista = true;
            _testo.text = Frasi.PrimaVoce(prima);
            Mostra(_riquadro, true);
        }
    }
}
