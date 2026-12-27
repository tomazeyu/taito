using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 4: in alto al centro della mappa, sotto l'avviso del conto: le elezioni in arrivo con la stima (gli
    /// incerti a parte), poi il risultato per le settimane del premio. Nascosto senza elezioni.
    /// </summary>
    public sealed class AvvisoElezioni
    {
        private readonly Label _riga;

        public AvvisoElezioni(VisualElement contenitore)
        {
            _riga = Testo("", "avviso-elezioni");
            _riga.name = "avviso-elezioni";
            contenitore.Add(_riga);
            Mostra(_riga, false);
        }

        public void Ridisegna(Partita p)
        {
            string testo = p != null && p.Parametri.ElezioniPossibili ? Frasi.Elezioni(p) : "";
            Mostra(_riga, testo.Length > 0);
            if (_riga.text != testo) _riga.text = testo;
        }
    }
}
