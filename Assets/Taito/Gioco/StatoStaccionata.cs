using System;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>Come si vede la staccionata della difesa in una settimana.</summary>
    public enum FaseStaccionata
    {
        Nessuna,
        Alta,

        /// <summary>L'ultima settimana: piu' bassa e con qualche asse mancante.</summary>
        Ultima
    }

    /// <summary>
    /// La staccionata della difesa (A5, T22): dura quanto la difesa che legge dal nucleo, settimana in corso compresa.
    /// Appena organizzata vale "questa settimana e le SettimaneDifesa dopo": 3 settimane con i parametri di oggi.
    /// [inventata per il gioco]
    /// </summary>
    public static class StatoStaccionata
    {
        /// <summary>Le settimane di difesa che restano, compresa quella in corso; 0 se l'isolato non e' difeso.</summary>
        public static int SettimaneRimaste(Func<int, bool> difesoIn, int settimana, int settimaneDifesa)
        {
            int n = 0;
            while (n <= settimaneDifesa && difesoIn(settimana + n)) n++;
            return n;
        }

        public static int SettimaneRimaste(Partita partita, int isolato, IdFazione fazione)
        {
            Isolato i = partita.Quartiere.Isolati[isolato];
            return SettimaneRimaste(s => i.DifesoDa(fazione, s), partita.SettimanaInCorso, partita.Parametri.SettimaneDifesa);
        }

        public static FaseStaccionata Fase(int rimaste) =>
            rimaste <= 0 ? FaseStaccionata.Nessuna : rimaste == 1 ? FaseStaccionata.Ultima : FaseStaccionata.Alta;

        public static FaseStaccionata Fase(Partita partita, int isolato, IdFazione fazione) =>
            Fase(SettimaneRimaste(partita, isolato, fazione));
    }
}
