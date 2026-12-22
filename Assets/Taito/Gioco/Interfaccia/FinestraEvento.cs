using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// In basso al centro: l'evento da scegliere, o la pausa dei 5 isolati (§5.1).
    /// Intanto si possono cliccare abitanti e isolati per leggerne i dati; le azioni sono spente.
    /// In 5a i testi sono minimi; le frasi complete delle scelte arrivano con 5b.
    /// </summary>
    public static class FinestraEvento
    {
        public static void Ridisegna(VisualElement finestra, Avvio avvio, IReadOnlyList<string> nomi)
        {
            finestra.Clear();
            Partita p = avvio.Partita;
            Orologio orologio = avvio.Orologio;
            bool evento = orologio.Motivo == MotivoPausa.Evento && p.EventoInAttesa != null;
            bool cinque = orologio.Motivo == MotivoPausa.CinqueIsolati;
            Mostra(finestra, evento || cinque);

            if (cinque)
            {
                finestra.Add(Testo("Il quartiere sta per essere tuo", "titolo"));
                finestra.Add(Testo($"Tieni {p.Parametri.IsolatiPerVittoria} isolati: tienili per {p.Parametri.SettimanePerVittoria} settimane di fila e hai vinto.", "piccolo"));
                finestra.Add(Pulsante("Riprendi", orologio.Riprendi, "principale"));
                return;
            }

            if (!evento) return;
            Evento e = p.EventoInAttesa;
            finestra.Add(Testo(Frasi.TitoloEvento(e.Tipo), "titolo"));
            if (e.Isolati.Count > 0)
                finestra.Add(Testo((e.Isolati.Count == 1 ? "Isolato " : "Isolati ") + string.Join(", ", e.Isolati), "piccolo"));
            if (e.Abitante.HasValue)
                finestra.Add(Testo($"Riguarda {Frasi.Nome(nomi, e.Abitante.Value)}", "piccolo"));
            finestra.Add(Testo(Frasi.SceltaDaFare, "piccolo", "attenuato"));

            VisualElement scelte = Blocco("riga", "scelte");
            foreach (SceltaEvento scelta in e.Scelte)
            {
                SceltaEvento questa = scelta;
                scelte.Add(Pulsante(Frasi.Scelta(scelta), () => avvio.Scegli(questa), "scelta"));
            }

            finestra.Add(scelte);
        }
    }
}
