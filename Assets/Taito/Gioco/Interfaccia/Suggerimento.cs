using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Il testo al passaggio del mouse sui pulsanti (T19): il motivo di un'azione spenta, effetto e rischio di una possibile.
    /// Fatto qui perche' <c>tooltip</c> di UI Toolkit funziona solo nell'Editor, non nel gioco.
    /// </summary>
    public sealed class Suggerimento
    {
        private const float Distanza = 6f;
        private const float Larghezza = 420f;

        private readonly VisualElement _strato;
        private readonly VisualElement _scatola;
        private VisualElement _sopra;
        private Func<string> _testo;

        public Suggerimento(VisualElement strato)
        {
            _strato = strato;
            _scatola = Blocco("suggerimento");
            _scatola.pickingMode = PickingMode.Ignore;
            Mostra(_scatola, false);
            _strato.Add(_scatola);
        }

        /// <summary>Il testo si chiede quando il mouse entra: segue lo stato della partita.</summary>
        public void Collega(VisualElement elemento, Func<string> testo)
        {
            elemento.RegisterCallback<PointerEnterEvent>(_ => Apri(elemento, testo));
            elemento.RegisterCallback<PointerLeaveEvent>(_ => { if (_sopra == elemento) Chiudi(); });
            elemento.RegisterCallback<DetachFromPanelEvent>(_ => { if (_sopra == elemento) Chiudi(); });
        }

        private void Apri(VisualElement elemento, Func<string> testo)
        {
            string contenuto = testo?.Invoke();
            if (string.IsNullOrEmpty(contenuto))
            {
                Chiudi();
                return;
            }

            _sopra = elemento;
            _testo = testo;
            _scatola.Clear();
            foreach (string riga in contenuto.Split('\n')) _scatola.Add(Testo(riga, "piccolo"));
            Mostra(_scatola, true);
            Posiziona();
        }

        public void Chiudi()
        {
            _sopra = null;
            _testo = null;
            Mostra(_scatola, false);
        }

        /// <summary>Sopra l'elemento; sotto se in alto non c'e' posto; mai fuori dallo schermo.</summary>
        private void Posiziona()
        {
            if (_sopra == null) return;
            Rect e = _sopra.worldBound;
            float larghezzaSchermo = _strato.layout.width, altezzaSchermo = _strato.layout.height;
            _scatola.style.left = Mathf.Clamp(e.xMin, 4f, Mathf.Max(4f, larghezzaSchermo - Larghezza - 4f));
            if (e.yMin > 160f)
            {
                _scatola.style.top = StyleKeyword.Auto;
                _scatola.style.bottom = altezzaSchermo - e.yMin + Distanza;
            }
            else
            {
                _scatola.style.bottom = StyleKeyword.Auto;
                _scatola.style.top = e.yMax + Distanza;
            }
        }

        /// <summary>Ogni fotogramma: se il pulsante sparisce o si sposta, il suggerimento lo segue.</summary>
        public void Aggiorna()
        {
            if (_sopra == null) return;
            if (_sopra.panel == null || _sopra.resolvedStyle.display == DisplayStyle.None) Chiudi();
            else Posiziona();
        }
    }

    /// <summary>
    /// Il riquadro vicino al mouse sulla mappa (T19): chi e' la persona o com'e' l'isolato, e con un'azione in mano
    /// effetto e rischio a parole (workaround) o il motivo del rifiuto. Per l'anteprima esatta cambiera' solo il testo.
    /// </summary>
    public sealed class RiquadroMappa
    {
        private const float Scarto = 18f;

        /// <summary>Distanza dai bordi della zona della mappa.</summary>
        private const float Margine = 12f;

        private readonly VisualElement _strato;
        private readonly VisualElement _scatola;
        private Descrizione _ultima;

        public RiquadroMappa(VisualElement strato)
        {
            _strato = strato;
            _scatola = Blocco("riquadro");
            _scatola.pickingMode = PickingMode.Ignore;
            Elementi.Mostra(_scatola, false);
            _strato.Add(_scatola);
        }

        /// <summary>
        /// In un posto fisso (T20): l'angolo in basso a sinistra della zona della mappa, sopra la barra delle azioni;
        /// se il mouse ci cade dentro, l'angolo in basso a destra. Cosi' non insegue il mouse e non copre il bersaglio.
        /// </summary>
        /// <param name="zona">La zona della mappa tra le colonne e sopra la barra delle azioni, in coordinate del pannello.</param>
        public void Mostra(Descrizione descrizione, Vector2 puntoPannello, Rect zona)
        {
            if (descrizione == null)
            {
                Nascondi();
                return;
            }

            if (!ReferenceEquals(descrizione, _ultima))
            {
                _ultima = descrizione;
                _scatola.Clear();
                _scatola.Add(Testo(descrizione.Titolo, "riquadro-titolo"));
                if (descrizione.Avviso != null) _scatola.Add(Testo(descrizione.Avviso, "riquadro-avviso"));
                foreach (string riga in descrizione.Righe) _scatola.Add(Testo(riga));
                if (descrizione.Effetto != null) _scatola.Add(Testo(descrizione.Effetto, "riquadro-effetto"));
                if (descrizione.Rischio != null) _scatola.Add(Testo("Rischio: " + descrizione.Rischio, "azione-rischio"));
                if (descrizione.Rifiuto != null) _scatola.Add(Testo(descrizione.Rifiuto, "riquadro-rifiuto"));
            }

            Elementi.Mostra(_scatola, true);
            float larghezza = _scatola.resolvedStyle.width, altezza = _scatola.resolvedStyle.height;
            if (float.IsNaN(larghezza)) larghezza = 300f;
            if (float.IsNaN(altezza)) altezza = 80f;
            float x = zona.xMin + Margine, y = zona.yMax - Margine - altezza;
            var aSinistra = new Rect(x - Scarto, y - Scarto, larghezza + 2f * Scarto, altezza + 2f * Scarto);
            if (aSinistra.Contains(puntoPannello)) x = zona.xMax - Margine - larghezza;
            _scatola.style.left = x;
            _scatola.style.top = y;
        }

        public void Nascondi()
        {
            _ultima = null;
            Elementi.Mostra(_scatola, false);
        }
    }
}
