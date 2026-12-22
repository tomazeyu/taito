using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>"Il quartiere": chi tiene quanti isolati, l'obiettivo e le settimane di fila (§5.1). Sotto, la legenda dei colori.</summary>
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

            _contenuto.Add(RigaFazione(Colori.TuSeguaci, "Tu", p.IsolatiTenuti(IdFazione.Giocatore)));
            _contenuto.Add(RigaFazione(Colori.RivaleSeguaci, Frasi.NomeRivale(p.Rivale), p.IsolatiTenuti(IdFazione.Rivale)));
            _contenuto.Add(Testo($"Obiettivo: {par.IsolatiPerVittoria} isolati su {Rete.NumeroIsolati} per {par.SettimanePerVittoria} settimane di fila.", "piccolo"));
            _contenuto.Add(Testo($"Di fila: tu {p.Fazione(IdFazione.Giocatore).SettimaneInVantaggio} di {par.SettimanePerVittoria} · "
                                 + $"rivale {p.Fazione(IdFazione.Rivale).SettimaneInVantaggio} di {par.SettimanePerVittoria}", "piccolo"));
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
