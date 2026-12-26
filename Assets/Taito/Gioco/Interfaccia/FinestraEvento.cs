using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// In cima alla colonna sinistra (T19): l'evento da scegliere (§6), o la pausa dei 5 isolati (§5.1).
    /// Ogni scelta mostra costo, effetto e rischio; quelle impossibili restano, spente, con il motivo.
    /// Non copre la mappa ne' la scheda: durante l'evento si possono ancora leggere abitanti e isolati.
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
            finestra.Add(Testo(Frasi.DescrizioneEvento(e, p, nomi), "testo-evento"));
            finestra.Add(Testo(Frasi.SceltaDaFare, "piccolo", "attenuato"));

            Fazione tu = p.Fazione(IdFazione.Giocatore);
            foreach (VoceScelta voce in ElencoAzioni.Scelte(p))
            {
                string nome = Frasi.Scelta(voce.Scelta);
                if (!voce.Possibile)
                {
                    finestra.Add(Testo($"<b>{nome}</b>  {Frasi.RifiutoScelta(voce, tu)}", "azione-spenta"));
                    continue;
                }

                SceltaEvento scelta = voce.Scelta;
                Button pulsante = Pulsante("", () => avvio.Scegli(scelta), "azione", "scelta-evento");
                VisualElement testa = Blocco("riga", "azione-testa");
                testa.Add(Testo(nome, "azione-nome"));
                testa.Add(Testo(Frasi.Costo(voce.Tempo, voce.Denaro), "azione-costo"));
                pulsante.Add(testa);
                pulsante.Add(Testo(Frasi.EffettoScelta(scelta, p.Parametri), "azione-effetto"));
                string rischio = Frasi.RischioScelta(scelta, p.Parametri, p.Rivale);
                if (scelta == SceltaEvento.OffrireLavoro)
                {
                    // T28: il saldo di prima e di dopo, evidenziato se arriva a zero o sotto.
                    string saldo = Frasi.SaldoConUominiInPiu(p, p.Parametri.UominiLavoro, voce.Denaro, out bool attenzione);
                    if (saldo.Length > 0) rischio += " " + (attenzione ? "Attenzione: " + Frasi.Minuscola(saldo) : saldo);
                    pulsante.EnableInClassList("scelta-a-rischio", attenzione);
                }

                if (rischio.Length > 0) pulsante.Add(Testo("Rischio: " + rischio, "azione-rischio"));
                finestra.Add(pulsante);
            }
        }
    }
}
