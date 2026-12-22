using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Fine partita: com'e' andata e "Nuova partita".</summary>
    public static class FineDellaPartita
    {
        public static void Ridisegna(VisualElement finestra, Avvio avvio)
        {
            finestra.Clear();
            Partita p = avvio.Partita;
            bool finita = avvio.Fase == FaseGioco.Fine && p != null;
            Mostra(finestra, finita);
            if (!finita) return;

            finestra.Add(Testo(Frasi.Vinta(p.Esito) ? "Hai vinto" : "Hai perso", "titolo-grande"));
            finestra.Add(Testo(Frasi.Esito(p), "piccolo"));
            finestra.Add(Testo($"Settimana {System.Math.Min(p.SettimanaInCorso, p.Impostazioni.Durata)} di {p.Impostazioni.Durata} · {Frasi.NomeRivale(p.Rivale)} · seme {p.Impostazioni.Seme}", "piccolo", "attenuato"));
            finestra.Add(Pulsante("Nuova partita", avvio.NuovaPartita, "principale"));
        }
    }
}
