using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Il testo al passaggio del mouse sui pulsanti (T19): il motivo di un'azione spenta, effetto e rischio di una possibile.
    /// Fatto qui perche' <c>tooltip</c> di UI Toolkit funziona solo nell'Editor, non nel gioco.
    /// T48: anche a righe con la loro classe (il nome in evidenza in cima), centrato subito sopra il pulsante.
    /// </summary>
    public sealed class Suggerimento
    {
        private const float Distanza = 6f;
        private const float Larghezza = 420f;

        private readonly VisualElement _strato;
        private readonly VisualElement _scatola;
        private VisualElement _sopra;
        private Func<IReadOnlyList<(string Testo, string Classe)>> _righe;

        public Suggerimento(VisualElement strato)
        {
            _strato = strato;
            _scatola = Blocco("suggerimento");
            _scatola.pickingMode = PickingMode.Ignore;
            Mostra(_scatola, false);
            _strato.Add(_scatola);
        }

        /// <summary>Il testo si chiede quando il mouse entra: segue lo stato della partita.</summary>
        public void Collega(VisualElement elemento, Func<string> testo) => Collega(elemento, () => Righe(testo?.Invoke()));

        /// <summary>T48: righe con la loro classe; null o vuoto, niente suggerimento.</summary>
        public void Collega(VisualElement elemento, Func<IReadOnlyList<(string Testo, string Classe)>> righe)
        {
            elemento.RegisterCallback<PointerEnterEvent>(_ => Apri(elemento, righe));
            elemento.RegisterCallback<PointerLeaveEvent>(_ => { if (_sopra == elemento) Chiudi(); });
            elemento.RegisterCallback<DetachFromPanelEvent>(_ => { if (_sopra == elemento) Chiudi(); });
        }

        private static IReadOnlyList<(string, string)> Righe(string contenuto)
        {
            if (string.IsNullOrEmpty(contenuto)) return null;
            var righe = new List<(string, string)>();
            foreach (string riga in contenuto.Split('\n')) righe.Add((riga, "piccolo"));
            return righe;
        }

        private void Apri(VisualElement elemento, Func<IReadOnlyList<(string Testo, string Classe)>> righe)
        {
            IReadOnlyList<(string Testo, string Classe)> contenuto = righe?.Invoke();
            if (contenuto == null || contenuto.Count == 0)
            {
                Chiudi();
                return;
            }

            _sopra = elemento;
            _righe = righe;
            _scatola.Clear();
            foreach ((string testo, string classe) in contenuto)
            {
                Label riga = Testo(testo, "piccolo");
                if (!string.IsNullOrEmpty(classe) && classe != "piccolo") riga.AddToClassList(classe);
                _scatola.Add(riga);
            }

            Mostra(_scatola, true);
            Posiziona();
        }

        /// <summary>Il testo del suggerimento aperto, riga per riga (per i test e gli strumenti), o null.</summary>
        public IReadOnlyList<(string Testo, string Classe)> Aperto => _sopra == null ? null : _righe?.Invoke();

        public void Chiudi()
        {
            _sopra = null;
            _righe = null;
            Mostra(_scatola, false);
        }

        /// <summary>
        /// Subito sopra l'elemento, centrato (T48); sotto se in alto non c'e' posto; mai fuori dallo schermo e mai sopra
        /// la fila dell'elemento.
        /// </summary>
        private void Posiziona()
        {
            if (_sopra == null) return;
            Rect e = _sopra.worldBound;
            float larghezzaSchermo = _strato.layout.width, altezzaSchermo = _strato.layout.height;
            float larga = _scatola.resolvedStyle.width, alta = _scatola.resolvedStyle.height;
            if (float.IsNaN(larga) || larga <= 0f) larga = Larghezza;
            if (float.IsNaN(alta) || alta <= 0f) alta = 160f;
            _scatola.style.left = Mathf.Clamp(e.center.x - larga / 2f, 4f, Mathf.Max(4f, larghezzaSchermo - larga - 4f));
            if (e.yMin - Distanza - alta >= 4f)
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
        /// <param name="pilaSinistra">Rivale vivo, parte 0: quanto e' gia' occupato in fondo all'angolo sinistro (0: libero).</param>
        /// <param name="pilaDestra">Lo stesso per l'angolo destro.</param>
        public void Mostra(Descrizione descrizione, Vector2 puntoPannello, Rect zona, float pilaSinistra = 0f, float pilaDestra = 0f)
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
            AngoliInBasso.Posto posto = AngoliInBasso.Riquadro(larghezza, altezza, zona.width, zona.height,
                puntoPannello.x - zona.xMin, zona.yMax - puntoPannello.y, pilaSinistra, pilaDestra, Scarto);
            _scatola.style.left = posto.ADestra ? zona.xMax - Margine - larghezza : zona.xMin + Margine;
            _scatola.style.top = zona.yMax - posto.Basso - altezza;
        }

        public void Nascondi()
        {
            _ultima = null;
            Elementi.Mostra(_scatola, false);
        }
    }
}
