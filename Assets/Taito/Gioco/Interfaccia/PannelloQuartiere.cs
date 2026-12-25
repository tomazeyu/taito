using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// "Il quartiere" (T20): per te e per il rivale le caselle dell'obiettivo (isolati tenuti) e le settimane di fila (§5.1).
    /// La legenda dei colori sta a destra senza selezione e nella guida.
    /// </summary>
    public sealed class PannelloQuartiere
    {
        private readonly VisualElement _contenuto;

        public PannelloQuartiere(VisualElement colonna)
        {
            colonna.Add(Testo("IL QUARTIERE", "sezione"));
            _contenuto = Blocco();
            colonna.Add(_contenuto);
        }

        public void Ridisegna(Partita p)
        {
            _contenuto.Clear();
            ParametriSimulazione par = p.Parametri;

            _contenuto.Add(Testo($"Obiettivo: {par.IsolatiPerVittoria} isolati su {Rete.NumeroIsolati} per {par.SettimanePerVittoria} settimane di fila.", "piccolo"));
            _contenuto.Add(Caselle(Colori.TuSeguaci, "Tu", p.IsolatiTenuti(IdFazione.Giocatore), p.Fazione(IdFazione.Giocatore).SettimaneInVantaggio, par));
            _contenuto.Add(Caselle(Colori.RivaleSeguaci, Frasi.NomeRivale(p.Rivale), p.IsolatiTenuti(IdFazione.Rivale), p.Fazione(IdFazione.Rivale).SettimaneInVantaggio, par));
        }

        /// <summary>Nome, una casella per ogni isolato dell'obiettivo (piena se tenuto), isolati e settimane di fila.</summary>
        private static VisualElement Caselle(UnityEngine.Color colore, string chi, int isolati, int diFila, ParametriSimulazione par)
        {
            VisualElement blocco = Blocco("obiettivo");
            VisualElement riga = Blocco("riga", "riga-centrata");
            riga.Add(Testo(chi, "obiettivo-nome"));
            for (int i = 0; i < par.IsolatiPerVittoria; i++)
            {
                VisualElement casella = Blocco("casella");
                casella.style.borderTopColor = casella.style.borderBottomColor = casella.style.borderLeftColor = casella.style.borderRightColor = colore;
                if (i < isolati) casella.style.backgroundColor = colore;
                riga.Add(casella);
            }

            riga.Add(Testo(isolati > par.IsolatiPerVittoria ? $"+{isolati - par.IsolatiPerVittoria}" : "", "piccolo"));
            blocco.Add(riga);
            blocco.Add(Testo(isolati == 1 ? $"1 isolato · di fila {diFila} di {par.SettimanePerVittoria}"
                : $"{isolati} isolati · di fila {diFila} di {par.SettimanePerVittoria}", "piccolo", "attenuato"));
            return blocco;
        }

        private static VisualElement RigaFazione(UnityEngine.Color colore, string chi, int isolati)
        {
            VisualElement riga = Blocco("riga", "riga-fazione");
            riga.Add(Quadratino(colore, "quadratino-legenda"));
            riga.Add(Testo(chi, "riga-fazione-nome"));
            riga.Add(Testo(isolati == 1 ? "1 isolato" : $"{isolati} isolati", "riga-fazione-valore"));
            return riga;
        }

        /// <summary>La legenda dei colori: per chi guarda la mappa la prima volta.</summary>
        public static void Legenda(VisualElement colonna)
        {
            colonna.Add(Testo("LEGENDA", "sezione"));
            for (int i = 0; i < Colori.Legenda.Length; i++)
            {
                VisualElement riga = Blocco("riga", "riga-legenda");
                riga.Add(Quadratino(Colori.Legenda[i], "quadratino-legenda"));
                riga.Add(Testo(Frasi.Legenda[i], "piccolo"));
                colonna.Add(riga);
            }

            colonna.Add(Testo(Frasi.LegendaBlocchi, "piccolo", "attenuato"));
        }
    }
}
