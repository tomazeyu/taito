using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>Fine partita: com'e' andata, come hai vinto (portavoce o padrone, §5.1) o perso, e "Nuova partita".</summary>
    public static class FineDellaPartita
    {
        public static void Ridisegna(VisualElement finestra, Avvio avvio)
        {
            finestra.Clear();
            Partita p = avvio.Partita;
            bool finita = avvio.Fase == FaseGioco.Fine && p != null;
            Mostra(finestra, finita);
            if (!finita) return;

            bool vinta = Frasi.Vinta(p.Esito);
            finestra.EnableInClassList("fine-vinta", vinta);
            finestra.Add(Testo(vinta ? "Hai vinto" : "Hai perso", "titolo-grande"));
            finestra.Add(Testo(Frasi.Esito(p), "testo-evento"));
            finestra.Add(Testo(Frasi.ComeEFinita(p), "piccolo"));
            finestra.Add(Testo(Frasi.Bilancio(p), "piccolo"));
            finestra.Add(Testo($"Settimana {System.Math.Min(p.SettimanaInCorso, p.Impostazioni.Durata)} di {p.Impostazioni.Durata} · "
                               + $"{Frasi.NomeRivale(p.Rivale)} · seme {p.Impostazioni.Seme}", "piccolo", "attenuato"));
            finestra.Add(Pulsante("Nuova partita", avvio.NuovaPartita, "principale"));
        }
    }
}
