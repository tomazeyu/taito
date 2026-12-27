using System;
using Taito.Simulazione;
using UnityEngine;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Parte 4 (T40): il menu di un lotto, vicino al punto del clic. Ogni voce mostra costo, settimane, mantenimento ed
    /// effetto; se e' spenta, il motivo. Demolire chiede un secondo clic. Si chiude con la ×, con Esc, cliccando altrove
    /// sulla mappa o all'inizio di un'altra partita. Il contenuto viene da <see cref="MenuDelLotto"/>.
    /// </summary>
    public sealed class FinestraLotto
    {
        private readonly VisualElement _finestra, _contenuto;
        private readonly Func<Partita> _partita;
        private readonly Action<Azione> _fai;
        private readonly Suggerimento _suggerimento;
        private int _isolato = -1, _lotto = -1, _versione = -1;
        private Vector2 _punto;
        private Azione _daConfermare;

        public FinestraLotto(VisualElement sopra, Func<Partita> partita, Action<Azione> fai, Suggerimento suggerimento)
        {
            _partita = partita;
            _fai = fai;
            _suggerimento = suggerimento;
            _finestra = Blocco("finestra-lotto");
            _contenuto = Blocco();
            _finestra.Add(_contenuto);
            _finestra.Add(Pulsante("×", Chiudi, "velocita", "chiudi-lotto"));
            sopra.Add(_finestra);
            Mostra(_finestra, false);
        }

        public bool Aperta => _isolato >= 0;
        public int Isolato => _isolato;
        public int Lotto => _lotto;

        /// <summary>Apre il menu del lotto vicino al punto (coordinate del pannello).</summary>
        public void Apri(int isolato, int lotto, Vector2 punto)
        {
            _isolato = isolato;
            _lotto = lotto;
            _punto = punto;
            _daConfermare = null;
            _versione = -1;
            Mostra(_finestra, true);
        }

        public void Chiudi()
        {
            _isolato = _lotto = -1;
            _daConfermare = null;
            Mostra(_finestra, false);
        }

        /// <summary>Ogni fotogramma: si ridisegna quando cambia la partita; resta dentro il centro.</summary>
        public void Aggiorna(int versione, Rect centro)
        {
            Partita p = _partita();
            if (!Aperta || p == null) return;
            if (versione != _versione)
            {
                _versione = versione;
                Ridisegna(p);
            }

            Rect misura = _finestra.layout;
            float larga = float.IsNaN(misura.width) ? 0f : misura.width, alta = float.IsNaN(misura.height) ? 0f : misura.height;
            float x = Mathf.Clamp(_punto.x + 16f, centro.xMin + 8f, Mathf.Max(centro.xMin + 8f, centro.xMax - larga - 8f));
            float y = Mathf.Clamp(_punto.y - alta / 2f, centro.yMin + 8f, Mathf.Max(centro.yMin + 8f, centro.yMax - alta - 8f));
            _finestra.style.left = x;
            _finestra.style.top = y;
        }

        private void Ridisegna(Partita p)
        {
            _contenuto.Clear();
            ContenutoLotto menu = MenuDelLotto.Di(p, _isolato, _lotto);
            _contenuto.Add(Testo(menu.Titolo, "titolo-lotto"));
            foreach (string riga in menu.Righe) _contenuto.Add(Testo(riga, "piccolo"));
            foreach (VoceLotto voce in menu.Voci) _contenuto.Add(Voce(voce, p));
        }

        private VisualElement Voce(VoceLotto voce, Partita p)
        {
            bool conferma = voce.Conferma && _daConfermare == voce.Voce.Azione;
            Button pulsante = Pulsante("", () => Clic(voce), "azione", "voce-lotto");
            pulsante.EnableInClassList("spento", !voce.Voce.Possibile);
            pulsante.EnableInClassList("conferma", conferma);
            VisualElement testa = Blocco("riga", "azione-testa");
            testa.Add(Testo(conferma ? $"Conferma: {Frasi.Minuscola(voce.Nome)}" : voce.Nome, "azione-nome"));
            testa.Add(CostoBreve(voce.Voce.Tempo, voce.Voce.Denaro));
            pulsante.Add(testa);
            string tempi = Frasi.TempiLotto(voce);
            if (voce.Settimane > 0) pulsante.Add(Testo($"{tempi} · {voce.Effetto}", "azione-effetto"));
            if (!voce.Voce.Possibile)
                pulsante.Add(Testo(Frasi.RifiutoAzione(voce.Voce.Tipo, voce.Voce.Motivo, p), "azione-spenta"));
            else if (conferma)
                pulsante.Add(Testo(voce.Effetto, "azione-rischio"));
            _suggerimento?.Collega(pulsante, () => EffettoERischio(voce.Voce.Tipo, p, voce.Nome, voce.Voce.Azione.Bersaglio));
            return pulsante;
        }

        private void Clic(VoceLotto voce)
        {
            if (!voce.Voce.Possibile) return;
            if (voce.Conferma && _daConfermare != voce.Voce.Azione)
            {
                _daConfermare = voce.Voce.Azione;
                _versione = -1;
                return;
            }

            _daConfermare = null;
            _fai(voce.Voce.Azione);
            _versione = -1;
        }
    }
}
